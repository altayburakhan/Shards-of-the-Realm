using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    public enum UpgradeCategory
    {
        General,
        Weapon,
        Class,
    }

    /// <summary>Sayı değiştirmek yerine oynanışı değiştiren özel etki.</summary>
    public enum UpgradeEffect
    {
        None,
        /// <summary>Başarılı bloktan sonraki ilk kılıç vuruşu 2× hasar.</summary>
        CounterAttack,
        /// <summary>Düşman öldürünce kısa süre gelen hasar azalır.</summary>
        KillShield,
        /// <summary>Savaş Ritmi: isabet eden savurmalar yük biriktirir (BattleRhythm).</summary>
        BattleRhythm,
        /// <summary>Kusursuz Blok: vuruştan hemen önce açılan blok şok dalgası çıkarır (PerfectBlock).</summary>
        PerfectBlock,
        /// <summary>Kasırga: her N. savurma 360° döner (Whirlwind).</summary>
        Whirlwind,
        /// <summary>Yansıtan Kalkan: bloklanan mermi atana geri döner (ReflectShield).</summary>
        ReflectShield,
        /// <summary>Kalkan Fırlatma: yakında düşman yokken kalkan uzaktakine fırlatılır (ShieldThrow).</summary>
        ShieldThrow,
        /// <summary>Ruh Kılıçları: öldürülen düşmandan hayalet kılıç çıkar (SpiritSwords).</summary>
        SpiritSwords,
        /// <summary>Spor Patlaması: ölen düşman şansla oyuncunun spor bulutunu bırakır (SporeBurst).</summary>
        SporeBurst,
    }

    /// <summary>Tier'lı yükseltmenin son tier'ı alınınca karakterde görünen efekt.</summary>
    public enum MasteryVisual
    {
        None,
        /// <summary>Kılıç savurma izinin iç tarafı hafif kırmızı (Ağır Darbe).</summary>
        RedSwingCore,
        /// <summary>Sağ el (kılıç eli) hafif sarı parlar (Usta Savaşçı).</summary>
        HandGlow,
        /// <summary>Karakterin etrafında kırmızı aura (Kan Tutkusu).</summary>
        BloodAura,
        /// <summary>Karakterin etrafında dönen rüzgâr (Geniş Yelpaze).</summary>
        WindSwirl,
        /// <summary>Kalkan kaldırılınca etrafta 4 sarı kalkan silueti (Sağlam Kalkan).</summary>
        ShieldGuard,
        /// <summary>Karşı vuruş buff'ı sürerken ayakların altından hafif sarı parçacıklar (Karşı Saldırı).</summary>
        CounterSparks,
        /// <summary>Düşman öldürünce gelen kararma daha koyu (Yüzyüze).</summary>
        DeepKillShield,
        /// <summary>Blok yaparken kalkanın sağında ve solunda geniş yeşil aura (Kaplumbağa Kalkanı).</summary>
        TurtleAura,
        // SHA-260: alt sınıf güçlendirmelerinin 3. seviye görselleri (değerler asset'lerde int: yenisi sona).
        /// <summary>Karakterin dört çaprazında sırayla parlayan küçük kılıç savurmaları (Kasırga).</summary>
        WhirlSlashes,
        /// <summary>Karakterin etrafında yavaşça dönen, süzülen küçük hayalet kılıç siluetleri (Ruh Kılıçları).</summary>
        SpiritBlades,
        /// <summary>Ayakların altında, ritim yüküyle büyüyüp parlayan sarı aura (Savaş Ritmi).</summary>
        RhythmAura,
        /// <summary>Fırlatılan kalkanın arkasında sönen altın hayalet kopyalar (Kalkan Fırlatma).</summary>
        ShieldTrail,
        /// <summary>Kusursuz blokta genişleyen altın halka ve sekiz kollu ışık patlaması (Kusursuz Blok).</summary>
        PerfectBurst,
        /// <summary>Elde kalkanın üzerinde birkaç saniyede bir ayna gibi gümüş-mavi parlama ve köşede ışıltı (Yansıtan Kalkan).</summary>
        MirrorShine,
        /// <summary>Ayakların çevresinden yükselen, koyu kırmızıdan turuncuya sönen kor kıvılcımları (Kızıl Kor, büyücü).</summary>
        EmberRise,
        /// <summary>Ayakların altında kıpırdayan soluk yeşil zehir birikintisi, ondan yükselip sönen kabarcıklar (Bataklık Ruhu).</summary>
        SwampPool,
        /// <summary>Gövdenin çevresinde ara ara çakıp sönen küçük şimşek çatırtıları (Fırtına Kalbi).</summary>
        StormCrackle,
        /// <summary>Ayakların altında yavaşça dönen, saniyede bir tık atar gibi parlayan kum saati rün çemberi (Gecikme).</summary>
        DelayRune,
        /// <summary>Başın üstünde süzülen, para gibi ağır ağır dönen altın dönüşüm mührü (Simya).</summary>
        AlchemySigil,
        /// <summary>Bel hizasında basık halkada dönen üç küçük mor küre; önden geçerken önde, arkadan geçerken arkada (Yörünge).</summary>
        OrbitMotes,
        /// <summary>Gövdenin arkasında ayna gibi ters, yavaşça yana süzülen soluk mor yansıma (Ayna Rünü).</summary>
        MirrorEcho,
        /// <summary>Karakterin çevresinde görünmez bir halkaya çarpıp seken, arkasında kısa iz bırakan kıvılcım (Sekme).</summary>
        RicochetSpark,
        /// <summary>Asanın ucunda ara ara üç kola ayrılıp sönen ışık çatalı (Çatallanma).</summary>
        StaffFork,
        /// <summary>Ayakların önünde yan yana dört element rengi nokta; sırayla dolup boşalır (Geniş Çubuk).</summary>
        ElementPips,
    }

    /// <summary>Tier'lı yükseltmenin bir kademesi: değerleri ve açıklaması.</summary>
    [System.Serializable]
    public class UpgradeTier
    {
        [TextArea] public string description;
        public List<StatModifier> modifiers = new List<StatModifier>();
    }

    /// <summary>
    /// Bir yükseltme: değer değişiklikleri ve/veya anında iyileşme. Sandıktan çıkan 3 seçenekten biri.
    /// Tier'lı yükseltmede (tiers dolu) her alış bir sonraki tier'ı verir; yeni tier öncekinin yerini alır
    /// (önceki tier'ın değerleri silinir, yalnızca son alınan tier geçerlidir).
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Upgrade Definition", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        public string id = "upgrade";
        public string displayName = "Upgrade";
        [TextArea] public string description;
        public Sprite icon;
        public UpgradeCategory category = UpgradeCategory.General;

        [Tooltip("Sadece bu sınıfa çıkar (boş = herkese). Örn. \"warrior\".")]
        public string classId = "";

        [Tooltip("Sınıf içindeki alt sınıf (ör. Fighter, Sentinel); boş = genel.")]
        public string subclass = "";

        [Tooltip("Doluysa tier'lı: n. alış n. tier'ı verir, öncekinin yerini alır. modifiers yok sayılır.")]
        public List<UpgradeTier> tiers = new List<UpgradeTier>();

        public List<StatModifier> modifiers = new List<StatModifier>();

        [Tooltip("Alındığı anda azami canın bu oranı kadar iyileştirir (0-1).")]
        [Range(0f, 1f)] public float healPercent;

        [Tooltip("Oynanışı değiştiren özel etki (yoksa None).")]
        public UpgradeEffect effect = UpgradeEffect.None;

        [Tooltip("Son tier alınınca karakterde görünen efekt (yoksa None).")]
        public MasteryVisual masteryVisual = MasteryVisual.None;

        [Tooltip("Doluysa bu kristal tableti (ör. dungeon) tamamlanana kadar sandıklarda çıkmaz.")]
        public string requiredTablet = "";

        [Tooltip("Bir run'da en fazla kaç kez alınabilir.")]
        public int maxStacks = 3;

        public static UpgradeDefinition Create(string id, string displayName, params StatModifier[] modifiers)
        {
            var upgrade = CreateInstance<UpgradeDefinition>();
            upgrade.id = id;
            upgrade.name = id;
            upgrade.displayName = displayName;
            upgrade.modifiers.AddRange(modifiers);
            return upgrade;
        }

        public bool IsTiered => tiers != null && tiers.Count > 0;

        // Oyunda görünen yazılar tr.txt'den (upgrade.<id>.name, .description, .tier1...); alanlar yedektir.
        // Açıklamadaki {0}, {1}... o kademenin değerleri, sırayla (StatModifier.ShownValue); iyileşmesi olanda sonuncusu
        // healPercent. Böylece değer Gelişim Ayarları'nda değişince yazı da değişir.
        public string Name => Core.Localization.Loc.GetOr($"upgrade.{id}.name", displayName);

        public IEnumerable<(string key, string text)> LocalizableTexts()
        {
            yield return ($"upgrade.{id}.name", displayName);
            if (!IsTiered)
            {
                yield return ($"upgrade.{id}.description", description);
                yield break;
            }
            for (var i = 0; i < tiers.Count; i++)
                yield return ($"upgrade.{id}.tier{i + 1}", tiers[i].description);
        }

        /// <summary>En fazla kaç kez alınabilir (tier'lıda tier sayısı).</summary>
        public int MaxLevel => IsTiered ? tiers.Count : Mathf.Max(1, maxStacks);

        /// <summary>level kez alınmışken (1 = ilk tier) geçerli değerler.</summary>
        public IReadOnlyList<StatModifier> ModifiersAt(int level) =>
            IsTiered ? tiers[Mathf.Clamp(level, 1, tiers.Count) - 1].modifiers : modifiers;

        /// <summary>level. alışta (1 = ilk) kartta görünen açıklama, değerleri doldurulmuş.</summary>
        public string DescriptionAt(int level)
        {
            var text = Core.Localization.Loc.Fill(DescriptionFormatAt(level), DescriptionArgs(level));
            // Telefonda büyücünün element kartları yolu da seçer (SHA-155).
            var note = ElementPaths.MobileNote(this);
            if (!string.IsNullOrEmpty(note))
                text += "\n" + note;
            // Telefonda kalkan kartı blok şansı da verir (SHA-200).
            var block = MobileBlockCards.Note(this, level);
            return string.IsNullOrEmpty(block) ? text : text + "\n" + block;
        }

        /// <summary>Doldurulmamış açıklama ({0}, {1}... ile).</summary>
        public string DescriptionFormatAt(int level)
        {
            if (!IsTiered)
                return Core.Localization.Loc.GetOr($"upgrade.{id}.description", description);
            var tier = Mathf.Clamp(level, 1, tiers.Count);
            return Core.Localization.Loc.GetOr($"upgrade.{id}.tier{tier}", tiers[tier - 1].description);
        }

        /// <summary>Açıklamanın {0}, {1}... değerleri: kademenin değerleri sırayla, varsa en sonda iyileşme yüzdesi.</summary>
        public object[] DescriptionArgs(int level)
        {
            var args = new List<object>();
            foreach (var modifier in ModifiersAt(level))
                args.Add(Core.Localization.Loc.Number(modifier.ShownValue));
            if (healPercent > 0f)
                args.Add(Core.Localization.Loc.Percent(healPercent));
            return args.ToArray();
        }

        /// <summary>Bu sınıfın oyuncusuna çıkabilir mi?</summary>
        public bool IsAvailableFor(string playerClassId) =>
            string.IsNullOrEmpty(classId) || classId == playerClassId;

        public void Validate()
        {
            maxStacks = IsTiered ? tiers.Count : Mathf.Max(1, maxStacks);
            healPercent = Mathf.Clamp01(healPercent);
        }

        private void OnValidate() => Validate();
    }
}
