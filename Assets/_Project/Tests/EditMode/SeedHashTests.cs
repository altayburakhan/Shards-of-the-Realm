using NUnit.Framework;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Tests
{
    public class SeedHashTests
    {
        // Sabit değerler bağımsız bir Python uygulamasıyla hesaplandı.
        // Bu testler kırılırsa: aynı seed artık farklı harita üretiyor demektir.

        [Test]
        public void Mix_MatchesSplitMix64Reference()
        {
            Assert.AreEqual(0xE220A8397B1DCDAFUL, SeedHash.Mix(0UL));
        }

        [Test]
        public void Combine_GoldenValues()
        {
            Assert.AreEqual(16171810823986729605UL, SeedHash.Combine(1UL, 2UL));
            Assert.AreEqual(1207559942052091789UL, SeedHash.Combine(12345UL, 3UL, 7UL));
        }

        [Test]
        public void FromString_GoldenValues()
        {
            Assert.AreEqual(5864118022096940260UL, SeedHash.FromString("topology"));
            Assert.AreEqual(14695981039346656037UL, SeedHash.FromString(""));
        }

        [Test]
        public void Combine_IsOrderSensitive()
        {
            Assert.AreNotEqual(SeedHash.Combine(1UL, 2UL), SeedHash.Combine(2UL, 1UL));
        }

        [Test]
        public void Combine_ParamsEqualsChainedCalls()
        {
            var chained = SeedHash.Combine(SeedHash.Combine(10UL, 20UL), 30UL);
            Assert.AreEqual(chained, SeedHash.Combine(10UL, 20UL, 30UL));
        }

        [Test]
        public void SmallInputChange_FlipsManyOutputBits()
        {
            var a = SeedHash.Combine(1UL, 0UL);
            var b = SeedHash.Combine(1UL, 1UL);

            var differentBits = 0;
            for (var diff = a ^ b; diff != 0; diff &= diff - 1)
                differentBits++;

            Assert.Greater(differentBits, 16, "Komşu seed'ler birbirine benzer sonuç vermemeli");
        }

        [Test]
        public void FromString_SameTextSameHash_DifferentTextDifferentHash()
        {
            Assert.AreEqual(SeedHash.FromString("loot"), SeedHash.FromString("loot"));
            Assert.AreNotEqual(SeedHash.FromString("loot"), SeedHash.FromString("spawn"));
        }

        [Test]
        public void FromString_NullIsSameAsEmpty()
        {
            Assert.AreEqual(SeedHash.FromString(""), SeedHash.FromString(null));
        }
    }
}
