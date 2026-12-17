#!/usr/bin/env python3
"""
Shards of the Realm - altın verimi: kalıcı harcamaya verilen altın ne kadar güç getiriyor?

Kamp ağacı ve Atölye (Demirci) için:
  1. Gelir: bir koşuda kasaya kaç altın geçer (4. bölüme kadar / 8. bölüme kadar / zafer; bölge 12 bölüm).
  2. Kamp düğümleri: her düğümün tamamı tek başına, tipik koşunun gücünü yüzde kaç artırır ve 100 altın başına yüzde kaç
     (bölüm 1 / 4 / 8 / 12). Altına orantılı mı, erken ve geç oyunda işe yarıyor mu?
  3. Kamp eğrisi: Kamp'a harcanan altına göre güç çarpanı (tipik koşu ve yükseltmesiz koşu) ve kaç koşuda kazanıldığı.
  4. Atölye eğrisi: aynı ölçüler, alt sınıf takımının seviyelerine göre (5 parça, malzemeler ayrıca gerekir).
  5. Aynı altına Kamp mı Atölye mi daha çok güç veriyor?

Güç = denge_analizi'ndeki tek hedef gücü (etkin DPS × etkin can). Çarpan 2,0 = iki kat güçlü. Değerler oyunun asset'lerinden
okunur; Kamp ve Atölye ayarı değişince yeniden çalıştır.

Çalıştırma (proje kökünden):
    python3 Tools/balance/altin_verimi.py                 # savaşçı ve büyücü
    python3 Tools/balance/altin_verimi.py --sinif savasci --runs 80 --seed 3

Modelin sınırları:
  * Kamp eğrisinde her düğüm aynı oranda doldurulur (ön koşul sırası yok sayılır); ekonomi düğümleri (altın, sandık,
    parşömen, gizli duvar...) güç getirmez ama bedelleri altına sayılır. Altın Mıknatısı'nın canı sayılmaz.
  * Atölye takımının 5 parçası aynı seviyede sayılır; malzeme ayrıca gerekir (süreyi asıl malzeme belirleyebilir:
    malzeme_ekonomisi.py).
  * "Kaç koşu": kasaya geçen altının --kamp-payi kadarı Kamp'a (Atölye için kalanı) gider, koşular --gelir-bolum'e kadar.
"""

import argparse
import random
import statistics
import sys
import types
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import denge_analizi as d  # noqa: E402
import malzeme_ekonomisi as m  # noqa: E402

FLOORS = (1, 4, 8, 12)  # SHA-268: bölge 12 bölüm
ALL_FLOORS = FLOORS
CAMP_STEPS = (0.0, 0.1, 0.2, 0.35, 0.5, 0.75, 1.0)
CRAFT_STEPS = (10, 20, 40, 80, 120, 160, 200)
COMPARE_GOLD = (500, 1500, 4000, 10000, 24000)
SUBS = {"warrior": "Fighter", "mage": "Elementalist"}
CLASS_TR = {"warrior": "SAVAŞÇI", "mage": "BÜYÜCÜ"}
BARE = {"key": "ciplak", "yalniz_zorla": True, "ekipmansiz": True}
TYPICAL = {"key": "tipik"}


def sample(game, scenario, runs, rng, args):
    sim = types.SimpleNamespace(isabet=args.isabet, akil=True, zanaat_build=None, kamp=0.0)
    return [d.simulate(game, dict(scenario, kamp=0.0), ALL_FLOORS, sim, rng) for _ in range(runs)]


def pack_left(runs, floor, args, **change):
    """Medyan: 4 düşmanlık sürüden sonra kalan can oranı (eksi = ölür)."""
    return statistics.median(power(r[floor]["build"], floor, args, **change)["pack_left"] for r in runs)


def power(build, floor, args, fraction=None, craft=None, meta=None):
    """Kurulumun gücü; fraction / craft / meta verilirse geçici olarak onlarla."""
    game = build.game
    saved = (build.meta_fraction, build.craft, game.meta)
    if fraction is not None:
        build.meta_fraction = fraction
    if craft is not None:
        build.craft = craft
    if meta is not None:
        game.meta = meta
    try:
        return d.evaluate(build, floor, args.isabet)
    finally:
        build.meta_fraction, build.craft, game.meta = saved


