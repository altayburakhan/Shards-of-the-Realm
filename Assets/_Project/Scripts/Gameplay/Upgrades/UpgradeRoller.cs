using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Sandıktan çıkan yükseltme teklifi: havuzdan oyuncunun alabileceği, birbirinden farklı (id) en fazla
    /// count yükseltme seçer. Aynı seed aynı teklifi verir.
    /// Bir yükseltme alındıkça tekrar çıkma ihtimali düşer: ağırlığı RepeatWeight^(alınma sayısı).
    /// </summary>
    public static class UpgradeRoller
    {
        public const int DefaultOfferSize = 3;
        /// <summary>Her alınışta çıkma ağırlığı bununla çarpılır (0.75 = her seferinde %25 daha az çıkar).</summary>
        public const float RepeatWeight = 0.75f;

        /// <summary>stacks kez alınmış yükseltmenin çıkma ağırlığı (hiç alınmamış = 1).</summary>
        public static float Weight(int stacks) => (float)Math.Pow(RepeatWeight, Math.Max(0, stacks));

        public static List<UpgradeDefinition> Roll(IReadOnlyList<UpgradeDefinition> pool, Func<UpgradeDefinition, bool> canTake,
            int count, ulong seed) => Roll(pool, canTake, null, count, seed);

        /// <summary>stacksOf: oyuncunun o yükseltmeyi kaç kez aldığı (null = hepsi eşit ihtimalle).</summary>
        public static List<UpgradeDefinition> Roll(IReadOnlyList<UpgradeDefinition> pool, Func<UpgradeDefinition, bool> canTake,
            Func<UpgradeDefinition, int> stacksOf, int count, ulong seed)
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

            // Ağırlıklı, tekrarsız seçim: her slot için kalanlar arasından ağırlığa orantılı biri.
            var random = new SeededRandom(seed);
            var weights = candidates.ConvertAll(u => stacksOf == null ? 1f : Weight(stacksOf(u)));
            var result = new List<UpgradeDefinition>();
            while (result.Count < count && candidates.Count > 0)
            {
                var total = 0f;
                foreach (var w in weights)
                    total += w;
                var pick = random.NextFloat() * total;
                var index = candidates.Count - 1;
                for (var i = 0; i < weights.Count; i++)
                {
                    pick -= weights[i];
                    if (pick < 0f)
                    {
                        index = i;
                        break;
                    }
                }
                result.Add(candidates[index]);
                candidates.RemoveAt(index);
                weights.RemoveAt(index);
            }
            return result;
        }
    }
}
