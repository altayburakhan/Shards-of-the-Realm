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
        public void Sacrifice_CostsQuarter_OnlyOnce_NeverKills()
        {
            Assert.AreEqual(25, BloodAltar.CostFor(100));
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

                health.TakeDamage(new DamageInfo(75, Vector2.right));
                altar.Interact(player);
                Assert.AreEqual(25, health.Current, "Bedel kadar can varsa da feda edilmez (ölürdü)");
                Assert.IsFalse(altar.IsUsed);

                health.Heal(1);
                // Lanet alınan hasarı artırır ama bedeli büyütmez.
                Hex.Apply(player, 5f, 0.2f);
                altar.Interact(player);
                Assert.AreEqual(1, health.Current, "Tam %25 alınır, lanet işlemez");
                Assert.IsFalse(health.IsDead);
                Assert.IsTrue(altar.IsUsed);
                Assert.AreEqual(1, used);
                Assert.IsFalse(altar.CanInteract);
                altar.Interact(player);
                Assert.AreEqual(1, health.Current, "Bir kez kullanılır");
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