def ratio(runs, floor, args, **change):
    """Medyan güç çarpanı (değişiklikle / değişikliksiz)."""
    values = []
    for r in runs:
        b = r[floor]["build"]
        base = power(b, floor, args, fraction=0.0, meta=b.game.meta)["single_power"]
        values.append(power(b, floor, args, **change)["single_power"] / max(1e-9, base))
    return statistics.median(values)


def camp_gold(game, fraction):
    return sum(sum(n["costs"][:round(n["levels"] * fraction)]) for n in game.meta)


def craft_gold(rules, progress, pieces=5):
    return pieces * sum(rules.gold_for(level) for level in range(1, progress + 1))


def income(sub, args, rng, runs=150):
    eco = m.Economy(sub, types.SimpleNamespace(olum_payi=args.olum_payi))
    return {reach: statistics.mean(eco.run(reach, rng)[1] for _ in range(runs)) for reach in (4, 8, 12)}


def runs_for(gold, per_run):
    return "-" if gold <= 0 else f"{gold / max(1e-9, per_run):.0f}"


def interpolate(curve, gold):
    """(altın, çarpanlar) eğrisinde verilen altının çarpanları (doğrusal; eğrinin sonundan ötesi son değer)."""
    for (g0, v0), (g1, v1) in zip(curve, curve[1:]):
        if g0 <= gold <= g1:
            t = (gold - g0) / max(1e-9, g1 - g0)
            return [a + (b - a) * t for a, b in zip(v0, v1)]
    return curve[-1][1] if gold > curve[-1][0] else curve[0][1]


def fmt_x(values):
    return "  ".join(f"{v:5.2f}x" for v in values)


