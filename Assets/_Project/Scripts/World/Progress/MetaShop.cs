using ShardsOfTheRealm.Gameplay.Upgrades;

namespace ShardsOfTheRealm.World
{
    /// <summary>Kalıcı gelişim satın alma kuralları: ön koşul, azami seviye, fiyat ve kasa.</summary>
    public static class MetaShop
    {
        public static int LevelOf(MetaUpgradeDefinition upgrade, ProgressData data) =>
            upgrade != null && data != null ? data.LevelOf(upgrade.id) : 0;

        /// <summary>Ön koşulu sağlanmış mı (ön koşulsuz gelişim hep açık).</summary>
        public static bool IsUnlocked(MetaUpgradeDefinition upgrade, ProgressData data) =>
            upgrade != null && (upgrade.requires == null || LevelOf(upgrade.requires, data) >= upgrade.requiresLevel);

        public static bool IsMaxed(MetaUpgradeDefinition upgrade, ProgressData data) =>
            upgrade != null && LevelOf(upgrade, data) >= upgrade.MaxLevel;

        /// <summary>Sıradaki seviyenin fiyatı (son seviyedeyse -1).</summary>
        public static int NextCost(MetaUpgradeDefinition upgrade, ProgressData data) =>
            upgrade != null ? upgrade.CostOfNext(LevelOf(upgrade, data)) : -1;

        public static bool CanBuy(MetaUpgradeDefinition upgrade, ProgressData data)
        {
            var cost = NextCost(upgrade, data);
            return data != null && IsUnlocked(upgrade, data) && cost >= 0 && data.bank >= cost;
        }

        /// <summary>Bir seviye satın alır (kasadan düşer). Alındıysa true; kaydetmek çağıranın işi.</summary>
        public static bool Buy(MetaUpgradeDefinition upgrade, ProgressData data)
        {
            if (!CanBuy(upgrade, data))
                return false;
            data.bank -= NextCost(upgrade, data);
            data.SetLevel(upgrade.id, LevelOf(upgrade, data) + 1);
            return true;
        }
    }
}
