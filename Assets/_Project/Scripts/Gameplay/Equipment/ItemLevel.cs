using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşya seviyesi: parça bulunduğu bölümün numarasını taşır. Tierin değer eklemeleri (ör. mavi Demir Kılıç'ın +12
    /// hasarı) seviyeye göre ölçeklenir: Ölçek(seviye) = Floor + (1 - Floor) × min(1, seviye / Full). 1. bölümde bulunan
    /// mavi kılıç bonusunun yaklaşık %62'sini (SHA-211: taban %40 yerine %60), Full. bölümde ve sonrasında bulunan hepsini verir. Eşyanın temel değerleri
    /// ve etkileri (şanslar, süreler, takım bonusları) ölçeklenmez. Seviyesi verilmeyen parça (başlangıç takımı,
    /// Sandbox) tam güçtedir. SHA-267: Full 16 → 8 (bölge 12 bölüm).
    /// </summary>
    public static class ItemLevel
    {
        /// <summary>Bu seviyede ve sonrasında tier eklemeleri tam güçte.</summary>
        public const int Full = 8;
        /// <summary>Seviye 0'daki ölçek (tier eklemesinin bu kadarı her zaman gelir).</summary>
        public const float Floor = 0.6f;
        /// <summary>Seviyesi belirtilmeyen parça.</summary>
        public const int Max = Full;

        /// <summary>Bu seviyedeki parçanın tier eklemelerinin çarpanı (0-1).</summary>
        public static float Scale(int level) =>
            Floor + (1f - Floor) * Mathf.Clamp01(level / (float)Full);

        /// <summary>Tier eklemesinin bu seviyedeki hali: toplananlar ve çarpanların değişimi ölçeklenir.</summary>
        public static StatModifier Apply(StatModifier modifier, int level)
        {
            var scale = Scale(level);
            if (scale >= 1f)
                return modifier;
            if (modifier.operation == StatOperation.Multiply)
            {
                modifier.value = 1f + (modifier.value - 1f) * scale;
                return modifier;
            }
            var scaled = modifier.value * scale;
            // Tam sayı değerler (hasar, can) tam sayı kalır; sıfırlanmaz.
            if (!StatModifier.IsFraction(modifier.stat) && Mathf.Approximately(modifier.value, Mathf.Round(modifier.value)))
                scaled = Mathf.Sign(modifier.value) * Mathf.Max(1f, Mathf.Round(Mathf.Abs(scaled)));
            modifier.value = scaled;
            return modifier;
        }
    }
}
