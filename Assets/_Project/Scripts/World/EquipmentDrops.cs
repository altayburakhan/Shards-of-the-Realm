using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Equipment;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Düşmanların ekipman (silah, kalkan, zırh, ayakkabı, eldiven) düşürmesi. Bölümün harita seed'inden türeyen kendi akışını ("equip") kullanır:
    /// aynı bölümde aynı düşman hep aynı parçayı düşürür; parşömen düşürmeleriyle karışmaz.
    /// </summary>
    public static class EquipmentDrops
    {
        public static readonly ulong EquipStream = SeedHash.FromString("equip");
        public static readonly ulong BossStream = SeedHash.FromString("equip-boss");
        public const float NormalDropChance = 0.05f;
        /// <summary>Elit her zaman bir parça düşürür.</summary>
        public const float EliteDropChance = 1f;
        /// <summary>Boss'un düşürdüğü parça sayısı.</summary>
        public const int BossDropCount = 2;
        /// <summary>
        /// Efsane (tiersiz) eşyanın seçilme ağırlığı; diğerleri 1. Bölüm sınırı yok, yalnız nadir (SHA-80): savaşçı
        /// havuzunda bir düşüşte ~%1 yerine ~%0,3.
        /// </summary>
        public const float LegendaryWeight = 1f / 3f;

        /// <summary>Bölümün enemyIndex'inci düşmanı ölünce parça düşürür mü? Düşürürse hangisini (yoksa null).</summary>
        public static T Roll<T>(IReadOnlyList<T> pool, ulong mapSeed, int enemyIndex, bool elite) where T : class
        {
            var random = new SeededRandom(SeedHash.Combine(mapSeed, EquipStream, (ulong)enemyIndex));
            if (!random.Chance(elite ? EliteDropChance : NormalDropChance))
                return null;
            return Pick(pool, random);
        }

        /// <summary>Boss'un index'inci parçası (her zaman düşer; index 0 eski tek parçayla aynı).</summary>
        public static T RollBoss<T>(IReadOnlyList<T> pool, ulong seed, int index = 0) where T : class =>
            Pick(pool, new SeededRandom(index == 0 ? SeedHash.Combine(seed, BossStream) : SeedHash.Combine(seed, BossStream, (ulong)index)));

        private static T Pick<T>(IReadOnlyList<T> pool, SeededRandom random) where T : class
        {
            var valid = new List<T>();
            var weighted = false;
            if (pool != null)
            {
                foreach (var item in pool)
                {
                    if (item == null)
                        continue;
                    valid.Add(item);
                    weighted |= WeightOf(item) != 1f;
                }
            }
            if (valid.Count == 0)
                return null;
            // Efsane yoksa eski eşit seçim (aynı seed aynı parça).
            if (!weighted)
                return random.Pick(valid);

            var total = 0f;
            foreach (var item in valid)
                total += WeightOf(item);
            var roll = random.NextFloat() * total;
            foreach (var item in valid)
            {
                roll -= WeightOf(item);
                if (roll < 0f)
                    return item;
            }
            return valid[valid.Count - 1];
        }

        private static float WeightOf<T>(T item) =>
            item is EquipmentDefinition definition && !definition.hasTiers ? LegendaryWeight : 1f;
    }
}
