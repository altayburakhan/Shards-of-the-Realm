using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;

namespace ShardsOfTheRealm.World
{
    /// <summary>Kalıcı gelişim satın alma kuralları: ön koşul, azami seviye, fiyat, kasa ve ücretli sıfırlama.</summary>
    public static class MetaShop
    {
        public static int LevelOf(MetaUpgradeDefinition upgrade, ProgressData data) =>
            upgrade != null && data != null ? data.LevelOf(upgrade.id) : 0;

        /// <summary>Ön koşulu sağlanmış mı (ön koşulsuz gelişim hep açık).</summary>
        public static bool IsUnlocked(MetaUpgradeDefinition upgrade, ProgressData data) =>
            upgrade != null && (upgrade.requires == null || LevelOf(upgrade.requires, data) >= upgrade.requiresLevel) &&
            (upgrade.requiresAlso == null || LevelOf(upgrade.requiresAlso, data) >= upgrade.requiresAlsoLevel);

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

        /// <summary>Sıfırlamanın ücreti: önce kasadan ödenir (kasada yoksa sıfırlanamaz).</summary>
        public const int ResetCost = 300;
        /// <summary>Sıfırlanınca harcanan altının bu kadarı geri döner (yarısı, aşağı yuvarlanır).</summary>
        public const float RefundShare = 0.5f;

        /// <summary>Bu gelişime şimdiye kadar harcanan altın (alınan seviyelerin fiyatları).</summary>
        public static int SpentOn(MetaUpgradeDefinition upgrade, ProgressData data)
        {
            var spent = 0;
            var level = LevelOf(upgrade, data);
            for (var i = 0; i < level; i++)
                spent += System.Math.Max(0, upgrade.CostOfNext(i));
            return spent;
        }

        /// <summary>Ağaçtaki gelişimlere harcanan toplam altın.</summary>
        public static int Spent(IEnumerable<MetaUpgradeDefinition> upgrades, ProgressData data)
        {
            var total = 0;
            if (upgrades == null || data == null)
                return 0;
            foreach (var upgrade in upgrades)
            {
                if (upgrade != null)
                    total += SpentOn(upgrade, data);
            }
            return total;
        }

        /// <summary>Sıfırlanınca geri dönen altın: harcananın yarısı (aşağı yuvarlanır).</summary>
        public static int Refund(IEnumerable<MetaUpgradeDefinition> upgrades, ProgressData data) =>
            (int)(Spent(upgrades, data) * RefundShare);

        /// <summary>Sıfırlanacak bir gelişim var ve kasada ücret (300) var mı?</summary>
        public static bool CanReset(IEnumerable<MetaUpgradeDefinition> upgrades, ProgressData data) =>
            data != null && data.bank >= ResetCost && Spent(upgrades, data) > 0;

        /// <summary>
        /// Ağaçtaki bütün gelişimleri sıfırlar: önce ResetCost kasadan ödenir, sonra harcanan altının yarısı kasaya döner.
        /// Olduysa true; kaydetmek çağıranın işi.
        /// </summary>
        public static bool Reset(IEnumerable<MetaUpgradeDefinition> upgrades, ProgressData data)
        {
            if (!CanReset(upgrades, data))
                return false;
            var refund = Refund(upgrades, data);
            data.bank -= ResetCost;
            data.bank += refund;
            foreach (var upgrade in upgrades)
            {
                if (upgrade != null)
                    data.SetLevel(upgrade.id, 0);
            }
            return true;
        }
    }
}
