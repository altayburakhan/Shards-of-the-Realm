using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün elementleri: dört temel (tuşlar 1-4) ve onların çiftlerinden türeyen altı element. Sayı olarak
    /// saklanabilir: yenileri (üçlü türetmeler) sona eklenir.
    /// </summary>
    public enum MagicElement
    {
        Fire,
        Water,
        Lightning,
        Earth,
        /// <summary>Ateş + Su: bulut, içindekiler ıskalar.</summary>
        Steam,
        /// <summary>Su + Toprak: zehir birikir, iyileşmeyi durdurur.</summary>
        Poison,
        /// <summary>Ateş + Toprak: lav topu, yanan zemin.</summary>
        Magma,
        /// <summary>Su + Yıldırım: düşmanlar arasında zincirlenen ışın.</summary>
        Storm,
        /// <summary>Ateş + Yıldırım: ses dalgası, sersemletir ve iter.</summary>
        Thunder,
        /// <summary>Toprak + Yıldırım: delici mızrak, zırhı yok sayar.</summary>
        Crystal,
        /// <summary>Zehir + Ateş (Simya): Çürük Alev, yakar ve zehirler; ölen düşman yanındakilere bulaştırır.</summary>
        RotFlame,
        /// <summary>Buhar + Yıldırım (Simya): Yıldırım Bulutu, içindekileri her saniye çarpar.</summary>
        StormCloud,
        /// <summary>Magma + Su (Simya): Obsidyen, soğuyan magma değdiği yerde duvar olur.</summary>
        Obsidian,
        /// <summary>Kristal + Ateş (Simya): Prizma, kristal mızrak ışına döner, her düşmanı deler.</summary>
        Prism,
    }

    /// <summary>Birleşme tablosu (tek yer): iki elementten ne türer; Simya açıkken türetilmişler de birleşir (üçlü).</summary>
    public static class ElementRecipes
    {
        public const int ElementCount = 14;

        private static readonly (MagicElement a, MagicElement b, MagicElement result)[] Pairs =
        {
            (MagicElement.Fire, MagicElement.Water, MagicElement.Steam),
            (MagicElement.Water, MagicElement.Earth, MagicElement.Poison),
            (MagicElement.Fire, MagicElement.Earth, MagicElement.Magma),
            (MagicElement.Water, MagicElement.Lightning, MagicElement.Storm),
            (MagicElement.Fire, MagicElement.Lightning, MagicElement.Thunder),
            (MagicElement.Earth, MagicElement.Lightning, MagicElement.Crystal),
        };

        /// <summary>Üçlü türetmeler (Simya): türetilmiş bir element + bir element.</summary>
        private static readonly (MagicElement a, MagicElement b, MagicElement result)[] Triples =
        {
            (MagicElement.Poison, MagicElement.Fire, MagicElement.RotFlame),
            (MagicElement.Steam, MagicElement.Lightning, MagicElement.StormCloud),
            (MagicElement.Magma, MagicElement.Water, MagicElement.Obsidian),
            (MagicElement.Crystal, MagicElement.Fire, MagicElement.Prism),
        };

        /// <summary>İkili birleşmeler (yardım ekranı için).</summary>
        public static IReadOnlyList<(MagicElement a, MagicElement b, MagicElement result)> PairRecipes => Pairs;

        /// <summary>Üçlü birleşmeler (Simya; yardım ekranı için).</summary>
        public static IReadOnlyList<(MagicElement a, MagicElement b, MagicElement result)> TripleRecipes => Triples;

        /// <summary>
        /// a ile b birleşirse sonucu (sıra fark etmez; aynı element birleşmez, üst üste biner). allowTriples: Simya'yla
        /// türetilmiş elementler de birleşir (üçlü türetme).
        /// </summary>
        public static MagicElement? Combine(MagicElement a, MagicElement b, bool allowTriples = false)
        {
            foreach (var (x, y, result) in Pairs)
                if ((x == a && y == b) || (x == b && y == a))
                    return result;
            if (allowTriples)
                foreach (var (x, y, result) in Triples)
                    if ((x == a && y == b) || (x == b && y == a))
                        return result;
            return null;
        }

        public static bool IsDerived(MagicElement element) => element > MagicElement.Earth;

        /// <summary>Element, verilen temel elementi içeriyor mu (kendisi ya da türetildiği elementlerden biri; ör. Zehir Su içerir)?</summary>
        public static bool Contains(MagicElement element, MagicElement baseElement)
        {
            if (element == baseElement)
                return true;
            foreach (var (x, y, result) in Pairs)
                if (result == element)
                    return Contains(x, baseElement) || Contains(y, baseElement);
            foreach (var (x, y, result) in Triples)
                if (result == element)
                    return Contains(x, baseElement) || Contains(y, baseElement);
            return false;
        }

        /// <summary>Üçlü türetme (Simya): türetilmiş bir elementin başka bir elementle birleşmesi.</summary>
        public static bool IsTriple(MagicElement element) => (int)element >= PairCount;

        /// <summary>Temel ve ikili türetilmiş element sayısı (üçlüler bunlardan sonra).</summary>
        public const int PairCount = 10;
    }

    /// <summary>
    /// Büyücünün element çubuğu: en fazla Capacity element sırayla dizilir (olağan 3; Geniş Çubuk 4-5, MaxCapacity). Eklenen element, çubuktaki birleşebilen SON
    /// elementle hemen birleşir (Ateş, Su → Buhar); birleşemiyorsa sona eklenir, çubuk doluysa en eskisi düşer. Atınca
    /// boşalır (MageCasting). Saf C#: kuralları sahnesiz sınanır.
    /// </summary>
    public class ElementQueue
    {
        public const int DefaultCapacity = 3;
        /// <summary>Geniş Çubuk'la en fazla yuva (HUD bu kadar yuva kurar).</summary>
        public const int MaxCapacity = 5;

        private readonly List<MagicElement> elements = new List<MagicElement>(MaxCapacity);
        private int capacity = DefaultCapacity;

        /// <summary>Yuva sayısı (1..MaxCapacity). Azalırsa fazlası en eskiden düşer.</summary>
        public int Capacity
        {
            get => capacity;
            set
            {
                var next = Mathf.Clamp(value, 1, MaxCapacity);
                if (next == capacity)
                    return;
                capacity = next;
                var changed = false;
                while (elements.Count > capacity)
                {
                    elements.RemoveAt(0);
                    changed = true;
                }
                if (changed)
                    Changed?.Invoke();
                CapacityChanged?.Invoke();
            }
        }

        /// <summary>Yuva sayısı değişti (HUD yeniden dizer).</summary>
        public event Action CapacityChanged;

        /// <summary>Çubuk dolu mu (Geniş Çubuk 3: dolu çubukla atış güçlü).</summary>
        public bool IsFull => elements.Count >= capacity;

        /// <summary>Üçlü türetme açık mı (Simya): türetilmiş elementler de birleşir.</summary>
        public bool AllowTriples { get; set; }

        /// <summary>Çubuk değişti (eklendi, birleşti, düştü, boşaldı): HUD yenilenir.</summary>
        public event Action Changed;

        /// <summary>İki element birleşti: (yuvası, sonuç). Parlama ve ses için.</summary>
        public event Action<int, MagicElement> Combined;

        public int Count => elements.Count;
        public bool IsEmpty => elements.Count == 0;
        public MagicElement this[int index] => elements[index];
        public IReadOnlyList<MagicElement> Elements => elements;

        /// <summary>Elementi ekler: birleşebilen son elementle birleşir, yoksa sona eklenir (doluysa en eskisi düşer).</summary>
        public void Add(MagicElement element)
        {
            for (var i = elements.Count - 1; i >= 0; i--)
            {
                var result = ElementRecipes.Combine(elements[i], element, AllowTriples);
                if (!result.HasValue)
                    continue;
                elements[i] = result.Value;
                Combined?.Invoke(i, result.Value);
                Changed?.Invoke();
                return;
            }
            if (elements.Count >= capacity)
                elements.RemoveAt(0);
            elements.Add(element);
            Changed?.Invoke();
        }

        public void Clear()
        {
            if (elements.Count == 0)
                return;
            elements.Clear();
            Changed?.Invoke();
        }

        public int CountOf(MagicElement element)
        {
            var count = 0;
            foreach (var e in elements)
                if (e == element)
                    count++;
            return count;
        }

        /// <summary>Çubuktaki elementlerden kurulan büyü (boşsa null: temel ok atılır).</summary>
        public ElementSpell? Build() => IsEmpty ? (ElementSpell?)null : new ElementSpell(elements);
    }

    /// <summary>
    /// Çubuktan kurulan büyünün değerleri. Temel element 5, türetilmiş 8 hasar katar; aynı element üst üste güçlenir
    /// (etkisi adediyle büyür), her element büyüyü biraz büyütür ve menzilini uzatır, beklemeyi uzatır. Hasar tipi baskın
    /// elementin (en çok olan; eşitlikte son eklenen). Etkiler:
    /// Ateş yakar; Su yavaşlatır ve iter; Yıldırım hızlı uçar ve az bekletir; Toprak ağır, çok iter, zırhı geçici kırar;
    /// Buhar kör eder (vurduğu ıskalar) ve çevrene bulut olur; Zehir birikir ve iyileşmeyi durdurur; Magma çok yakar ve
    /// yanan zemin bırakır; Fırtına yakındaki düşmanlara zincirlenir; Gök Gürültüsü sersemletir ve iter; Kristal delip
    /// geçer ve zırhı yok sayar.
    /// </summary>
    public readonly struct ElementSpell
    {
        public const int ElementDamage = 5;
        public const int DerivedDamage = 8;
        /// <summary>Üçlü türetilmiş element (Simya) bu kadar hasar katar.</summary>
        public const int TripleDamage = 12;
        /// <summary>Her ek element: büyü bu kadar büyür (oran) ve menzil bu kadar uzar (birim).</summary>
        public const float ScalePerElement = 0.3f;
        public const float RangePerElement = 1.5f;

        // Ateş/Magma: yanık.
        public const float BurnBaseSeconds = 2f;
        public const float BurnSecondsPerFire = 1f;
        public const int BurnDamagePerFire = 1;
        public const int BurnDamagePerMagma = 2;
        // Su: yavaşlatma ve itme.
        public const float SlowBase = 0.15f;
        public const float SlowPerWater = 0.1f;
        public const float SlowBaseSeconds = 1.5f;
        public const float SlowSecondsPerWater = 0.5f;
        // Toprak: zırh kırma.
        public const float ArmorBreakPerEarth = 0.15f;
        public const float ArmorBreakSeconds = 4f;
        public const string ArmorBreakKey = "mage_earth";
        // Buhar: körlük ve bulut.
        public const float MissChance = 0.5f;
        public const float BlindBaseSeconds = 2f;
        public const float BlindSecondsPerSteam = 1f;
        public const float CloudBaseSeconds = 3f;
        public const float CloudSecondsPerSteam = 1f;
        // Zehir: birikir, iyileşmeyi keser.
        public const int PoisonDamagePerPoison = 2;
        public const float PoisonBaseSeconds = 3f;
        public const float PoisonSecondsPerPoison = 1f;
        public const float HealBlockSeconds = 4f;
        // Magma: yanan zemin.
        public const float GroundBaseSeconds = 2.5f;
        public const float GroundSecondsPerMagma = 0.5f;
        public const float GroundBaseRadius = 0.9f;
        public const float GroundRadiusPerMagma = 0.3f;
        // Fırtına: zincir.
        public const float ChainRange = 2.5f;
        // Gök Gürültüsü: sersemletme.
        public const float StunBaseSeconds = 0.5f;
        public const float StunSecondsPerThunder = 0.25f;

        // Element başına: bekleme, hız ve itme katkısı (MagicElement sırasıyla).
        private static readonly float[] CooldownWeight = { 0.5f, 0.5f, 0.25f, 0.75f, 0.6f, 0.6f, 0.9f, 0.5f, 0.6f, 0.8f, 0.8f, 0.8f, 1f, 0.8f };
        private static readonly float[] SpeedWeight = { 1f, 0.9f, 1.8f, 0.7f, 1f, 0.9f, 0.6f, 1.6f, 1.2f, 1.3f, 1f, 0.9f, 0.6f, 1.8f };
        private static readonly float[] KnockbackWeight = { 0f, 1.5f, 0f, 3f, 0.5f, 0f, 2f, 0.5f, 4f, 1f, 0.5f, 0.5f, 4f, 1f };

        private readonly int[] counts;

        public int Count { get; }
        public MagicElement Dominant { get; }

        public ElementSpell(IReadOnlyList<MagicElement> elements)
        {
            counts = new int[ElementRecipes.ElementCount];
            Count = elements.Count;
            foreach (var e in elements)
                counts[(int)e]++;
            Dominant = Count > 0 ? elements[Count - 1] : MagicElement.Fire;
            var best = 0;
            // Sondan başa: eşitlikte son eklenen kazanır.
            for (var i = Count - 1; i >= 0; i--)
            {
                var n = counts[(int)elements[i]];
                if (n > best)
                {
                    best = n;
                    Dominant = elements[i];
                }
            }
        }

        public int CountOf(MagicElement element) => counts == null ? 0 : counts[(int)element];

        public bool Has(MagicElement element) => CountOf(element) > 0;

        /// <summary>Üçlü türetilmiş element (Simya) içeriyor mu?</summary>
        public bool HasTriple
        {
            get
            {
                for (var i = ElementRecipes.PairCount; counts != null && i < counts.Length; i++)
                    if (counts[i] > 0)
                        return true;
                return false;
            }
        }

        public DamageType Type => TypeOf(Dominant);

        /// <summary>Baskın element Kristal ya da Prizma: zırhı (fiziksel direnci ve kalkanı) yok sayar.</summary>
        public bool IgnoresArmor => Dominant == MagicElement.Crystal || Dominant == MagicElement.Prism;

        /// <summary>Kristal varsa mermi düşmanları delip geçer.</summary>
        public bool Pierces => Has(MagicElement.Crystal);

        public static DamageType TypeOf(MagicElement element) => element switch
        {
            MagicElement.Fire => DamageType.Fire,
            MagicElement.Water => DamageType.Water,
            MagicElement.Lightning => DamageType.Lightning,
            MagicElement.Earth => DamageType.Earth,
            MagicElement.Steam => DamageType.Water,
            MagicElement.Poison => DamageType.Poison,
            MagicElement.Magma => DamageType.Fire,
            MagicElement.Storm => DamageType.Lightning,
            MagicElement.Thunder => DamageType.Sound,
            MagicElement.RotFlame => DamageType.Rot,
            MagicElement.StormCloud => DamageType.Lightning,
            MagicElement.Obsidian => DamageType.Earth,
            MagicElement.Prism => DamageType.Fire,
            _ => DamageType.Physical,
        };

        private float Sum(float[] weights)
        {
            var total = 0f;
            for (var i = 0; counts != null && i < counts.Length; i++)
                total += weights[i] * counts[i];
            return total;
        }

        /// <summary>
        /// Hasar: temel element 5, türetilmiş 8, üçlü 12; saldırı gücü oranıyla (Güç yükseltmeleri) çarpılır. Simya:
        /// türetilmişlerin (üçlüler dahil) payı derivedBonus, üçlülerin payı ayrıca tripleBonus kadar artar.
        /// </summary>
        public int Damage(float powerRatio = 1f, float derivedBonus = 0f, float tripleBonus = 0f)
        {
            var raw = 0f;
            for (var i = 0; counts != null && i < counts.Length; i++)
            {
                if (counts[i] == 0)
                    continue;
                var element = (MagicElement)i;
                float each = ElementRecipes.IsTriple(element) ? TripleDamage * (1f + derivedBonus) * (1f + tripleBonus)
                    : ElementRecipes.IsDerived(element) ? DerivedDamage * (1f + derivedBonus) : ElementDamage;
                raw += counts[i] * each;
            }
            return Math.Max(1, (int)Math.Round(raw * Math.Max(0f, powerRatio)));
        }

        /// <summary>Bekleme çarpanı (temel atış beklemesiyle çarpılır): her element ekler, Yıldırım az, Magma çok.</summary>
        public float CooldownFactor => 1f + Sum(CooldownWeight);

        /// <summary>Uçuş hızı çarpanı: elementlerin ortalaması (Yıldırım hızlı, Toprak/Magma yavaş).</summary>
        public float SpeedFactor => Count == 0 ? 1f : Sum(SpeedWeight) / Count;

        public float Scale => 1f + ScalePerElement * (Count - 1);

        public float Range(float baseRange) => baseRange + RangePerElement * (Count - 1);

        public float Knockback(float baseKnockback) => baseKnockback + Sum(KnockbackWeight);

        private int Fire => CountOf(MagicElement.Fire);
        private int Magma => CountOf(MagicElement.Magma);
        private int Rot => CountOf(MagicElement.RotFlame);

        // Çürük Alev hem Magma kadar yakar hem zehirler.
        public float BurnSeconds => Fire + Magma + Rot > 0 ? BurnBaseSeconds + BurnSecondsPerFire * (Fire + Magma + Rot) : 0f;
        public int BurnDamagePerSecond => BurnDamagePerFire * Fire + BurnDamagePerMagma * (Magma + Rot);

        public float Slow => Has(MagicElement.Water) ? SlowBase + SlowPerWater * CountOf(MagicElement.Water) : 0f;
        public float SlowSeconds => Has(MagicElement.Water) ? SlowBaseSeconds + SlowSecondsPerWater * CountOf(MagicElement.Water) : 0f;

        public float ArmorBreak => ArmorBreakPerEarth * CountOf(MagicElement.Earth);

        public float BlindSeconds => Has(MagicElement.Steam) ? BlindBaseSeconds + BlindSecondsPerSteam * CountOf(MagicElement.Steam) : 0f;
        public float CloudSeconds => Has(MagicElement.Steam) ? CloudBaseSeconds + CloudSecondsPerSteam * CountOf(MagicElement.Steam) : 0f;

        private int Toxic => CountOf(MagicElement.Poison) + Rot;
        public int PoisonDamagePerSecond => PoisonDamagePerPoison * Toxic;
        public float PoisonSeconds => Toxic > 0 ? PoisonBaseSeconds + PoisonSecondsPerPoison * Toxic : 0f;
        public float HealBlock => Toxic > 0 ? HealBlockSeconds : 0f;

        public float GroundSeconds => Magma > 0 ? GroundBaseSeconds + GroundSecondsPerMagma * Magma : 0f;
        public float GroundRadius => Magma > 0 ? GroundBaseRadius + GroundRadiusPerMagma * Magma : 0f;

        /// <summary>Fırtına: vurulan her düşmandan bu kadar yakındaki düşmana sıçrar.</summary>
        public int ChainJumps => Has(MagicElement.Storm) ? 1 + CountOf(MagicElement.Storm) : 0;

        // Simya'nın üçlüleri.
        public const float StormCloudBaseRadius = 1.4f;
        public const float StormCloudRadiusPer = 0.2f;
        public const float StormCloudSeconds = 4f;
        public const float ObsidianWallSeconds = 5f;
        public const float PrismReachBonus = 0.5f;

        /// <summary>Yıldırım Bulutu'nun yarıçapı (bulut yoksa 0).</summary>
        public float StormCloudRadius => Has(MagicElement.StormCloud)
            ? StormCloudBaseRadius + StormCloudRadiusPer * (Count - 1) : 0f;

        public float StunSeconds => Has(MagicElement.Thunder) ? StunBaseSeconds + StunSecondsPerThunder * CountOf(MagicElement.Thunder) : 0f;
    }
}
