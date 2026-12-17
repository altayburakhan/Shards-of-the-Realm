#!/usr/bin/env python3
"""
Shards of the Realm - denge analizi.

Oyunun değerlerini doğrudan Unity asset'lerinden ve C# sabitlerinden okur (Data/Upgrades, Data/Enemies,
Data/Bosses, Data/Equipment, Data/MetaUpgrades, Resources/EnemyBalance, Resources/EnemyDamageTypes, Player.prefab).
Sonra senaryoları Monte Carlo ile koşar: her senaryo yüzlerce rastgele run'dır (sandık teklifleri, ekipman düşüşleri
oyundaki olasılıklarla). Her seferinde farklı sonuç çıkar; aynı sonucu görmek için --seed ver.

Çalıştırma (proje kökünden):
    python3 Tools/balance/denge_analizi.py                       # savaşçı ve büyücü (varsayılan)
    python3 Tools/balance/denge_analizi.py --sinif buyucu        # yalnız büyücü (+ savaşçıyla karşılaştırma)
    python3 Tools/balance/denge_analizi.py --runs 600 --kamp 1 --katlar 1,8,16,24
    python3 Tools/balance/denge_analizi.py --senaryo guc5        # yalnız bir senaryo
    python3 Tools/balance/denge_analizi.py --liste               # senaryoları ve yükseltme id'lerini yaz

Rapor ekrana yazılır ve Tools/balance/raporlar/<tarih>_seed<seed>.txt dosyasına kaydedilir (--kaydetme ile kaydedilmez).

Senaryo eklemek için aşağıdaki SCENARIOS listesine bir sözlük ekle.

Modelin sınırları (sonuçları okurken akılda tut):
  * Yükseltmelerin değer (stat) etkileri tam oyundaki formülle hesaplanır (eklemeler + yüzdeler; yetenek yüzdeleri
    0.85 katıyla azalarak). Sınıf yeteneklerinin özel etkileri (Savaş Ritmi, Kan Tutkusu, Yüzyüze...) kaba ortalamayla
    yaklaşıklanır; Karşı Saldırı, Kusursuz Blok gibi zamanlamaya bağlı etkiler hesaba katılmaz.
  * Ekipmanın yalnız değerleri (hasar, zırh, direnç, hız...) sayılır; giysi/kılıç özel etkileri (Gölge, Rakip...) sayılmaz.
  * Düşman ve boss özel hamleleri (EnemyTechnique, BossTechnique) ortalama vuruşa eklenir: düşmanda saldırı döngüsü
    başına (vuruş katı × döngü / bekleme), bossta ortalamaya bir saldırı olarak (katlar ENEMY/BOSS_TECHNIQUE_HIT'te).
    Tapınakta konuk türler (ilk bölgenin düşmanları) bölge içeriğindeki pay ve can/hasar çarpanıyla havuza girer.
  * Oyuncu becerisi tek sayıyla temsil edilir: düşman saldırılarının ne kadarı isabet eder (--isabet, varsayılan 0.30).
    Blok, takla ve hareket bu sayının içindedir.
"""

import argparse
import contextlib
import datetime
import io
import math
import random
import re
import statistics
import struct
import sys
from pathlib import Path

try:
    import yaml
except ImportError:  # pragma: no cover
    sys.exit("PyYAML gerekli: pip install pyyaml")

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "Assets" / "_Project"
DATA = PROJECT / "Data"
SCRIPTS = PROJECT / "Scripts"

# PlayerStat sırası (PlayerStats.cs ile aynı; asset'ler int saklar).
STATS = [
    "MaxHealth", "MoveSpeed", "AttackDamage", "AttackSpeed", "CritChance", "BlockReduction", "Knockback", "AttackArc",
    "AttackRange", "BlockMoveMultiplier", "KillShieldSeconds", "KillShieldReduction", "BlockArc", "BlockStunSeconds",
    "BlockReflectDamage", "BlockReflectMaxHealth", "CounterMultiplier", "CounterExecute", "CounterKillSeconds",
    "CounterKillMoveSpeed", "CounterKillAttackSpeed", "CleaveFalloff", "WallSlamDamage", "BleedSeconds",
    "BleedMaxStacks", "BleedLifesteal", "ComboDash", "DodgeCooldown", "PhysicalResistance", "BleedDamage",
    "RhythmMaxStacks", "RhythmDamagePerStack", "RhythmAttackSpeedPerStack", "RhythmMaxCrit", "PerfectBlockKnockback",
    "PerfectBlockStunSeconds", "PerfectBlockDamage", "PerfectBlockDodgeReset", "GritCapBonus", "Armor",
    "FireResistance", "WaterResistance", "LightningResistance", "SoundResistance", "RotResistance",
    "PoisonResistance", "BloodResistance", "GritGainBonus", "EarthResistance",
    # Büyücü: Rünbilimci (SHA-36) ve Elementçi (SHA-37).
    "ForkCount", "ForkSplit", "BounceCount", "BounceDamage", "BounceEnemies", "OrbitOrbs", "OrbitSeconds", "OrbitLaunch",
    "DelaySeconds", "DelayDamage", "DelayMines", "DelayLinkDamage", "MirrorSeconds", "MirrorGhosts", "MirrorFinale",
    "BarCapacity", "FullBarDamage", "TripleDerive", "DerivedDamageBonus", "TripleDamageBonus", "TripleEcho",
    "BurnStacks", "BurnSpread", "BurnBlast", "PoisonMarkSeconds", "PoisonVulnerability", "PoisonPuddle",
    "ChainBonusJumps", "ChainCharge", "ChainGrowth",
]
S = {name: i for i, name in enumerate(STATS)}
DAMAGE_TYPES = ["physical", "fire", "water", "lightning", "sound", "rot", "poison", "blood", "earth"]
TYPE_TR = ["Fiziksel", "Ateş", "Su", "Yıldırım", "Ses", "Çürüme", "Zehir", "Kan", "Toprak"]
SLOTS = ["weapon", "shield", "armor", "boots", "gloves"]
SLOT_TR = {"weapon": "Kılıç", "shield": "Kalkan", "armor": "Zırh", "boots": "Ayakkabı", "gloves": "Eldiven"}
TIER_TR = ["Beyaz", "Yeşil", "Mavi", "Mor", "Turuncu"]
FRACTION_STATS = {S[n] for n in ("CritChance", "PhysicalResistance", "BlockReduction", "BounceDamage", "DelayDamage",
                                  "DelayLinkDamage", "FullBarDamage", "DerivedDamageBonus", "TripleDamageBonus",
                                  "PoisonVulnerability", "ChainGrowth")}
CLASSES = {"savasci": "warrior", "buyucu": "mage"}
# Kamp etkileri (MetaEffect sırası): büyücüye özel olanlar.
META_TRIPLE_CAST, META_REACTION_LEECH, META_REACTION_WAVE, META_ECHO_DURATION, META_BLINK_PATH = 24, 25, 26, 27, 28
# SHA-90: Mana Kalkanı (+ Kristal Kalkan), Toprak Zırhı, Su Şifası.
META_MANA_WARD, META_EARTH_ARMOR, META_WATER_MEND = 29, 30, 31
# SHA-179: Dayanıklılık / Dev Yürek ve Saldırı / Usta Kılıç oransal (+%can, +%hasar).
META_HEALTH_PERCENT, META_DAMAGE_PERCENT = 33, 34
# SHA-180: Altın Mıknatısı (çekilen para can; sayılmaz, küçük), Dikenli Zırh (vurana yansıma), Yanık İz (kombo yakar, 3 sn).
META_GOLD_MAGNET, META_THORNS, META_COMBO_BURN = 35, 36, 37
COMBO_BURN_SECONDS, COMBO_LENGTH = 3.0, 3
# Yaklaşık: Toprak / Su içeren atışların payı (temel + türetilmiş), Toprak Zırhı'nın açık kalma oranı, kalkanın dövüş
# başına dolma sayısı (3 sn vurulmayınca dolar).
EARTH_UPTIME, WATER_SHARE, WARD_REFILLS = 0.5, 0.45, 2.0
# Kamp kesişimleri (MetaEffect sırası): Son Nefes, İkinci Rüzgâr / Kristal Koza, ışınlanma / takla beklemesi ve patlaması,
# Yankı Kaçışı.
META_DODGE_COOLDOWN, META_LAST_BREATH, META_SECOND_WIND, META_DODGE_BLAST, META_ECHO_ESCAPE = 3, 12, 13, 20, 32
# Son Nefes bölüm başına bir ölümcül vuruşu savuşturur: etkin cana azami canın bu kadarı sayılır.
LAST_BREATH_VALUE = 0.3
# Güç endeksinde sürü payı: dövüşlerin bu kadarı 4'lü sürüye karşı sayılır (büyücüde atışın kaç düşmana değdiği,
# savaşçıda savurmanın yayılması). Sürü etkisi olan yükseltmeler (rünler, zincir, Usta Savaşçı) böylece değer kazanır.
CROWD_SHARE = 0.35


# Atölye (crafting, SHA-98; aşamalı sistem SHA-104): alt sınıf ekipmanı C# kodundan (World/Crafting/CraftedGear.cs) okunur.
CRAFT_SLOT = {"Weapon": "weapon", "Shield": "shield", "Armor": "armor", "Boots": "boots", "Gloves": "gloves"}
def _craft_constants():
    text = (SCRIPTS / "World/Crafting/CraftedGear.cs").read_text(encoding="utf-8")
    per = re.search(r"LevelsPerTier\s*=\s*(\d+)", text)
    scale = re.search(r"TierScale\s*=\s*\{([^}]*)\}", text)
    levels = int(per.group(1)) if per else 40
    scales = [float(x.strip().rstrip("f")) for x in scale.group(1).split(",")] if scale else [1, 1.25, 1.5, 1.75, 2]
    return levels, scales


CRAFT_LEVELS_PER_TIER, CRAFT_TIER_SCALE = _craft_constants()
CRAFT_MAX = CRAFT_LEVELS_PER_TIER * len(CRAFT_TIER_SCALE)


def load_crafted_gear():
    """{alt sınıf: [{slot, stages: [(başlangıç, stat, op, toplam)], features: [[(stat, op, value), ...] x5]}]}"""
    text = (SCRIPTS / "World/Crafting/CraftedGear.cs").read_text(encoding="utf-8")
    mod = re.compile(r"\b([AM])\(PlayerStat\.(\w+),\s*(-?[\d.]+)f?\)")
    stage = re.compile(r"\bS([AM])\((\d+),\s*PlayerStat\.(\w+),\s*(-?[\d.]+)f?\)")
    result = {}
    for block in text.split("new Piece {")[1:]:
        block = block.split("} },")[0]
        sub = re.search(r'Subclass = "(\w+)"', block).group(1)
        slot = CRAFT_SLOT[re.search(r"Slot = EquipmentSlot\.(\w+)", block).group(1)]
        stages = [(int(f), name, 0 if op == "A" else 1, float(v))
                  for op, f, name, v in stage.findall(block.split("Stages =")[1].split("Features =")[0])]
        feats = []
        for f in re.findall(r"F\(([^()]*(?:\([^()]*\)[^()]*)*)\)", block.split("Features =")[1]):
            feats.append([(name, 0 if op == "A" else 1, float(v)) for op, name, v in mod.findall(f)])
        result.setdefault(sub, []).append({"slot": slot, "stages": stages, "features": feats})
    return result


def crafted_weight(start, end):
    """CraftedGear.Weight: start..end seviyelerinin ağırlığı (her seviye kendi tierinin çarpanı)."""
    return sum(CRAFT_TIER_SCALE[crafted_tier(level)] for level in range(max(1, start), end + 1))


def crafted_stage_amount(start, total, progress):
    """CraftedGear.Stage.AmountAt (SHA-183): start (1..200) ilerlemesinden 200'e dek birikerek büyür."""
    if progress < start:
        return 0.0
    return total * crafted_weight(start, min(progress, CRAFT_MAX)) / crafted_weight(start, CRAFT_MAX)


def crafted_piece_mods(piece, progress):
    """Atölye parçasının bu ilerlemedeki (1..200) değerleri: (stat, op, value) listesi."""
    out = []
    if progress <= 0:
        return out
    for start, name, op, total in piece["stages"]:
        amount = crafted_stage_amount(start, total, progress)
        if name in S:
            out.append((S[name], op, 1 + amount if op == 1 else amount))
    features = crafted_tier(progress) + (1 if progress >= CRAFT_MAX else 0)
    for feat in piece["features"][:features]:
        for name, op, v in feat:
            if name in S:
                out.append((S[name], op, v))
    return out


