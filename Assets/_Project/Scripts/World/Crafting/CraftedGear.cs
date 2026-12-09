using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Alt sınıf ekipmanı (crafting 4. adım SHA-98, aşamalı sistem SHA-104): her alt sınıfın kendi silahı, kalkanı / odağı
    /// ve zırhı / cübbesi. Kampta üretilir ve yükseltilir; seçilen alt sınıfın üretilmiş parçaları koşuya başlangıç takımı
    /// olarak gelir (üretilmemiş yuvada Tahta kalır).
    /// İlerleme: her tier 40 seviye (Beyaz → Turuncu, toplam 200; kayıtta tek sayı 1..200). Aşamalı güçlendirme: tierin
    /// 1. seviyesinden yuvanın ana değeri artar (silah hasar, kalkan / odak can, zırh zırh, ayakkabı hız, eldiven saldırı
    /// hızı; SHA-182: 120. seviyede yerden düşen Turuncu eşyaya denk, 200'de iki katı). Her 20 seviyede bir yenilik
    /// (SHA-183): alt sınıfın diğer değerleri her tierin 20. seviyesinde (ilerleme 20, 60, 100, 140) birer birer açılır,
    /// özellikler tier atlatmada; açılan değer açıldığı seviyeden 200'e dek birikerek büyür,
    /// tier yükseldikçe seviye başına değer büyür (TierScale). 40. seviyeden sonraki adım tier atlatmadır: ayrı bedel
    /// (hedef tier renginde Kristal Kırığı, nişan, mühür), bir özellik açılır, seviye 1'e döner, önceki tierin gücü kalır.
    /// 5. özellik Turuncu 40'ta. Ana malzeme savaşçıda çoğunlukla Metal Hurdası, büyücüde Gizem Kristali (SHA-101).
    /// </summary>
    public static class CraftedGear
    {
        public const int LevelsPerTier = 40;
        public const int TierCount = 5;
        public const int MaxProgress = LevelsPerTier * TierCount;
        /// <summary>Tierin seviye başına değer çarpanı (Beyaz 1 ... Turuncu 2); toplamı TierScaleSum.</summary>
        public static readonly float[] TierScale = { 1f, 1.25f, 1.5f, 1.75f, 2f };
        public const float TierScaleSum = 7.5f;
        /// <summary>Seviye altını: GoldBase × TierGold[tier] × (1 + GoldPerLevel × (seviye-1)).</summary>
        public const float GoldBase = 5f;
        public const float GoldPerLevel = 0.025f;
        public static readonly float[] TierGold = { 1f, 1.5f, 2.25f, 3.4f, 5f };
        /// <summary>Tier atlatma: altın (hedef tiere göre) ve hedef tierde Kristal Kırığı, nişan, mühür, ana malzeme.</summary>
        public static readonly int[] AscendGold = { 0, 100, 200, 350, 550 };
        public const int AscendCrystals = 3;
        public const int AscendInsignias = 3;
        public const int AscendSeals = 3;
        public const int AscendPrimary = 2;
        public const int CraftPrimary = 3;
        public const int SecondaryFrom = 11;
        public const int SecondaryEvery = 4;
        public const int SealEvery = 10;
        public const string IdPrefix = "crafted_";

        /// <summary>Aşama: From. ilerlemeden (1..200) itibaren her seviye Stat artar; Total Turuncu 40'taki toplamı.</summary>
        public readonly struct Stage
        {
            public readonly int From;
            public readonly PlayerStat Stat;
            public readonly StatOperation Operation;
            /// <summary>Toplananlarda değer, çarpanlarda artış payı (0,1 = %10; eksi azaltır).</summary>
            public readonly float Total;

            public Stage(int from, PlayerStat stat, StatOperation operation, float total)
            {
                From = from;
                Stat = stat;
                Operation = operation;
                Total = total;
            }

            /// <summary>
            /// İlerlemedeki toplam artış (çarpanda pay): From'dan bu ilerlemeye dek seviyelerin ağırlığı (seviyenin tierinin
            /// TierScale'i) / From'dan 200'e dek ağırlık. Tier yükseldikçe seviye başına artış büyür.
            /// </summary>
            public float AmountAt(int progress)
            {
                if (progress < From)
                    return 0f;
                return Total * Weight(From, Mathf.Min(progress, MaxProgress)) / Weight(From, MaxProgress);
            }

            public StatModifier ToModifier(float amount) => Operation == StatOperation.Multiply
                ? new StatModifier(Stat, Operation, 1f + amount)
                : new StatModifier(Stat, Operation, amount);
        }

        public sealed class Piece
        {
            public string Subclass;
            public string ClassId;
            public EquipmentSlot Slot;
            public string TemplateId;
            public CraftMaterial Primary;
            public CraftMaterial Secondary;
            /// <summary>Aşamalar (From sırasıyla).</summary>
            public Stage[] Stages;
            /// <summary>Tier atlamalarında (Yeşil, Mavi, Mor, Turuncu) ve Turuncu 40'ta açılan özellikler.</summary>
            public StatModifier[][] Features;

            public string Id => IdPrefix + Subclass.ToLowerInvariant() + "_" + Slot.ToString().ToLowerInvariant();
            public string Name => Core.Localization.Loc.Get("equipment." + Id + ".name");
        }

        private static Stage SA(int from, PlayerStat stat, float total) => new Stage(from, stat, StatOperation.Add, total);
        private static Stage SM(int from, PlayerStat stat, float total) => new Stage(from, stat, StatOperation.Multiply, total);
        private static Stage[] St(params Stage[] stages) => stages;
        private static StatModifier A(PlayerStat stat, float value) => StatModifier.Add(stat, value);
        private static StatModifier M(PlayerStat stat, float value) => StatModifier.Multiply(stat, value);
        private static StatModifier[] F(params StatModifier[] values) => values;

        public static readonly Piece[] Pieces =
        {
            // Dövüşçü (saldırı)
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Weapon, TemplateId = "knight_sword",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.BloodDrop, Stages = St(SA(1, PlayerStat.AttackDamage, 56f), SM(20, PlayerStat.AttackSpeed, 0.1f), SA(60, PlayerStat.CritChance, 0.04f), SA(100, PlayerStat.BleedDamage, 2f)),
                Features = new[] { F(A(PlayerStat.BleedSeconds, 2f), A(PlayerStat.BleedDamage, 1f)), F(A(PlayerStat.CritChance, 0.05f)),
                    F(A(PlayerStat.RhythmMaxStacks, 3f), A(PlayerStat.RhythmDamagePerStack, 0.03f)), F(M(PlayerStat.AttackSpeed, 1.1f)),
                    F(A(PlayerStat.BleedLifesteal, 0.1f)) } },
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Shield, TemplateId = "knight_shield",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.SoulEssence, Stages = St(SA(1, PlayerStat.MaxHealth, 152f), SA(20, PlayerStat.CritChance, 0.06f), SA(60, PlayerStat.BlockReduction, 0.06f), SA(100, PlayerStat.CounterMultiplier, 0.15f), SA(140, PlayerStat.BlockReflectDamage, 4f)),
                Features = new[] { F(A(PlayerStat.BlockReflectDamage, 5f)), F(A(PlayerStat.CounterMultiplier, 0.25f)),
                    F(A(PlayerStat.KillShieldSeconds, 2f), A(PlayerStat.KillShieldReduction, 0.3f)), F(A(PlayerStat.PerfectBlockDamage, 10f)),
                    F(A(PlayerStat.CounterExecute, 0.1f)) } },
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Armor, TemplateId = "knight_armor",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.MetalScrap, Stages = St(SA(1, PlayerStat.Armor, 120f), SA(20, PlayerStat.MaxHealth, 30f), SM(60, PlayerStat.MoveSpeed, 0.04f), SM(100, PlayerStat.DodgeCooldown, -0.05f)),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.05f)), F(A(PlayerStat.PhysicalResistance, 0.05f)),
                    F(A(PlayerStat.BloodResistance, 0.2f)), F(M(PlayerStat.DodgeCooldown, 0.9f)), F(A(PlayerStat.MaxHealth, 20f)) } },
            // Sentinel (savunma)
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Weapon, TemplateId = "dwarven_sword",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.Obsidian, Stages = St(SA(1, PlayerStat.AttackDamage, 56f), SA(20, PlayerStat.Knockback, 1f), SM(60, PlayerStat.AttackSpeed, 0.06f), SA(100, PlayerStat.CounterMultiplier, 0.15f)),
                Features = new[] { F(A(PlayerStat.Knockback, 2f)), F(A(PlayerStat.WallSlamDamage, 8f)),
                    F(A(PlayerStat.CounterKillSeconds, 3f), A(PlayerStat.CounterKillAttackSpeed, 0.2f)), F(A(PlayerStat.CounterMultiplier, 0.3f)),
                    F(A(PlayerStat.CounterExecute, 0.15f)) } },
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Shield, TemplateId = "dwarven_shield",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.BoneDust, Stages = St(SA(1, PlayerStat.MaxHealth, 152f), SA(20, PlayerStat.BlockReduction, 0.08f), SA(60, PlayerStat.BlockArc, 10f), SA(100, PlayerStat.GritGainBonus, 0.1f)),
                Features = new[] { F(A(PlayerStat.BlockArc, 20f)), F(A(PlayerStat.PerfectBlockStunSeconds, 0.5f)),
                    F(A(PlayerStat.GritGainBonus, 0.2f)), F(A(PlayerStat.BlockReflectMaxHealth, 0.02f)), F(A(PlayerStat.GritCapBonus, 25f)) } },
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Armor, TemplateId = "plate_armor",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.CrystalShard, Stages = St(SA(1, PlayerStat.Armor, 120f), SA(20, PlayerStat.MaxHealth, 20f), SA(60, PlayerStat.PhysicalResistance, 0.04f), SA(100, PlayerStat.BlockMoveMultiplier, 0.1f)),
                Features = new[] { F(A(PlayerStat.MaxHealth, 15f)), F(A(PlayerStat.PhysicalResistance, 0.05f)),
                    F(A(PlayerStat.BlockMoveMultiplier, 0.2f)), F(A(PlayerStat.PerfectBlockDodgeReset, 1f)), F(A(PlayerStat.Armor, 20f)) } },
            // Elementçi
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Weapon, TemplateId = "magma_staff",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.FireDust, Stages = St(SA(1, PlayerStat.AttackDamage, 12f), SM(20, PlayerStat.AttackSpeed, 0.08f), SA(60, PlayerStat.CritChance, 0.04f), SA(100, PlayerStat.DerivedDamageBonus, 0.08f)),
                Features = new[] { F(A(PlayerStat.BurnStacks, 1f)), F(A(PlayerStat.DerivedDamageBonus, 0.15f)), F(A(PlayerStat.BurnSpread, 1f)),
                    F(A(PlayerStat.BarCapacity, 1f)), F(A(PlayerStat.TripleDamageBonus, 0.25f)) } },
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Shield, TemplateId = "magma_focus",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.SwampEssence, Stages = St(SA(1, PlayerStat.MaxHealth, 60f), SM(20, PlayerStat.AttackSpeed, 0.08f), SA(60, PlayerStat.CritChance, 0.04f), SA(100, PlayerStat.FullBarDamage, 0.08f), SA(140, PlayerStat.PoisonVulnerability, 0.05f)),
                Features = new[] { F(A(PlayerStat.PoisonMarkSeconds, 2f)), F(A(PlayerStat.PoisonVulnerability, 0.1f)),
                    F(A(PlayerStat.ChainBonusJumps, 1f)), F(A(PlayerStat.FullBarDamage, 0.15f)), F(A(PlayerStat.BurnBlast, 1f)) } },
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Armor, TemplateId = "gambeson",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.SoulEssence, Stages = St(SA(1, PlayerStat.Armor, 110f), SA(20, PlayerStat.MaxHealth, 22f), SA(60, PlayerStat.FireResistance, 0.08f), SM(100, PlayerStat.MoveSpeed, 0.03f)),
                Features = new[] { F(A(PlayerStat.FireResistance, 0.15f)), F(A(PlayerStat.WaterResistance, 0.15f)),
                    F(A(PlayerStat.LightningResistance, 0.15f)), F(A(PlayerStat.EarthResistance, 0.15f)), F(A(PlayerStat.MaxHealth, 20f)) } },
            // Rünbilimci
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Weapon, TemplateId = "storm_staff",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.StormEssence, Stages = St(SA(1, PlayerStat.AttackDamage, 12f), SM(20, PlayerStat.AttackSpeed, 0.08f), SA(60, PlayerStat.CritChance, 0.04f), SA(100, PlayerStat.BounceDamage, 0.08f)),
                Features = new[] { F(A(PlayerStat.ForkCount, 1f)), F(A(PlayerStat.BounceCount, 1f)),
                    F(A(PlayerStat.OrbitOrbs, 1f), A(PlayerStat.OrbitSeconds, 4f)), F(A(PlayerStat.MirrorSeconds, 1f)), F(A(PlayerStat.BounceDamage, 0.2f)) } },
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Shield, TemplateId = "storm_focus",
                Primary = CraftMaterial.MysteryCrystal, Secondary = CraftMaterial.Obsidian, Stages = St(SA(1, PlayerStat.MaxHealth, 60f), SA(20, PlayerStat.CritChance, 0.06f), SM(60, PlayerStat.AttackSpeed, 0.05f), SA(100, PlayerStat.DelayDamage, 0.1f), SA(140, PlayerStat.BounceDamage, 0.08f)),
                Features = new[] { F(A(PlayerStat.BounceDamage, 0.15f)), F(A(PlayerStat.DelaySeconds, 1f), A(PlayerStat.DelayDamage, 0.3f)),
                    F(A(PlayerStat.MirrorGhosts, 1f)), F(A(PlayerStat.DelayLinkDamage, 0.2f)), F(A(PlayerStat.OrbitLaunch, 1f)) } },
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Armor, TemplateId = "studded_leather",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.BoneDust, Stages = St(SA(1, PlayerStat.Armor, 110f), SA(20, PlayerStat.MaxHealth, 12f), SM(60, PlayerStat.MoveSpeed, 0.03f), SM(100, PlayerStat.DodgeCooldown, -0.05f)),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.05f)), F(M(PlayerStat.DodgeCooldown, 0.9f)), F(A(PlayerStat.MaxHealth, 15f)),
                    F(A(PlayerStat.PhysicalResistance, 0.05f)), F(M(PlayerStat.DodgeCooldown, 0.85f)) } },

            // Ayakkabı ve eldiven (SHA-111): ayakkabı hareketi (hız, takla/ışınlanma), eldiven saldırıyı besler; her alt sınıf
            // kendi oyun tarzında. Ana malzeme ayakkabıda ve büyücü eldiveninde Deri ve Kumaş,
            // savaşçı eldiveninde Metal Hurdası (büyücünün kıt Gizem Kristali asa ve odağa kalır).
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Boots, TemplateId = "knight_boots",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.MetalScrap, Stages = St(SM(1, PlayerStat.MoveSpeed, 0.26f), SM(20, PlayerStat.DodgeCooldown, -0.08f), SA(60, PlayerStat.CritChance, 0.03f), SA(100, PlayerStat.RhythmAttackSpeedPerStack, 0.01f)),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.04f)), F(M(PlayerStat.DodgeCooldown, 0.9f)),
                    F(A(PlayerStat.CounterKillSeconds, 2f), A(PlayerStat.CounterKillMoveSpeed, 0.2f)), F(A(PlayerStat.CritChance, 0.04f)),
                    F(A(PlayerStat.RhythmMaxStacks, 2f)) } },
            new Piece { Subclass = "Fighter", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Gloves, TemplateId = "knight_gauntlets",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.BloodDrop, Stages = St(SM(1, PlayerStat.AttackSpeed, 0.26f), SA(20, PlayerStat.BleedDamage, 1.5f), SA(60, PlayerStat.CritChance, 0.03f), SA(100, PlayerStat.RhythmDamagePerStack, 0.02f)),
                Features = new[] { F(A(PlayerStat.BleedMaxStacks, 1f)), F(A(PlayerStat.CritChance, 0.04f)),
                    F(A(PlayerStat.RhythmAttackSpeedPerStack, 0.02f)), F(M(PlayerStat.AttackSpeed, 1.06f)), F(A(PlayerStat.BleedLifesteal, 0.05f)) } },
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Boots, TemplateId = "plate_boots",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.BoneDust, Stages = St(SM(1, PlayerStat.MoveSpeed, 0.26f), SA(20, PlayerStat.MaxHealth, 15f), SA(60, PlayerStat.Armor, 10f), SA(100, PlayerStat.BlockMoveMultiplier, 0.08f), SM(140, PlayerStat.DodgeCooldown, -0.05f)),
                Features = new[] { F(A(PlayerStat.Armor, 10f)), F(A(PlayerStat.BlockMoveMultiplier, 0.15f)),
                    F(A(PlayerStat.PhysicalResistance, 0.04f)), F(A(PlayerStat.GritCapBonus, 15f)), F(A(PlayerStat.MaxHealth, 20f)) } },
            new Piece { Subclass = "Sentinel", ClassId = PlayerClasses.Warrior, Slot = EquipmentSlot.Gloves, TemplateId = "plate_gauntlets",
                Primary = CraftMaterial.MetalScrap, Secondary = CraftMaterial.Obsidian, Stages = St(SM(1, PlayerStat.AttackSpeed, 0.26f), SA(20, PlayerStat.BlockReduction, 0.05f), SA(60, PlayerStat.CounterMultiplier, 0.12f), SA(100, PlayerStat.PerfectBlockDamage, 4f), SA(140, PlayerStat.GritGainBonus, 0.08f)),
                Features = new[] { F(A(PlayerStat.PerfectBlockStunSeconds, 0.3f)), F(A(PlayerStat.CounterMultiplier, 0.2f)),
                    F(A(PlayerStat.BlockReflectDamage, 4f)), F(A(PlayerStat.GritGainBonus, 0.15f)), F(A(PlayerStat.CounterExecute, 0.08f)) } },
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Boots, TemplateId = "linen_shoes",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.FireDust, Stages = St(SM(1, PlayerStat.MoveSpeed, 0.26f), SM(20, PlayerStat.DodgeCooldown, -0.08f), SA(60, PlayerStat.FireResistance, 0.08f), SA(100, PlayerStat.DerivedDamageBonus, 0.05f)),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.04f)), F(M(PlayerStat.DodgeCooldown, 0.9f)),
                    F(A(PlayerStat.WaterResistance, 0.12f)), F(A(PlayerStat.BurnStacks, 1f)), F(A(PlayerStat.MaxHealth, 15f)) } },
            new Piece { Subclass = "Elementalist", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Gloves, TemplateId = "linen_gloves",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.SwampEssence, Stages = St(SM(1, PlayerStat.AttackSpeed, 0.26f), SA(20, PlayerStat.DerivedDamageBonus, 0.06f), SA(60, PlayerStat.CritChance, 0.03f), SA(100, PlayerStat.TripleDamageBonus, 0.08f)),
                Features = new[] { F(A(PlayerStat.PoisonMarkSeconds, 1f)), F(A(PlayerStat.DerivedDamageBonus, 0.1f)), F(A(PlayerStat.BurnSpread, 1f)),
                    F(A(PlayerStat.FullBarDamage, 0.1f)), F(A(PlayerStat.TripleDamageBonus, 0.15f)) } },
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Boots, TemplateId = "studded_boots",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.StormEssence, Stages = St(SM(1, PlayerStat.MoveSpeed, 0.26f), SM(20, PlayerStat.DodgeCooldown, -0.08f), SA(60, PlayerStat.LightningResistance, 0.08f), SA(100, PlayerStat.MirrorSeconds, 0.5f)),
                Features = new[] { F(M(PlayerStat.MoveSpeed, 1.04f)), F(M(PlayerStat.DodgeCooldown, 0.9f)), F(A(PlayerStat.MirrorSeconds, 1f)),
                    F(A(PlayerStat.OrbitSeconds, 2f)), F(A(PlayerStat.PhysicalResistance, 0.05f)) } },
            new Piece { Subclass = "Runesmith", ClassId = PlayerClasses.Mage, Slot = EquipmentSlot.Gloves, TemplateId = "studded_gloves",
                Primary = CraftMaterial.LeatherCloth, Secondary = CraftMaterial.BoneDust, Stages = St(SM(1, PlayerStat.AttackSpeed, 0.26f), SA(20, PlayerStat.CritChance, 0.05f), SA(60, PlayerStat.BounceDamage, 0.06f), SA(100, PlayerStat.DelayDamage, 0.08f)),
                Features = new[] { F(A(PlayerStat.BounceCount, 1f)), F(A(PlayerStat.BounceDamage, 0.12f)), F(A(PlayerStat.ForkCount, 1f)),
                    F(A(PlayerStat.DelayLinkDamage, 0.15f)), F(A(PlayerStat.OrbitLaunch, 1f)) } },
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

        // ---- İlerleme, tier, maliyet ----

        /// <summary>Kayıttaki ilerleme (0 = üretilmedi, 1..200).</summary>
        public static int LevelOf(ProgressData data, Piece piece) =>
            data != null ? Mathf.Clamp(data.CraftLevelOf(piece.Id), 0, MaxProgress) : 0;

        public static int TierIndex(int progress) => Mathf.Clamp((Mathf.Max(1, progress) - 1) / LevelsPerTier, 0, TierCount - 1);

        /// <summary>İlerlemenin tieri (eşyanın ve malzemesinin rengi).</summary>
        public static EquipmentTier TierOf(int progress) => (EquipmentTier)TierIndex(progress);

        /// <summary>Tier içindeki seviye (1..40; üretilmemişse 0).</summary>
        public static int LevelInTier(int progress) => progress <= 0 ? 0 : (progress - 1) % LevelsPerTier + 1;

        /// <summary>from..to seviyelerinin (dahil) ağırlık toplamı: her seviye kendi tierinin TierScale'i.</summary>
        public static float Weight(int from, int to)
        {
            var total = 0f;
            for (var level = Mathf.Max(1, from); level <= to; level++)
                total += TierScale[TierIndex(level)];
            return total;
        }

        /// <summary>Bu ilerlemede yeni bir değer (aşama) açılıyor mu (ilk üretim sayılmaz)?</summary>
        public static bool OpensStage(Piece piece, int progress) =>
            progress > 1 && piece != null && System.Array.Exists(piece.Stages, s => s.From == progress);

        /// <summary>Bu ilerlemeye çıkmak tier atlatma mı (40'tan sonraki tierin 1. seviyesi)?</summary>
        public static bool IsAscension(int progress) => progress > 1 && LevelInTier(progress) == 1;

        /// <summary>Açık özellik sayısı: her tier atlaması bir, Turuncu 40 bir.</summary>
        public static int FeatureCount(int progress) =>
            progress <= 0 ? 0 : TierIndex(progress) + (progress >= MaxProgress ? 1 : 0);

        public static int GoldFor(int progress)
        {
            if (progress <= 0)
                return 0;
            var tier = TierIndex(progress);
            if (IsAscension(progress))
                return AscendGold[tier];
            return Mathf.RoundToInt(GoldBase * TierGold[tier] * (1f + GoldPerLevel * (LevelInTier(progress) - 1)));
        }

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

        /// <summary>
        /// Bu ilerlemeye çıkmak için gereken malzemeler. Üretme: ana malzeme 3. Seviye: tek seviyelerde 1 ana malzeme,
        /// 11. seviyeden her 4 seviyede 1 ikinci malzeme, her 10 seviyede 1 mühür (tierin renginde). Tier atlatma: hedef
        /// tier renginde Kristal Kırığı ve ana malzeme, nişan ve mühür.
        /// </summary>
        public static List<Need> MaterialsFor(Piece piece, int progress)
        {
            var needs = new List<Need>();
            if (progress <= 0)
                return needs;
            var tier = TierOf(progress);
            var level = LevelInTier(progress);
            var seal = MaterialDrops.SealOf(piece.ClassId);
            if (progress == 1)
            {
                needs.Add(new Need(piece.Primary, tier, CraftPrimary));
                return needs;
            }
            if (IsAscension(progress))
            {
                needs.Add(new Need(CraftMaterial.CrystalShard, tier, AscendCrystals));
                needs.Add(new Need(piece.Primary, tier, AscendPrimary));
                var insignia = MaterialDrops.InsigniaOf(piece.Subclass);
                if (insignia.HasValue)
                    needs.Add(new Need(insignia.Value, EquipmentTier.White, AscendInsignias));
                needs.Add(new Need(seal, EquipmentTier.White, AscendSeals));
                return needs;
            }
            if (level % 2 == 1)
                needs.Add(new Need(piece.Primary, tier, 1));
            if (level >= SecondaryFrom && level % SecondaryEvery == 0)
                needs.Add(new Need(piece.Secondary, tier, 1));
            if (level % SealEvery == 0)
                needs.Add(new Need(seal, EquipmentTier.White, 1));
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

        public static bool CanAfford(ProgressData data, Piece piece, int progress)
        {
            if (data == null || progress < 1 || progress > MaxProgress || data.bank < GoldFor(progress))
                return false;
            foreach (var need in MaterialsFor(piece, progress))
                if (Have(data, need.Material, need.MinTier) < need.Count)
                    return false;
            return true;
        }

        /// <summary>Bir sonraki adım (üret, yükselt ya da tier atlat): altın ve malzeme düşer (en düşük uygun tierden). Kaydetmez.</summary>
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
            Core.Analytics.Telemetry.Log(Core.Analytics.TelemetryEvents.ItemCrafted,
                ("class", piece.ClassId), ("subclass", piece.Subclass), ("piece", piece.Id), ("progress", next),
                ("tier", TierIndex(next)), ("ascension", IsAscension(next)), ("gold_spent", GoldFor(next)),
                ("bank_after", data.bank));
            return true;
        }

        // ---- Değerler ve oyundaki eşya ----

        /// <summary>Bu ilerlemede parçanın verdikleri: aşamaların birikmiş değerleri ve açılmış özellikler.</summary>
        public static List<StatModifier> ModifiersAt(Piece piece, int progress)
        {
            var result = new List<StatModifier>();
            if (progress <= 0)
                return result;
            foreach (var stage in piece.Stages)
            {
                var amount = stage.AmountAt(progress);
                if (!Mathf.Approximately(amount, 0f))
                    result.Add(stage.ToModifier(amount));
            }
            var features = FeatureCount(progress);
            for (var i = 0; i < piece.Features.Length && i < features; i++)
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
