using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PotionTests
    {
        [Test]
        public void Drink_HealsThirtyFivePercent_NotAtFullHealth_CapacityLimited()
        {
            var go = new GameObject("Player");
            try
            {
                var health = go.AddComponent<Health>();
                health.Configure(100, Faction.Player, 0f);
                var belt = go.AddComponent<PotionBelt>();
                Assert.AreEqual(PotionBelt.StartCount, belt.Count, "Run bir iksirle başlar");

                Assert.AreEqual(0, belt.TryDrink(), "Can doluyken içilmez");
                Assert.AreEqual(1, belt.Count);

                health.TakeDamage(new DamageInfo(60, Vector2.right));
                Assert.AreEqual(35, belt.TryDrink(), "Azami canın %35'i");
                Assert.AreEqual(75, health.Current);
                Assert.AreEqual(0, belt.Count);
                Assert.AreEqual(0, belt.TryDrink(), "İksir yokken içilmez");

                Assert.AreEqual(PotionBelt.DefaultCapacity, belt.Capacity);
                Assert.IsTrue(belt.TryAdd());
                Assert.IsFalse(belt.TryAdd(), "Varsayılan en fazla 1");
                belt.SetCapacity(3);
                Assert.IsTrue(belt.TryAdd());
                Assert.IsTrue(belt.TryAdd());
                Assert.IsFalse(belt.TryAdd(), "Kapasite artınca en fazla 3");
                Assert.AreEqual(0, belt.TryDrink(), "Bekleme bitmeden ikincisi içilmez");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Pickup_GoesIntoTheBelt_StaysWhenFull()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.PotionPrefabPath(SandboxSceneBuilder.DefaultRoot));
            Assert.IsNotNull(prefab, "İksir prefab'ı kurulu");
            var player = new GameObject("Player");
            var first = Object.Instantiate(prefab);
            var second = Object.Instantiate(prefab);
            try
            {
                player.AddComponent<Health>().Configure(100, Faction.Player, 0f);
                var belt = player.AddComponent<PotionBelt>();
                belt.SetCount(belt.Capacity - 1);
                Assert.IsTrue(first.GetComponent<PotionPickup>().Collect(player));
                Assert.AreEqual(belt.Capacity, belt.Count);
                Assert.IsFalse(second.GetComponent<PotionPickup>().Collect(player), "Kemer doluyken yerde kalır");
                Assert.IsTrue(second.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(player);
            }
        }
    }
}
