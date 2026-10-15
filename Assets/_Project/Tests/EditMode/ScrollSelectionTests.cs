using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollSelectionTests
    {
        private ScrollDefinition war, treasure;
        private ScrollInventory inventory;
        private ScrollSelection selection;

        [SetUp]
        public void SetUp()
        {
            war = ScrollDefinition.Create("war", "Savaş");
            treasure = ScrollDefinition.Create("treasure", "Hazine");
            inventory = new ScrollInventory();
            inventory.Add(war, 1);
            inventory.Add(treasure, 3);
            selection = new ScrollSelection(inventory);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(war);
            Object.DestroyImmediate(treasure);
        }

        [Test]
        public void CannotSelectMoreThanOwned()
        {
            Assert.IsTrue(selection.TryAdd(war));
            Assert.IsFalse(selection.TryAdd(war), "Tek Savaş var");
            Assert.AreEqual(0, selection.RemainingOf(war));
        }

        [Test]
        public void AtMostThreeSlots()
        {
            selection.TryAdd(treasure);
            selection.TryAdd(treasure);
            selection.TryAdd(treasure);

            Assert.IsTrue(selection.IsFull);
            Assert.IsFalse(selection.TryAdd(war));
            Assert.AreEqual(3, selection.Count);
        }

        [Test]
        public void CanSubmit_OnlyWithTwoOrThree()
        {
            Assert.IsFalse(selection.CanSubmit);
            selection.TryAdd(treasure);
            Assert.IsFalse(selection.CanSubmit);
            selection.TryAdd(war);
            Assert.IsTrue(selection.CanSubmit);
            selection.TryAdd(treasure);
            Assert.IsTrue(selection.CanSubmit);
        }

        [Test]
        public void RemoveAt_FreesTheScrollAgain()
        {
            selection.TryAdd(war);
            Assert.IsTrue(selection.RemoveAt(0));
            Assert.AreEqual(1, selection.RemainingOf(war));
            Assert.IsFalse(selection.RemoveAt(5));
        }

        [Test]
        public void SelectionDoesNotTouchInventory()
        {
            selection.TryAdd(treasure);
            selection.TryAdd(treasure);
            Assert.AreEqual(4, inventory.Count, "Seçim sadece gönderilince harcanır");
        }

        [Test]
        public void Clear_EmptiesSlots()
        {
            selection.TryAdd(treasure);
            selection.Clear();
            Assert.AreEqual(0, selection.Count);
        }
    }
}
