#!/usr/bin/env python3
"""
Shards of the Realm - düşman değer raporu (txt).

Oyundaki bütün düşmanların ve bossların değerlerini asset'lerden okur (Data/Enemies, Data/Bosses, Data/Regions,
Resources/EnemyBalance, Resources/EnemyDamageTypes, düşman prefab'larındaki özel hamleler) ve tek bir txt'ye yazar:
  [1] temel değerler (tanımda yazanlar),
  [2] bölge bölge, bölüm bölüm can / vuruş / tehdit (bölüm büyümesi, konuk çarpanları ve özel hamleler dahil),
  [3] hasar tipi dirençleri,
  [4] bosslar,
  [5] dikkat çekenler: aynı bölgede, aynı bölümde açık olanlara göre fazla güçlü ya da zayıf kalanlar.

Çalıştırma (proje kökünden):
    python3 Tools/balance/dusman_raporu.py                 # Tools/balance/raporlar/dusman_raporu_<tarih>.txt
    python3 Tools/balance/dusman_raporu.py --cikti x.txt   # başka bir yere
    python3 Tools/balance/dusman_raporu.py --katlar 1,3,6,9,12
"""

import argparse
import datetime
import statistics
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import denge_analizi as da  # noqa: E402

REGIONS = [("zindan", "Sessiz Zindan"), ("tapinak", "Yosunlu Tapınak")]
# Dikkat eşikleri: bölümdeki açık türlerin ortancasına göre.
STRONG = 1.6
WEAK = 0.55
TAG_TR = [(1, "Canlı"), (2, "Goblin"), (4, "Ölümsüz"), (8, "Hayvan"), (16, "Uçan"), (32, "Menzilli")]


def tags_of(value):
    value = int(value or 0)
    return ",".join(name for bit, name in TAG_TR if value & bit) or "-"


def num(a, key, default=0.0):
    try:
        return float(a.get(key, default))
    except (TypeError, ValueError):
        return default


def load_enemies():
    """Bütün düşman tanımları (havuz dışı olanlar dahil) ve özel hamleleri."""
    temple_ids, _ = da.region_content("moss_temple")
    kinds = da.technique_kinds("TechniqueKind")
    cooldowns, default_cd = da.enemy_technique_cooldowns()
    damage_types = {e["id"]: e for e in (da.load_asset(da.PROJECT / "Resources" / "EnemyDamageTypes.asset").get("entries") or [])}
    result = []
    for path in sorted((da.DATA / "Enemies").glob("*.asset")):
        a = da.load_asset(path)
        eid = a.get("id", path.stem)
        tech = da.prefab_technique(eid, da.ENEMY_TECHNIQUE_GUID)
        tech_name = kinds[tech["kind"]] if tech and tech["kind"] < len(kinds) else ""
        types = damage_types.get(eid, {})
        windup, recovery, cooldown = num(a, "attackWindup", 0.3), num(a, "attackRecovery", 0.5), num(a, "attackCooldown", 1)
        cycle = max(0.3, windup + recovery + cooldown)
        first = int(num(a, "firstRoom", 1))
        result.append({
            "id": eid,
            "name": a.get("displayName", eid),
            "region": "Özel" if first >= 99 else ("Tapınak" if eid in temple_ids else "Zindan"),
            "first": first,
            "health": num(a, "maxHealth", 20),
            "damage": num(a, "attackDamage", 8),
            "tech_damage_base": num(a, "techniqueDamage", 0),
            "windup": windup,
            "cycle": cycle,
            "range": num(a, "attackRange", 0.9),
            "speed": num(a, "moveSpeed", 2),
            "aggro": num(a, "aggroRange", 6),
            "knockback": num(a, "attackKnockback", 5),
            "ranged": int(num(a, "ranged", 0)) == 1,
            "flying": int(num(a, "flying", 0)) == 1,
            "poison": (num(a, "poisonSeconds", 0), num(a, "poisonDamage", 0), num(a, "poisonTickSeconds", 0.5)),
            "tags": tags_of(a.get("tags")),
            "attack_type": da.TYPE_TR[int(types.get("attackType", 0))] if types else da.TYPE_TR[0],
            "resist": [float(types.get(t, 0)) for t in da.DAMAGE_TYPES],
            "technique": tech_name,
            "tech_cd": cooldowns.get(tech_name, default_cd) if tech_name else 0.0,
            "tech_hit": da.ENEMY_TECHNIQUE_HIT.get(tech_name, 0.0),
        })
    return result


