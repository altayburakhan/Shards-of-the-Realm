using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Sandık ganimetlerini seçer. Bölümün harita seed'inden türetilen kendi akışını ("loot") kullanır:
    /// aynı bölümdeki sandıklar her zaman aynı ganimeti verir; yerleşim değişse bile akışlar karışmaz.
    /// </summary>
    public static class LootRoller
    {
        public static readonly ulong LootStream = SeedHash.FromString("loot");

        /// <summary>count adet sandık için parşömen seçer (plan sırasıyla). Havuz boşsa her biri null.</summary>
        public static List<ScrollDefinition> RollScrolls(int count, IReadOnlyList<ScrollDefinition> pool, ulong mapSeed)
        {
            var valid = new List<ScrollDefinition>();
            if (pool != null)
            {
                foreach (var scroll in pool)
                {
                    if (scroll != null)
                        valid.Add(scroll);
                }
            }

            var random = new SeededRandom(SeedHash.Combine(mapSeed, LootStream));
            var result = new List<ScrollDefinition>(count);
            for (var i = 0; i < count; i++)
                result.Add(valid.Count > 0 ? random.Pick(valid) : null);
            return result;
        }
    }
}
