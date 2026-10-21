using System.Collections.Generic;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Parşömen ganimetlerini seçer (yerdeki parşömenler ve düşman düşürmeleri). Bölümün harita seed'inden türetilen kendi akışını ("loot") kullanır:
    /// aynı bölüm her zaman aynı ganimeti verir; yerleşim değişse bile akışlar karışmaz.
    /// </summary>
    public static class LootRoller
    {
        public static readonly ulong LootStream = SeedHash.FromString("loot");
        public static readonly ulong DropStream = SeedHash.FromString("drop");
        public const float NormalDropChance = 0.06f;
        public const float EliteDropChance = 0.5f;

        /// <summary>
        /// Bölümün enemyIndex'inci düşmanı ölünce parşömen düşürür mü? Düşürürse hangisini (yoksa null).
        /// </summary>
        public static ScrollDefinition RollDrop(IReadOnlyList<ScrollDefinition> pool, ulong mapSeed, int enemyIndex, bool elite)
        {
            var random = new SeededRandom(SeedHash.Combine(mapSeed, DropStream, (ulong)enemyIndex));
            if (!random.Chance(elite ? EliteDropChance : NormalDropChance))
                return null;
            var rolled = RollScrolls(1, pool, SeedHash.Combine(mapSeed, DropStream, (ulong)enemyIndex));
            return rolled[0];
        }

        /// <summary>count adet parşömen seçer (plan sırasıyla). Havuz boşsa her biri null.</summary>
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