def load_bosses():
    _, temple_bosses = da.region_content("moss_temple")
    kinds = da.technique_kinds("BossTechniqueKind")
    damage_types = {e["id"]: e for e in (da.load_asset(da.PROJECT / "Resources" / "EnemyDamageTypes.asset").get("entries") or [])}
    order = {"MadSoldier": 0, "Minotaur": 1, "CursedKnight": 2}
    order.update({k: 10 + i for i, k in enumerate(temple_bosses)})
    result = []
    for path in sorted((da.DATA / "Bosses").glob("*.asset"), key=lambda p: order.get(p.stem, 99)):
        a = da.load_asset(path)
        tuning = a.get("tuning") or {}
        tech = da.prefab_technique(path.stem, da.BOSS_TECHNIQUE_GUID)
        tech_name = kinds[tech["kind"]] if tech and tech["kind"] < len(kinds) else ""
        hits = {k: num(a, k + "Damage") for k in ("slash", "slam", "charge", "spin", "stomp")}
        tech_hit = 0.0
        if tech_name:
            slash_k, slam_k = da.BOSS_TECHNIQUE_HIT.get(tech_name, (0.5, 0.5))
            tech_hit = slash_k * hits["slash"] + slam_k * hits["slam"]
        types = damage_types.get(path.stem, {})
        specials = tuning.get("specials") or []
        if isinstance(specials, str):  # Unity enum dizisini onaltılık yazar
            specials = da.hex_ints(specials)
        result.append({
            "key": path.stem,
            "name": a.get("displayName", path.stem),
            "region": "Tapınak" if path.stem in temple_bosses else "Zindan",
            "slot": ["4. bölüm sonu", "8. bölüm sonu", "son boss"][order.get(path.stem, 0) % 10] if path.stem in order else "?",
            "health": num(a, "maxHealth", 500),
            "speed": num(a, "moveSpeed", 1.6),
            "hits": hits,
            "tech": tech_name,
            "tech_cd": tech["cooldown"] if tech and tech["cooldown"] else 0.0,
            "tech_hit": tech_hit,
            "specials": len(specials) if isinstance(specials, list) else 0,
            "special_cd": float(tuning.get("specialCooldown", 0) or 0),
            "slash_reach": float(tuning.get("slashReach", 0) or 0),
            "resist": [float(types.get(t, 0)) for t in da.DAMAGE_TYPES],
        })
    return result


def chapter_values(game, enemy, floor):
    """Bölümdeki can ve döngü başına vuruş (özel hamle dahil) ile tehdit (can × saniyelik vuruş)."""
    hp, dmg = game.enemy_at(enemy, floor)
    dps = dmg / enemy["cycle"]
    return hp, dmg, dps, hp * dps


def table(rows, headers, aligns):
    widths = [max(len(str(h)), *(len(str(r[i])) for r in rows)) if rows else len(str(h)) for i, h in enumerate(headers)]
    def line(values):
        return "  ".join(str(v).rjust(w) if a == ">" else str(v).ljust(w) for v, w, a in zip(values, widths, aligns))
    out = [line(headers), "  ".join("-" * w for w in widths)]
    out += [line(r) for r in rows]
    return "\n".join(out)


def fmt(x, digits=0):
    return f"{x:.{digits}f}" if x else "-"


