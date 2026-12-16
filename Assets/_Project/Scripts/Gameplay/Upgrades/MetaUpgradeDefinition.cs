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
        // Kesişimler (üçüncü sıra): iki komşu gelişimin ortası.
        /// <summary>Bölüm başına bir kez ölümcül vuruşu savuşturur.</summary>
        LastBreath,
        /// <summary>Can %25'in altına düşünce bölüm başına bir kez 3 sn can yenilenir (değer: toplam iyileşme oranı).</summary>
        SecondWind,
        /// <summary>Kombo vuruşu verdiği hasarın bu oranı kadar iyileştirir.</summary>
        ComboLifesteal,
        /// <summary>Kombo vuruşu ileri, duvarlardan geçen bir şok dalgası yollar (değer: kılıç hasarının oranı).</summary>
        ComboShockwave,
        /// <summary>Gizli duvarlar haritada görünür, çatlakları hep belli.</summary>
        SecretSense,
        /// <summary>Sandık seçiminde bölüm başına bu kadar yeniden atma.</summary>
        OfferReroll,
        /// <summary>Taklayla atlatılan her vuruş bu kadar altın düşürür.</summary>
        DodgeGold,
        /// <summary>Takla bitince bu kadar sn içindeki ilk vuruş kesin kritik.</summary>
        DodgeCrit,
        /// <summary>Takla bitince çevreye bu kadar hasarlık patlama.</summary>
        DodgeBlast,
        // Dördüncü sıra: iki komşu kesişimin ortası, temel değerlerin güçlü hâlleri (diğerleri MaxHealth, AttackDamage...).
        /// <summary>Kritik vuruş şansı (+oran; 0.03 = %3).</summary>
        CritChance,
        /// <summary>Hareket hızı (+oran; 0.04 = %4).</summary>
        MoveSpeed,
        /// <summary>Saldırı hızı (+oran; 0.05 = %5).</summary>
        AttackSpeed,
        // Büyücü ağacı (SHA-39).
        /// <summary>Üçlü Dizilim: 3 ya da daha çok elementli atış bu oranda güçlü.</summary>
        TripleCastDamage,
        /// <summary>Ruh Emici: tepkime hasarının bu oranı kadar can.</summary>
        ReactionLifesteal,
        /// <summary>Tepkime Dalgası: tepkime çevresine tepkime hasarının bu oranında dalga yollar.</summary>
        ReactionWave,
        /// <summary>Yankı hayaleti bu kadar sn uzun kalır.</summary>
        EchoDuration,
        /// <summary>Işınlanmanın yolundaki düşmanlar bu kadar hasar alır.</summary>
        BlinkPathDamage,
        // Büyücü ağacının ikinci elden geçirilişi (SHA-90).
        /// <summary>Mana Kalkanı / Kristal Kalkan: hasar almadan WardRechargeSeconds geçince bu kadar puanlık kalkan dolar.</summary>
        ManaWard,
        /// <summary>Toprak Zırhı: Toprak içeren atıştan sonra EarthArmorSeconds boyunca bu oranda az hasar.</summary>
        EarthArmor,
        /// <summary>Su Şifası: Su içeren her atış bu kadar can yeniler.</summary>
        WaterMend,
        /// <summary>Yankı Kaçışı: bölüm başına bir ölümcül vuruşu savuşturur, yerinde büyü tekrarlayan Yankı hayaleti kalır.</summary>
        EchoEscape,
        // SHA-179: sabit değerler oyun sonunda eriyordu (bölüm 24'te vuruş ~60, can ~220); temel değerler artık oransal.
        /// <summary>Azami can (+oran; 0.08 = %8).</summary>
        MaxHealthPercent,
        /// <summary>Saldırı / büyü hasarı (+oran; 0.08 = %8).</summary>
        AttackDamagePercent,
        // SHA-180: yaratıcı kesişimler.
        /// <summary>Altın Mıknatısı: paralar bu kadar birim daha uzaktan çekilir; çekilen her para GoldMagnetHeal can yeniler.</summary>
        GoldMagnet,
        /// <summary>Dikenli Zırh: sana yakından vuran düşman, kılıç hasarının bu oranı kadar hasar alır.</summary>
        Thorns,
        /// <summary>Yanık İz: kombo vuruşu vurduklarını ComboBurnSeconds boyunca saniyede kılıç hasarının bu oranı kadar yakar.</summary>
        ComboBurn,
        // SHA-256: ağacın üst kısmı (sıra 13-22), hasar ve savunma.
        /// <summary>Zırh (+; fiziksel vuruşu zırh / (zırh + 100) oranında azaltır).</summary>
        Armor,
        /// <summary>Kritik vuruşun hasar çarpanına ekleme (+oran; 0.15 = ×2 yerine ×2,15).</summary>
        CritDamage,
    }

    /// <summary>
    /// Kamp'ta altınla alınan kalıcı gelişim: seviyeleri, seviye fiyatları, etkisi ve ön koşulu (başka bir gelişimin belli
    /// bir seviyesi). Yetenek ağacı tek gövde (SHA-185): tier sırasında, branch kolunda durur (tier 0 = kök).
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Meta Upgrade", fileName = "MetaUpgrade")]
    public class MetaUpgradeDefinition : ScriptableObject
    {
        public string id = "meta";
        [Tooltip("Yazıların anahtarı (meta.<textId>.name); boşsa id. Ortak ilerlemeli düğüm sınıfa göre başka adla görünsün diye (SHA-90).")]
        public string textId = "";
        public string displayName = "Meta Upgrade";
        [Tooltip("Kısa açıklama; {0} seviye başına değer (ör. \"+{0} azami can\").")]
        public string description = "";
        public MetaEffect effect;
        public float valuePerLevel = 1f;
        [Tooltip("Seviye fiyatları: ilk eleman 1. seviye. Seviye sayısı bu listenin uzunluğu.")]
        public List<int> costs = new List<int>();
        [Tooltip("Sıradaki kol: 0 sol, 1 sağ (sırada tek düğümse ortada durur).")]
        public int branch;
        [Tooltip("Ağaçtaki sıra: 0 kök, yukarı doğru artar (bir sırada en çok iki düğüm).")]
        public int tier;
        [Tooltip("Açılmak için gereken gelişim (boş: hep açık).")]
        public MetaUpgradeDefinition requires;
        public int requiresLevel = 3;
        [Tooltip("Kesişim: ikinci gereken gelişim (boş: yalnızca requires).")]
        public MetaUpgradeDefinition requiresAlso;
        public int requiresAlsoLevel = 1;
        public Sprite icon;

        public int MaxLevel => costs.Count;

        /// <summary>Seviye alındığında etki: valuePerLevel × seviye.</summary>
        public float ValueAt(int level) => valuePerLevel * Mathf.Clamp(level, 0, MaxLevel);

        /// <summary>Bir sonraki seviyenin fiyatı (son seviyedeyse -1).</summary>
        public int CostOfNext(int level) =>
            level >= 0 && level < costs.Count ? Mathf.Max(1, Mathf.RoundToInt(costs[level] * CostScale)) : -1;

        /// <summary>Kamp fiyatlarının genel çarpanı (SHA-252: fiyatlar pahalıydı, %30 indirildi).</summary>
        public const float CostScale = 0.7f;

        /// <summary>Etkinin oransal olup olmadığı (açıklamada yüzde olarak yazılır).</summary>
        public bool IsPercent => effect == MetaEffect.GoldBonus || effect == MetaEffect.DamageReduction ||
                                 effect == MetaEffect.BossHeal || effect == MetaEffect.ExtraChestOption ||
                                 effect == MetaEffect.SecondWind || effect == MetaEffect.ComboLifesteal ||
                                 effect == MetaEffect.ComboShockwave || effect == MetaEffect.CritChance ||
                                 effect == MetaEffect.MoveSpeed || effect == MetaEffect.AttackSpeed ||
                                 effect == MetaEffect.EarthArmor || effect == MetaEffect.TripleCastDamage ||
                                 effect == MetaEffect.ReactionLifesteal || effect == MetaEffect.ReactionWave ||
                                 effect == MetaEffect.MaxHealthPercent || effect == MetaEffect.AttackDamagePercent ||
                                 effect == MetaEffect.Thorns || effect == MetaEffect.ComboBurn ||
                                 effect == MetaEffect.CritDamage;

        /// <summary>Açıklamada yazılan seviye başına değer: oranlar yüzde, süreler işaretsiz.</summary>
        public float ShownValue => IsPercent ? valuePerLevel * 100f : Mathf.Abs(valuePerLevel);

        // Oyunda görünen yazılar tr.txt'den (meta.<id>.name, meta.<id>.description; {0} seviye başına değer).
        public string TextId => string.IsNullOrEmpty(textId) ? id : textId;
        public string Name => Core.Localization.Loc.GetOr($"meta.{TextId}.name", displayName);
        public string DescriptionFormat => Core.Localization.Loc.GetOr($"meta.{TextId}.description", description);

        public IEnumerable<(string key, string text)> LocalizableTexts()
        {
            yield return ($"meta.{TextId}.name", displayName);
            yield return ($"meta.{TextId}.description", description);
        }

        public string Describe() => DescribeValue(ShownValue);

        /// <summary>İkinci Rüzgâr: can bu oranın altına inince, bu kadar saniyede iyileşir (MetaPerks bunları kullanır).</summary>
        public const float SecondWindThreshold = 0.25f;
        public const float SecondWindSeconds = 3f;

        /// <summary>Şanslı Kaçış: taklayla düşman vuruşu atlatılınca, takla bittikten sonra bu kadar saniye öldürmeler altın düşürür.</summary>
        public const float LuckyEscapeSeconds = 1f;

        /// <summary>Altın Mıknatısı: mıknatısla çekilen her paranın yenilediği can.</summary>
        public const int GoldMagnetHeal = 1;

        /// <summary>Yanık İz: kombo vuruşunun yanması bu kadar saniye sürer.</summary>
        public const float ComboBurnSeconds = 3f;

        /// <summary>Mana Kalkanı: hasar almadan bu kadar saniye geçince kalkan tam dolar.</summary>
        public const float WardRechargeSeconds = 3f;

        /// <summary>Toprak Zırhı: Toprak içeren atıştan sonra bu kadar saniye az hasar.</summary>
        public const float EarthArmorSeconds = 3f;

        /// <summary>
        /// Açıklama, {0} = verilen değer; bazı gelişimlerde ek değerler de gelir (İkinci Rüzgâr: {1} can eşiği yüzdesi,
        /// {2} süre; Şanslı Kaçış: {1} süre).
        /// </summary>
        public string DescribeValue(float shown)
        {
            var text = Core.Localization.Loc.Fill(DescriptionFormat, DescriptionArgs(shown));
            // Telefonda Taş Beden blok şansı da verir (SHA-200).
            var block = MobileBlockCards.MetaNote(this, shown);
            return string.IsNullOrEmpty(block) ? text : text + "\n" + block;
        }

        public object[] DescriptionArgs(float shown)
        {
            if (effect == MetaEffect.SecondWind)
                return new object[]
                {
                    FormatValue(shown), Core.Localization.Loc.Percent(SecondWindThreshold),
                    Core.Localization.Loc.Number(SecondWindSeconds),
                };
            if (effect == MetaEffect.DodgeGold)
                return new object[] { FormatValue(shown), Core.Localization.Loc.Number(LuckyEscapeSeconds) };
            if (effect == MetaEffect.ManaWard)
                return new object[] { FormatValue(shown), Core.Localization.Loc.Number(WardRechargeSeconds) };
            if (effect == MetaEffect.EarthArmor)
                return new object[] { FormatValue(shown), Core.Localization.Loc.Number(EarthArmorSeconds) };
            if (effect == MetaEffect.GoldMagnet)
                return new object[] { FormatValue(shown), Core.Localization.Loc.Number(GoldMagnetHeal) };
            if (effect == MetaEffect.ComboBurn)
                return new object[] { FormatValue(shown), Core.Localization.Loc.Number(ComboBurnSeconds) };
            return new object[] { FormatValue(shown) };
        }

        public static string FormatValue(float value) => Core.Localization.Loc.Number(value);
    }
}
