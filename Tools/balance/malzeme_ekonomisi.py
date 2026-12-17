#!/usr/bin/env python3
"""
Shards of the Realm - malzeme ekonomisi (SHA-101).

Atölye'nin (alt sınıf ekipmanı) ilerleme hızını ölçer: koşu başına ne kadar malzeme (tier tier) ve altın gelir,
bir alt sınıf takımını her tierin 40. seviyesine (tier atlatmalar dahil) çıkarmak kaç koşu sürer (SHA-104).

Değerler oyundan okunur (denge_analizi.py'nin Game sınıfı + C# sabitleri):
  * Düşme olasılıkları  : World/Crafting/CraftMaterials.cs (MaterialDrops)
  * Maliyet             : World/Crafting/CraftedGear.cs (GoldFor ve MaterialsFor ile aynı; tier atlatma dahil)
  * Eritme              : World/Crafting/ItemStash.cs (grup malzemesi, metal eşyaya Metal Hurdası, büyücü eşyasına
                          Gizem Kristali, 9. seviyeden +1,
                          efsane 3 turuncu)
  * Düşman sayısı, elit, tür ağırlıkları, ekipman düşmesi ve tier tablosu: denge_analizi.Game
  * Altın: World/Progress/GoldDrops.cs

Çalıştırma (proje kökünden):
    python3 Tools/balance/malzeme_ekonomisi.py
    python3 Tools/balance/malzeme_ekonomisi.py --kariyer 300 --atolye-payi 0.5 --seed 1
    python3 Tools/balance/malzeme_ekonomisi.py --alt-sinif Fighter

Modelin sınırları:
  * Bir koşu "N. bölüme kadar" sayılır: 1..N bölümlerin hepsi temizlenir (12 = zafer; SHA-268 öncesi 24). Ölümde koşu altınının
    --olum-payi kadarı kasaya geçer (oyunda güvencedeki + riskteki yarısı; yaklaşık).
  * Oyuncu Atölye'de çalıştığı alt sınıfla oynar (nişan düşer). Kırılan eşyalar, gizli sandıklar, oda kuralları ve
    lanetler sayılmaz. Bulunan her eşya koşu sonunda saklanır ve eritilir (çanta 24 + 5 yuva).
  * Altının --atolye-payi kadarı Atölye'ye gider, kalanı Kamp ağacına.
"""

import argparse
import random
import re
import statistics
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from denge_analizi import CLASSES, DATA, SCRIPTS, TIER_TR, Game, cs_const, load_asset  # noqa: E402

CRAFT_FILE = "World/Crafting/CraftMaterials.cs"
MATERIAL_TR = {
    "MetalScrap": "Metal Hurdası", "BoneDust": "Kemik Tozu", "SoulEssence": "Ruh Özü", "SwampEssence": "Bataklık Özü",
    "CrystalShard": "Kristal Kırığı", "LeatherCloth": "Deri ve Kumaş", "FireDust": "Ateş Tozu",
    "IceCrystal": "Buz Kristali", "StormEssence": "Fırtına Özü", "Obsidian": "Obsidyen", "BloodDrop": "Kan Damlası",
    "MysteryCrystal": "Gizem Kristali", "WarriorSeal": "Savaşçı Mührü", "MageSeal": "Büyücü Mührü",
    "FighterInsignia": "Dövüşçü Nişanı", "SentinelInsignia": "Sentinel Nişanı",
    "ElementalistInsignia": "Elementçi Nişanı", "RunesmithInsignia": "Rünbilimci Nişanı",
}
SUB_TR = {"Fighter": "Dövüşçü", "Sentinel": "Sentinel", "Elementalist": "Elementçi", "Runesmith": "Rünbilimci"}
SUB_CLASS = {"Fighter": "warrior", "Sentinel": "warrior", "Elementalist": "mage", "Runesmith": "mage"}
SLOT_TR = {"Weapon": "Silah", "Shield": "Kalkan/Odak", "Armor": "Zırh/Cübbe", "Boots": "Ayakkabı", "Gloves": "Eldiven"}
ELEMENTS = ["FireDust", "IceCrystal", "StormEssence", "Obsidian"]
UNTIERED = {"WarriorSeal", "MageSeal", "FighterInsignia", "SentinelInsignia", "ElementalistInsignia", "RunesmithInsignia"}
# Kilometre taşları (ilerleme 1..200): üretme, her tierin 40'ı.
LEVELS = (1, 40, 80, 120, 160, 200)
LEVEL_TR = {1: "üret", 40: "Beyaz40", 80: "Yeşil40", 120: "Mavi40", 160: "Mor40", 200: "Trnc40"}
BAG_SLOTS = 24 + 5


