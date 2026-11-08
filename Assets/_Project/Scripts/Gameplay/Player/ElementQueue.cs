using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>Büyücünün dört temel elementi (tuşlar 1-4).</summary>
    public enum MagicElement
    {
        Fire,
        Water,
        Lightning,
        Earth,
    }

    /// <summary>
    /// Büyücünün element çubuğu: en fazla Capacity element sırayla dizilir; doluyken yeni element en eskisini düşürür.
    /// Atınca boşalır (MageCasting). Saf C#: kuralları sahnesiz sınanır.
    /// </summary>
    public class ElementQueue
    {
        public const int Capacity = 3;

        private readonly List<MagicElement> elements = new List<MagicElement>(Capacity);

        /// <summary>Çubuk değişti (eklendi, düştü, boşaldı): HUD yenilenir.</summary>
        public event Action Changed;

        public int Count => elements.Count;
        public bool IsEmpty => elements.Count == 0;
        public MagicElement this[int index] => elements[index];
        public IReadOnlyList<MagicElement> Elements => elements;

        /// <summary>Elementi sona ekler; çubuk doluysa en eskisi düşer.</summary>
        public void Add(MagicElement element)
        {
            if (elements.Count >= Capacity)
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
    /// Çubuktan kurulan büyünün değerleri. Element başına ElementDamage hasar; aynı element üst üste güçlenir (etkisi
    /// adediyle büyür), her element büyüyü biraz büyütür ve menzilini uzatır, beklemeyi uzatır (Yıldırım az, Toprak çok).
    /// Hasar tipi baskın elementin (en çok olan; eşitlikte son eklenen). Etkiler:
    /// Ateş yakar, Su yavaşlatır ve iter, Yıldırım hızlı uçar ve az bekletir, Toprak ağır ve yavaş uçar, çok iter ve
    /// fiziksel direnci (zırhı) geçici kırar.
    /// </summary>
    public readonly struct ElementSpell
    {
        public const int ElementDamage = 5;
        /// <summary>Her ek element: büyü bu kadar büyür (oran) ve menzil bu kadar uzar (birim).</summary>
        public const float ScalePerElement = 0.3f;
        public const float RangePerElement = 1.5f;

        // Ateş: yanık (sn ve saniyelik hasar adetle büyür).
        public const float BurnBaseSeconds = 2f;
        public const float BurnSecondsPerFire = 1f;
        public const int BurnDamagePerFire = 1;
        // Su: yavaşlatma ve itme.
        public const float SlowBase = 0.15f;
        public const float SlowPerWater = 0.1f;
        public const float SlowBaseSeconds = 1.5f;
        public const float SlowSecondsPerWater = 0.5f;
        public const float KnockbackPerWater = 1.5f;
        // Toprak: güçlü itme, zırh kırma.
        public const float KnockbackPerEarth = 3f;
        public const float ArmorBreakPerEarth = 0.15f;
        public const float ArmorBreakSeconds = 4f;
        public const string ArmorBreakKey = "mage_earth";

        private readonly int fire, water, lightning, earth;

        public int Count { get; }
        public MagicElement Dominant { get; }

        public ElementSpell(IReadOnlyList<MagicElement> elements)
        {
            fire = water = lightning = earth = 0;
            Count = elements.Count;
            Dominant = Count > 0 ? elements[Count - 1] : MagicElement.Fire;
            var best = 0;
            // Sondan başa: eşitlikte son eklenen kazanır.
            for (var i = Count - 1; i >= 0; i--)
            {
                var n = 0;
                for (var j = 0; j < Count; j++)
                    if (elements[j] == elements[i])
                        n++;
                if (n > best)
                {
                    best = n;
                    Dominant = elements[i];
                }
            }
            foreach (var e in elements)
            {
                switch (e)
                {
                    case MagicElement.Fire: fire++; break;
                    case MagicElement.Water: water++; break;
                    case MagicElement.Lightning: lightning++; break;
                    default: earth++; break;
                }
            }
        }

        public int CountOf(MagicElement element) => element switch
        {
            MagicElement.Fire => fire,
            MagicElement.Water => water,
            MagicElement.Lightning => lightning,
            _ => earth,
        };

        public DamageType Type => TypeOf(Dominant);

        public static DamageType TypeOf(MagicElement element) => element switch
        {
            MagicElement.Fire => DamageType.Fire,
            MagicElement.Water => DamageType.Water,
            MagicElement.Lightning => DamageType.Lightning,
            _ => DamageType.Earth,
        };

        /// <summary>Hasar: element başına ElementDamage, saldırı gücü oranıyla (Güç yükseltmeleri) çarpılır.</summary>
        public int Damage(float powerRatio = 1f) =>
            Math.Max(1, (int)Math.Round(ElementDamage * Count * Math.Max(0f, powerRatio)));

        /// <summary>Bekleme çarpanı (temel atış beklemesiyle çarpılır): her element ekler, Yıldırım az, Toprak çok.</summary>
        public float CooldownFactor => 1f + 0.5f * fire + 0.5f * water + 0.25f * lightning + 0.75f * earth;

        /// <summary>Uçuş hızı çarpanı: elementlerin ortalaması (Yıldırım hızlı, Toprak yavaş).</summary>
        public float SpeedFactor => Count == 0 ? 1f : (1f * fire + 0.9f * water + 1.8f * lightning + 0.7f * earth) / Count;

        public float Scale => 1f + ScalePerElement * (Count - 1);

        public float Range(float baseRange) => baseRange + RangePerElement * (Count - 1);

        public float Knockback(float baseKnockback) => baseKnockback + KnockbackPerWater * water + KnockbackPerEarth * earth;

        public float BurnSeconds => fire > 0 ? BurnBaseSeconds + BurnSecondsPerFire * fire : 0f;
        public int BurnDamagePerSecond => BurnDamagePerFire * fire;
        public float Slow => water > 0 ? SlowBase + SlowPerWater * water : 0f;
        public float SlowSeconds => water > 0 ? SlowBaseSeconds + SlowSecondsPerWater * water : 0f;
        public float ArmorBreak => ArmorBreakPerEarth * earth;
    }
}
