using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Sandıktan çıkan yükseltme teklifi: havuzdan oyuncunun alabileceği, birbirinden farklı (id) en fazla
    /// count yükseltme seçer. Aynı seed aynı teklifi verir.
    /// Bir yükseltme alındıkça tekrar çıkma ihtimali düşer: ağırlığı RepeatWeight^(alınma sayısı).
    /// Sınıfa özel yükseltmeler genel olanlardan seyrek çıkar (ClassWeight); tier'lı bir yükseltmenin son tier'ı
    /// (Tier 3, çok güçlü) ayrıca FinalTierWeight ile daha da seyrek.
    /// </summary>
    public static class UpgradeRoller
    {
        public const int DefaultOfferSize = 3;
        /// <summary>Şanslı Sandık (Kamp) ile sunulabilecek en çok seçenek.</summary>
        public const int MaxOfferSize = 4;
        /// <summary>Her alınışta çıkma ağırlığı bununla çarpılır (0.75 = her seferinde %25 daha az çıkar).</summary>
        public const float RepeatWeight = 0.75f;

        /// <summary>stacks kez alınmış yükseltmenin çıkma ağırlığı (hiç alınmamış = 1).</summary>
        /// <summary>Sınıfa özel yükseltmenin çıkma ağırlığı, genel yükseltmeye göre.</summary>
        public const float ClassWeight = 0.6f;
        /// <summary>Tier'lı yükseltmenin son tier'ı teklif edilirken ağırlık bununla da çarpılır.</summary>
        public const float FinalTierWeight = 0.5f;

        public static float Weight(int stacks) => (float)Math.Pow(RepeatWeight, Math.Max(0, stacks));

        /// <summary>Yükseltmenin teklif ağırlığı: tekrar azalması × sınıf çarpanı × (sıradaki son tier ise) son tier çarpanı.</summary>
        public static float Weight(UpgradeDefinition upgrade, int stacks)
        {
            var weight = Weight(stacks);
            if (upgrade.category == UpgradeCategory.Class)
                weight *= ClassWeight;
            if (upgrade.IsTiered && stacks == upgrade.tiers.Count - 1)
                weight *= FinalTierWeight;
            if (ElementPaths.Is(upgrade))
                weight *= ElementPaths.OfferWeight;
            return weight;
        }

        public static List<UpgradeDefinition> Roll(IReadOnlyList<UpgradeDefinition> pool, Func<UpgradeDefinition, bool> canTake,
            int count, ulong seed) => Roll(pool, canTake, null, count, seed);

        /// <summary>stacksOf: oyuncunun o yükseltmeyi kaç kez aldığı (null = hiç alınmamış sayılır).</summary>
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
            var weights = candidates.ConvertAll(u => Weight(u, stacksOf == null ? 0 : stacksOf(u)));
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
