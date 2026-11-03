using NUnit.Framework;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class GoldDropsTests
    {
        [Test]
        public void Amounts_FollowTheDesign()
        {
            var dropped = 0;
            for (ulong seed = 0; seed < 200; seed++)
            {
                var gold = GoldDrops.ForEnemy(false, seed);
                Assert.That(gold, Is.EqualTo(1).Or.EqualTo(2), "Normal düşman: 1 ya da 2");
                dropped += gold;
                Assert.AreEqual(5, GoldDrops.ForEnemy(true, seed), "Elit hep 5");
                Assert.AreEqual(GoldDrops.ForEnemy(true, seed), GoldDrops.ForEnemy(true, seed), "Aynı seed aynı altın");
            }
            Assert.AreEqual(240, dropped, 20, "%20'si 2 altın: 200 × 1.2");
            Assert.AreEqual(10, GoldDrops.ForChest(false));
            Assert.AreEqual(20, GoldDrops.ForChest(true));
            Assert.AreEqual(16, GoldDrops.ForRoomClear(8));
            Assert.AreEqual(100, GoldDrops.ForBoss(1), "Deli Asker");
            Assert.AreEqual(200, GoldDrops.ForBoss(2), "Minotor");
        }

        [Test]
        public void Coins_FivesThenOnes()
        {
            CollectionAssert.AreEqual(new[] { 5, 1, 1 }, GoldDrops.Coins(7));
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, GoldDrops.Coins(3));
            CollectionAssert.AreEqual(new[] { 5, 5 }, GoldDrops.Coins(10));
            CollectionAssert.IsEmpty(GoldDrops.Coins(0));
        }

        [Test]
        public void Pickup_FliesToNearbyPlayer_AndCollects()
        {
            var go = new GameObject("Coin");
            var coin = go.AddComponent<GoldPickup>();
            coin.SetValue(5);
            var collected = 0;
            System.Action<int, GoldSource> onCollected = (amount, source) => collected += amount;
            GoldPickup.AnyCollected += onCollected;

            try
            {
                coin.Step(0.1f, new Vector2(5f, 0f));
                Assert.IsFalse(coin.IsAttracted, "Uzaktaki oyuncuya uçmaz");

                coin.Step(0.1f, new Vector2(1.5f, 0f));
                Assert.IsTrue(coin.IsAttracted, "Mıknatıs mesafesinde uçmaya başlar");
                for (var i = 0; i < 30 && go != null; i++)
                    coin.Step(0.05f, new Vector2(1.5f, 0f));
                Assert.AreEqual(5, collected);
                Assert.IsTrue(go == null, "Toplanan para yok olur");
            }
            finally
            {
                GoldPickup.AnyCollected -= onCollected;
                if (go != null)
                    Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CollectAll_TakesEveryCoinOnTheGround()
        {
            var a = new GameObject("A").AddComponent<GoldPickup>();
            var b = new GameObject("B").AddComponent<GoldPickup>();
            b.SetValue(5);
            var collected = 0;
            System.Action<int, GoldSource> onCollected = (amount, source) => collected += amount;
            GoldPickup.AnyCollected += onCollected;

            try
            {
                Assert.AreEqual(6, GoldPickup.CollectAll());
                Assert.AreEqual(6, collected);
                Assert.IsTrue(a == null && b == null, "Toplanan paralar yok olur");
            }
            finally
            {
                GoldPickup.AnyCollected -= onCollected;
                if (a != null) Object.DestroyImmediate(a.gameObject);
                if (b != null) Object.DestroyImmediate(b.gameObject);
            }
        }
    }
}
