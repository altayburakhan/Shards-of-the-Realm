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

        [Tooltip("Harita genişliği (hücre)")]
        public int width = 48;

        [Tooltip("Harita yüksekliği (hücre)")]
        public int height = 32;

        [Tooltip("Ana yolun kalınlığı (1-3 hücre)")]
        public int mainPathWidth = 2;

        [Tooltip("Ana yolun yukarı/aşağı sapma olasılığı. 0 = düz, 0.8 = çok kıvrımlı")]
        [Range(0f, MaxWander)]
        public float mainPathWander = 0.35f;

        /// <summary>Yolun kenara ne kadar yaklaşabileceği; kenar her zaman duvar kalır.</summary>
        public int EdgeMargin => 1 + mainPathWidth;

        /// <summary>Anlamsız değerleri düzeltir. Üretici her çalıştığında çağırır.</summary>
        public void Validate()
        {
            mainPathWidth = Mathf.Clamp(mainPathWidth, 1, MaxPathWidth);
            width = Mathf.Max(width, Mathf.Max(MinWidth, 4 * EdgeMargin));
            height = Mathf.Max(height, Mathf.Max(MinHeight, 4 * EdgeMargin));
            mainPathWander = float.IsNaN(mainPathWander) ? 0f : Mathf.Clamp(mainPathWander, 0f, MaxWander);
        }

        public GenerationSettings Clone() => (GenerationSettings)MemberwiseClone();
    }
}
