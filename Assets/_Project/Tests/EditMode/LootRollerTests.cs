using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class LootRollerTests
    {
        private ScrollDefinition war, treasure;

        [SetUp]
        public void SetUp()
        {
            war = ScrollDefinition.Create("war", "Savaş");
            treasure = ScrollDefinition.Create("treasure", "Hazine");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(war);
            Object.DestroyImmediate(treasure);
        }

        [Test]
        public void Drops_AreRareForNormalCommonForElite_AndDeterministic()
        {
            var pool = new[] { war, treasure };
            int normal = 0, elite = 0;
            for (var i = 0; i < 1000; i++)
            {
                if (LootRoller.RollDrop(pool, 5UL, i, false) != null) normal++;
                if (LootRoller.RollDrop(pool, 5UL, i, true) != null) elite++;
            }

            Assert.That(normal, Is.InRange(50, 110), "~%8");
            Assert.That(elite, Is.InRange(440, 560), "~%50");
            Assert.AreSame(LootRoller.RollDrop(pool, 5UL, 3, true), LootRoller.RollDrop(pool, 5UL, 3, true));
            Assert.IsNull(LootRoller.RollDrop(new ScrollDefinition[0], 5UL, 3, true), "Havuz boşsa düşmez");
        }

        [Test]
        public void SameSeed_SameLoot()
        {
            var pool = new[] { war, treasure };
            CollectionAssert.AreEqual(LootRoller.RollScrolls(10, pool, 42UL), LootRoller.RollScrolls(10, pool, 42UL));
        }

        [Test]
        public void Loot_ComesFromPool_AndBothTypesAppear()
        {
            var seen = new HashSet<string>();
            foreach (var scroll in LootRoller.RollScrolls(40, new[] { war, treasure }, 7UL))
            {
                Assert.IsTrue(scroll == war || scroll == treasure);
                seen.Add(scroll.id);
            }
            Assert.AreEqual(2, seen.Count);
        }

        [Test]
        public void DifferentSeeds_DifferentLoot()
        {
            var pool = new[] { war, treasure };
            var a = LootRoller.RollScrolls(12, pool, 1UL);
            var b = LootRoller.RollScrolls(12, pool, 2UL);
            CollectionAssert.AreNotEqual(a, b);
        }

        [Test]
        public void EmptyOrNullPool_GivesEmptyChests()
        {
            foreach (var scroll in LootRoller.RollScrolls(3, new ScrollDefinition[0], 1UL))
                Assert.IsNull(scroll);
            Assert.AreEqual(3, LootRoller.RollScrolls(3, null, 1UL).Count);
        }

        [Test]
        public void NullEntriesInPool_AreSkipped()
        {
            foreach (var scroll in LootRoller.RollScrolls(20, new[] { null, war, null }, 3UL))
                Assert.AreSame(war, scroll);
        }

        [Test]
        public void ZeroChests_EmptyList()
        {
            Assert.AreEqual(0, LootRoller.RollScrolls(0, new[] { war }, 1UL).Count);
        }
    
        [Test]
        public void UpgradeOrb_OnlyFromElites_OnePercent_AndBossDropsFourScrolls()
        {
            int normal = 0, elite = 0;
            const int enemies = 20000;
            for (var i = 0; i < enemies; i++)
            {
                if (LootRoller.RollUpgradeOrb(9UL, i, false)) normal++;
                if (LootRoller.RollUpgradeOrb(9UL, i, true)) elite++;
            }
            Assert.AreEqual(0, normal, "Normal düşman özellik küresi düşürmez");
            Assert.AreEqual(LootRoller.EliteUpgradeOrbChance, elite / (float)enemies, 0.004f);

            var scrolls = LootRoller.RollBossScrolls(new[] { war, treasure }, 77UL);
            Assert.AreEqual(4, scrolls.Count);
            CollectionAssert.AreEqual(scrolls, LootRoller.RollBossScrolls(new[] { war, treasure }, 77UL), "Aynı seed aynı parşömenler");
        }
    }
}
