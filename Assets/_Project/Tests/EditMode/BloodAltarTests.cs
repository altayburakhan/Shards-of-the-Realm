using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BloodAltarTests
    {
        [Test]
        public void Sacrifice_CostsTwentyPercent_OnlyOnce_NotWhenTooWeak()
        {
            Assert.AreEqual(20, BloodAltar.CostFor(100));
            Assert.AreEqual(1, BloodAltar.CostFor(3), "En az 1");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.AltarPrefabPath(SandboxSceneBuilder.DefaultRoot));
            Assert.IsNotNull(prefab, "Sunak prefab'ı kurulu");
            var altarGo = Object.Instantiate(prefab);
            var player = new GameObject("Player");
            try
            {
                var health = player.AddComponent<Health>();
                health.Configure(100, Faction.Player, 0f);
                var altar = altarGo.GetComponent<BloodAltar>();
                var used = 0;
                altar.Used += _ => used++;

                health.TakeDamage(new DamageInfo(85, Vector2.right));
                altar.Interact(player);
                Assert.AreEqual(15, health.Current, "Canı yetmezken kan alınmaz");
                Assert.IsFalse(altar.IsUsed);

                health.Heal(85);
                altar.Interact(player);
                Assert.AreEqual(80, health.Current, "Azami canın %20'si");
                Assert.IsTrue(altar.IsUsed);
                Assert.AreEqual(1, used);
                Assert.IsFalse(altar.CanInteract);
                altar.Interact(player);
                Assert.AreEqual(80, health.Current, "Bir kez kullanılır");
            }
            finally
            {
                Object.DestroyImmediate(altarGo);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void ShouldAppear_FromRoomTwo_AboutThirtyPercent()
        {
            var count = 0;
            for (var seed = 0UL; seed < 3000UL; seed++)
            {
                Assert.IsFalse(BloodAltar.ShouldAppear(1, seed), "1. bölümde yok");
                if (BloodAltar.ShouldAppear(BloodAltar.FromRoom, seed))
                    count++;
            }
            Assert.AreEqual(BloodAltar.Chance, count / 3000f, 0.03f);
        }
    }
}
