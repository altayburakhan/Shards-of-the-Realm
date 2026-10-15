using System;
using System.Collections.Generic;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Seed'li rastgele sayı üreteci (PCG32, pcg-random.org). Aynı seed her zaman aynı diziyi verir.
    /// Harita üretiminde UnityEngine.Random ve System.Random yerine bu kullanılır.
    ///
    /// UYARI: Bu dosyadaki algoritma değişirse aynı seed farklı harita üretir.
    /// </summary>
    public sealed class SeededRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;
        public const ulong DefaultStream = 54UL;

        private readonly ulong increment;
        private ulong state;

        public SeededRandom(ulong seed, ulong stream = DefaultStream)
        {
            unchecked
            {
                state = 0UL;
                increment = (stream << 1) | 1UL;
                NextUInt();
                state += seed;
                NextUInt();
            }
        }

        /// <summary>0 ile uint.MaxValue arası.</summary>
        public uint NextUInt()
        {
            unchecked
            {
                var old = state;
                state = old * Multiplier + increment;
                var xorShifted = (uint)(((old >> 18) ^ old) >> 27);
                var rotation = (int)(old >> 59);
                return (xorShifted >> rotation) | (xorShifted << (-rotation & 31));
            }
        }

        /// <summary>[minInclusive, maxExclusive) aralığında, eşit olasılıklı tamsayı.</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), $"max ({maxExclusive}) min'den ({minInclusive}) büyük olmalı");

            unchecked
            {
                var bound = (uint)((long)maxExclusive - minInclusive);
                // Modulo yanlılığını önlemek için alt kısımdaki eşitsiz bölge reddedilir.
                var threshold = (0u - bound) % bound;
                while (true)
                {
                    var value = NextUInt();
                    if (value >= threshold)
                        return (int)(minInclusive + (long)(value % bound));
                }
            }
        }

        /// <summary>[0, 1) aralığında. 24 bitlik tamsayıdan üretilir, platformdan bağımsızdır.</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>probability (0-1) olasılıkla true.</summary>
        public bool Chance(float probability) => NextFloat() < probability;

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0)
                throw new ArgumentException("Boş listeden seçim yapılamaz", nameof(items));
            return items[Range(0, items.Count)];
        }

        /// <summary>Fisher-Yates karıştırma (yerinde).</summary>
        public void Shuffle<T>(IList<T> items)
        {
            for (var i = items.Count - 1; i > 0; i--)
            {
                var j = Range(0, i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
