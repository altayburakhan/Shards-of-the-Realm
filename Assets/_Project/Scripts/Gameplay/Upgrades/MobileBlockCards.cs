using System.Collections.Generic;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Telefonda Nöbetçi kartlarının otomatik kalkana ek etkisi (SHA-200, 2026-12-17 genişletildi). Telefonda blok
    /// otomatik (şansla kalkar, ara sıra kusursuz denk gelir); bloğa bağlı kartlar oyuncunun elinde olmayan bir şeye
    /// bağlı kalmasın diye her biri kalkanın kendisini besler. PC'de blok elle olduğu için kartın asset'ine yazılmaz:
    /// yalnız telefonda karta ek değer ve ek satır olarak gelir.
    /// - Sağlam Kalkan, Karşı Saldırı: blok şansı.
    /// - Kusursuz Blok: blokların kusursuz denk gelme şansı (temel %30; son kademede hep kusursuz).
    /// - Kaplumbağa Kalkanı: kalkan yandan gelenlere de kalkar (açı bonusu PlayerUpgrades'te BlockArc'tan hesaplanır).
    /// - Yansıtan Kalkan: öndeki mermiler zarsız hep karşılanır (PlayerUpgrades bileşenden okur).
    /// Kamp'ta Taş Beden her seviyede blok şansı verir.
    /// </summary>
    public static class MobileBlockCards
    {
        public const string SturdyShieldId = "sturdy_shield";
        public const string CounterAttackId = "counter_attack";
        public const string PerfectBlockId = "perfect_block";
        public const string TurtleId = "turtle";
        public const string ReflectShieldId = "reflect_shield";

        /// <summary>Sağlam Kalkan kademelerinin blok şansı eklemesi (1., 2., 3. kademe).</summary>
        public static readonly float[] SturdyShieldChance = { 0.1f, 0.15f, 0.2f };

        /// <summary>Karşı Saldırı kademelerinin blok şansı eklemesi: blok sıklaştıkça karşı vuruş da sıklaşır.</summary>
        public static readonly float[] CounterAttackChance = { 0.05f, 0.1f, 0.15f };

        /// <summary>Kusursuz Blok kademelerinin kusursuz denk gelme şansı eklemesi (temel %30: %60, %80, %100).</summary>
        public static readonly float[] PerfectBlockChance = { 0.3f, 0.5f, 0.7f };

        public const string StoneSkinId = "stone_skin";

        /// <summary>Kamp'ta Taş Beden'in seviye başına blok şansı eklemesi (5 seviyede +%20).</summary>
        public const float StoneSkinChancePerLevel = 0.04f;

        /// <summary>Kamp gelişiminin bu seviyedeki blok şansı eklemesi (telefonda değilse ya da Taş Beden değilse 0).</summary>
        public static float MetaChanceAt(MetaUpgradeDefinition upgrade, int level)
        {
            if (!Core.MobileTuning.Active || upgrade == null || upgrade.id != StoneSkinId || level < 1)
                return 0f;
            return StoneSkinChancePerLevel * System.Math.Min(level, upgrade.MaxLevel);
        }

        /// <summary>Kamp kartında telefonda görünen ek satır; shown gelişimin gösterilen değeri (seviye × seviye değeri).</summary>
        public static string MetaNote(MetaUpgradeDefinition upgrade, float shown)
        {
            if (upgrade == null || upgrade.valuePerLevel <= 0f)
                return string.Empty;
            var chance = MetaChanceAt(upgrade, UnityEngine.Mathf.RoundToInt(shown / upgrade.valuePerLevel));
            return chance > 0f
                ? Core.Localization.Loc.Format("stat.auto_block_chance", Core.Localization.Loc.Percent(chance))
                : string.Empty;
        }

        private static float At(float[] values, int level) => values[System.Math.Min(level, values.Length) - 1];

        /// <summary>Kartın level. alıştaki blok şansı eklemesi (telefonda değilse ya da kalkan kartı değilse 0).</summary>
        public static float ChanceAt(UpgradeDefinition upgrade, int level)
        {
            if (!Core.MobileTuning.Active || upgrade == null || level < 1)
                return 0f;
            return upgrade.id == SturdyShieldId ? At(SturdyShieldChance, level)
                : upgrade.id == CounterAttackId ? At(CounterAttackChance, level)
                : 0f;
        }

        /// <summary>Kartın level. alıştaki kusursuz blok şansı eklemesi (telefonda Kusursuz Blok değilse 0).</summary>
        public static float PerfectChanceAt(UpgradeDefinition upgrade, int level)
        {
            if (!Core.MobileTuning.Active || upgrade == null || level < 1 || upgrade.id != PerfectBlockId)
                return 0f;
            return At(PerfectBlockChance, level);
        }

        /// <summary>Kartın değerleri, telefonda blok ve kusursuz blok şansı eklenmiş.</summary>
        public static IReadOnlyList<StatModifier> ModifiersAt(UpgradeDefinition upgrade, int level)
        {
            var modifiers = upgrade.ModifiersAt(level);
            var chance = ChanceAt(upgrade, level);
            var perfect = PerfectChanceAt(upgrade, level);
            if (chance <= 0f && perfect <= 0f)
                return modifiers;
            var result = new List<StatModifier>(modifiers);
            if (chance > 0f)
                result.Add(StatModifier.Add(PlayerStat.AutoBlockChance, chance));
            if (perfect > 0f)
                result.Add(StatModifier.Add(PlayerStat.PerfectBlockChance, perfect));
            return result;
        }

        /// <summary>Kartta telefonda görünen ek satır ("Blok şansı +%10", "Kalkan yandan gelenlere de kalkar"); yoksa boş.</summary>
        public static string Note(UpgradeDefinition upgrade, int level)
        {
            if (!Core.MobileTuning.Active || upgrade == null || level < 1)
                return string.Empty;
            var chance = ChanceAt(upgrade, level);
            if (chance > 0f)
                return Core.Localization.Loc.Format("stat.auto_block_chance", Core.Localization.Loc.Percent(chance));
            var perfect = PerfectChanceAt(upgrade, level);
            if (perfect > 0f)
                return Core.Localization.Loc.Format("stat.auto_perfect_chance", Core.Localization.Loc.Percent(perfect));
            if (upgrade.id == TurtleId)
                return Core.Localization.Loc.Get("mobile.card.turtle_guard");
            if (upgrade.id == ReflectShieldId)
                return Core.Localization.Loc.Get("mobile.card.reflect_guard");
            return string.Empty;
        }
    }
}