class Rules:
    """Düşme, eritme ve maliyet kuralları (C#'tan)."""

    def __init__(self):
        c = lambda name, d: cs_const(CRAFT_FILE, name, d)  # noqa: E731
        self.normal = c("NormalChance", 0.06)
        self.elite_element = c("EliteElementChance", 0.5)
        self.elite_family = c("EliteFamilyChance", 0.25)
        self.elite_seal = c("EliteSealChance", 0.35)
        self.elite_insignia = c("EliteInsigniaChance", 0.5)
        self.elite_crystal = c("EliteCrystalChance", 0.08)
        self.boss_crystal = int(c("BossCrystalCount", 1))
        self.w_family, self.w_soul, self.w_seal = c("FamilyWeight", 3), c("SoulWeight", 1), c("SealWeight", 1)
        stash = "World/Crafting/ItemStash.cs"
        self.legendary_count = int(cs_const(stash, "LegendaryCount", 3))
        self.bonus_level = int(cs_const(stash, "BonusLevel", 9))
        gear = "World/Crafting/CraftedGear.cs"
        g = lambda name, d: cs_const(gear, name, d)  # noqa: E731
        text = (SCRIPTS / gear).read_text(encoding="utf-8")
        arr = lambda name: [float(x.strip().rstrip("f")) for x in  # noqa: E731
                            re.search(rf"{name}\s*=\s*\{{([^}}]*)\}}", text).group(1).split(",")]
        self.per_tier = int(re.search(r"LevelsPerTier\s*=\s*(\d+)", text).group(1))
        self.max = self.per_tier * 5
        self.gold_base, self.gold_per_level = g("GoldBase", 5), g("GoldPerLevel", 0.025)
        self.tier_gold, self.ascend_gold = arr("TierGold"), arr("AscendGold")
        self.ascend = {k: int(g("Ascend" + k, d)) for k, d in
                       (("Crystals", 3), ("Insignias", 3), ("Seals", 3), ("Primary", 2))}
        self.craft_primary = int(g("CraftPrimary", 3))
        self.secondary_from, self.secondary_every = int(g("SecondaryFrom", 11)), int(g("SecondaryEvery", 4))
        self.seal_every = int(g("SealEvery", 10))
        gold = "World/Progress/GoldDrops.cs"
        self.enemy_gold = cs_const(gold, "EnemyGold", 1) * (1 + cs_const(gold, "EnemyDoubleGoldChance", 0.2))
        self.elite_gold = cs_const(gold, "EliteGold", 5)
        self.chest_gold = cs_const(gold, "ChestGold", 10)
        self.room_gold = cs_const(gold, "RoomClearPerRoom", 2)
        self.boss_gold = cs_const(gold, "BossGoldPerLevel", 100)
        text = (SCRIPTS / "World/Crafting/ItemStash.cs").read_text(encoding="utf-8")
        self.groups = {k: v for k, v in re.findall(r'\["(\w+)"\]\s*=\s*CraftMaterial\.(\w+)', text)}
        self.pieces = self._pieces()

    def _pieces(self):
        text = (SCRIPTS / "World/Crafting/CraftedGear.cs").read_text(encoding="utf-8")
        out = {}
        for block in text.split("new Piece {")[1:]:
            sub = re.search(r'Subclass = "(\w+)"', block).group(1)
            out.setdefault(sub, []).append({
                "slot": re.search(r"Slot = EquipmentSlot\.(\w+)", block).group(1),
                "primary": re.search(r"Primary = CraftMaterial\.(\w+)", block).group(1),
                "secondary": re.search(r"Secondary = CraftMaterial\.(\w+)", block).group(1),
            })
        return out

    def tier_of(self, progress):
        return min(4, (max(1, progress) - 1) // self.per_tier)

    def level_in_tier(self, progress):
        return (progress - 1) % self.per_tier + 1

    def is_ascension(self, progress):
        return progress > 1 and self.level_in_tier(progress) == 1

    def gold_for(self, progress):
        tier = self.tier_of(progress)
        if self.is_ascension(progress):
            return round(self.ascend_gold[tier])
        return round(self.gold_base * self.tier_gold[tier] * (1 + self.gold_per_level * (self.level_in_tier(progress) - 1)))

    def needs(self, sub, piece, progress):
        """CraftedGear.MaterialsFor: [(malzeme, en az tier, adet)]."""
        tier = self.tier_of(progress)
        level = self.level_in_tier(progress)
        seal = "MageSeal" if SUB_CLASS[sub] == "mage" else "WarriorSeal"
        if progress == 1:
            return [(piece["primary"], tier, self.craft_primary)]
        if self.is_ascension(progress):
            a = self.ascend
            return [("CrystalShard", tier, a["Crystals"]), (piece["primary"], tier, a["Primary"]),
                    (sub + "Insignia", 0, a["Insignias"]), (seal, 0, a["Seals"])]
        out = []
        if level % 2 == 1:
            out.append((piece["primary"], tier, 1))
        if level >= self.secondary_from and level % self.secondary_every == 0:
            out.append((piece["secondary"], tier, 1))
        if level % self.seal_every == 0:
            out.append((seal, 0, 1))
        return out


def load_enemy_families(game):
    """Düşman id -> türüne özgü malzemeler (MaterialDrops.FamilyOf)."""
    families = {}
    for path in sorted((DATA / "Enemies").glob("*.asset")):
        a = load_asset(path)
        tags = int(a.get("tags", 0))
        fam = []
        if int(a.get("undead", 0)) or tags & 4:
            fam.append("BoneDust")
        if tags & (2 | 8):
            fam.append("LeatherCloth")
        extra = {"Necromancer": ["BoneDust", "MysteryCrystal"], "ShieldSoldier": ["MetalScrap"], "Mimic": ["MetalScrap"],
                 "Slime": ["SwampEssence"], "SlimeSmall": ["SwampEssence"]}.get(a["id"], [])
        for m in extra:
            if m not in fam:
                fam.append(m)
        families[a["id"]] = fam
    return families


def load_items(cls):
    """Sınıfın bulabileceği eşyalar (başlangıç takımı hariç): id, sınıf, efsane mi."""
    items = []
    for path in sorted((DATA / "Equipment").glob("*.asset")):
        a = load_asset(path)
        slot = int(a.get("slot", 0))
        if slot >= 5 or a["id"] in ("wooden_sword", "wooden_shield", "wooden_staff", "apprentice_focus"):
            continue
        item_class = a.get("classId") or ""
        if item_class and item_class != cls:
            continue
        if not item_class and slot < 2 and cls == "mage":
            continue
        items.append({"id": a["id"], "cls": item_class, "legendary": not int(a.get("hasTiers", 1))})
    return items


def melt(rules, item, tier, level):
    """ItemStash.MeltYield: [(malzeme, tier, adet)]."""
    out_tier = 4 if item["legendary"] else tier
    group = rules.groups.get(item["id"].split("_")[0])
    if group is None and item["cls"] == "mage":
        group = "MysteryCrystal"
    out = []
    if group:
        out.append((group, out_tier, rules.legendary_count if item["legendary"] else 2 if level >= rules.bonus_level else 1))
    if group != "LeatherCloth" and item["cls"] != "mage":
        out.append(("MetalScrap", out_tier, 1))
    elif item["cls"] == "mage" and group != "MysteryCrystal":
        out.append(("MysteryCrystal", out_tier, 1))
    return out


class Economy:
    def __init__(self, sub, args):
        self.sub = sub
        self.cls = SUB_CLASS[sub]
        self.game = Game(self.cls)
        self.rules = Rules()
        self.families = load_enemy_families(self.game)
        self.items = load_items(self.cls)
        self.seal = "MageSeal" if self.cls == "mage" else "WarriorSeal"
        self.insignia = sub + "Insignia"
        self.args = args

    def tier(self, floor, rng):
        weights = self.game.tier_weights(floor)
        return rng.choices(range(5), weights=weights)[0]

    def run(self, reach, rng):
        """Bir koşu (1..reach bölüm): ({(malzeme, tier): adet}, kasaya giden altın)."""
        g, r = self.game, self.rules
        bag = {}
        found = []

        def add(material, floor, count=1, tier=None):
            t = 0 if material in UNTIERED else (self.tier(floor, rng) if tier is None else tier)
            bag[(material, t)] = bag.get((material, t), 0) + count

        gold = 0.0
        for floor in range(1, reach + 1):
            roster = g.roster(floor)
            enemies = [e for e, _ in roster]
            weights = [w for _, w in roster]
            count = int(round(g.enemies_per_floor(floor)))
            for _ in range(count):
                enemy = rng.choices(enemies, weights=weights)[0]
                family = self.families.get(enemy["id"], [])
                if rng.random() < g.elite_chance:
                    gold += r.elite_gold
                    if rng.random() < r.elite_element:
                        add(rng.choice(ELEMENTS), floor)
                    if family and rng.random() < r.elite_family:
                        add(rng.choice(family), floor)
                    if rng.random() < r.elite_seal:
                        add(self.seal, floor)
                    if rng.random() < r.elite_insignia:
                        add(self.insignia, floor)
                    if rng.random() < r.elite_crystal:
                        add("CrystalShard", floor)
                    if rng.random() < g.elite_drop:
                        found.append((floor, self.tier(floor, rng)))
                    continue
                gold += r.enemy_gold
                if rng.random() < g.normal_drop:
                    found.append((floor, self.tier(floor, rng)))
                if rng.random() >= r.normal:
                    continue
                total = len(family) * r.w_family + r.w_soul + r.w_seal
                pick = rng.random() * total
                if pick < len(family) * r.w_family:
                    add(family[min(len(family) - 1, int(pick / r.w_family))], floor)
                elif pick < len(family) * r.w_family + r.w_soul:
                    add("SoulEssence", floor)
                else:
                    add(self.seal, floor)
            gold += r.chest_gold
            if floor in g.boss_rooms:
                add("CrystalShard", floor, r.boss_crystal)
                add(self.seal, floor)
                add(self.insignia, floor)
                found.append((floor, self.tier(floor, rng)))
                gold += r.boss_gold * (g.boss_rooms.index(floor) + 1)  # GoldDrops.ForBoss: 50 x boss sırası
            else:
                gold += r.room_gold * floor
        for floor, tier in found[-BAG_SLOTS:]:
            for material, t, n in melt(r, rng.choice(self.items), tier, floor):
                add(material, floor, n, t)
        if reach < g.room_count:
            gold *= self.args.olum_payi
        return bag, gold

    def career(self, reach_of, rng, pieces):
        """Koşular birikir, açgözlü yükseltme (en düşük seviyeli parça önce). {seviye: kaçıncı koşuda}."""
        r = self.rules
        stock = {}
        bank = 0.0
        levels = [0] * len(pieces)
        reached = {}
        for run_index in range(1, self.args.tavan + 1):
            bag, gold = self.run(reach_of(run_index), rng)
            for key, n in bag.items():
                stock[key] = stock.get(key, 0) + n
            bank += gold * self.args.atolye_payi
            while True:
                i = min(range(len(pieces)), key=lambda k: levels[k])
                nxt = levels[i] + 1
                if nxt > r.max or not self._try_upgrade(stock, pieces[i], nxt, bank):
                    break
                bank -= r.gold_for(nxt)
                levels[i] = nxt
            low = min(levels)
            for lv in LEVELS:
                if low >= lv and lv not in reached:
                    reached[lv] = run_index
            if low >= r.max:
                break
        return reached

    def _try_upgrade(self, stock, piece, level, bank):
        if bank < self.rules.gold_for(level):
            return False
        plan = []
        for material, min_tier, count in self.rules.needs(self.sub, piece, level):
            left = count
            for t in range(min_tier, 5):
                take = min(left, stock.get((material, t), 0))
                if take:
                    plan.append(((material, t), take))
                    left -= take
                if not left:
                    break
            if left:
                return False
        for key, take in plan:
            stock[key] -= take
        return True


SCENARIOS = [
    # SHA-268: bölge 12 bölüm (4, 8, 12'de boss).
    ("kisa", "Hep 4. bölüme kadar", lambda i: 4),
    ("orta", "Hep 8. bölüme kadar", lambda i: 8),
    ("tam", "Hep zafer (12)", lambda i: 12),
    ("gelisen", "Gelişen oyuncu (2. bölümden başlar, her koşu +1, 12'de kalır)", lambda i: min(12, 1 + i)),
]


def income_report(eco, rng, runs):
    sub = eco.sub
    needed = set()
    for piece in eco.rules.pieces[sub]:
        needed |= {piece["primary"], piece["secondary"]}
    needed |= {eco.seal, eco.insignia}
    print(f"Koşu başına ortalama gelir ({SUB_TR[sub]} takımının malzemeleri; tier: B/Y/M/Mo/T)")
    header = f"  {'Malzeme':<18}" + "".join(f"{name:>22}" for _, name, _ in SCENARIOS[:3])
    print(header)
    totals = {}
    golds = {}
    for key, _, reach in SCENARIOS[:3]:
        acc = {}
        gold = 0.0
        for _ in range(runs):
            bag, g = eco.run(reach(1), rng)
            gold += g
            for k, n in bag.items():
                acc[k] = acc.get(k, 0) + n
        totals[key] = {k: v / runs for k, v in acc.items()}
        golds[key] = gold / runs
    for material in sorted(needed, key=lambda m: list(MATERIAL_TR).index(m)):
        row = f"  {MATERIAL_TR[material]:<18}"
        for key, _, _ in SCENARIOS[:3]:
            if material in UNTIERED:
                cell = f"{totals[key].get((material, 0), 0):.1f}"
            else:
                cell = "/".join(f"{totals[key].get((material, t), 0):.1f}" for t in range(5))
            row += f"{cell:>22}"
        print(row)
    print(f"  {'Altın (kasaya)':<18}" + "".join(f"{golds[k]:>22.0f}" for k, _, _ in SCENARIOS[:3]))
    print()


def cost_report(eco):
    r = eco.rules
    print(f"Bir parçanın toplam bedeli (üretme → Turuncu 40, tier atlatmalar dahil): "
          f"{sum(r.gold_for(l) for l in range(1, r.max + 1))} altın; malzemeler (tier: B/Y/M/Mo/T):")
    for piece in r.pieces[eco.sub]:
        sums = {}
        for level in range(1, r.max + 1):
            for material, tier, count in r.needs(eco.sub, piece, level):
                sums[(material, tier)] = sums.get((material, tier), 0) + count
        parts = []
        for material in dict.fromkeys(m for m, _ in sums):
            if material in UNTIERED:
                parts.append(f"{MATERIAL_TR[material]} {sums[(material, 0)]}")
            else:
                parts.append(f"{MATERIAL_TR[material]} " + "/".join(str(sums.get((material, t), 0)) for t in range(5)))
        print(f"  {SLOT_TR[piece['slot']]:<12} " + ", ".join(parts))
    print()


def career_report(eco, rng, careers):
    pieces = eco.rules.pieces[eco.sub]
    cap = eco.args.tavan
    print(f"Takımın ({len(pieces)} parça) en düşük seviyesi kaçıncı koşuda? (medyan, {careers} kariyer; '>{cap}' = tavanda bitmedi)")
    print(f"  {'Senaryo':<62}" + "".join(f"{LEVEL_TR[l]:>9}" for l in LEVELS))
    for key, name, reach_of in SCENARIOS:
        results = [eco.career(reach_of, rng, pieces) for _ in range(careers)]
        row = f"  {name:<62}"
        for lv in LEVELS:
            values = [res.get(lv, cap + 1) for res in results]
            med = statistics.median(values)
            row += f"{'>' + str(cap) if med > cap else int(med):>9}"
        print(row)
    print()


def bottleneck_report(eco, rng):
    """Tam koşularla 25'e giderken en çok beklenen malzeme: her seviyede ilk eksik kalan."""
    pieces = eco.rules.pieces[eco.sub]
    r = eco.rules
    waits = {}
    stock, bank, levels = {}, 0.0, [0] * len(pieces)
    for _ in range(eco.args.tavan):
        bag, gold = eco.run(eco.args.darbogaz_bolum, rng)
        for k, n in bag.items():
            stock[k] = stock.get(k, 0) + n
        bank += gold * eco.args.atolye_payi
        while True:
            i = min(range(len(pieces)), key=lambda k: levels[k])
            nxt = levels[i] + 1
            if nxt > r.max:
                break
            if eco._try_upgrade(stock, pieces[i], nxt, bank):
                bank -= r.gold_for(nxt)
                levels[i] = nxt
                continue
            # Neden olmadı?
            if bank < r.gold_for(nxt):
                waits["Altın"] = waits.get("Altın", 0) + 1
            else:
                for material, min_tier, count in r.needs(eco.sub, pieces[i], nxt):
                    have = sum(stock.get((material, t), 0) for t in range(min_tier, 5))
                    if have < count:
                        label = MATERIAL_TR[material] + ("" if material in UNTIERED else f" ({TIER_TR[min_tier]}+)")
                        waits[label] = waits.get(label, 0) + 1
                        break
            break
        if min(levels) >= r.max:
            break
    print(f"Darboğaz ({eco.args.darbogaz_bolum}. bölüme kadar koşularla): yükseltmeyi en çok bekleten (koşu sayısı)")
    for label, n in sorted(waits.items(), key=lambda kv: -kv[1])[:6]:
        print(f"  {label:<28} {n}")
    print()


def main():
    parser = argparse.ArgumentParser(description="Shards of the Realm malzeme ekonomisi (Atölye ilerlemesi)")
    parser.add_argument("--alt-sinif", default="", help="Fighter, Sentinel, Elementalist, Runesmith (boş: hepsi)")
    parser.add_argument("--kariyer", type=int, default=40, help="senaryo başına kariyer sayısı (varsayılan 40)")
    parser.add_argument("--gelir-kosu", type=int, default=200, help="gelir tablosu için koşu sayısı")
    parser.add_argument("--tavan", type=int, default=300, help="bir kariyerde en çok koşu (varsayılan 300)")
    parser.add_argument("--atolye-payi", type=float, default=0.5, help="altının Atölye'ye giden payı (varsayılan 0.5)")
    parser.add_argument("--olum-payi", type=float, default=0.5, help="ölünce koşu altınının kasaya geçen payı")
    parser.add_argument("--darbogaz-bolum", type=int, default=16, help="darboğaz analizinde koşuların bölümü")
    parser.add_argument("--seed", type=int, default=None)
    args = parser.parse_args()
    seed = args.seed if args.seed is not None else random.randrange(1_000_000)
    subs = [args.alt_sinif] if args.alt_sinif else ["Fighter", "Sentinel", "Elementalist", "Runesmith"]
    print(f"Malzeme ekonomisi  (seed {seed}, Atölye payı {args.atolye_payi:.0%}, ölümde altının {args.olum_payi:.0%}'i)\n")
    for sub in subs:
        rng = random.Random(seed)
        eco = Economy(sub, args)
        print(f"{'=' * 30} {SUB_TR[sub].upper()} {'=' * 30}\n")
        cost_report(eco)
        income_report(eco, rng, args.gelir_kosu)
        career_report(eco, rng, args.kariyer)
        bottleneck_report(eco, rng)


if __name__ == "__main__":
    main()