def class_report(cls, args, rng):
    game = d.Game(cls)
    sub = SUBS[cls]
    rules = m.Rules()
    print(f"\n{'=' * 34} {CLASS_TR[cls]} {'=' * 34}")
    gain = income(sub, args, rng)
    camp_per_run = gain[args.gelir_bolum] * args.kamp_payi
    craft_per_run = gain[args.gelir_bolum] * (1 - args.kamp_payi)
    print(f"\n1) Gelir: kasaya koşu başına ortalama altın  4. bölüme kadar {gain[4]:.0f} · 8. bölüme kadar {gain[8]:.0f} · "
          f"zafer {gain[12]:.0f}")
    print(f"   Hesap: {args.gelir_bolum}. bölüme kadar koşular, altının %{args.kamp_payi * 100:.0f}'i Kamp'a "
          f"({camp_per_run:.0f}/koşu), kalanı Atölye'ye ({craft_per_run:.0f}/koşu).")

    typical = sample(game, TYPICAL, args.runs, rng, args)
    bare = sample(game, BARE, 1, rng, args)  # yükseltmesiz ve ekipmansız koşu rastgele değil

    # 2) Düğümler
    print(f"\n2) Kamp düğümleri (tamamı tek başına, Kamp'ı boş tipik koşuya göre)")
    print(f"   {'düğüm':18} {'altın':>6}   güç artışı  bölüm 1 / 4 / 8 / 12       100 altın başına %  1 / 4 / 8 / 12")
    rows = []
    for node in sorted(game.meta, key=lambda n: (n["tier"], n["id"])):
        gains = [ratio(typical, f, args, fraction=1.0, meta=[node]) - 1 for f in FLOORS]
        rows.append((node, gains))
        if max(abs(x) for x in gains) < 0.005:
            print(f"   {node['id']:18} {node['cost']:6}   güç dışı (ekonomi / yardım)")
            continue
        per = [g / node["cost"] * 100 * 100 for g in gains]
        print(f"   {node['id']:18} {node['cost']:6}   " + " ".join(f"+%{g * 100:4.0f}" for g in gains) +
              "        " + " ".join(f"{p:5.2f}" for p in per))
    combat = [(n, g) for n, g in rows if max(abs(x) for x in g) >= 0.005]
    if combat:
        early = statistics.median(g[0] / n["cost"] * 1e4 for n, g in combat)
        late = statistics.median(g[-1] / n["cost"] * 1e4 for n, g in combat)
        print(f"   Medyan verim (100 altın başına): bölüm 1'de %{early:.2f}, bölüm 12'de %{late:.2f}"
              f" -> geç oyunda erkenin {late / max(1e-9, early):.2f} katı.")
        lows = [n["id"] for n, g in combat if g[-1] / n["cost"] * 1e4 < late * 0.5]
        highs = [n["id"] for n, g in combat if g[-1] / n["cost"] * 1e4 > late * 2]
        if lows:
            print(f"   ! Altınına göre geç oyunda zayıf (medyanın yarısından az): {', '.join(lows)}")
        if highs:
            print(f"   ! Altınına göre geç oyunda çok güçlü (medyanın 2 katından çok): {', '.join(highs)}")

    # 3) Kamp eğrisi
    print(f"\n3) Kamp eğrisi: harcanan altın -> güç çarpanı (tipik koşu) | yükseltmesiz koşu: 4'lü sürüden sonra kalan can")
    print(f"   {'doluluk':>7} {'altın':>6} {'koşu':>5}   bölüm 1 / 4 / 8 / 12              |  bölüm 4 / 8 / 12")
    camp_curve = []
    for step in CAMP_STEPS:
        gold = camp_gold(game, step)
        typ = [ratio(typical, f, args, fraction=step) for f in FLOORS]
        camp_curve.append((gold, typ))
        left = [pack_left(bare, f, args, fraction=step) for f in (4, 8, 12)]
        print(f"   %{step * 100:5.0f} {gold:6} {runs_for(gold, camp_per_run):>5}   {fmt_x(typ)}   | "
              + " ".join(f"{'ÖLÜR' if x < 0 else f'%{x * 100:.0f}':>5}" for x in left))

    # 4) Atölye eğrisi
    print(f"\n4) Atölye eğrisi ({m.SUB_TR[sub]} takımı, 5 parça aynı seviyede; malzeme ayrıca)")
    print(f"   {'seviye':>9} {'altın':>6} {'koşu':>5}   bölüm 1 / 4 / 8 / 12              100 altın başına %  1 / 12")
    craft_curve = [(0, [1.0] * len(FLOORS))]
    for progress in CRAFT_STEPS:
        gold = craft_gold(rules, progress)
        typ = [ratio(typical, f, args, fraction=0.0, craft=(sub, progress)) for f in FLOORS]
        craft_curve.append((gold, typ))
        name = m.LEVEL_TR.get(progress) or f"{d.TIER_TR[(progress - 1) // rules.per_tier]} {(progress - 1) % rules.per_tier + 1}"
        print(f"   {name:>9} {gold:6} {runs_for(gold, craft_per_run):>5}   {fmt_x(typ)}   "
              f"{(typ[0] - 1) / gold * 1e4:6.2f} {(typ[-1] - 1) / gold * 1e4:6.2f}")

    # 5) Karşılaştırma
    print(f"\n5) Aynı altın: Kamp mı Atölye mi? (güç çarpanı, bölüm 1 / 4 / 8 / 12)")
    for gold in COMPARE_GOLD:
        camp = interpolate(camp_curve, gold)
        craft = interpolate(craft_curve, gold)
        print(f"   {gold:6} altın   Kamp {fmt_x(camp)}   Atölye {fmt_x(craft)}")


def main():
    parser = argparse.ArgumentParser(description="Kamp ve Atölye'ye verilen altının güç verimi")
    parser.add_argument("--sinif", default="ikisi", choices=["ikisi", "savasci", "buyucu"])
    parser.add_argument("--runs", type=int, default=60, help="örnek tipik koşu sayısı (varsayılan 60)")
    parser.add_argument("--isabet", type=float, default=0.30, help="düşman saldırılarının isabet oranı")
    parser.add_argument("--kamp-payi", type=float, default=0.5, help="kasaya geçen altının Kamp'a giden payı")
    parser.add_argument("--olum-payi", type=float, default=0.5, help="ölünce koşu altınının kasaya geçen payı")
    parser.add_argument("--gelir-bolum", type=int, default=8, choices=[4, 8, 12], help="'kaç koşu' hesabında koşuların bölümü")
    parser.add_argument("--seed", type=int, default=None)
    args = parser.parse_args()
    seed = args.seed if args.seed is not None else random.randrange(1_000_000)
    print(f"Altın verimi (seed {seed}, {args.runs} tipik koşu, isabet %{args.isabet * 100:.0f})")
    classes = ["warrior", "mage"] if args.sinif == "ikisi" else [d.CLASSES[args.sinif]]
    for cls in classes:
        class_report(cls, args, random.Random(seed))


if __name__ == "__main__":
    main()
