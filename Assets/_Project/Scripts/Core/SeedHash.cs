using System.Text;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Birden fazla değeri tek bir seed'e çevirir. Tamamen tamsayı aritmetiği kullanır;
    /// her platformda ve Unity sürümünde aynı sonucu verir.
    ///
    /// Örnek: MapSeed = Combine(runSeed, roomIndex, recipeId, GeneratorVersion)
    ///        topologySeed = Combine(mapSeed, FromString("topology"))
    ///
    /// UYARI: Bu dosyadaki sabitler değişirse aynı seed farklı harita üretir.
    /// </summary>
    public static class SeedHash
    {
        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
        private const ulong FnvOffset = 0xCBF29CE484222325UL;
        private const ulong FnvPrime = 0x100000001B3UL;

        /// <summary>SplitMix64 karıştırıcı: girdideki küçük farkı çıktının tüm bitlerine yayar.</summary>
        public static ulong Mix(ulong value)
        {
            unchecked
            {
                var z = value + GoldenGamma;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>İki değeri birleştirir. Sıra önemlidir: Combine(a, b) != Combine(b, a).</summary>
        public static ulong Combine(ulong a, ulong b) => Mix(a ^ Mix(b));

        /// <summary>Soldan sağa birleştirir: Combine(Combine(a, b), c) ...</summary>
        public static ulong Combine(ulong first, params ulong[] rest)
        {
            var result = first;
            foreach (var value in rest)
                result = Combine(result, value);
            return result;
        }

        /// <summary>Metni sabit bir sayıya çevirir (FNV-1a, UTF-8). string.GetHashCode gibi oturuma göre değişmez.</summary>
        public static ulong FromString(string text)
        {
            unchecked
            {
                var hash = FnvOffset;
                if (string.IsNullOrEmpty(text))
                    return hash;

                foreach (var b in Encoding.UTF8.GetBytes(text))
                {
                    hash ^= b;
                    hash *= FnvPrime;
                }
                return hash;
            }
        }
    }
}
