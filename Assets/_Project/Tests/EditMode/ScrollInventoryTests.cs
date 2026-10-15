using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using Object = UnityEngine.Object;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollInventoryTests
    {
        private readonly List<ScrollDefinition> created = new List<ScrollDefinition>();
        private ScrollInventory inventory;
        private ScrollDefinition war, treasure, mystery, exploration;
        private int changedCount;

        [SetUp]
        public void SetUp()
        {
            war = Make("war");
            treasure = Make("treasure");
            mystery = Make("mystery");
            exploration = Make("exploration");
            inventory = new ScrollInventory();
            changedCount = 0;
            inventory.Changed += () => changedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var scroll in created)
                Object.DestroyImmediate(scroll);
            created.Clear();
        }

        private ScrollDefinition Make(string id)
        {
            var scroll = ScrollDefinition.Create(id, id);
            created.Add(scroll);
            return scroll;
        }

        [Test]
        public void NewInventory_IsEmptyAndCannotCombine()
        {
            Assert.AreEqual(0, inventory.Count);
            Assert.IsFalse(inventory.CanCombine);
        }

        [Test]
        public void Add_AccumulatesWithoutLimit()
        {
            inventory.Add(treasure, 25);
            inventory.Add(war);

            Assert.AreEqual(26, inventory.Count);
            Assert.AreEqual(25, inventory.CountOf(treasure));
            Assert.AreEqual(1, inventory.CountOf("war"));
            Assert.AreEqual(2, changedCount);
        }

        [Test]
        public void Add_NullThrows_ZeroIgnored()
        {
            Assert.Throws<ArgumentNullException>(() => inventory.Add(null));
            inventory.Add(war, 0);
            Assert.AreEqual(0, inventory.Count);
            Assert.AreEqual(0, changedCount);
        }

        [Test]
        public void CanCombine_NeedsAtLeastTwo()
        {
            inventory.Add(war);
            Assert.IsFalse(inventory.CanCombine);
            inventory.Add(war);
            Assert.IsTrue(inventory.CanCombine);
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        public void SelectionSize(int count, bool valid)
        {
            Assert.AreEqual(valid, ScrollInventory.IsValidSelectionSize(count));
        }

        [Test]
        public void Consume_RemovesExactlyTheSelection()
        {
            inventory.Add(treasure, 3);
            inventory.Add(war, 2);

            Assert.IsTrue(inventory.TryConsume(new[] { treasure, treasure, war }));

            Assert.AreEqual(1, inventory.CountOf(treasure));
            Assert.AreEqual(1, inventory.CountOf(war));
            Assert.AreEqual(2, inventory.Count);
        }

        [Test]
        public void Consume_SameTypeTwice_Allowed()
        {
            inventory.Add(treasure, 2);
            Assert.IsTrue(inventory.TryConsume(new[] { treasure, treasure }));
            Assert.AreEqual(0, inventory.Count);
        }

        [Test]
        public void Consume_TooFewOrTooMany_ChangesNothing()
        {
            inventory.Add(war, 5);
            changedCount = 0;

            Assert.IsFalse(inventory.TryConsume(new[] { war }));
            Assert.IsFalse(inventory.TryConsume(new[] { war, war, war, war }));

            Assert.AreEqual(5, inventory.Count);
            Assert.AreEqual(0, changedCount);
        }

        [Test]
        public void Consume_MissingScroll_ChangesNothing()
        {
            inventory.Add(treasure);
            inventory.Add(war);

            Assert.IsFalse(inventory.TryConsume(new[] { treasure, treasure }), "Tek Hazine varken iki Hazine harcanamaz");
            Assert.IsFalse(inventory.TryConsume(new[] { war, mystery }));
            Assert.AreEqual(2, inventory.Count);
        }

        [Test]
        public void Consume_NullEntries_Rejected()
        {
            inventory.Add(war, 3);
            Assert.IsFalse(inventory.TryConsume(new[] { war, null }));
            Assert.IsFalse(inventory.TryConsume(null));
            Assert.AreEqual(3, inventory.Count);
        }

        [Test]
        public void ScrollsAreMatchedById()
        {
            var otherCopyOfWar = Make("war");
            inventory.Add(war, 2);

            Assert.AreEqual(2, inventory.CountOf(otherCopyOfWar));
            Assert.IsTrue(inventory.TryConsume(new[] { otherCopyOfWar, otherCopyOfWar }));
        }

        [Test]
        public void Grouped_CountsPerTypeInStableOrder()
        {
            inventory.Add(war);
            inventory.Add(treasure, 2);
            inventory.Add(exploration);
            inventory.Add(war);

            var groups = inventory.Grouped();

            CollectionAssert.AreEqual(new[] { "exploration", "treasure", "war" }, groups.ConvertAll(g => g.scroll.id));
            CollectionAssert.AreEqual(new[] { 1, 2, 2 }, groups.ConvertAll(g => g.count));
        }

        [Test]
        public void Clear_EmptiesAndNotifiesOnce()
        {
            inventory.Add(war, 3);
            changedCount = 0;

            inventory.Clear();
            inventory.Clear();

            Assert.AreEqual(0, inventory.Count);
            Assert.AreEqual(1, changedCount);
        }
    }
}
