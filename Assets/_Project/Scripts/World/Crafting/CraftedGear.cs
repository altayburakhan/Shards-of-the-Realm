using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Alt sınıf ekipmanı (crafting 4. adım, SHA-98): her alt sınıfın kendi silahı, kalkanı / odağı ve zırhı / cübbesi.
    /// Kampta üretilir (1. seviye) ve 25'e kadar yükseltilir: her seviye basit bir istatistik, her 5 seviyede bir yeni
    /// özellik (alt sınıf mekaniklerinin istatistikleri: kanama, karşı vuruş, çatallanma, yanık ...). Seçilen alt sınıfın
    /// üretilmiş parçaları koşuya başlangıç takımı olarak gelir (üretilmemiş yuvada Tahta kalır).
    /// Ana malzeme savaşçıda çoğunlukla Metal Hurdası, büyücüde Gizem Kristali (ikisi de her sınıf eşyası eritilince gelir);
    /// element malzemeleri büyücünün ikinci malzemesidir (SHA-101: seyrek ana malzemeyle büyücü ~3 kat yavaştı).
    /// Maliyet: altın 20 × 1,115^(seviye-1) (25. seviye ~270, parça başına toplam ~2.500); malzemenin tieri her 5
    /// seviyede bir yükselir (Beyaz → Turuncu), ana malzeme 2-6, 6. seviyeden ikinci malzeme ve sınıf mührü, özellik
    /// seviyelerinde alt sınıf nişanı.
    /// </summary>
    public static class CraftedGear
    {
        public const int MaxLevel = 25;
        public const int FeatureEvery = 5;
        public const float GoldBase = 20f;
        public const float GoldGrowth = 1.115f;
        public const string IdPrefix = "crafted_";

        public sealed class Piece
        {
            public string Subclass;
            public string ClassId;
            public EquipmentSlot Slot;
            public string TemplateId;
            public CraftMaterial Primary;
            public CraftMaterial Secondary;
            public StatModifier PerLevel;
            /// <summary>5, 10, 15, 20 ve 25. seviyede açılan özellikler (her biri bir ya da iki değer).</summary>
            public StatModifier[][] Features;

            public string Id => IdPrefix + Subclass.ToLowerInvariant() + "_" + Slot.ToString().ToLowerInvariant();
            public string Name => Core.Localization.Loc.Get("equipment." + Id + ".name");
        }

        private static StatModifier A(PlayerStat stat, float value) => StatModifier.Add(stat, value);
        private static StatModifier M(PlayerStat stat, float value) => StatModifier.Multiply(stat, value);
        private static StatModifier[] F(params StatModifier[] values) => values;

        public static readonly Piece[] Pieces =
        {
            // Dövüşçü (saldırı)
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Weapon, TemplateId = "knight_sword",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.BloodDrop, PerLevel = A(PlayerStat.AttackDamage, 0.4f),
                Features = new[] { F(A(PlayerStat.BleedSeconds, 2f), A(PlayerStat.BleedDamage, 1f)), F(A(PlayerStat.CritChance, 0.05f)),
                    F(A(PlayerStat.RhythmMaxStacks, 3f), A(PlayerStat.RhythmDamagePerStack, 0.03f)), F(M(PlayerStat.AttackSpeed, 1.1f)),
                    F(A(PlayerStat.BleedLifesteal, 0.1f)) } },
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Shield, TemplateId = "knight_shield",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.SoulEssence, PerLevel = A(PlayerStat.CritChance, 0.005f),
                Features = new[] { F(A(PlayerStat.BlockReflectDamage, 5f)), F(A(PlayerStat.CounterMultiplier, 0.25f)),
                    F(A(PlayerStat.KillShieldSeconds, 2f), A(PlayerStat.KillShieldReduction, 0.3f)), F(A(PlayerStat.PerfectBlockDamage, 10f)),
                    F(A(PlayerStat.CounterExecute, 0.1f)) } },
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Armor, TemplateId = "knight_armor",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.MetalScrap, PerLevel = A(PlayerStat.MaxHealth, 2f),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.05f)), F(A(PlayerStat.PhysicalResistance, 0.05f)),
                    F(A(PlayerStat.BloodResistance, 0.2f)), F(M(PlayerStat.DodgeCooldown, 0.9f)), F(A(PlayerStat.MaxHealth, 20f)) } },
            // Sentinel (savunma)
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Weapon, TemplateId = "dwarven_sword",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.Obsidian, PerLevel = A(PlayerStat.AttackDamage, 0.25f),
                Features = new[] { F(A(PlayerStat.Knockback, 2f)), F(A(PlayerStat.WallSlamDamage, 8f)),
                    F(A(PlayerStat.CounterKillSeconds, 3f), A(PlayerStat.CounterKillAttackSpeed, 0.2f)), F(A(PlayerStat.CounterMultiplier, 0.3f)),
                    F(A(PlayerStat.CounterExecute, 0.15f)) } },
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Shield, TemplateId = "dwarven_shield",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.BoneDust, PerLevel = A(PlayerStat.BlockReduction, 0.006f),
                Features = new[] { F(A(PlayerStat.BlockArc, 20f)), F(A(PlayerStat.PerfectBlockStunSeconds, 0.5f)),
                    F(A(PlayerStat.GritGainBonus, 0.2f)), F(A(PlayerStat.BlockReflectMaxHealth, 0.02f)), F(A(PlayerStat.GritCapBonus, 25f)) } },
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Armor, TemplateId = "plate_armor",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.CrystalShard, PerLevel = A(PlayerStat.Armor, 2f),
                Features = new[] { F(A(PlayerStat.MaxHealth, 15f)), F(A(PlayerStat.PhysicalResistance, 0.05f)),
                    F(A(PlayerStat.BlockMoveMultiplier, 0.2f)), F(A(PlayerStat.PerfectBlockDodgeReset, 1f)), F(A(PlayerStat.Armor, 20f)) } },
            // Elementçi
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Weapon, TemplateId = "magma_staff",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.FireDust, PerLevel = A(PlayerStat.AttackDamage, 0.12f),
                Features = new[] { F(A(PlayerStat.BurnStacks, 1f)), F(A(PlayerStat.DerivedDamageBonus, 0.15f)), F(A(PlayerStat.BurnSpread, 1f)),
                    F(A(PlayerStat.BarCapacity, 1f)), F(A(PlayerStat.TripleDamageBonus, 0.25f)) } },
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Shield, TemplateId = "magma_focus",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.SwampEssence, PerLevel = M(PlayerStat.AttackSpeed, 1.006f),
                Features = new[] { F(A(PlayerStat.PoisonMarkSeconds, 2f)), F(A(PlayerStat.PoisonVulnerability, 0.1f)),
                    F(A(PlayerStat.ChainBonusJumps, 1f)), F(A(PlayerStat.FullBarDamage, 0.15f)), F(A(PlayerStat.BurnBlast, 1f)) } },
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Armor, TemplateId = "gambeson",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.SoulEssence, PerLevel = A(PlayerStat.MaxHealth, 1.5f),
                Features = new[] { F(A(PlayerStat.FireResistance, 0.15f)), F(A(PlayerStat.WaterResistance, 0.15f)),
                    F(A(PlayerStat.LightningResistance, 0.15f)), F(A(PlayerStat.EarthResistance, 0.15f)), F(A(PlayerStat.MaxHealth, 20f)) } },
            // Rünbilimci
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Weapon, TemplateId = "storm_staff",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.StormEssence, PerLevel = A(PlayerStat.AttackDamage, 0.1f),
                Features = new[] { F(A(PlayerStat.ForkCount, 1f)), F(A(PlayerStat.BounceCount, 1f)),
                    F(A(PlayerStat.OrbitOrbs, 1f), A(PlayerStat.OrbitSeconds, 4f)), F(A(PlayerStat.MirrorSeconds, 1f)), F(A(PlayerStat.BounceDamage, 0.2f)) } },
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Shield, TemplateId = "storm_focus",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.Obsidian, PerLevel = A(PlayerStat.CritChance, 0.005f),
                Features = new[] { F(A(PlayerStat.BounceDamage, 0.15f)), F(A(PlayerStat.DelaySeconds, 1f), A(PlayerStat.DelayDamage, 0.3f)),
                    F(A(PlayerStat.MirrorGhosts, 1f)), F(A(PlayerStat.DelayLinkDamage, 0.2f)), F(A(PlayerStat.OrbitLaunch, 1f)) } },
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Armor, TemplateId = "studded_leather",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.BoneDust, PerLevel = A(PlayerStat.Armor, 1.5f),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.05f)), F(M(PlayerStat.DodgeCooldown, 0.9f)), F(A(PlayerStat.MaxHealth, 15f)),
                    F(A(PlayerStat.PhysicalResistance, 0.05f)), F(M(PlayerStat.DodgeCooldown, 0.85f)) } },
        };

        public static bool IsCrafted(EquipmentDefinition item) => item != null && item.id.StartsWith(IdPrefix);

        public static IEnumerable<Piece> PiecesOf(string subclass)
        {
            foreach (var piece in Pieces)
                if (piece.Subclass == subclass)
                    yield return piece;
        }

        /// <summary>Sınıfın iki alt sınıfı (savaşçı: Dövüşçü, Sentinel; büyücü: Elementçi, Rünbilimci).</summary>
        public static string[] SubclassesOf(string classId) =>
            classId == PlayerClasses.Mage ? new[] { "Elementalist", "Runesmith" } : new[] { "Fighter", "Sentinel" };

        // ---- Seviye, tier, maliyet ----

        public static int LevelOf(ProgressData data, Piece piece) => data != null ? data.CraftLevelOf(piece.Id) : 0;

        /// <summary>Seviyenin tieri (malzemesinin ve eşyanın rengi): 1-5 Beyaz ... 21-25 Turuncu.</summary>
        public static EquipmentTier TierOf(int level) =>
            (EquipmentTier)Mathf.Clamp((Mathf.Max(1, level) - 1) / FeatureEvery, 0, (int)EquipmentTier.Orange);

        public static int GoldFor(int level) => Mathf.RoundToInt(GoldBase * Mathf.Pow(GoldGrowth, level - 1));

        public readonly struct Need
        {
            public readonly CraftMaterial Material;
            /// <summary>En az bu tier (üstü de sayılır); mühür ve nişanda tier aranmaz (White).</summary>
            public readonly EquipmentTier MinTier;
            public readonly int Count;

            public Need(CraftMaterial material, EquipmentTier minTier, int count)
            {
                Material = material;
                MinTier = minTier;
                Count = count;
            }
        }

        /// <summary>Verilen seviyeye çıkmak (1 = üretmek) için gereken malzemeler.</summary>
        public static List<Need> MaterialsFor(Piece piece, int level)
        {
            var needs = new List<Need>();
            var tier = TierOf(level);
            var step = (level - 1) % FeatureEvery;
            needs.Add(new Need(piece.Primary, tier, 2 + step + (level == 1 ? 1 : 0)));
            if (level > FeatureEvery)
            {
                needs.Add(new Need(piece.Secondary, tier, 1 + step / 2));
                needs.Add(new Need(MaterialDrops.SealOf(piece.ClassId), EquipmentTier.White, 1));
            }
            if (level % FeatureEvery == 0)
            {
                var insignia = MaterialDrops.InsigniaOf(piece.Subclass);
                if (insignia.HasValue)
                    needs.Add(new Need(insignia.Value, EquipmentTier.White, 1));
            }
            return needs;
        }

        /// <summary>Malzemenin en az bu tierdeki toplamı.</summary>
        public static int Have(ProgressData data, CraftMaterial material, EquipmentTier minTier)
        {
            var key = CraftMaterials.Key(material);
            var total = 0;
            for (var t = (int)minTier; t <= (int)EquipmentTier.Orange; t++)
                total += data.MaterialCount(key, t);
            return total;
        }

        public static bool CanAfford(ProgressData data, Piece piece, int level)
        {
            if (data == null || level < 1 || level > MaxLevel || data.bank < GoldFor(level))
                return false;
            foreach (var need in MaterialsFor(piece, level))
                if (Have(data, need.Material, need.MinTier) < need.Count)
                    return false;
            return true;
        }

        /// <summary>Bir sonraki seviyeye yükseltir (yoksa üretir): altın ve malzeme düşer (en düşük uygun tierden). Kaydetmez.</summary>
        public static bool TryUpgrade(ProgressData data, Piece piece)
        {
            var next = LevelOf(data, piece) + 1;
            if (!CanAfford(data, piece, next))
                return false;
            data.bank -= GoldFor(next);
            foreach (var need in MaterialsFor(piece, next))
            {
                var key = CraftMaterials.Key(need.Material);
                var left = need.Count;
                for (var t = (int)need.MinTier; t <= (int)EquipmentTier.Orange && left > 0; t++)
                {
                    var take = Mathf.Min(left, data.MaterialCount(key, t));
                    if (take > 0)
                    {
                        data.RemoveMaterial(key, t, take);
                        left -= take;
                    }
                }
            }
            data.SetCraftLevel(piece.Id, next);
            return true;
        }

        // ---- Değerler ve oyundaki eşya ----

        /// <summary>Bu seviyede parçanın verdikleri: seviye × temel değer ve açılmış özellikler.</summary>
        public static List<StatModifier> ModifiersAt(Piece piece, int level)
        {
            var result = new List<StatModifier>();
            if (level <= 0)
                return result;
            var basic = piece.PerLevel;
            // Toplananlar seviyeyle çarpılır; çarpanlarda artış payı (1,006 → 1 + 0,006 × seviye).
            result.Add(basic.operation == StatOperation.Multiply
                ? new StatModifier(basic.stat, basic.operation, 1f + (basic.value - 1f) * level)
                : new StatModifier(basic.stat, basic.operation, basic.value * level));
            for (var i = 0; i < piece.Features.Length && (i + 1) * FeatureEvery <= level; i++)
                result.AddRange(piece.Features[i]);
            return result;
        }

        /// <summary>Oyunda takılacak eşya: şablonun görseli, bu seviyenin değerleri (şablonun değer ve etkileri yok).</summary>
        public static EquipmentDefinition CreateItem(Piece piece, int level)
        {
            var template = EquipmentIndex.Find(piece.TemplateId);
            if (template == null || level <= 0)
                return null;
            var item = Object.Instantiate(template);
            item.name = piece.Id;
            item.id = piece.Id;
            item.displayName = piece.Name;
            item.modifiers = ModifiersAt(piece, level);
            item.effects = new List<EquipmentEffectValue>();
            item.tiers = EquipmentDefinition.NewTiers();
            item.ability = EquipmentAbility.None;
            item.hasTiers = true;
            item.classId = piece.ClassId;
            ApplyArt(item, piece);
            return item;
        }

        /// <summary>Kendi görseli (Resources/Crafted; şablonun alt sınıf rengine boyanmışı): yoksa şablonunki kalır.</summary>
        public const string ArtFolder = "Crafted";
        private static readonly string[] ShieldViewNames = { "south", "south-west", "west", "north-west", "north" };

        private static void ApplyArt(EquipmentDefinition item, Piece piece)
        {
            var path = ArtFolder + "/" + piece.Id;
            switch (piece.Slot)
            {
                case EquipmentSlot.Weapon:
                    var weapon = Resources.Load<Sprite>(path);
                    if (weapon != null)
                        item.weaponSprite = weapon;
                    break;
                case EquipmentSlot.Shield:
                    var single = Resources.Load<Sprite>(path);
                    var views = new Sprite[EquipmentDefinition.ShieldViewCount];
                    for (var i = 0; i < views.Length; i++)
                        views[i] = single != null ? single : Resources.Load<Sprite>(path + "_" + ShieldViewNames[i]);
                    if (System.Array.TrueForAll(views, v => v != null))
                        item.shieldViews = views;
                    break;
                default:
                    var icon = Resources.Load<Sprite>(path);
                    if (icon != null)
                        item.armorIcon = icon;
                    break;
            }
        }

        /// <summary>Sınıfın seçili alt sınıf takımı (kayıtta; yoksa ilk alt sınıf).</summary>
        public static string ActiveKit(ProgressData data, string classId)
        {
            var stored = data?.KitOf(classId);
            var subclasses = SubclassesOf(classId);
            return !string.IsNullOrEmpty(stored) && System.Array.IndexOf(subclasses, stored) >= 0 ? stored : subclasses[0];
        }
    }
}
