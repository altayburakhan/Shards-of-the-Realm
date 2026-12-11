using System.Collections.Generic;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Telefonda kalkan kartlarının otomatik blok şansı (SHA-200). PC'de blok elle olduğu için kartın asset'ine
    /// yazılmaz: yalnız telefonda karta ek değer ve ek satır olarak gelir. Sağlam Kalkan her kademede, Kamp'ta Taş Beden
    /// her seviyede blok şansı verir.
    /// </summary>
    public static class MobileBlockCards
    {
        public const string SturdyShieldId = "sturdy_shield";

        /// <summary>Sağlam Kalkan kademelerinin blok şansı eklemesi (1., 2., 3. kademe).</summary>
        public static readonly float[] SturdyShieldChance = { 0.1f, 0.15f, 0.2f };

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

        /// <summary>Kartın level. alıştaki blok şansı eklemesi (telefonda değilse ya da kalkan kartı değilse 0).</summary>
        public static float ChanceAt(UpgradeDefinition upgrade, int level)
        {
            if (!Core.MobileTuning.Active || upgrade == null || upgrade.id != SturdyShieldId || level < 1)
                return 0f;
            return SturdyShieldChance[System.Math.Min(level, SturdyShieldChance.Length) - 1];
        }

        /// <summary>Kartın değerleri, telefonda blok şansı eklenmiş.</summary>
        public static IReadOnlyList<StatModifier> ModifiersAt(UpgradeDefinition upgrade, int level)
        {
            var modifiers = upgrade.ModifiersAt(level);
            var chance = ChanceAt(upgrade, level);
            if (chance <= 0f)
                return modifiers;
            var result = new List<StatModifier>(modifiers) { StatModifier.Add(PlayerStat.AutoBlockChance, chance) };
            return result;
        }

        /// <summary>Kartta telefonda görünen ek satır ("Blok şansı +%10"); yoksa boş.</summary>
        public static string Note(UpgradeDefinition upgrade, int level)
        {
            var chance = ChanceAt(upgrade, level);
            return chance > 0f
                ? Core.Localization.Loc.Format("stat.auto_block_chance", Core.Localization.Loc.Percent(chance))
                : string.Empty;
        }
    }
}
