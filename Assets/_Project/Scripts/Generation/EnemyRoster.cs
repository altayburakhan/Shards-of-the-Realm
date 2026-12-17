using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Bölüme göre düşman havuzu ve sayısı (Unity'den bağımsız).
    ///
    /// Sayı: düşman yoğunluğu her bölümde DensityGrowthPerRoom kadar artar:
    ///     çarpan = 1 + artış × (bölüm - 1)        (1. bölüm ×1, 12. bölüm ×2.32; SHA-268: bölge 12 bölüm)
    ///
    /// Havuz: bir tür, kendi ilk bölümünden (firstRoom) itibaren çıkar. Açılmış k tür, açılış sırasına göre dizilir;
    /// en eski türün ağırlığı k, sonraki k-1, ... en son açılan 1:
    ///     ağırlık(i) = k - i          (i = 0 en eski)
    ///     olasılık(i) = ağırlık(i) / (k(k+1)/2)
    /// Ör. 4 tür açıkken %40, %30, %20, %10: en az en son açılan yaratık gelir, sonra bir önceki, ...
    /// </summary>
    public static class EnemyRoster
    {
        /// <summary>Her bölümde düşman yoğunluğuna eklenen pay (0.12 = bölüm başına %12; SHA-268: 0.07'den).</summary>
        public const float DensityGrowthPerRoom = 0.12f;

        /// <summary>Bölüm başına can ve hasar artışı (EnemyBalance'tan, Düşman Ayarları sayfasında düzenlenir).</summary>
        public static float HealthGrowthPerRoom => EnemyBalance.Current.healthGrowthPerRoom;
        public static float DamageGrowthPerRoom => EnemyBalance.Current.damageGrowthPerRoom;

        /// <summary>Can artışının ilk bölümlerdeki yavaş oranı ve sürdüğü son bölüm (SHA-237).</summary>
        public static float EarlyHealthGrowthPerRoom => EnemyBalance.Current.earlyHealthGrowthPerRoom;
        public static int EarlyGrowthRooms => EnemyBalance.Current.earlyGrowthRooms;

        /// <summary>
        /// Düşmanın bu bölümdeki can çarpanı: kendi ilk bölümünden sonraki her bölüm geçişi taban cana bir artış ekler.
        /// EarlyGrowthRooms'a (3) kadar olan geçişlerde EarlyHealthGrowthPerRoom (0.2), sonrakilerde HealthGrowthPerRoom (0.4)
        /// (SHA-237, SHA-268; goblin 2. bölümde ×1.2, 3. bölümde ×1.4, 4. bölümde ×1.8, 12. bölümde ×5).
        /// </summary>
        public static float HealthMultiplier(int firstRoom, int roomNumber)
        {
            var from = Mathf.Max(1, firstRoom);
            var early = Mathf.Max(0, Mathf.Min(roomNumber, EarlyGrowthRooms) - from);
            var late = RoomsSince(firstRoom, roomNumber) - early;
            return 1f + EarlyHealthGrowthPerRoom * early + HealthGrowthPerRoom * late;
        }

        /// <summary>Düşmanın bu bölümdeki hasar çarpanı: 1 + 0.08 × (bölüm - ilk bölüm) (goblin 12. bölümde ×1.88).</summary>
        public static float DamageMultiplier(int firstRoom, int roomNumber) =>
            1f + DamageGrowthPerRoom * RoomsSince(firstRoom, roomNumber);

        private static int RoomsSince(int firstRoom, int roomNumber) => Mathf.Max(0, roomNumber - Mathf.Max(1, firstRoom));

        /// <summary>Bölümün (1'den sayılır) düşman yoğunluğu çarpanı.</summary>
        public static float DensityMultiplier(int roomNumber) => 1f + DensityGrowthPerRoom * Mathf.Max(0, roomNumber - 1);

        /// <summary>
        /// Türlerin bu bölümdeki ağırlıkları (firstRooms ile aynı sırada; açılmamış tür 0). Açılış bölümü aynı olanlar
        /// listedeki sırayla dizilir. Hiçbir tür açılmamışsa en erken açılanlar eşit ağırlıkla çıkar.
        /// </summary>
        public static float[] Weights(IReadOnlyList<int> firstRooms, int roomNumber)
        {
            var weights = new float[firstRooms.Count];
            var unlocked = new List<int>();
            for (var i = 0; i < firstRooms.Count; i++)
            {
                if (firstRooms[i] <= roomNumber)
                    unlocked.Add(i);
            }

            if (unlocked.Count == 0)
            {
                var earliest = int.MaxValue;
                foreach (var room in firstRooms)
                    earliest = Mathf.Min(earliest, room);
                for (var i = 0; i < firstRooms.Count; i++)
                    weights[i] = firstRooms[i] == earliest ? 1f : 0f;
                return weights;
            }

            // Kararlı sıralama: açılış bölümü, eşitse listedeki sıra.
            unlocked.Sort((a, b) => firstRooms[a] != firstRooms[b] ? firstRooms[a].CompareTo(firstRooms[b]) : a.CompareTo(b));
            for (var rank = 0; rank < unlocked.Count; rank++)
                weights[unlocked[rank]] = unlocked.Count - rank;
            return weights;
        }

        /// <summary>Ağırlıklara göre bir sıra seçer; roll [0, 1). Ağırlıkların hepsi 0 ise 0 döner.</summary>
        public static int PickWeighted(IReadOnlyList<float> weights, float roll)
        {
            var total = 0f;
            foreach (var weight in weights)
                total += Mathf.Max(0f, weight);
            if (total <= 0f)
                return 0;

            var target = roll * total;
            var last = 0;
            for (var i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f)
                    continue;
                last = i;
                target -= weights[i];
                if (target < 0f)
                    return i;
            }
            return last;
        }
    }
}