def build_report(floors):
    out = []
    p = out.append
    zindan = da.Game("warrior", "zindan")
    tapinak = da.Game("warrior", "tapinak")
    enemies = load_enemies()
    bosses = load_bosses()

    p("=" * 110)
    p("SHARDS OF THE REALM - DÜŞMAN DEĞER RAPORU")
    p(f"Oluşturma: {datetime.datetime.now():%Y-%m-%d %H:%M} · kaynak: Data/Enemies, Data/Bosses, Data/Regions, Resources/EnemyBalance")
    p(f"Bölüm büyümesi: can +%{zindan.early_health_growth * 100:.0f}/bölüm ({zindan.early_growth_rooms}. bölüme kadar), sonra "
      f"+%{zindan.health_growth * 100:.0f}/bölüm; hasar +%{zindan.damage_growth * 100:.0f}/bölüm (türün ilk bölümünden sayılır).")
    p(f"Elit: can x{zindan.elite_health:g}, çıkma şansı %{zindan.elite_chance * 100:.0f}.")
    if tapinak.guest_share:
        p(f"Tapınakta konuklar (ilk bölgenin düşmanları): düşmanların %{tapinak.guest_share * 100:.0f}'i, can x{tapinak.guest_health:g}, "
          f"hasar x{tapinak.guest_damage:g}.")
    p("=" * 110)
    p("""
Sütunlar:
  Döngü  = hazırlık + toparlanma + bekleme (sn): iki sıradan saldırı arası.
  V/sn   = vuruş / döngü (saniyelik sıradan vuruş).
  Hamle  = özel hamle (EnemyTechnique), bekleme süresi ve vuruş katı (hamle vuruşu = temel × kat; zehirliler zehir dahil).
  Tehdit = can × saniyelik vuruş (hamle dahil): öldürmesi ve yanında durması ne kadar pahalı; büyük = tehlikeli.
""")

    # [1] Temel değerler
    p("[1] TEMEL DEĞERLER (tanımda yazanlar; bölüm büyümesi yok)")
    for region in ("Zindan", "Tapınak", "Özel"):
        group = sorted([e for e in enemies if e["region"] == region], key=lambda e: (e["first"], e["name"]))
        if not group:
            continue
        title = {"Zindan": "Sessiz Zindan", "Tapınak": "Yosunlu Tapınak", "Özel": "Havuz dışı (çağrılan, mimik, bölünen)"}[region]
        p(f"\n  {title}")
        rows = []
        for e in group:
            poison = f"{e['poison'][0]:g}sn x{e['poison'][1]:g}" if e["poison"][0] > 0 else "-"
            tech_base = e["tech_damage_base"] or e["damage"]
            tech = f"{e['technique']} {e['tech_cd']:g}sn x{e['tech_hit']:g} (={tech_base * e['tech_hit']:.0f})" if e["technique"] else "-"
            kind = ("uzak" if e["ranged"] else "yakın") + (", uçar" if e["flying"] else "")
            rows.append([e["name"], "-" if e["first"] >= 99 else e["first"], f"{e['health']:.0f}", f"{e['damage']:.0f}",
                         e["attack_type"], f"{e['cycle']:.1f}", f"{e['damage'] / e['cycle']:.1f}", f"{e['windup']:.2f}",
                         f"{e['range']:.1f}", f"{e['speed']:.1f}", f"{e['aggro']:.0f}", f"{e['knockback']:.0f}", kind,
                         poison, tech, e["tags"]])
        p(table(rows, ["Ad", "İlk", "Can", "Vuruş", "Tip", "Döngü", "V/sn", "Hazırlık", "Menzil", "Hız", "Fark", "İtme",
                       "Tür", "Zehir", "Hamle", "Etiket"],
                ["<", ">", ">", ">", "<", ">", ">", ">", ">", ">", ">", ">", "<", "<", "<", "<"]))

    # [2] Bölge bölge, bölüm bölüm
    p("\n\n[2] BÖLÜM BÖLÜM (o bölümdeki değerler; yalnız açılmış türler; konuk çarpanları ve hamleler dahil)")
    flags = []
    for key, title in REGIONS:
        game = zindan if key == "zindan" else tapinak
        p(f"\n  {title}")
        rows = []
        for enemy in sorted(game.enemies, key=lambda e: (e["guest"], e["first"], e["name"])):
            row = [enemy["name"] + (" (konuk)" if enemy["guest"] else ""), enemy["first"]]
            for f in floors:
                if enemy["first"] > f:
                    row.append("·")
                    continue
                hp, dmg, dps, threat = chapter_values(game, enemy, f)
                row.append(f"{hp:.0f}/{dmg:.0f}")
            rows.append(row)
        p(table(rows, ["Ad", "İlk"] + [f"B{f} can/vuruş" for f in floors], ["<", ">"] + [">"] * len(floors)))

        # Tehdit: bölümdeki açık türlerin ortancasına oran.
        p(f"\n  {title} - tehdit (can × saniyelik vuruş), bölümün ortancasına oran")
        rows = []
        medians = {}
        for f in floors:
            values = [chapter_values(game, e, f)[3] for e in game.enemies if e["first"] <= f]
            medians[f] = statistics.median(values) if values else 1.0
        for enemy in sorted(game.enemies, key=lambda e: (e["guest"], e["first"], e["name"])):
            row = [enemy["name"] + (" (konuk)" if enemy["guest"] else "")]
            for f in floors:
                if enemy["first"] > f:
                    row.append("·")
                    continue
                ratio = chapter_values(game, enemy, f)[3] / max(1e-6, medians[f])
                mark = " !" if ratio >= STRONG else " ?" if ratio <= WEAK else ""
                row.append(f"x{ratio:.2f}{mark}")
            rows.append(row)
            # İlk çıktığı bölümde dikkat çekiyorsa listeye.
            f0 = min((f for f in floors if f >= enemy["first"]), default=None)
            if f0 is not None:
                hp, dmg, dps, threat = chapter_values(game, enemy, f0)
                ratio = threat / max(1e-6, medians[f0])
                if ratio >= STRONG or ratio <= WEAK:
                    flags.append((title, enemy, f0, ratio, hp, dps))
        p(table(rows, ["Ad"] + [f"B{f}" for f in floors], ["<"] + [">"] * len(floors)))
        p("  ! ortancanın 1.6 katı ve üstü (çok güçlü)   ? 0.55 katı ve altı (çok zayıf; kendisi vurmayanlar doğal olarak düşük)")

    # [3] Dirençler
    p("\n\n[3] HASAR TİPİ DİRENÇLERİ (+ azaltır, - zayıflık; 1 = bağışık). Yalnız sıfır olmayanlar.")
    rows = []
    for e in sorted(enemies, key=lambda e: (e["region"], e["first"])):
        parts = [f"{da.TYPE_TR[i]} {v:+.0%}" if v < 1 else f"{da.TYPE_TR[i]} bağışık" for i, v in enumerate(e["resist"]) if v]
        rows.append([e["name"], e["region"], e["attack_type"], ", ".join(parts) or "-"])
    for b in bosses:
        parts = [f"{da.TYPE_TR[i]} {v:+.0%}" if v < 1 else f"{da.TYPE_TR[i]} bağışık" for i, v in enumerate(b["resist"]) if v]
        rows.append([b["name"] + " (boss)", b["region"], "-", ", ".join(parts) or "-"])
    p(table(rows, ["Ad", "Bölge", "Vuruş tipi", "Dirençler"], ["<", "<", "<", "<"]))

    # [4] Bosslar
    p("\n\n[4] BOSSLAR")
    rows = []
    for b in bosses:
        h = b["hits"]
        tech = f"{b['tech']} {b['tech_cd']:g}sn (~{b['tech_hit']:.0f})" if b["tech"] else "-"
        rows.append([b["name"], b["region"], b["slot"], f"{b['health']:.0f}", f"{b['speed']:.1f}", fmt(h["slash"]),
                     fmt(h["slam"]), fmt(h["charge"]), fmt(h["spin"]), fmt(h["stomp"]),
                     f"{b['specials']} / {b['special_cd']:g}sn" if b["specials"] else "-", tech])
    p(table(rows, ["Ad", "Bölge", "Yeri", "Can", "Hız", "Kılıç", "YereVur", "Hücum", "Dönme", "Sarsıntı",
                   "Özel (adet/bekleme)", "Bölge hamlesi"],
            ["<", "<", "<", ">", ">", ">", ">", ">", ">", ">", "<", "<"]))
    # Aynı sıradaki bosslar bölgeler arası.
    p("\n  Aynı sıradaki bosslar (tapınak / zindan oranı):")
    for slot in ("4. bölüm sonu", "8. bölüm sonu", "son boss"):
        pair = {b["region"]: b for b in bosses if b["slot"] == slot}
        if "Zindan" in pair and "Tapınak" in pair:
            z, t = pair["Zindan"], pair["Tapınak"]
            zh = statistics.mean([v for v in z["hits"].values() if v] or [1])
            th = statistics.mean([v for v in t["hits"].values() if v] or [1])
            p(f"    {slot:<14} {t['name']} / {z['name']}: can x{t['health'] / z['health']:.2f}, ortalama vuruş x{th / zh:.2f}")

    # [5] Dikkat çekenler
    p("\n\n[5] DİKKAT ÇEKENLER (ilk çıktığı raporlu bölümde, o bölümün ortanca tehdidine göre)")
    if not flags:
        p("  Yok.")
    for title, enemy, f, ratio, hp, dps in sorted(flags, key=lambda x: -x[3]):
        verdict = "çok güçlü" if ratio >= STRONG else "çok zayıf"
        note = ""
        if enemy["damage"] == 0 and not enemy["technique"]:
            note = " (kendisi vurmuyor: çağırma / patlama ile tehlikeli olabilir)"
        elif enemy["damage"] == 0:
            note = " (kendisi vurmuyor; tehdit yalnız özel hamlesinden)"
        p(f"  {title:<16} {enemy['name']:<24} B{f}: tehdit x{ratio:.2f} {verdict} - can {hp:.0f}, saniyelik vuruş {dps:.1f}{note}")
    p("""
Notlar:
  * Tehdit kaba bir ölçüdür: çağırma (Nekromant, Yılan Rahibe), patlama (Bombacı), ölünce bulut (Spor Mantarı), kalkan
    (Kalkanlı Asker, Yosun Golemi), sürü halinde gelme ve menzil hesaba katılmaz. "?" alan uzaktan/çağıran türler çoğu
    zaman başka yoldan tehlikelidir; önce oyunda bak.
  * Özel hamle vuruşu Tools/balance/denge_analizi.py'deki ENEMY_TECHNIQUE_HIT / BOSS_TECHNIQUE_HIT katlarıyla sayılır.
  * Değerleri değiştirmek için: Data/Enemies/<id>.asset (Inspector) ve boss'ta Data/Bosses/<ad>.asset.
""")
    return "\n".join(out)


def main():
    parser = argparse.ArgumentParser(description="Düşman değer raporu (txt)")
    parser.add_argument("--katlar", default="1,4,8,12", help="raporlanacak bölümler")
    parser.add_argument("--cikti", default="", help="txt yolu (varsayılan raporlar/dusman_raporu_<tarih>.txt)")
    args = parser.parse_args()
    floors = sorted({int(x) for x in args.katlar.split(",") if x.strip()})
    text = build_report(floors)
    path = Path(args.cikti) if args.cikti else (
        Path(__file__).resolve().parent / "raporlar" / f"dusman_raporu_{datetime.datetime.now():%Y-%m-%d_%H-%M}.txt")
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")
    print(text)
    print(f"\nRapor kaydedildi: {path}")


if __name__ == "__main__":
    main()
