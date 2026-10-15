using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Sandıktan çıkan yükseltme teklifi: havuzdan oyuncunun alabileceği, birbirinden farklı (id) en fazla
    /// count yükseltme seçer. Aynı seed aynı teklifi verir.
    /// </summary>
    public static class UpgradeRoller
    {
        public const int DefaultOfferSize = 3;

        public static List<UpgradeDefinition> Roll(IReadOnlyList<UpgradeDefinition> pool, Func<UpgradeDefinition, bool> canTake,
            int count, ulong seed)
        {
            var candidates = new List<UpgradeDefinition>();
            var seen = new HashSet<string>();
            if (pool != null)
            {
                foreach (var upgrade in pool)
                {
                    if (upgrade == null || !seen.Add(upgrade.id))
                        continue;
                    if (canTake == null || canTake(upgrade))
                        candidates.Add(upgrade);
                }
            }

            new SeededRandom(seed).Shuffle(candidates);
            if (candidates.Count > count)
                candidates.RemoveRange(count, candidates.Count - count);
            return candidates;
        }
    }
}
