using System;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Harita üretiminin ayarları. Faz 5'te parşömenler bu değerleri değiştirecek.
    /// </summary>
    [Serializable]
    public class GenerationSettings
    {
        public const int MinWidth = 16;
        public const int MinHeight = 12;
        public const int MaxPathWidth = 3;
        public const float MaxWander = 0.8f;

        [Tooltip("Harita genişliği (hücre); büyük odalar birbirine binmeden sığsın")]
        public int width = 70;

        [Tooltip("Harita yüksekliği (hücre)")]
        public int height = 44;

        [Tooltip("Ana yolun kalınlığı (1-3 hücre)")]
        public int mainPathWidth = 3;

        [Tooltip("Ana yolun yukarı/aşağı sapma olasılığı. 0 = düz, 0.8 = çok kıvrımlı")]
        [Range(0f, MaxWander)]
        public float mainPathWander = 0.35f;

        [Header("Odalar")]
        [Tooltip("Ana yol boyunca açılan oda sayısı (odalar birbirine binmez)")]
        public int roomCount = 4;
        [Tooltip("Oda kenarı (hücre); kamera ~20x11 hücre görür")]
        public int roomMinSize = 9;
        public int roomMaxSize = 13;

        [Header("Yan dallar")]
        [Tooltip("Ana yoldan ayrılan çıkmaz koridor sayısı (ortalarından çıkan ikinci kollar hariç)")]
        public int branchCount = 3;
        public int branchMinLength = 6;
        public int branchMaxLength = 14;
        [Tooltip("Dalın ucunda küçük bir oda olma olasılığı")]
        [Range(0f, 1f)]
        public float branchRoomChance = 0.5f;

        [Header("Yerleşim (Faz 6'da kullanılacak)")]
        [Tooltip("Her 100 yürünebilir hücre başına düşman sayısı")]
        public float enemyDensity = 3.5f;
        [Tooltip("Düşman sürüsünün en az ve en çok kişisi: düşmanlar odalarda bu boyda gruplar hâlinde durur")]
        public int packMinSize = 3;
        public int packMaxSize = 5;
        [Tooltip("Sürülerin ortaları arasındaki en az mesafe (hücre); büyük odaya birden çok sürü sığar")]
        public int packSpacing = 6;
        [Tooltip("Düşmanların sürüye girmeyip koridorlarda tek başına duran payı (0.15 = %15)")]
        [Range(0f, 1f)]
        public float loneEnemyShare = 0.15f;
        [Tooltip("Her bölümde 1 sandık kesin; bu, 2. sandığın çıkma olasılığı (Hazine parşömeni, Altın parçalar artırır)")]
        [Range(0f, 1f)]
        public float chestChance = 0f;
        [Tooltip("Koridor hücresi başına tuzak olasılığı")]
        [Range(0f, 1f)]
        public float trapChance = 0.035f;
        [Tooltip("Çıkmaz uçta gizli geçit olasılığı")]
        [Range(0f, 1f)]
        public float secretChance = 0f;
        [Tooltip("Bir odada çukur olma olasılığı (odada 1-2 çukur)")]
        [Range(0f, 1f)]
        public float pitChance = 0.25f;

        public const float MaxEnemyDensity = 20f;
        public const int MaxPackSize = 8;
        public const int MaxRooms = 12;
        public const int MaxBranches = 12;
        public const int MinRoomSize = 3;

        /// <summary>Yolun kenara ne kadar yaklaşabileceği; kenar her zaman duvar kalır.</summary>
        public int EdgeMargin => 1 + mainPathWidth;

        /// <summary>Anlamsız değerleri düzeltir. Üretici her çalıştığında çağırır.</summary>
        public void Validate()
        {
            mainPathWidth = Mathf.Clamp(mainPathWidth, 1, MaxPathWidth);
            width = Mathf.Max(width, Mathf.Max(MinWidth, 4 * EdgeMargin));
            height = Mathf.Max(height, Mathf.Max(MinHeight, 4 * EdgeMargin));
            mainPathWander = Clamp(mainPathWander, 0f, MaxWander);

            roomCount = Mathf.Clamp(roomCount, 0, MaxRooms);
            var largestRoom = Mathf.Max(MinRoomSize, Mathf.Min(width, height) / 2);
            roomMinSize = Mathf.Clamp(roomMinSize, MinRoomSize, largestRoom);
            roomMaxSize = Mathf.Clamp(roomMaxSize, roomMinSize, largestRoom);

            branchCount = Mathf.Clamp(branchCount, 0, MaxBranches);
            branchMinLength = Mathf.Max(2, branchMinLength);
            branchMaxLength = Mathf.Max(branchMinLength, branchMaxLength);
            branchRoomChance = Clamp(branchRoomChance, 0f, 1f);

            enemyDensity = Clamp(enemyDensity, 0f, MaxEnemyDensity);
            packMinSize = Mathf.Clamp(packMinSize, 1, MaxPackSize);
            packMaxSize = Mathf.Clamp(packMaxSize, packMinSize, MaxPackSize);
            packSpacing = Mathf.Max(1, packSpacing);
            loneEnemyShare = Clamp(loneEnemyShare, 0f, 1f);
            chestChance = Clamp(chestChance, 0f, 1f);
            trapChance = Clamp(trapChance, 0f, 1f);
            secretChance = Clamp(secretChance, 0f, 1f);
            pitChance = Clamp(pitChance, 0f, 1f);
        }

        private static float Clamp(float value, float min, float max) =>
            float.IsNaN(value) ? min : Mathf.Clamp(value, min, max);

        public GenerationSettings Clone() => (GenerationSettings)MemberwiseClone();
    }
}
