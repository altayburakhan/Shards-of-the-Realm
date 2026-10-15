using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void MatchesOfficialPcg32ReferenceOutput()
        {
            // pcg32-demo (pcg-random.org): seed 42, stream 54
            var random = new SeededRandom(42UL, 54UL);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };

            foreach (var value in expected)
                Assert.AreEqual(value, random.NextUInt());
        }

        [Test]
        public void DefaultStream_GoldenValues()
        {
            var random = new SeededRandom(12345UL);
            Assert.AreEqual(4127262169u, random.NextUInt());
            Assert.AreEqual(3468701408u, random.NextUInt());
            Assert.AreEqual(2272573525u, random.NextUInt());
        }

        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new SeededRandom(777UL);
            var b = new SeededRandom(777UL);
            for (var i = 0; i < 1000; i++)
                Assert.AreEqual(a.NextUInt(), b.NextUInt());
        }

        [Test]
        public void DifferentSeed_DifferentSequence()
        {
            var a = new SeededRandom(777UL);
            var b = new SeededRandom(778UL);
            var same = Enumerable.Range(0, 100).Count(_ => a.NextUInt() == b.NextUInt());
            Assert.Less(same, 3);
        }

        [Test]
        public void Range_StaysInBoundsAndHitsBothEnds()
        {
            var random = new SeededRandom(1UL);
            var seen = new HashSet<int>();
            for (var i = 0; i < 10000; i++)
            {
                var value = random.Range(-2, 3);
                Assert.That(value, Is.InRange(-2, 2));
                seen.Add(value);
            }
            CollectionAssert.AreEquivalent(new[] { -2, -1, 0, 1, 2 }, seen);
        }

        [Test]
        public void Range_IsRoughlyUniform()
        {
            var random = new SeededRandom(2UL);
            var counts = new int[6];
            const int draws = 60000;
            for (var i = 0; i < draws; i++)
                counts[random.Range(0, 6)]++;

            foreach (var count in counts)
                Assert.That(count, Is.InRange(draws / 6 * 0.95, draws / 6 * 1.05));
        }

        [Test]
        public void Range_SingleValue_AlwaysReturnsIt()
        {
            var random = new SeededRandom(3UL);
            for (var i = 0; i < 100; i++)
                Assert.AreEqual(7, random.Range(7, 8));
        }

        [Test]
        public void Range_FullIntSpan_DoesNotOverflow()
        {
            var random = new SeededRandom(4UL);
            for (var i = 0; i < 1000; i++)
                Assert.That(random.Range(int.MinValue, int.MaxValue), Is.LessThan(int.MaxValue));
        }

        [Test]
        public void Range_EmptyRange_Throws()
        {
            var random = new SeededRandom(5UL);
            Assert.Throws<ArgumentOutOfRangeException>(() => random.Range(3, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => random.Range(5, 1));
        }

        [Test]
        public void NextFloat_IsBetweenZeroAndOne()
        {
            var random = new SeededRandom(6UL);
            for (var i = 0; i < 10000; i++)
                Assert.That(random.NextFloat(), Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
        }

        [Test]
        public void Chance_ZeroNeverOneAlways()
        {
            var random = new SeededRandom(7UL);
            for (var i = 0; i < 1000; i++)
            {
                Assert.IsFalse(random.Chance(0f));
                Assert.IsTrue(random.Chance(1f));
            }
        }

        [Test]
        public void Chance_ThirtyPercent_IsAboutThirtyPercent()
        {
            var random = new SeededRandom(8UL);
            var hits = Enumerable.Range(0, 20000).Count(_ => random.Chance(0.3f));
            Assert.That(hits, Is.InRange(5700, 6300));
        }

        [Test]
        public void Shuffle_IsPermutationAndDeterministic()
        {
            var a = Enumerable.Range(0, 20).ToList();
            var b = Enumerable.Range(0, 20).ToList();
            new SeededRandom(9UL).Shuffle(a);
            new SeededRandom(9UL).Shuffle(b);

            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 20), a);
            CollectionAssert.AreNotEqual(Enumerable.Range(0, 20), a);
        }

        [Test]
        public void Pick_ReturnsItemFromList()
        {
            var random = new SeededRandom(10UL);
            var items = new[] { "a", "b", "c" };
            for (var i = 0; i < 100; i++)
                CollectionAssert.Contains(items, random.Pick(items));
        }

        [Test]
        public void Pick_EmptyList_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SeededRandom(11UL).Pick(new int[0]));
        }
    }
}
