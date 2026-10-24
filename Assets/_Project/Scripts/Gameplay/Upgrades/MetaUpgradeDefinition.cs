using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>Kalıcı gelişimin etkisi (değer seviye başına valuePerLevel kadar).</summary>
    public enum MetaEffect
    {
        /// <summary>Azami can (+).</summary>
        MaxHealth,
        /// <summary>Kılıç hasarı (+).</summary>
        AttackDamage,
        /// <summary>Toplanan altın (+oran; 0.1 = %10).</summary>
        GoldBonus,
        /// <summary>Yuvarlanma bekleme süresi (sn; negatif değer azaltır).</summary>
        DodgeCooldown,
        // Dallar (sonraki adımlar): sona eklenir, asset'lerde sıra (int) saklanıyor.
        DamageReduction,
        BossHeal,
        ThirdHitDamage,
        AttackThroughWalls,
        StartingScroll,
        ExtraChestOption,
        DodgeInvulnerability,
        DodgeDamage,
    }

    /// <summary>
    /// Kamp'ta altınla alınan kalıcı gelişim: seviyeleri, seviye fiyatları, etkisi ve ön koşulu (başka bir gelişimin belli
    /// bir seviyesi). Yetenek ağacında branch sütununda, tier sırasında durur (tier 0 = dalın temeli).
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Meta Upgrade", fileName = "MetaUpgrade")]
    public class MetaUpgradeDefinition : ScriptableObject
    {
        public string id = "meta";
        public string displayName = "Gelişim";
        [Tooltip("Kısa açıklama; {0} seviye başına değer (ör. \"+{0} azami can\").")]
        public string description = "";
        public MetaEffect effect;
        public float valuePerLevel = 1f;
        [Tooltip("Seviye fiyatları: ilk eleman 1. seviye. Seviye sayısı bu listenin uzunluğu.")]
        public List<int> costs = new List<int>();
        [Tooltip("Ağaçtaki sütun (0 Dayanıklılık, 1 Saldırı, 2 Hazine, 3 Takla).")]
        public int branch;
        [Tooltip("Ağaçtaki satır: 0 dalın temeli, 1 temelin üstü.")]
        public int tier;
        [Tooltip("Açılmak için gereken gelişim (boş: hep açık).")]
        public MetaUpgradeDefinition requires;
        public int requiresLevel = 3;
        public Sprite icon;

        public int MaxLevel => costs.Count;

        /// <summary>Seviye alındığında etki: valuePerLevel × seviye.</summary>
        public float ValueAt(int level) => valuePerLevel * Mathf.Clamp(level, 0, MaxLevel);

        /// <summary>Bir sonraki seviyenin fiyatı (son seviyedeyse -1).</summary>
        public int CostOfNext(int level) => level >= 0 && level < costs.Count ? costs[level] : -1;

        /// <summary>Etkinin oransal olup olmadığı (açıklamada yüzde olarak yazılır).</summary>
        public bool IsPercent => effect == MetaEffect.GoldBonus || effect == MetaEffect.DamageReduction ||
                                 effect == MetaEffect.BossHeal || effect == MetaEffect.ExtraChestOption;

        /// <summary>Açıklamada yazılan seviye başına değer: oranlar yüzde, süreler işaretsiz.</summary>
        public float ShownValue => IsPercent ? valuePerLevel * 100f : Mathf.Abs(valuePerLevel);

        public string Describe() => string.Format(description, FormatValue(ShownValue));

        public static string FormatValue(float value) =>
            Mathf.Approximately(value, Mathf.Round(value))
                ? Mathf.RoundToInt(value).ToString()
                : value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }
}