def crafted_tier(progress):
    """Atölye parçasının tieri (CraftedGear.TierOf): her tier 40 seviye (1-40 Beyaz ... 161-200 Turuncu)."""
    return min(len(CRAFT_TIER_SCALE) - 1, (max(1, progress) - 1) // CRAFT_LEVELS_PER_TIER)


def crowd_factor(pack_mult):
    """Tek hedef gücünü sürü payıyla harmanlar: sürüde bir vuruş pack_mult düşmana değer (1 = yalnız tek hedef)."""
    return (1 - CROWD_SHARE) + CROWD_SHARE * pack_mult


# ----------------------------------------------------------------------------------------------------------------------
# Okuma
# ----------------------------------------------------------------------------------------------------------------------

def region_content(region_id):
    """Bölge içeriğinin (RegionContent) düşman kimlikleri ve sıralı bossları (ara bosslar, son boss): prefab adları."""
    path = DATA / "Regions" / f"{region_id}.asset"
    if not path.exists():
        return set(), []
    names = {}
    for meta in (PROJECT / "Prefabs" / "Enemies").glob("*.prefab.meta"):
        guid = re.search(r"guid: ([0-9a-f]{32})", meta.read_text(encoding="utf-8"))
        if guid:
            names[guid.group(1)] = meta.name[:-len(".prefab.meta")]
    text = path.read_text(encoding="utf-8")

    def guids(section):
        block = re.search(rf"^  {section}:(.*?)(?=^  \w|\Z)", text, re.S | re.M)
        return [names.get(g, "") for g in re.findall(r"guid: ([0-9a-f]{32})", block.group(1))] if block else []

    return set(guids("enemies")), guids("midBosses") + guids("finalBoss")


# Özel hamleler (SHA-282/283). Bekleme süreleri ve sıra C#'tan okunur; bir hamlenin vuruşu düşmanın saldırı hasarının
# (bossta kılıç / yere vuruş hasarının) bu katı sayılır. Zehirli hamlelerde zehir tikleri ve bulut yaklaşık eklenmiştir.
ENEMY_TECHNIQUE_HIT = {
    "Leap": 1.3,         # iniş darbesi ×1.3
    "Lunge": 1.2,        # atılma ×1.2
    "SporeBurst": 1.9,   # ×0.5 + zehir (~×0.6) + bulut (~×0.8: tik saldırının %40'ı, genelde 2 tik içeride)
    "FanVolley": 1.4,    # 3 × 0.85 cirit, genelde 1-2'si değer
    "GroundSlam": 1.4,   # yere vuruş ×1.4
    "DiveSting": 1.3,    # dalış ×1 + tanımın zehri
    "SerpentHiss": 1.1,  # ×0.5 + zehir (~×0.6)
    "ThornNova": 1.4,    # 8 × 0.7 diken, genelde 2'si değer
}
# Boss hamlesinin vuruşu: (kılıç hasarı katı, yere vuruş hasarı katı).
BOSS_TECHNIQUE_HIT = {
    "PetrifyGaze": (0.5, 0.7),    # yere vuruş ×0.7; taşlaşırken (0.7 sn) gelen kılıç ~×0.5
    "VenomSpit": (1.04, 0.0),     # tükürük kılıç ×0.5 + gölcükte ~3 tik ×0.18
    "CreepingRoots": (0.0, 0.6),  # kök ×0.6
}
ENEMY_TECHNIQUE_GUID = "6e07b9e9c66e8ea40ae24667f5f5a036"
BOSS_TECHNIQUE_GUID = "746f2badb591129449c9264e221a8ea3"


def technique_kinds(enum_name):
    """C# enum'unun üye adları sırasıyla (prefab'ta kind sayı olarak durur)."""
    for file in ("Gameplay/Enemies/EnemyTechnique.cs", "Gameplay/Enemies/BossTechnique.cs"):
        text = (SCRIPTS / file).read_text(encoding="utf-8")
        block = re.search(rf"enum {enum_name}\s*\{{(.*?)\}}", text, re.S)
        if block:
            body = re.sub(r"///.*", "", block.group(1))
            return [n.strip() for n in body.split(",") if n.strip()]
    return []


def enemy_technique_cooldowns():
    """EnemyTechnique.Cooldown: tür -> saniye (yazılmayan tür varsayılan)."""
    text = (SCRIPTS / "Gameplay/Enemies/EnemyTechnique.cs").read_text(encoding="utf-8")
    block = re.search(r"private float Cooldown => kind switch\s*\{(.*?)\};", text, re.S)
    if not block:
        return {}, 6.0
    found = {k: float(v) for k, v in re.findall(r"TechniqueKind\.(\w+) => ([\d.]+)f", block.group(1))}
    default = re.search(r"_ => ([\d.]+)f", block.group(1))
    return found, float(default.group(1)) if default else 6.0


def prefab_technique(prefab_name, script_guid):
    """Prefab'taki hamle bileşeninin alanları (kind, cooldown); yoksa None."""
    path = PROJECT / "Prefabs" / "Enemies" / f"{prefab_name}.prefab"
    if not path.exists():
        return None
    text = path.read_text(encoding="utf-8")
    at = text.find(f"guid: {script_guid}")
    if at < 0:
        return None
    block = text[at:text.find("--- !u!", at) if "--- !u!" in text[at:] else len(text)]
    kind = re.search(r"^  kind: (\d+)", block, re.M)
    cooldown = re.search(r"^  cooldown: ([\d.]+)", block, re.M)
    return {"kind": int(kind.group(1)) if kind else 0, "cooldown": float(cooldown.group(1)) if cooldown else None}


def load_asset(path):
    """Unity YAML'ından ilk MonoBehaviour sözlüğü."""
    text = path.read_text(encoding="utf-8")
    lines = []
    for line in text.splitlines():
        if line.startswith("%"):
            continue
        if line.startswith("--- !u!"):
            line = "---"
        lines.append(line)
    for doc in yaml.safe_load_all("\n".join(lines)):
        if isinstance(doc, dict) and "MonoBehaviour" in doc:
            return doc["MonoBehaviour"]
    return {}


def hex_ints(value):
    """Unity'nin int dizisi yazımı ("2800000073000000...i" gibi küçük endian onaltılık)."""
    if not isinstance(value, str):
        return []
    raw = value.rstrip("i")
    try:
        data = bytes.fromhex(raw)
    except ValueError:
        return []
    return [v[0] for v in struct.iter_unpack("<i", data[: len(data) // 4 * 4])]


def cs_const(relative, name, default):
    """C# dosyasındaki 'name = 1.5f' sabitini okur; bulamazsa varsayılan."""
    path = SCRIPTS / relative
    if path.exists():
        match = re.search(rf"\b{name}\s*=\s*(-?[\d.]+)f?\s*;", path.read_text(encoding="utf-8"))
        if match:
            return float(match.group(1))
    return default


def prefab_value(text, component, field, default):
    """Player.prefab'da bileşenin (EditorClassIdentifier'ı ile) alanı."""
    block = re.search(rf"{component}\n(.*?)(?=\n--- |\Z)", text, re.S)
    if block:
        match = re.search(rf"^  {field}: (-?[\d.]+)", block.group(1), re.M)
        if match:
            return float(match.group(1))
    return default


def effects_of(asset):
    """Eşyanın etkileri: temel + tier eklemeleri (EquipmentEffect sıra numarası -> [beyaz..turuncu] toplam)."""
    base = {}
    for e in asset.get("effects") or []:
        if isinstance(e, dict):
            base[int(e.get("effect", -1))] = base.get(int(e.get("effect", -1)), 0.0) + float(e.get("value", 0))
    tiers = []
    for t in asset.get("tiers") or []:
        extra = dict(base)
        for e in (t.get("effects") or []) if isinstance(t, dict) else []:
            extra[int(e.get("effect", -1))] = extra.get(int(e.get("effect", -1)), 0.0) + float(e.get("value", 0))
        tiers.append(extra)
    return tiers or [base]


def modifiers(raw):
    result = []
    for m in raw or []:
        if isinstance(m, dict) and "stat" in m:
            result.append((int(m["stat"]), int(m.get("operation", 0)), float(m.get("value", 0))))
    return result


class Game:
    """Oyundan okunan bütün değerler."""

    def __init__(self, cls="warrior", region="zindan"):
        self.cls = cls
        self.region = region
        self.mage = cls == "mage"
        prefab = (PROJECT / "Prefabs" / "Player.prefab").read_text(encoding="utf-8")
        self.base_health = prefab_value(prefab, "Combat.Health", "maxHealth", 100)
        self.base_damage = prefab_value(prefab, "Player.PlayerCombat", "attackDamage", 10)
        self.attack_cooldown = prefab_value(prefab, "Player.PlayerCombat", "attackCooldown", 0.7)
        if self.mage:
            # Büyücünün temeli PlayerClassLoadout'tan (can, ok hasarı, atış beklemesi).
            self.base_health = prefab_value(prefab, "Player.PlayerClassLoadout", "mageMaxHealth", 75)
            self.base_damage = prefab_value(prefab, "Player.PlayerClassLoadout", "mageBoltDamage", 4)
            self.attack_cooldown = prefab_value(prefab, "Player.PlayerClassLoadout", "mageCastCooldown", 0.4)
        self.blink_cooldown = prefab_value(prefab, "Player.PlayerClassLoadout", "mageBlinkCooldown", 2.5)
        self.cleave_falloff = prefab_value(prefab, "Player.PlayerCombat", "cleaveFalloff", 0.3)
        self.block_reduction = prefab_value(prefab, "Player.PlayerCombat", "blockReduction", 0.75)
        self.move_speed = prefab_value(prefab, "Player.PlayerMovement", "moveSpeed", 4)

        self.crit_multiplier = cs_const("Gameplay/Player/PlayerCombat.cs", "CritMultiplier", 2.0)
        self.stack_falloff = cs_const("Gameplay/Upgrades/PlayerStats.cs", "StackFalloff", 0.85)
        self.armor_scale = cs_const("Gameplay/Upgrades/PlayerUpgrades.cs", "ArmorScale", 100.0)
        self.repeat_weight = cs_const("Gameplay/Upgrades/UpgradeRoller.cs", "RepeatWeight", 0.75)
        self.class_weight = cs_const("Gameplay/Upgrades/UpgradeRoller.cs", "ClassWeight", 0.6)
        self.final_tier_weight = cs_const("Gameplay/Upgrades/UpgradeRoller.cs", "FinalTierWeight", 0.5)
        self.offer_size = int(cs_const("Gameplay/Upgrades/UpgradeRoller.cs", "DefaultOfferSize", 3))
        self.normal_drop = cs_const("Generation/LootRoller.cs", "NormalDropChance", 0.06)
        self.elite_drop = cs_const("Generation/LootRoller.cs", "EliteDropChance", 0.5)
        self.elite_orb = cs_const("Generation/LootRoller.cs", "EliteUpgradeOrbChance", 0.05)
        self.density_growth = cs_const("Generation/EnemyRoster.cs", "DensityGrowthPerRoom", 0.07)
        self.item_level_full = cs_const("Gameplay/Equipment/ItemLevel.cs", "Full", 16)
        self.item_level_floor = cs_const("Gameplay/Equipment/ItemLevel.cs", "Floor", 0.4)
        self.room_count = int(cs_const("World/DungeonRun.cs", "DefaultRoomCount", 24))
        self.blood_moon = (cs_const("Generation/RuleValues.cs", "BloodMoonHealth", 1.5),
                           cs_const("Generation/RuleValues.cs", "BloodMoonDamage", 1.6))
        mid = re.search(r"DefaultMidBossRooms\s*=\s*\{([^}]*)\}", (SCRIPTS / "World/DungeonRun.cs").read_text("utf-8"))
        self.boss_rooms = [int(x) for x in mid.group(1).split(",")] if mid else [8, 16]
        self.boss_rooms.append(self.room_count)
        self.tier_brackets = self._tier_brackets()

        balance = load_asset(PROJECT / "Resources" / "EnemyBalance.asset")
        self.health_growth = float(balance.get("healthGrowthPerRoom", 0.2))
        # SHA-237: ilk bölümlerde yavaş can artışı (EnemyRoster.HealthMultiplier ile aynı).
        self.early_health_growth = float(balance.get("earlyHealthGrowthPerRoom", self.health_growth))
        self.early_growth_rooms = int(float(balance.get("earlyGrowthRooms", 1)))
        self.damage_growth = float(balance.get("damageGrowthPerRoom", 0.05))
        self.elite_chance = float(balance.get("eliteChance", 0.03))
        self.elite_health = float(balance.get("eliteHealthMultiplier", 2))

        self.upgrades = {}
        for path in sorted((DATA / "Upgrades").glob("*.asset")):
            a = load_asset(path)
            tiers = [modifiers(t.get("modifiers")) for t in (a.get("tiers") or []) if isinstance(t, dict)]
            # Sınıfa göre: boş ya da oyuncunun sınıfı (savaşçıya büyücü yükseltmesi çıkmaz, tersi de).
            if (a.get("classId") or "") not in ("", cls):
                continue
            self.upgrades[a["id"]] = {
                "id": a["id"],
                "name": a.get("displayName", a["id"]),
                "category": int(a.get("category", 0)),
                "subclass": a.get("subclass") or "",
                "modifiers": modifiers(a.get("modifiers")),
                "tiers": tiers,
                "max": len(tiers) if tiers else int(a.get("maxStacks", 1)),
                "heal": float(a.get("healPercent", 0)),
            }

        # Bölge (SHA-279): tapınak düşmanları ve bossları Data/Regions/moss_temple.asset'ten; zindan geri kalanı.
        temple_enemies, temple_bosses = region_content("moss_temple")
        # Konuklar (SHA-284): tapınakta ilk bölgenin düşmanları da çıkar; payı ve can/hasar çarpanı bölge içeriğinden.
        content = load_asset(DATA / "Regions" / "moss_temple.asset") if region == "tapinak" else {}
        self.guest_share = float(content.get("guestShare", 0)) if int(content.get("firstRegionGuests", 0)) else 0.0
        self.guest_health = float(content.get("guestHealthMultiplier", 1))
        self.guest_damage = float(content.get("guestDamageMultiplier", 1))
        kinds = technique_kinds("TechniqueKind")
        cooldowns, default_cooldown = enemy_technique_cooldowns()
        self.enemies = []
        resist = {e["id"]: e for e in (load_asset(PROJECT / "Resources" / "EnemyDamageTypes.asset").get("entries") or [])}
        for path in sorted((DATA / "Enemies").glob("*.asset")):
            a = load_asset(path)
            if int(a.get("firstRoom", 1)) >= 99:  # mimik ve küçük balçık havuzda değil
                continue
            own = (a["id"] in temple_enemies) == (region == "tapinak")
            guest = not own and self.guest_share > 0 and a["id"] not in temple_enemies
            if not own and not guest:
                continue
            entry = resist.get(a["id"], {})
            cycle = max(0.3, float(a.get("attackWindup", 0.3)) + float(a.get("attackRecovery", 0.5)) + float(a.get("attackCooldown", 1)))
            # Özel hamle: her saldırı döngüsüne ortalama düşen ek hasar (vuruş katı × döngü / bekleme).
            tech = prefab_technique(a["id"], ENEMY_TECHNIQUE_GUID)
            tech_name = kinds[tech["kind"]] if tech and tech["kind"] < len(kinds) else ""
            # Hamlenin hasar temeli: techniqueDamage (kendisi vurmayan türler), yoksa saldırı hasarı.
            base_damage = float(a.get("attackDamage", 10))
            tech_base = float(a.get("techniqueDamage", 0)) or base_damage
            tech_damage = 0.0
            if tech_name:
                tech_damage = (ENEMY_TECHNIQUE_HIT.get(tech_name, 1.0) * tech_base * cycle /
                               cooldowns.get(tech_name, default_cooldown))
            scale = self.guest_damage if guest else 1
            self.enemies.append({
                "id": a["id"],
                "name": a.get("displayName", a["id"]),
                "first": int(a.get("firstRoom", 1)),
                "health": float(a.get("maxHealth", 30)) * (self.guest_health if guest else 1),
                "damage": base_damage * scale,
                "tech_damage": tech_damage * scale,
                "cycle": cycle,
                "resist": [float(entry.get(t, 0)) for t in DAMAGE_TYPES],
                "guest": guest,
                "technique": tech_name,
                "tech_cooldown": cooldowns.get(tech_name, default_cooldown) if tech_name else 0.0,
            })
        firsts = sorted(range(len(self.enemies)), key=lambda i: (self.enemies[i]["first"], i))
        self._order = firsts

        self.bosses = []
        for path in sorted((DATA / "Bosses").glob("*.asset")):
            if (path.stem in temple_bosses) != (region == "tapinak"):
                continue
            a = load_asset(path)
            hits = [float(a.get(k, 0)) for k in ("slashDamage", "slamDamage", "chargeDamage", "spinDamage") if a.get(k)]
            # Bölgeye özgü saldırı (SHA-283): bekleme süresi özel saldırılarınkine yakın, ortalamaya bir saldırı gibi girer.
            tech = prefab_technique(path.stem, BOSS_TECHNIQUE_GUID)
            boss_kinds = technique_kinds("BossTechniqueKind")
            tech_name = boss_kinds[tech["kind"]] if tech and tech["kind"] < len(boss_kinds) else ""
            if tech_name:
                slash_k, slam_k = BOSS_TECHNIQUE_HIT.get(tech_name, (0.5, 0.5))
                hits.append(slash_k * float(a.get("slashDamage", 0)) + slam_k * float(a.get("slamDamage", 0)))
            entry = resist.get(path.stem, {})
            self.bosses.append({
                "key": path.stem,
                "name": a.get("displayName", path.stem),
                "health": float(a.get("maxHealth", 500)),
                "hit": statistics.mean(hits) if hits else 30,
                "technique": tech_name,
                "resist": [float(entry.get(t, 0)) for t in DAMAGE_TYPES],
            })
        order = {"MadSoldier": 0, "Minotaur": 1, "CursedKnight": 2}
        if region == "tapinak":
            order = {key: i for i, key in enumerate(temple_bosses)}
        self.bosses.sort(key=lambda b: order.get(b["key"], 9))

        self.items = {slot: [] for slot in SLOTS}
        for path in sorted((DATA / "Equipment").glob("*.asset")):
            a = load_asset(path)
            slot = int(a.get("slot", 0))
            if slot >= len(SLOTS):
                continue
            tiers = [modifiers(t.get("modifiers")) for t in (a.get("tiers") or []) if isinstance(t, dict)]
            # EquipmentDefinition.FitsClass: asa/odak büyücüye, kılıç/kalkan savaşçıya; giysiler ikisine.
            item_class = a.get("classId") or ""
            wearable = slot >= 2
            if item_class and item_class != cls:
                continue
            if not item_class and not wearable and self.mage:
                continue
            self.items[SLOTS[slot]].append({
                "id": a["id"],
                "name": a.get("displayName", a["id"]),
                "slot": SLOTS[slot],
                "type": int(a.get("damageType", 0)),
                "base": modifiers(a.get("modifiers")),
                "tiers": tiers if int(a.get("hasTiers", 1)) else [],
                "starter": a["id"] in ("wooden_sword", "wooden_shield", "wooden_staff", "apprentice_focus"),
                "effects": effects_of(a),
            })

        self.crafted = load_crafted_gear()

        self.meta = []
        meta_folder = DATA / "MetaUpgrades" / ("Mage" if self.mage else "")
        # Yalnız katalogdaki düğümler (SHA-178'de kalkan Takla düğümlerinin dosyaları hâlâ klasörde).
        catalog = meta_folder / ("MetaUpgradeCatalog_Mage.asset" if self.mage else "MetaUpgradeCatalog.asset")
        listed = set(re.findall(r"guid: ([0-9a-f]{32})", catalog.read_text(encoding="utf-8").split("upgrades:")[1]))
        for path in sorted(meta_folder.glob("Meta_*.asset")):
            guid = re.search(r"guid: ([0-9a-f]{32})", Path(str(path) + ".meta").read_text(encoding="utf-8"))
            if not guid or guid.group(1) not in listed:
                continue
            a = load_asset(path)
            self.meta.append({
                "id": a.get("id", path.stem),
                "name": a.get("displayName", path.stem),
                "effect": int(a.get("effect", -1)),
                "per": float(a.get("valuePerLevel", 0)),
                "levels": len(hex_ints(a.get("costs"))) or 1,
                "cost": sum(hex_ints(a.get("costs"))),
                "costs": hex_ints(a.get("costs")),
                "tier": int(a.get("tier", 0)),
            })

    def _tier_brackets(self):
        text = (SCRIPTS / "World/EquipmentTierOdds.cs").read_text(encoding="utf-8")
        result = []
        for last, weights in re.findall(r"\((\d+|int\.MaxValue),\s*new\[\]\s*\{([^}]*)\}\)", text):
            result.append((10 ** 9 if last == "int.MaxValue" else int(last),
                           [float(w.strip().rstrip("f")) for w in weights.split(",")]))
        return result or [(10 ** 9, [20, 30, 28, 16, 6])]

    # Düşman tarafı ---------------------------------------------------------------------------------------------------

    def roster(self, floor):
        """
        Bölümdeki türlerin ağırlıkları (EnemyRoster.Weights: önce açılan daha sık). Konuk varsa (SpawnDirector.RegionWeights)
        bölgenin türleri ve konuklar ayrı sıralanır, konuklar toplamın guest_share kadarını alır.
        """
        def ranked(order, fallback):
            unlocked = [i for i in order if self.enemies[i]["first"] <= floor]
            if not unlocked and fallback:
                unlocked = [order[0]]
            n = len(unlocked)
            return [(self.enemies[i], n - rank) for rank, i in enumerate(unlocked)]

        own = ranked([i for i in self._order if not self.enemies[i]["guest"]], True)
        guests = ranked([i for i in self._order if self.enemies[i]["guest"]], False)
        if not guests:
            return own
        own_total = sum(w for _, w in own)
        guest_total = sum(w for _, w in guests)
        share = self.guest_share
        return ([(e, w / own_total * (1 - share)) for e, w in own] +
                [(e, w / guest_total * share) for e, w in guests])

    def enemy_at(self, enemy, floor, blood_moon=False):
        since = max(0, floor - max(1, enemy["first"]))
        early = max(0, min(floor, self.early_growth_rooms) - max(1, enemy["first"]))
        hp = enemy["health"] * (1 + self.early_health_growth * early + self.health_growth * (since - early))
        dmg = (enemy["damage"] + enemy.get("tech_damage", 0.0)) * (1 + self.damage_growth * since)
        if blood_moon:
            hp *= self.blood_moon[0]
            dmg *= self.blood_moon[1]
        return hp, dmg

    def enemies_per_floor(self, floor, base=18):
        return base * (1 + self.density_growth * max(0, floor - 1))

    def tier_weights(self, floor):
        for last, weights in self.tier_brackets:
            if floor <= last:
                return weights
        return self.tier_brackets[-1][1]

    def item_scale(self, level):
        return self.item_level_floor + (1 - self.item_level_floor) * min(1.0, max(0.0, level / self.item_level_full))


# ----------------------------------------------------------------------------------------------------------------------
# Oyuncu
# ----------------------------------------------------------------------------------------------------------------------

class Build:
    def __init__(self, game, meta_fraction=0.0):
        self.game = game
        self.stacks = {}
        self.gear = {}  # slot -> (item, tier, level)
        self.meta_fraction = meta_fraction
        self.earth_only = False  # büyücü: yalnız Toprak atar, Toprağa dirençli düşmanlara karşı
        self.craft = None  # (alt sınıf, seviye): Atölye takımı başlangıçta takılı

    def copy(self):
        other = Build(self.game, self.meta_fraction)
        other.craft = self.craft
        other.stacks = dict(self.stacks)
        other.gear = dict(self.gear)
        other.earth_only = self.earth_only
        return other

    def meta_total(self, effect):
        """Kamp etkisinin toplam değeri (doluluk oranına göre)."""
        return sum(m["per"] * round(m["levels"] * self.meta_fraction) for m in self.game.meta if m["effect"] == effect)

    def can_take(self, upgrade):
        return self.stacks.get(upgrade["id"], 0) < upgrade["max"]

    def take(self, upgrade):
        self.stacks[upgrade["id"]] = self.stacks.get(upgrade["id"], 0) + 1

    def upgrade_count(self):
        return sum(self.stacks.values())

    # PlayerStats.Get ile aynı formül.
    def _mods(self):
        """(stat, op, value, yetenek_mi) listesi."""
        out = []
        for uid, count in self.stacks.items():
            up = self.game.upgrades[uid]
            if up["tiers"]:
                for m in up["tiers"][min(count, len(up["tiers"])) - 1]:
                    out.append((*m, True))
            else:
                for _ in range(count):
                    for m in up["modifiers"]:
                        out.append((*m, True))
        # Atölye takımı: bulunan eşya parçayla aynı ya da daha yüksek tierdeyse oyuncu onu takar (daha iyisini seçer);
        # değilse Atölye parçasını taşır. Yaklaşık: aynı tierde hangisinin üstün olduğu ayrıca tartılmaz.
        crafted_slots = set()
        if self.craft and self.craft[1] > 0:
            for piece in self.game.crafted.get(self.craft[0], []):
                found = self.gear.get(piece["slot"])
                if found and not found[0].get("starter") and found[1] >= crafted_tier(self.craft[1]):
                    continue
                crafted_slots.add(piece["slot"])
                for m in crafted_piece_mods(piece, self.craft[1]):
                    out.append((*m, False))
        for slot, (item, tier, level) in self.gear.items():
            if slot in crafted_slots:
                continue
            for m in item["base"]:
                out.append((*m, False))
            if item["tiers"] and tier < len(item["tiers"]):
                scale = self.game.item_scale(level)
                for stat, op, value in item["tiers"][tier]:
                    if op == 1:
                        value = 1 + (value - 1) * scale
                    elif stat in FRACTION_STATS or value != round(value):
                        value *= scale
                    else:
                        value = math.copysign(max(1, round(abs(value * scale))), value)
                    out.append((stat, op, value, False))
        for meta in self.game.meta:
            level = round(meta["levels"] * self.meta_fraction)
            value = meta["per"] * level
            if level <= 0:
                continue
            effect = meta["effect"]
            if effect == 0:
                out.append((S["MaxHealth"], 0, value, False))
            elif effect == 1:
                out.append((S["AttackDamage"], 0, value, False))
            elif effect == 21:
                out.append((S["CritChance"], 0, value, False))
            elif effect == 23:
                out.append((S["AttackSpeed"], 0, value, False))
            elif effect == META_HEALTH_PERCENT:
                out.append((S["MaxHealth"], 1, 1 + value, False))
            elif effect == META_DAMAGE_PERCENT:
                out.append((S["AttackDamage"], 1, 1 + value, False))
        return out

    def stats(self):
        base = [0.0] * len(STATS)
        base[S["MaxHealth"]] = self.game.base_health
        base[S["AttackDamage"]] = self.game.base_damage
        base[S["AttackSpeed"]] = 1.0
        base[S["CleaveFalloff"]] = self.game.cleave_falloff
        add = [0.0] * len(STATS)
        pct = [0.0] * len(STATS)
        stacked = [[] for _ in STATS]
        for stat, op, value, from_upgrade in self._mods():
            if stat >= len(STATS):
                continue
            if op == 0:
                add[stat] += value
            elif from_upgrade and value - 1 > 0:
                stacked[stat].append(value - 1)
            else:
                pct[stat] += value - 1
        result = []
        for i in range(len(STATS)):
            bonus = sorted(stacked[i], reverse=True)
            weight = 1.0
            for b in bonus:
                pct[i] += b * weight
                weight *= self.game.stack_falloff
            result.append((base[i] + add[i]) * max(0.0, 1 + pct[i]))
        result[S["CritChance"]] = min(1.0, max(0.0, result[S["CritChance"]]))
        result[S["PhysicalResistance"]] = min(0.9, max(0.0, result[S["PhysicalResistance"]]))
        result[S["CleaveFalloff"]] = min(1.0, max(0.0, result[S["CleaveFalloff"]]))
        result[S["AttackSpeed"]] = max(0.1, result[S["AttackSpeed"]])
        return result

    def camp_survival(self, hp):
        """Kamp kesişimlerinin etkin cana katkısı: Son Nefes / Yankı Kaçışı ve İkinci Rüzgâr / Kristal Koza."""
        meta = self.meta_total
        extra = 0.0
        if meta(META_LAST_BREATH) > 0 or meta(META_ECHO_ESCAPE) > 0:
            extra += hp * LAST_BREATH_VALUE
        extra += hp * meta(META_SECOND_WIND)
        return extra

    def damage_reduction_meta(self):
        total = 0.0
        for meta in self.game.meta:
            if meta["effect"] == 4:
                total += meta["per"] * round(meta["levels"] * self.meta_fraction)
        return min(0.9, total)

    def weapon_type(self):
        gear = self.gear.get("weapon")
        return gear[0]["type"] if gear else 0


# ----------------------------------------------------------------------------------------------------------------------
# Büyücü modeli (SHA-44). Oyun dinamiği yaklaşıklanır; sayılar oyundaki sabitlerden (ElementSpell, MageCasting, MageEcho).
# ----------------------------------------------------------------------------------------------------------------------
# Yuva başına ortalama element (oyuncu çubuğu çoğunlukla türetilmiş elementlerle doldurur):
#   temel 5 hasar / bekleme ağırlığı ~0.5, türetilmiş 8 / ~0.7, üçlü (Simya) 12 / ~0.85.
ELEMENT_DAMAGE, DERIVED_DAMAGE, TRIPLE_DAMAGE = 5, 8, 12
MIX_PLAIN = {"base": 0.4, "derived": 0.6, "triple": 0.0}
MIX_ALCHEMY = {"base": 0.25, "derived": 0.4, "triple": 0.35}
WEIGHT = {"base": 0.5, "derived": 0.7, "triple": 0.85}
# Atışların yaklaşık hasar tipi dağılımı (baskın element): Ateş/Magma, Su/Buhar, Yıldırım/Fırtına, Toprak/Obsidyen, Zehir, Ses.
MAGE_TYPES = {1: 0.3, 2: 0.2, 3: 0.25, 8: 0.15, 6: 0.05, 4: 0.05}
STAFF_TYPE = {427: 1, 428: 2, 429: 3, 430: 8}  # asa etkisi -> desteklediği hasar tipi
REACTIONS_PER_CAST = 0.35   # izli düşmana farklı element değme olasılığı
REACTION_DAMAGE = 8         # MageCasting.ReactionDamage (türetilmiş kadar, Güç oranıyla)
ECHO_MAX, ECHO_PER_COMBINE, ECHO_PER_REACTION, GHOST_SECONDS = 100, 15, 20, 3
ECHO_USE = 0.5              # Yankı dolunca oyuncunun hemen ışınlanıp hayaleti kullanma payı
MAGE_RANGE_HIT = 0.7        # uzaktan atan büyücüye gelen isabet (savaşçıya göre); takla ve ışınlanma
# Rünlerin tek hedefe katkısı küçük (çatallar açılır, sekme duvardan nadiren döner, gecikmede düşman kaçar);
# asıl değerleri sürüde.
FORK_SINGLE, FORK_PACK = 0.1, 0.7
BOUNCE_SINGLE, ORBIT_SINGLE, DELAY_SINGLE = 0.05, 0.08, 0.75
HEAVY_SHARE = 0.3           # ileri atışların ağır mermi (kaya biçimi) olan payı; Gecikme yalnız bunlara işler
BLINK_USE = 0.3            # ışınlanmaların düşmana değen payı (bekleme başına)
BAR_FILL = 0.65             # atışta çubuğun ortalama doluluğu (türetmek iki tuş ister; oyuncu çoğu kez yarım atar)
ACCURACY = 0.75             # merminin hareketli düşmana isabeti (kılıç yakın dövüşte hep değer)


def mage_gear(build):
    """Takılı asa/odak etkilerinin toplamı (EquipmentEffect sırası -> değer)."""
    total = {}
    for item, tier, level in build.gear.values():
        effects = item.get("effects") or []
        if not effects:
            continue
        chosen = effects[min(tier, len(effects) - 1)]
        scale = build.game.item_scale(level)
        for effect, value in chosen.items():
            if effect in (433, 434, 435):  # zincir sıçraması, delme, takım: tam sayı, ölçeklenmez
                total[effect] = total.get(effect, 0.0) + value
            else:
                total[effect] = total.get(effect, 0.0) + value * scale
    # Takım (asa + odak aynı malzeme): SetStaffDerivedEvery yalnız ikisi birlikteyse.
    keys = {build.gear[s][0]["id"].rsplit("_", 1)[0] for s in ("weapon", "shield") if s in build.gear}
    if len(keys) != 1 or "weapon" not in build.gear or "shield" not in build.gear:
        total.pop(435, None)
    return total


def evaluate_mage(build, floor, hit_rate, blood_moon=False, earth_only=False):
    g = build.game
    st = build.stats()
    v = lambda name: st[S[name]]
    power = v("AttackDamage") / max(0.01, g.base_damage)
    gear = mage_gear(build)
    meta = build.meta_total

    # Çubuk: kapasite ve dolu çubuk; Simya üçlüler.
    capacity = min(5, 3 + round(v("BarCapacity")))
    mix = MIX_ALCHEMY if v("TripleDerive") > 0 else MIX_PLAIN
    per_slot = (mix["base"] * ELEMENT_DAMAGE + mix["derived"] * DERIVED_DAMAGE * (1 + v("DerivedDamageBonus"))
                + mix["triple"] * TRIPLE_DAMAGE * (1 + v("DerivedDamageBonus")) * (1 + v("TripleDamageBonus")))
    weight = sum(mix[k] * WEIGHT[k] for k in mix)
    # Oyuncu çubuğu her atışta tam doldurmaz: ortalama dolu yuva.
    slots = capacity * BAR_FILL
    cast = per_slot * slots * power
    cast *= 1 + 0.5 * v("FullBarDamage")              # dolu çubukla atışların yarısı
    if capacity >= 3:
        cast *= 1 + meta(META_TRIPLE_CAST) * 0.8
    # Asa: elementini taşıyan büyüler güçlü (atışların ~%55'i); her çubuk atışından sonra bedava element (~%6 hız).
    staff = sum(gear.get(e, 0.0) for e in STAFF_TYPE)
    cast *= 1 + staff * 0.55
    staff_free = 1.06 if staff > 0 else 1.0
    every = gear.get(435, 0.0)
    if every > 0:
        cast += DERIVED_DAMAGE * power / every
    cooldown = g.attack_cooldown / max(0.1, v("AttackSpeed")) * (1 + slots * weight)
    recipe = 1.03 if gear.get(432, 0.0) > 0 else 1.0
    casts = 1 / cooldown * staff_free * recipe
    crit = v("CritChance")
    crit_mult = 1 + crit * (g.crit_multiplier - 1)

    # Tepkime: türetilmiş kadar hasar, çevresine (Tepkime Dalgası kampı yayar).
    reaction = REACTIONS_PER_CAST * REACTION_DAMAGE * power
    # Süren hasar: Kızıl Kor yanığı biriktirir, Magma Odak uzatır; Bataklık Ruhu zehirliye fazla hasar.
    burn = 0.3 * 1.5 * (1 + round(v("BurnStacks"))) * power * (1 + gear.get(431, 0.0))
    vuln = 1 + v("PoisonVulnerability") * 0.6
    # Rünbilimci: Çatallanma, Sekme, Gecikme (ağır atış), Yörünge.
    forks = v("ForkCount")
    bounce = v("BounceCount") * (1 + v("BounceDamage"))
    # Gecikme yalnız ağır mermiye (kaya biçimi) işler: o atışlarda güçlü ama geç patlar (DELAY_SINGLE isabet kaybı).
    # 2. seviyeden sonra ağır mermi yerine tuzak bırakılır (DelayMines; DelaySeconds sıfırlanır): aynı güçlenme.
    delayed = v("DelaySeconds") > 0 or v("DelayMines") > 0
    delay = 1 + HEAVY_SHARE * ((1 + v("DelayDamage")) * DELAY_SINGLE - 1) if delayed else 1.0
    orbit = v("OrbitOrbs") * ORBIT_SINGLE
    single = (1 + forks * FORK_SINGLE) * (1 + bounce * BOUNCE_SINGLE) * delay * (1 + orbit)
    pack_mult = 1.3 + forks * FORK_PACK + v("ForkSplit") * 0.3 + bounce * (0.35 if v("BounceEnemies") > 0 else 0.15)
    pack_mult += (0.6 if delayed else 0) + max(0, round(v("DelayMines")) - 1) * 0.15
    pack_mult += v("DelayLinkDamage") + v("OrbitOrbs") * 0.2
    pack_mult += (v("ChainBonusJumps") + gear.get(433, 0.0)) * 0.25 * (1 + v("ChainGrowth") * 3)
    pack_mult += gear.get(434, 0.0) * 0.25 + v("BurnSpread") * 0.3 + v("BurnBlast") * 0.3 + v("PoisonPuddle") * 0.3
    pack_mult += meta(META_REACTION_WAVE) * 0.3

    # Yankı: birleşme ve tepkime doldurur; dolunca ışınlanınca hayalet aynı büyüleri atar.
    combines = slots * (mix["derived"] + 2 * mix["triple"])
    fill_seconds = ECHO_MAX / max(0.1, (combines * ECHO_PER_COMBINE + REACTIONS_PER_CAST * ECHO_PER_REACTION) * casts)
    ghost_seconds = GHOST_SECONDS + v("MirrorSeconds") + meta(META_ECHO_DURATION)
    ghosts = max(1, round(v("MirrorGhosts")) or 1)
    echo = 1 + ghosts * ghost_seconds / (fill_seconds + ghost_seconds) * ECHO_USE
    if v("TripleEcho") > 0:
        echo += 0.1
    # Işınlanma Darbesi (kamp): ışınlanma yolundakilere hasar; oyuncu her beklemede ışınlanmaz, yol hep dolu değil.
    # Işınlanma beklemesi Kamp'la kısalır (Işınlanma Ustası, Çevik Ruh); Patlayan Varış vardığın yerde patlar.
    blink_cooldown = max(0.5, g.blink_cooldown + meta(META_DODGE_COOLDOWN))
    blink_dps = (meta(META_BLINK_PATH) + meta(META_DODGE_BLAST)) * power / blink_cooldown * BLINK_USE

    base_dps = (cast * crit_mult * casts + reaction * casts) * vuln * echo * ACCURACY
    dps = base_dps * single + burn + blink_dps

    hp = v("MaxHealth")
    armor = v("Armor")
    armor_frac = armor / (armor + g.armor_scale) if armor > 0 else 0
    phys = 1 - (1 - armor_frac) * (1 - v("PhysicalResistance"))
    taken = (1 - phys) * (1 - build.damage_reduction_meta()) * MAGE_RANGE_HIT
    if v("KillShieldSeconds") > 0:
        taken *= 1 - v("KillShieldReduction") * 0.35
    # Ruh Emici (kamp): tepkimeden can; etkin cana yaklaşık katkı.
    leech = meta(META_REACTION_LEECH) * reaction * casts * 10
    # Toprak Zırhı: Toprak içeren atıştan sonra kısa süre az hasar. Su Şifası: Su içeren atış can (Ruh Emici gibi 10 sn).
    taken *= 1 - meta(META_EARTH_ARMOR) * EARTH_UPTIME
    leech += meta(META_WATER_MEND) * WATER_SHARE * casts * 10
    # Mana Kalkanı: vurulmadan 3 sn geçince dolan kalkan, dövüş başına birkaç kez.
    ward = meta(META_MANA_WARD) * WARD_REFILLS
    ehp = (hp + leech + ward + build.camp_survival(hp)) / max(0.05, taken)

    types = {8: 1.0} if earth_only else dict(MAGE_TYPES)
    if staff > 0 and not earth_only:
        for e, t in STAFF_TYPE.items():
            if gear.get(e, 0.0) > 0:
                types = {k: w * 0.5 for k, w in types.items()}
                types[t] = types.get(t, 0) + 0.5
    roster = g.roster(floor)
    if earth_only:
        roster = [(e, w) for e, w in roster if e["resist"][8] > 0] or roster
    total_w = sum(w for _, w in roster)
    avg_hp = avg_dmg = avg_mult = avg_cycle = 0.0
    immune = 0.0
    for enemy, w in roster:
        hp_e, dmg_e = g.enemy_at(enemy, floor, blood_moon)
        mult = sum(tw * max(0.0, 1 - enemy["resist"][t]) for t, tw in types.items()) / sum(types.values())
        if mult <= 0.001:
            immune += w
        avg_hp += hp_e * w
        avg_dmg += dmg_e * w
        avg_mult += mult * w
        avg_cycle += enemy["cycle"] * w
    avg_hp /= total_w
    avg_dmg /= total_w
    avg_mult /= total_w
    avg_cycle /= total_w
    eff_dps = max(0.01, dps * max(0.05, avg_mult))
    hit = cast * crit_mult * single
    ttk = avg_hp / eff_dps
    htk = math.ceil(avg_hp / max(0.01, hit * max(0.05, avg_mult)))
    hits_survived = hp / max(0.01, avg_dmg * taken)
    pack = 4
    alive_time = sum(ttk / pack_mult * k for k in range(1, pack + 1))
    incoming = alive_time / avg_cycle * avg_dmg * taken * hit_rate
    pack_left = 1 - incoming / hp
    return {
        "hp": hp, "hit": hit, "dps": dps, "crit": crit, "speed": casts, "armor": armor, "phys": phys, "ehp": ehp,
        "ttk": ttk, "htk": htk, "survive": hits_survived, "pack_left": pack_left, "enemy_hp": avg_hp,
        "enemy_dmg": avg_dmg, "immune": immune / total_w, "power": eff_dps * crowd_factor(pack_mult) * ehp,
        "single_power": eff_dps * ehp, "type_mult": avg_mult,
        "pack_mult": pack_mult,
    }


def evaluate(build, floor, hit_rate, blood_moon=False):
    """Bölümde oyuncunun gücü: tek hedef DPS, etkin can, ortalama düşmana karşı ölçüler ve 4'lü sürü sonucu."""
    if build.game.mage:
        return evaluate_mage(build, floor, hit_rate, blood_moon, build.earth_only)
    g = build.game
    st = build.stats()
    hit = st[S["AttackDamage"]]
    speed = st[S["AttackSpeed"]]
    # Savaş Ritmi: savaşta ortalama yüklerin ~%60'ı dolu.
    rhythm = st[S["RhythmMaxStacks"]] * 0.6
    hit *= 1 + rhythm * st[S["RhythmDamagePerStack"]]
    speed *= 1 + rhythm * st[S["RhythmAttackSpeedPerStack"]]
    crit = st[S["CritChance"]]
    if st[S["RhythmMaxCrit"]] > 0 and st[S["RhythmMaxStacks"]] > 0:
        crit = min(1.0, crit + 1 / (st[S["RhythmMaxStacks"]] + 1))
    hit_avg = hit * (1 + crit * (g.crit_multiplier - 1))
    swings = speed / g.attack_cooldown
    hit_dps = hit_avg * swings
    # Kan Tutkusu: kanama Kan tipidir (iskeletler bağışık); savaşta ortalama yarı yüklü sayılır.
    bleed_dps = st[S["BleedDamage"]] * max(1, st[S["BleedMaxStacks"]]) * 0.5 if st[S["BleedSeconds"]] > 0 else 0.0
    # Yanık İz: her COMBO_LENGTH. savuruş vurduklarını COMBO_BURN_SECONDS yakar (saniyede kılıç hasarının oranı).
    burn_dps = build.meta_total(META_COMBO_BURN) * hit * COMBO_BURN_SECONDS * swings / COMBO_LENGTH
    hit_dps += burn_dps
    dps = hit_dps + bleed_dps
    armor = st[S["Armor"]]
    armor_frac = armor / (armor + g.armor_scale) if armor > 0 else 0
    phys = 1 - (1 - armor_frac) * (1 - st[S["PhysicalResistance"]])
    taken = (1 - phys) * (1 - build.damage_reduction_meta())
    if st[S["KillShieldSeconds"]] > 0:
        taken *= 1 - st[S["KillShieldReduction"]] * 0.35
    ehp = (st[S["MaxHealth"]] + build.camp_survival(st[S["MaxHealth"]])) / max(0.05, taken)

    wtype = build.weapon_type()
    roster = g.roster(floor)
    total_w = sum(w for _, w in roster)
    avg_hp = avg_dmg = avg_mult = avg_cycle = avg_blood = 0.0
    immune = 0.0
    for enemy, w in roster:
        hp, dmg = g.enemy_at(enemy, floor, blood_moon)
        mult = 1 - enemy["resist"][wtype]
        if mult <= 0.001:
            immune += w
            mult = 0.0
        avg_hp += hp * w
        avg_dmg += dmg * w
        avg_mult += mult * w
        avg_blood += max(0.0, 1 - enemy["resist"][7]) * w
        avg_cycle += enemy["cycle"] * w
    avg_hp /= total_w
    avg_dmg /= total_w
    avg_mult /= total_w
    avg_cycle /= total_w
    avg_blood /= total_w
    # Dikenli Zırh: isabet eden her yakın düşman vuruşu kılıç hasarının oranı kadar geri (aynı anda ~2 düşman vurur sayılır).
    thorns_dps = build.meta_total(META_THORNS) * hit / avg_cycle * hit_rate * 2
    eff_dps = max(0.01, hit_dps * max(0.05, avg_mult) + bleed_dps * avg_blood + thorns_dps)
    eff_hit = hit * max(0.05, avg_mult)
    ttk = avg_hp / eff_dps
    htk = math.ceil(avg_hp / max(0.01, eff_hit))
    hits_survived = st[S["MaxHealth"]] / max(0.01, avg_dmg * taken)

    # 4'lü sürü: savurma birkaç düşmana birden değer (Usta Savaşçı azalmayı düşürür).
    pack = 4
    cleave = 1 + (1 - st[S["CleaveFalloff"]]) * 0.6
    alive_time = sum(ttk / cleave * k for k in range(1, pack + 1))  # her düşmanın hayatta kaldığı sürelerin toplamı
    incoming = alive_time / avg_cycle * avg_dmg * taken * hit_rate
    pack_left = 1 - incoming / st[S["MaxHealth"]]

    return {
        "hp": st[S["MaxHealth"]], "hit": hit, "dps": dps, "crit": crit, "speed": speed, "armor": armor,
        "phys": phys, "ehp": ehp, "ttk": ttk, "htk": htk, "survive": hits_survived, "pack_left": pack_left,
        "enemy_hp": avg_hp, "enemy_dmg": avg_dmg, "immune": immune / total_w,
        "power": eff_dps * crowd_factor(cleave) * ehp, "single_power": eff_dps * ehp, "pack_mult": cleave,
    }


def boss_fight(build, boss, hit_rate):
    m = evaluate(build, 1, hit_rate)
    st = build.stats()
    if build.game.mage:
        types = {8: 1.0} if build.earth_only else MAGE_TYPES
        mult = sum(w * max(0.0, 1 - boss["resist"][t]) for t, w in types.items()) / sum(types.values())
        seconds = boss["health"] / max(0.01, m["dps"] * mult)
        hits = st[S["MaxHealth"]] / max(0.01, boss["hit"] * (1 - m["phys"]) * (1 - build.damage_reduction_meta()) * MAGE_RANGE_HIT)
        return seconds, hits
    mult = max(0.0, 1 - boss["resist"][build.weapon_type()])
    seconds = boss["health"] / max(0.01, m["dps"] * mult) if mult > 0 else float("inf")
    taken = 1 - m["phys"]
    taken *= 1 - build.damage_reduction_meta()
    hits = st[S["MaxHealth"]] / max(0.01, boss["hit"] * taken)
    return seconds, hits


# ----------------------------------------------------------------------------------------------------------------------
# Run benzetimi
# ----------------------------------------------------------------------------------------------------------------------

def offer(game, build, rng, size):
    pool = []
    for up in game.upgrades.values():
        if not build.can_take(up):
            continue
        stacks = build.stacks.get(up["id"], 0)
        w = game.repeat_weight ** stacks
        if up["category"] == 2:
            w *= game.class_weight
        if up["tiers"] and stacks == len(up["tiers"]) - 1:
            w *= game.final_tier_weight
        pool.append((up, w))
    picked = []
    while pool and len(picked) < size:
        total = sum(w for _, w in pool)
        roll = rng.random() * total
        for i, (up, w) in enumerate(pool):
            roll -= w
            if roll <= 0 or i == len(pool) - 1:
                picked.append(up)
                pool.pop(i)
                break
    return picked


def choose(build, options, floor, hit_rate, rng, smart):
    if not options:
        return None
    if rng.random() > smart:
        return rng.choice(options)
    best, best_score = None, -1
    for up in options:
        trial = build.copy()
        trial.take(up)
        m = evaluate(trial, floor, hit_rate)
        score = m["power"] * (1 + max(-1, m["pack_left"]) * 0.2)
        if score > best_score:
            best, best_score = up, score
    return best


def great_luck(floor):
    """Büyük ödülün (boss eşyası, Gizem sandığı) şansı: EquipmentTierOdds.RewardLuck(Great)."""
    t = min(1.0, max(0.0, (floor - 1) / 23))
    return max(1.0, 0.5 + 1.3 * t + 0.3)


def roll_tier(game, floor, rng, luck=0.0):
    weights = list(game.tier_weights(floor))
    for i in range(len(weights) - 1):
        frac = min(1.0, max(0.0, luck - i))
        if frac <= 0:
            break
        moved = weights[i] * frac
        weights[i] -= moved
        weights[i + 1] += moved
    # Bölüm sınırı (EquipmentTierOdds.Cap): 5. bölümden önce mor, 9. bölümden önce turuncu yok.
    top = 2 if floor < 5 else 3 if floor < 9 else 4
    for i in range(top + 1, len(weights)):
        weights[top] += weights[i]
        weights[i] = 0.0
    roll = rng.random() * sum(weights)
    for i, w in enumerate(weights):
        roll -= w
        if roll < 0:
            return i
    return 0


def gear_value(build, floor, hit_rate):
    m = evaluate(build, floor, hit_rate)
    return m["power"]


def simulate(game, scenario, floors, args, rng):
    """Bir run; istenen katlardaki ölçüler."""
    build = Build(game, scenario.get("kamp", args.kamp))
    starter = {s: next((i for i in game.items[s] if i["starter"]), None) for s in ("weapon", "shield")}
    for slot, item in starter.items():
        if item:
            build.gear[slot] = (item, 0, 1)
    forced = dict(scenario.get("zorla", {}))
    only_forced = scenario.get("yalniz_zorla", False)
    no_gear = scenario.get("ekipmansiz", False)
    blood = scenario.get("kan_ayi", False)
    build.earth_only = scenario.get("toprak", False)
    build.craft = scenario.get("zanaat", args.zanaat_build)
    for slot, (item_id, tier) in scenario.get("ekipman", {}).items():
        item = next(i for i in game.items[slot] if i["id"] == item_id)
        build.gear[slot] = (item, tier, int(game.item_level_full))
    fixed_slots = set(scenario.get("ekipman", {}))

    out = {}
    last = max(floors)
    for floor in range(1, last + 1):
        # Yükseltme teklifleri: kesin 1 sandık, bosstan sonra küre, nadiren elit küresi.
        offers = 1
        if floor - 1 in game.boss_rooms:
            offers += 1
        elites = game.enemies_per_floor(floor) * game.elite_chance
        if rng.random() < elites * game.elite_orb:
            offers += 1
        for _ in range(offers):
            pending = [uid for uid, n in forced.items() if n > 0 and build.can_take(game.upgrades[uid])]
            if pending:
                uid = pending[0]
                build.take(game.upgrades[uid])
                forced[uid] -= 1
                continue
            if only_forced:
                continue
            options = offer(game, build, rng, game.offer_size)
            pick = choose(build, options, floor, args.isabet, rng, args.akil)
            if pick:
                build.take(pick)

        # Ekipman: normal düşmanlardan %6, elitlerden %50; düşen eşya rastgele yuva ve tier.
        if not no_gear:
            count = game.enemies_per_floor(floor)
            drops = sum(1 for _ in range(int(count)) if rng.random() < game.normal_drop)
            drops += sum(1 for _ in range(max(1, round(elites))) if rng.random() < elites / max(1, round(elites)) * game.elite_drop)
            if floor in game.boss_rooms:
                drops += 1
            for _ in range(drops):
                slot = rng.choice(SLOTS)
                if slot in fixed_slots:
                    continue
                pool = [i for i in game.items[slot] if not i["starter"]]
                if not pool:
                    continue
                item = rng.choice(pool)
                tier = roll_tier(game, floor, rng, 0.0 if floor not in game.boss_rooms else great_luck(floor))
                trial = build.copy()
                trial.gear[slot] = (item, tier, floor)
                if gear_value(trial, floor, args.isabet) > gear_value(build, floor, args.isabet) * 1.01:
                    build.gear[slot] = (item, tier, floor)

        if floor in floors:
            m = evaluate(build, floor, args.isabet, blood)
            m["upgrades"] = build.upgrade_count()
            m["build"] = build.copy()
            out[floor] = m
    return out


# ----------------------------------------------------------------------------------------------------------------------
# Senaryolar
# ----------------------------------------------------------------------------------------------------------------------
# Anahtarlar:
#   ad            : rapordaki ad
#   zorla         : {yükseltme_id: kaç kez}  bu yükseltmeler ilk tekliflerde kesin alınır (geri kalanı normal oyun)
#   yalniz_zorla  : True ise zorlananlardan başka yükseltme alınmaz
#   ekipman       : {yuva: (eşya_id, tier 0-4)}  baştan takılı (yuva: weapon, shield, armor, boots, gloves)
#   ekipmansiz    : True ise hiç ekipman düşmez (tahta kılıç ve kalkan)
#   kamp          : 0..1 Kamp gelişimlerinin doluluk oranı (verilmezse --kamp)
#   kan_ayi       : True ise ölçüler Kan Ayı düşmanlarına göre
#   not           : raporda senaryonun altına yazılan açıklama
#   ozet_kat      : özetteki uyarıda yalnız bu bölümden sonrası sayılır (baştan verilen ekipman erken bölümde doğal olarak güçlü)
SCENARIOS = [
    {"key": "tipik", "ad": "Tipik run (referans)"},
    {"key": "ciplak", "ad": "Hiç yükseltme, hiç ekipman", "yalniz_zorla": True, "ekipmansiz": True},
    {"key": "ekipmansiz", "ad": "Yükseltmeler var, ekipman yok", "ekipmansiz": True},
    {"key": "guc5", "ad": "5x Güç (kılıç hasarı)", "zorla": {"strength": 5}},
    {"key": "hiz5", "ad": "5x Çevik Kılıç (saldırı hızı)", "zorla": {"quick_blade": 5}},
    {"key": "goz5", "ad": "5x Keskin Göz (kritik)", "zorla": {"keen_eye": 5}},
    {"key": "can5", "ad": "5x Dirilik (azami can)", "zorla": {"vitality": 5}},
    {"key": "direnc5", "ad": "5x Fiziksel Direnç", "zorla": {"physical_resistance": 5}},
    {"key": "camtop", "ad": "Cam top: 5x Güç + 5x Çevik Kılıç + 5x Keskin Göz",
     "zorla": {"strength": 5, "quick_blade": 5, "keen_eye": 5}},
    {"key": "tank", "ad": "Tank: 5x Dirilik + 5x Fiziksel Direnç",
     "zorla": {"vitality": 5, "physical_resistance": 5}},
    {"key": "savasci", "ad": "Dövüşçü dalı tam (Usta, Ritim, Kan, Ağır Darbe, Geniş)",
     "zorla": {"sword_master": 3, "battle_rhythm": 3, "blood_passion": 3, "heavy_blow": 3, "wide_range": 3},
     "not": "Savaş Ritmi ve Kan Tutkusu ortalamayla yaklaşıklanır; Ağır Darbe ve Geniş Yelpaze'nin itme/açı etkisi sayılmaz."},
    {"key": "nobetci", "ad": "Nöbetçi dalı tam (Kalkan, Kusursuz Blok, Karşı, Yüzyüze, Kaplumbağa)",
     "zorla": {"sturdy_shield": 3, "perfect_block": 3, "counter_attack": 3, "face_to_face": 3, "turtle": 3},
     "not": "Nöbetçi'nin gücü çoğunlukla blok, kusursuz blok ve karşı vuruş zamanlamasında; model bunları sayamaz, "
            "sonuç gerçeğinden zayıf çıkar."},
    {"key": "kamp0", "ad": "Kamp boş", "kamp": 0.0},
    {"key": "kamp1", "ad": "Kamp tamamen dolu", "kamp": 1.0},
    {"key": "kamp1guc", "ad": "Kamp dolu + 5x Güç", "kamp": 1.0, "zorla": {"strength": 5}},
    {"key": "turuncukilic", "ad": "Baştan Turuncu Kristal Kılıç", "ekipman": {"weapon": ("crystal_sword", 4)},
     "ozet_kat": 16},
    {"key": "turuncutakim", "ad": "Baştan Turuncu Ejder Pulu zırh+eldiven+ayakkabı", "ozet_kat": 16,
     "ekipman": {"armor": ("dragonscale_armor", 4), "gloves": ("dragonscale_gauntlets", 4),
                 "boots": ("dragonscale_boots", 4)}},
    {"key": "demirkilic", "ad": "Baştan Mor Demir Kılıç (fiziksel)", "ekipman": {"weapon": ("iron_sword", 3)}, "ozet_kat": 16},
    {"key": "kankilic", "ad": "Baştan Mor Kan Kılıcı (iskeletler bağışık)", "ekipman": {"weapon": ("blood_sword", 3)}, "ozet_kat": 16,
     "not": "Mor Demir Kılıç satırıyla karşılaştır: aradaki fark hasar tipinden (bağışıklık/zayıflık) gelir."},
    {"key": "tanri", "ad": "Her şey: tüm genel yükseltmeler + Dövüşçü + Kamp + turuncu kılıç/zırh", "kamp": 1.0,
     "zorla": {"strength": 5, "quick_blade": 5, "keen_eye": 5, "vitality": 5, "physical_resistance": 5,
               "sword_master": 3, "battle_rhythm": 3, "blood_passion": 3},
     "ekipman": {"weapon": ("crystal_sword", 4), "armor": ("crystal_armor", 4)}},
    {"key": "kanayi", "ad": "Tipik run, Kan Ayı bölümünde", "kan_ayi": True},
    {"key": "atolye40", "ad": "Atölye: Dövüşçü takımı Beyaz 40", "zanaat": ("Fighter", 40)},
    {"key": "atolye120", "ad": "Atölye: Dövüşçü takımı Mavi 40", "zanaat": ("Fighter", 120)},
    {"key": "atolye200", "ad": "Atölye: Dövüşçü takımı Turuncu 40", "zanaat": ("Fighter", 200)},
    {"key": "atolye200s", "ad": "Atölye: Sentinel takımı Turuncu 40", "zanaat": ("Sentinel", 200)},
]

# Büyücü senaryoları (--sinif buyucu). Rün ve element etkileri evaluate_mage'de yaklaşıklanır.
MAGE_RUNESMITH = {"fork": 3, "ricochet": 3, "orbit": 3, "delay_rune": 3, "mirror_rune": 3}
MAGE_ELEMENTALIST = {"wide_bar": 3, "alchemy": 3, "crimson_ember": 3, "swamp_spirit": 3, "storm_heart": 3}
MAGE_SCENARIOS = [
    {"key": "tipik", "ad": "Tipik run (referans)"},
    {"key": "ciplak", "ad": "Hiç yükseltme, hiç ekipman", "yalniz_zorla": True, "ekipmansiz": True},
    {"key": "ekipmansiz", "ad": "Yükseltmeler var, asa/odak/giysi yok", "ekipmansiz": True},
    {"key": "guc5", "ad": "5x Büyü Gücü", "zorla": {"spell_power": 5}},
    {"key": "hiz5", "ad": "5x Hızlı Söz (atış hızı)", "zorla": {"quick_word": 5}},
    {"key": "goz5", "ad": "5x Keskin Göz (kritik)", "zorla": {"keen_eye": 5}},
    {"key": "can5", "ad": "5x Dirilik (azami can)", "zorla": {"vitality": 5}},
    {"key": "runbilimci", "ad": "Rünbilimci tam (Çatallanma, Sekme, Yörünge, Gecikme, Ayna)", "zorla": MAGE_RUNESMITH,
     "not": "Rünlerin gücü çoğunlukla sürüde: 'Sürü çarpanı' sütununa da bak."},
    {"key": "elementci", "ad": "Elementçi tam (Geniş Çubuk, Simya, Kızıl Kor, Bataklık, Fırtına)", "zorla": MAGE_ELEMENTALIST},
    {"key": "karma", "ad": "Karma: Çatallanma, Sekme, Geniş Çubuk, Simya, Fırtına Kalbi",
     "zorla": {"fork": 3, "ricochet": 3, "wide_bar": 3, "alchemy": 3, "storm_heart": 3}},
    {"key": "kalabalik", "ad": "Risk: Çatallanma x Sekme x Fırtına Kalbi (kalabalıkta)",
     "zorla": {"fork": 3, "ricochet": 3, "storm_heart": 3}},
    {"key": "camtop", "ad": "Cam top: 5x Büyü Gücü + 5x Hızlı Söz + 5x Keskin Göz",
     "zorla": {"spell_power": 5, "quick_word": 5, "keen_eye": 5}},
    {"key": "toprak", "ad": "Yalnız Toprak, Toprağa dirençli düşmanlara (yarasa, balçık)", "toprak": True,
     "not": "Kötü durum: element seçimi düşmana uymuyorsa ne kadar düşüyor."},
    {"key": "kamp0", "ad": "Kamp boş", "kamp": 0.0},
    {"key": "kamp1", "ad": "Kamp tamamen dolu", "kamp": 1.0},
    {"key": "turuncuasa", "ad": "Baştan Turuncu Kristal Asa", "ekipman": {"weapon": ("crystal_staff", 4)}, "ozet_kat": 16},
    {"key": "magmatakim", "ad": "Baştan Mor Magma Asa + Magma Odak (takım)", "ozet_kat": 16,
     "ekipman": {"weapon": ("magma_staff", 3), "shield": ("magma_focus", 3)}},
    {"key": "tanri", "ad": "Her şey: tüm genel + Elementçi + Rünbilimci + Kamp + turuncu asa", "kamp": 1.0,
     "zorla": {"spell_power": 5, "quick_word": 5, "keen_eye": 5, "vitality": 5, **MAGE_ELEMENTALIST, **MAGE_RUNESMITH},
     "ekipman": {"weapon": ("storm_staff", 4), "shield": ("storm_focus", 4)}},
    {"key": "kanayi", "ad": "Tipik run, Kan Ayı bölümünde", "kan_ayi": True},
    {"key": "atolye40", "ad": "Atölye: Elementçi takımı Beyaz 40", "zanaat": ("Elementalist", 40)},
    {"key": "atolye120", "ad": "Atölye: Elementçi takımı Mavi 40", "zanaat": ("Elementalist", 120)},
    {"key": "atolye200", "ad": "Atölye: Elementçi takımı Turuncu 40", "zanaat": ("Elementalist", 200)},
    {"key": "atolye200r", "ad": "Atölye: Rünbilimci takımı Turuncu 40", "zanaat": ("Runesmith", 200)},
]


# ----------------------------------------------------------------------------------------------------------------------
# Rapor
# ----------------------------------------------------------------------------------------------------------------------

def pct(values, q):
    values = sorted(values)
    if not values:
        return 0
    k = (len(values) - 1) * q
    lo, hi = math.floor(k), math.ceil(k)
    return values[lo] + (values[hi] - values[lo]) * (k - lo)


def percentile_of(values, x):
    values = sorted(values)
    below = sum(1 for v in values if v < x)
    return 100 * below / max(1, len(values))


def verdict(p, ratio):
    if p >= 97 or ratio >= 2.5:
        return "ÇOK GÜÇLÜ"
    if p >= 80 or ratio >= 1.6:
        return "güçlü"
    if p <= 3 or ratio <= 0.4:
        return "ÇOK ZAYIF"
    if p <= 20 or ratio <= 0.65:
        return "zayıf"
    return "dengeli"


def fmt(x, digits=1):
    if x == float("inf"):
        return "∞"
    return f"{x:.{digits}f}"


def run_scenarios(game, scenarios, floors, args, rng):
    results = {}
    for sc in scenarios:
        runs = [simulate(game, sc, floors, args, rng) for _ in range(args.runs)]
        results[sc["key"]] = runs
    return results


def describe_build(game, build):
    parts = []
    for uid, n in sorted(build.stacks.items(), key=lambda kv: -kv[1]):
        parts.append(f"{game.upgrades[uid]['name']} x{n}")
    gear = [f"{SLOT_TR[s]}: {item['name']} ({TIER_TR[t]})" for s, (item, t, _) in build.gear.items()]
    return ", ".join(parts[:8]) + (" ..." if len(parts) > 8 else ""), ", ".join(gear)


def report(game, results, scenarios, floors, args):
    ref = results["tipik"]
    print("=" * 100)
    print("SHARDS OF THE REALM - DENGE ANALİZİ")
    print(f"{args.runs} run/senaryo · Kamp doluluğu {args.kamp:.0%} · düşman isabeti {args.isabet:.0%} · "
          f"akıllı seçim {args.akil:.0%} · seed {args.seed}")
    print(f"Oyuncu: {game.base_health:.0f} can, {game.base_damage:.0f} hasar, {game.attack_cooldown}s saldırı · "
          f"Düşman büyümesi: can +%{game.early_health_growth * 100:.0f}/bölüm ({game.early_growth_rooms}. bölüme kadar), sonra +%{game.health_growth * 100:.0f}/bölüm, hasar +%{game.damage_growth * 100:.0f}/bölüm")
    camp = Build(game, args.kamp).stats()
    full = Build(game, 1.0).stats()
    print(f"Kamp %{args.kamp * 100:.0f}: +{camp[S['MaxHealth']] - game.base_health:.0f} can, "
          f"+{camp[S['AttackDamage']] - game.base_damage:.0f} hasar, +%{camp[S['CritChance']] * 100:.0f} kritik, "
          f"+%{(camp[S['AttackSpeed']] - 1) * 100:.0f} saldırı hızı, %{Build(game, args.kamp).damage_reduction_meta() * 100:.0f} hasar azaltma"
          f"   (tam Kamp: +{full[S['MaxHealth']] - game.base_health:.0f} can, +{full[S['AttackDamage']] - game.base_damage:.0f} hasar)")
    techs = sum(1 for e in game.enemies if e["technique"]) + sum(1 for b in game.bosses if b["technique"])
    if game.region != "zindan" or techs:
        guests = sum(1 for e in game.enemies if e["guest"])
        line = f"Bölge {game.region}: {techs} türün özel hamlesi düşman vuruşuna katıldı"
        if guests:
            line += (f" · {guests} konuk tür (ilk bölge) %{game.guest_share * 100:.0f} payla, "
                     f"can x{game.guest_health:g} hasar x{game.guest_damage:g}")
        print(line)
    print("=" * 100)

    # 1) Tipik run eğrisi
    print("\n[1] TİPİK RUN - BÖLÜM BÖLÜM (medyan, parantezde %10-%90 aralığı)")
    print(f"{'Bölüm':>5} {'Yüks.':>5} {'Can':>6} {'Vuruş':>6} {'DPS':>7} {'Fiz.Dir':>7} {'DüşmanCan':>9} "
          f"{'DüşmanVur':>9} {'Öldürme':>12} {'Kaç vuruş':>9} {'Dayanma':>8} {'Sürüden sonra can':>22}")
    curve = []
    for f in floors:
        ms = [r[f] for r in ref]
        med = lambda k: statistics.median(m[k] for m in ms)
        left = [m["pack_left"] for m in ms]
        curve.append((f, med("ttk"), statistics.median(left), sum(1 for x in left if x <= 0) / len(left)))
        print(f"{f:>5} {med('upgrades'):>5.0f} {med('hp'):>6.0f} {med('hit'):>6.1f} {med('dps'):>7.1f} "
              f"{med('phys') * 100:>6.0f}% {med('enemy_hp'):>9.0f} {med('enemy_dmg'):>9.1f} "
              f"{fmt(med('ttk'), 2):>6}s ({fmt(pct([m['ttk'] for m in ms], .1), 1)}-{fmt(pct([m['ttk'] for m in ms], .9), 1)}) "
              f"{med('htk'):>9.0f} {med('survive'):>7.1f}v "
              f"{statistics.median(left) * 100:>6.0f}% ({pct(left, .1) * 100:.0f}..{pct(left, .9) * 100:.0f}%)")

    print("\n  Yorum:")
    notes = []
    for i, (f, ttk, left, dead) in enumerate(curve):
        if dead >= 0.5:
            notes.append(f"  ! Bölüm {f}: tipik oyuncu 4'lü sürüden sağ çıkamıyor (%{dead * 100:.0f} run). Çok zor.")
        elif dead >= 0.2:
            notes.append(f"  ~ Bölüm {f}: run'ların %{dead * 100:.0f}'ı 4'lü sürüde ölüyor. Zorlayıcı.")
        if ttk < 0.5 and f > 3:
            notes.append(f"  ! Bölüm {f}: ortalama düşman {ttk:.2f} sn'de ölüyor. Çok kolay, düşman canı az kalmış.")
        elif ttk > 5:
            notes.append(f"  ! Bölüm {f}: ortalama düşmanı öldürmek {ttk:.1f} sn sürüyor. Süngerimsi, sıkıcı olabilir.")
        if i > 0:
            prev = curve[i - 1]
            if prev[1] > 0 and ttk / prev[1] > 1.8:
                notes.append(f"  ~ Bölüm {prev[0]} -> {f}: öldürme süresi {ttk / prev[1]:.1f} katına çıkıyor (zorluk sıçraması).")
    first, final = curve[0], curve[-1]
    trend = final[1] / max(0.01, first[1])
    if trend > 3:
        notes.append(f"  ~ Düşmanlar oyuncudan hızlı güçleniyor: öldürme süresi baştan sona {trend:.1f} kat uzuyor.")
    elif trend < 0.6:
        notes.append(f"  ~ Oyuncu düşmanlardan hızlı güçleniyor: öldürme süresi baştan sona {trend:.1f} katına iniyor.")
    else:
        notes.append(f"  = Öldürme süresi baştan sona {trend:.1f} kat değişiyor: güç eğrisi dengeli.")
    print("\n".join(notes) if notes else "  = Belirgin sorun yok.")

    # 2) Senaryolar
    print("\n[2] SENARYOLAR (tipik run'a göre; 'yüzdelik' = senaryonun medyanı tipik run'ların yüzde kaçından güçlü)")
    for f in floors:
        ref_power = [r[f]["power"] for r in ref]
        ref_med = statistics.median(ref_power)
        print(f"\n  --- Bölüm {f} --- (tipik güç = {ref_med:,.0f})")
        print(f"  {'Senaryo':<62} {'Güç':>6} {'Yüzd.':>6} {'Öldürme':>8} {'Dayanma':>8} {'Sürü sonrası':>12}  Karar")
        for sc in scenarios:
            if sc["key"] == "tipik":
                continue
            ms = [r[f] for r in results[sc["key"]]]
            power = statistics.median(m["power"] for m in ms)
            ratio = power / max(1, ref_med)
            p = percentile_of(ref_power, power)
            left = statistics.median(m["pack_left"] for m in ms)
            v = verdict(p, ratio)
            extra = ""
            immune = statistics.median(m["immune"] for m in ms)
            if immune > 0:
                extra = f"  (düşmanların %{immune * 100:.0f}'ı bağışık)"
            if sc.get("not") and f == floors[0]:
                extra += "\n      not: " + sc["not"]
            print(f"  {sc['ad'][:62]:<62} {ratio:>5.2f}x {p:>5.0f}% {statistics.median(m['ttk'] for m in ms):>7.2f}s "
                  f"{statistics.median(m['survive'] for m in ms):>7.1f}v {left * 100:>11.0f}%  {v}{extra}")

    # 3) Bosslar
    print("\n[3] BOSSLAR (medyan: kaç saniyede ölür / boss'un ortalama vuruşundan kaçını kaldırırsın)")
    for i, room in enumerate(game.boss_rooms):
        if i >= len(game.bosses):
            break
        boss = game.bosses[i]
        f = min(floors, key=lambda x: abs(x - room))
        line = f"  Bölüm {room} {boss['name']} ({boss['health']:.0f} can, vuruş ~{boss['hit']:.0f}) [bölüm {f} build'iyle]: "
        cells = []
        for key in ("tipik", "ekipmansiz", "guc5", "tank", "runbilimci", "elementci", "tanri"):
            if key not in results:
                continue
            fights = [boss_fight(r[f]["build"], boss, args.isabet) for r in results[key]]
            sec = statistics.median(x[0] for x in fights)
            hits = statistics.median(x[1] for x in fights)
            cells.append(f"{key} {fmt(sec)}s/{hits:.1f}v")
        print(line + " · ".join(cells))

    # 4) Örnek build
    print("\n[4] ÖRNEK TİPİK BUILD (son bölüm)")
    sample = ref[len(ref) // 2][floors[-1]]["build"]
    ups, gear = describe_build(game, sample)
    print(f"  Yükseltmeler: {ups}\n  Ekipman: {gear}")

    # 5) Yükseltme başına değer
    print("\n[5] BİR YÜKSELTME DAHA ALINCA (tipik build'e eklenince güç artışı, medyan; büyükten küçüğe)")
    for f in sorted({floors[len(floors) // 3], floors[-1]}):
        gains = {}
        for r in ref[: min(len(ref), 60)]:
            build = r[f]["build"]
            base = evaluate(build, f, args.isabet)["power"]
            for up in game.upgrades.values():
                if not build.can_take(up):
                    continue
                trial = build.copy()
                trial.take(up)
                gains.setdefault(up["id"], []).append(evaluate(trial, f, args.isabet)["power"] / base - 1)
        ranked = sorted(((statistics.median(v), uid) for uid, v in gains.items()), reverse=True)
        cells = [f"{game.upgrades[uid]['name']} +%{g * 100:.1f}" for g, uid in ranked]
        print(f"  Bölüm {f}: " + " · ".join(cells))
        top = [g for g, _ in ranked if g > 0]
        if len(top) >= 2 and top[0] > 2.5 * top[1]:
            print(f"    ! {game.upgrades[ranked[0][1]]['name']} ötekilerden çok daha değerli; her teklifte o seçilir.")
        dead = [game.upgrades[uid]["name"] for g, uid in ranked if g <= 0.005 and uid != "healing"]
        if dead:
            print(f"    ~ Modelin değer göremedikleri (etkileri hareket, blok, itme ya da zamanlamada): {', '.join(dead)}")

    # 6) Uyarılar özeti
    print("\n[6] ÖZET")
    flagged = []
    for sc in scenarios:
        if sc["key"] in ("tipik", "ciplak", "tanri", "ekipmansiz") or "kamp" in sc:
            continue
        ratios = []
        for f in [x for x in floors if x >= sc.get("ozet_kat", 0)] or floors[-1:]:
            ref_med = statistics.median(r[f]["power"] for r in ref)
            ratios.append(statistics.median(r[f]["power"] for r in results[sc["key"]]) / max(1, ref_med))
        peak = max(ratios)
        low = min(ratios)
        if peak >= 1.6:
            flagged.append(f"  ! {sc['ad']}: tipik run'ın {peak:.2f} katına çıkıyor -> güçlü, kısmayı düşün.")
        elif low <= 0.65:
            flagged.append(f"  ! {sc['ad']}: tipik run'ın {low:.2f} katına düşüyor -> zayıf, seçen oyuncu cezalanıyor.")
    print("\n".join(flagged) if flagged else "  = Hiçbir senaryo tipik run'dan belirgin sapmıyor.")
    if "kamp0" in results and "kamp1" in results:
        f = floors[-1]
        gap = statistics.median(r[f]["power"] for r in results["kamp1"]) / max(
            1, statistics.median(r[f]["power"] for r in results["kamp0"]))
        f1 = floors[0]
        gap1 = statistics.median(r[f1]["power"] for r in results["kamp1"]) / max(
            1, statistics.median(r[f1]["power"] for r in results["kamp0"]))
        print(f"  Kamp etkisi: tam Kamp, boş Kamp'tan bölüm {f1}'de {gap1:.1f} kat, bölüm {f}'te {gap:.1f} kat güçlü"
              + (" -> kalıcı gelişim run içi gelişimi gölgeliyor." if gap1 >= 4 else "."))
    if game.mage and "savasci_ref" in results:
        print("\n[7] BÜYÜCÜ - SAVAŞÇI KARŞILAŞTIRMASI (tipik run'lar, medyan)")
        print(f"  {'Bölüm':>5} {'Güç oranı':>9} {'Öldürme (B/S)':>16} {'Dayanma (B/S)':>15} {'Sürü sonrası (B/S)':>20} {'Sürü çarpanı':>12}")
        for f in floors:
            b = [r[f] for r in ref]
            w = [r[f] for r in results["savasci_ref"]]
            med = lambda ms, k: statistics.median(m[k] for m in ms)
            ratio = med(b, "power") / max(1, med(w, "power"))
            print(f"  {f:>5} {ratio:>8.2f}x {med(b, 'ttk'):>7.2f}s/{med(w, 'ttk'):.2f}s {med(b, 'survive'):>7.1f}v/{med(w, 'survive'):.1f}v "
                  f"{med(b, 'pack_left') * 100:>10.0f}%/{med(w, 'pack_left') * 100:.0f}% {med(b, 'pack_mult'):>11.2f}x")
        print("  Güç oranı 1.00x = savaşçıyla eşit. 0.75-1.35 arası 'denk' sayılır (uzaktan atış ve ışınlanma modelde")
        print(f"  kabaca: büyücüye gelen isabet x{MAGE_RANGE_HIT}). Sürü çarpanı: 4'lü sürüde bir atışın kaç düşmana değdiği.")
        print("\n  Senaryoların sürü çarpanı (son bölüm, medyan):")
        f = floors[-1]
        for sc in scenarios:
            print(f"    {sc['ad'][:62]:<62} {statistics.median(r[f]['pack_mult'] for r in results[sc['key']]):>5.2f}x")
    print("\n  Not: 'Güç' = (ortalama düşmana etkin DPS) x (etkin can). 1.00x = tipik run. Dayanma = ortalama düşman vuruşundan")
    print("  kaç tanesini kaldırırsın. Sürü sonrası = 4'lü sürüyü temizleyince kalan can (0 ve altı = ölüm).")


def list_content(game):
    print("Senaryolar:")
    for sc in MAGE_SCENARIOS if game.mage else SCENARIOS:
        print(f"  {sc['key']:<14} {sc['ad']}")
    print("\nYükseltmeler (zorla anahtarı):")
    for up in game.upgrades.values():
        kind = ["genel", "silah", "sınıf"][up["category"]]
        print(f"  {up['id']:<22} {up['name']:<22} en çok {up['max']} ({kind}{' ' + up['subclass'] if up['subclass'] else ''})")
    print("\nEkipman id'leri (ekipman anahtarı):")
    for slot in SLOTS:
        print(f"  {slot}: " + ", ".join(i["id"] for i in game.items[slot]))
    print("\nDüşmanlar:")
    for e in game.enemies:
        extra = f"  hamle {e['technique']} (döngü başına +{e['tech_damage']:.1f})" if e["technique"] else ""
        guest = "  konuk" if e["guest"] else ""
        print(f"  {e['name']:<20} bölüm {e['first']:>2}+  can {e['health']:>5.0f}  vuruş {e['damage']:>4.0f}{guest}{extra}")
    print("\nBosslar:")
    for b in game.bosses:
        extra = f"  hamle {b['technique']}" if b["technique"] else ""
        print(f"  {b['name']:<20} can {b['health']:>5.0f}  ortalama vuruş {b['hit']:>4.0f}{extra}")


def main():
    parser = argparse.ArgumentParser(description="Shards of the Realm denge analizi")
    parser.add_argument("--runs", type=int, default=200, help="senaryo başına run sayısı (varsayılan 200)")
    parser.add_argument("--katlar", default="1,4,8,12,16,20,24", help="raporlanacak bölümler")
    parser.add_argument("--kamp", type=float, default=0.5, help="Kamp gelişimlerinin doluluğu 0..1 (varsayılan 0.5)")
    parser.add_argument("--isabet", type=float, default=0.30, help="düşman saldırılarının isabet oranı (oyuncu becerisi)")
    parser.add_argument("--akil", type=float, default=0.75, help="oyuncunun en iyi teklifi seçme olasılığı")
    parser.add_argument("--senaryo", default="", help="yalnız bu senaryolar (virgülle; tipik hep eklenir)")
    parser.add_argument("--seed", type=int, default=None, help="aynı sonuç için sabit seed")
    parser.add_argument("--liste", action="store_true", help="senaryo, yükseltme, ekipman ve düşmanları listele")
    parser.add_argument("--sinif", default="ikisi", choices=sorted([*CLASSES, "ikisi"]),
                        help="hangi sınıf: savasci, buyucu ya da ikisi (varsayılan; büyücü raporunda savaşçıyla karşılaştırma)")
    parser.add_argument("--atolye", default="", help="her run'a Atölye takımı ekle: AltSınıf:ilerleme 1..200 (ör. Fighter:80 = Yeşil 40)")
    parser.add_argument("--bolge", default="zindan", choices=["zindan", "tapinak"],
                        help="hangi bölgenin düşmanları ve bossları (varsayılan zindan)")
    parser.add_argument("--kaydetme", action="store_true", help="raporu dosyaya kaydetme, yalnız ekrana yaz")
    args = parser.parse_args()

    classes = ["savasci", "buyucu"] if args.sinif == "ikisi" else [args.sinif]
    args.zanaat_build = None
    if args.atolye:
        sub, _, lvl = args.atolye.partition(":")
        args.zanaat_build = (sub, int(lvl or 200))
    if args.liste:
        for i, cls in enumerate(classes):
            if len(classes) > 1:
                print(("\n" if i else "") + f"===== {cls.upper()} =====")
            list_content(Game(CLASSES[cls], args.bolge))
        return
    if args.seed is None:
        args.seed = random.randrange(1_000_000)
    floors = sorted({int(x) for x in args.katlar.split(",") if x.strip()})
    texts = []
    for cls in classes:
        texts.append(class_report(Game(CLASSES[cls], args.bolge), args, floors, titled=len(classes) > 1))
    text = "\n".join(texts)
    print(text, end="")
    if not args.kaydetme:
        folder = Path(__file__).resolve().parent / "raporlar"
        folder.mkdir(exist_ok=True)
        name = f"{datetime.datetime.now():%Y-%m-%d_%H-%M-%S}_seed{args.seed}"
        if args.senaryo:
            name += "_" + args.senaryo.replace(",", "-")
        if args.bolge != "zindan":
            name += "_" + args.bolge
        name += {"savasci": "", "buyucu": "_buyucu", "ikisi": "_ikisi"}[args.sinif]
        path = folder / f"{name}.txt"
        command = "python3 Tools/balance/denge_analizi.py " + " ".join(sys.argv[1:])
        path.write_text(f"Komut: {command}\n\n{text}", encoding="utf-8")
        print(f"\nRapor kaydedildi: {path.relative_to(ROOT)}")


def class_report(game, args, floors, titled):
    """Bir sınıfın bütün raporu (metin). Her sınıf aynı seed'le başlar: sonuçlar tek başına çalıştırmayla aynı."""
    rng = random.Random(args.seed)
    all_scenarios = MAGE_SCENARIOS if game.mage else SCENARIOS
    scenarios = all_scenarios
    if args.senaryo:
        wanted = {"tipik", *[s.strip() for s in args.senaryo.split(",")]}
        scenarios = [s for s in all_scenarios if s["key"] in wanted]
    results = run_scenarios(game, scenarios, floors, args, rng)
    if game.mage:
        # Karşılaştırma için aynı ayarlarla savaşçının tipik run'ları.
        warrior = Game("warrior", game.region)
        results["savasci_ref"] = run_scenarios(warrior, [SCENARIOS[0]], floors, args, rng)["tipik"]
    buffer = io.StringIO()
    with contextlib.redirect_stdout(buffer):
        if titled:
            print(f"{'=' * 40} {'BÜYÜCÜ' if game.mage else 'SAVAŞÇI'} {'=' * 40}\n")
        report(game, results, scenarios, floors, args)
    return buffer.getvalue()


if __name__ == "__main__":
    main()
