using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Bir eşyanın kendi içindeki seviyesi: her silah/kalkan beş tierden biriyle düşer. Sıra kayıtlarda sayı olarak
    /// durur: değiştirilmez.
    /// </summary>
    public enum EquipmentTier
    {
        White,
        Green,
        Blue,
        Purple,
        Orange,
    }

    /// <summary>Bir tierin eşyaya kattıkları: temel değerlere ve temel etkilere eklenenler.</summary>
    [Serializable]
    public class EquipmentTierData
    {
        [Tooltip("Bu tierde eşyanın temel değerlerine eklenenler.")]
        public List<StatModifier> modifiers = new List<StatModifier>();
        [Tooltip("Bu tierde eşyanın temel etkilerine eklenenler (ör. kalkan vuruşu hasarı, takım bonusu).")]
        public List<EquipmentEffectValue> effects = new List<EquipmentEffectValue>();
    }

    /// <summary>Tierlerin adı ve rengi (yerdeki yazı, açıklama kutusu).</summary>
    public static class EquipmentTiers
    {
        public const int Count = 5;

        /// <summary>Tier adlarının tr.txt anahtarları.</summary>
        private static readonly string[] Names =
        {
            Core.Localization.Loc.Key("tier.white"), Core.Localization.Loc.Key("tier.green"), Core.Localization.Loc.Key("tier.blue"),
            Core.Localization.Loc.Key("tier.purple"), Core.Localization.Loc.Key("tier.orange"),
        };
        private static readonly Color[] Colors =
        {
            new Color(0.92f, 0.92f, 0.9f),
            new Color(0.38f, 0.88f, 0.38f),
            new Color(0.38f, 0.62f, 1f),
            new Color(0.74f, 0.45f, 1f),
            new Color(1f, 0.6f, 0.16f),
        };

        public static string NameOf(EquipmentTier tier) => Core.Localization.Loc.Get(Names[Index(tier)]);

        /// <summary>Tierin Roma rakamı (beyaz I ... turuncu V): renkler birbirine yakın, sıra ilk bakışta okunsun (SHA-78).</summary>
        public static string RomanOf(EquipmentTier tier) => Romans[Index(tier)];
        private static readonly string[] Romans = { "I", "II", "III", "IV", "V" };

        public static Color ColorOf(EquipmentTier tier) => Colors[Index(tier)];

        /// <summary>Efsane (tiersiz) eşyanın rengi: hiçbir tiere benzemeyen kızıl (beyazla karışmasın; SHA-60).</summary>
        public static readonly Color LegendaryColor = new Color(0.96f, 0.3f, 0.4f);

        /// <summary>Eşyanın rengi: efsaneyse efsane rengi, değilse tierinin rengi.</summary>
        public static Color ColorOf(EquipmentDefinition item, EquipmentTier tier) =>
            item != null && !item.hasTiers ? LegendaryColor : ColorOf(tier);

        /// <summary>Metni tier renginde yazar (zengin metin).</summary>
        public static string Colored(string text, EquipmentTier tier) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(ColorOf(tier))}>{text}</color>";

        private static int Index(EquipmentTier tier) => Mathf.Clamp((int)tier, 0, Count - 1);
    }
}
