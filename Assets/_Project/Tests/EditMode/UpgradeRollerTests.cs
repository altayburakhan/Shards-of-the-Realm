using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class UpgradeRollerTests
    {
        private readonly List<UpgradeDefinition> pool = new List<UpgradeDefinition>();

        [SetUp]
        public void SetUp()
        {
            for (var i = 0; i < 6; i++)
                pool.Add(UpgradeDefinition.Create("u" + i, "U" + i));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var upgrade in pool)
                Object.DestroyImmediate(upgrade);
            pool.Clear();
        }

        [Test]
        public void Offer_HasThreeDifferentUpgrades()
        {
            var offer = UpgradeRoller.Roll(pool, null, 3, 1UL);
            Assert.AreEqual(3, offer.Count);
            CollectionAssert.AllItemsAreUnique(offer);
        }

        [Test]
        public void SameSeed_SameOffer_DifferentSeedsVary()
        {
            CollectionAssert.AreEqual(UpgradeRoller.Roll(pool, null, 3, 5UL), UpgradeRoller.Roll(pool, null, 3, 5UL));

            var offers = new HashSet<string>();
            for (ulong seed = 0; seed < 10; seed++)
                offers.Add(string.Join(",", UpgradeRoller.Roll(pool, null, 3, seed).ConvertAll(u => u.id)));
            Assert.Greater(offers.Count, 3);
        }

        [Test]
        public void OnlyTakeableUpgradesAreOffered()
        {
            var offer = UpgradeRoller.Roll(pool, u => u.id == "u1" || u.id == "u4", 3, 2UL);
            CollectionAssert.AreEquivalent(new[] { pool[1], pool[4] }, offer, "Sadece 2 uygun var");
        }

        [Test]
        public void DuplicateIdsAndNulls_AreIgnored()
        {
            var copy = UpgradeDefinition.Create("u0", "Kopya");
            var offer = UpgradeRoller.Roll(new[] { pool[0], copy, null }, null, 3, 1UL);
            Assert.AreEqual(1, offer.Count);
            Object.DestroyImmediate(copy);
        }

        [Test]
        public void EmptyPool_EmptyOffer()
        {
            Assert.IsEmpty(UpgradeRoller.Roll(null, null, 3, 1UL));
        }
    }
}
