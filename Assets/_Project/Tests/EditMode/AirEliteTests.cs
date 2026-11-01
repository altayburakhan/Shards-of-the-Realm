using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class AirEliteTests
    {
        [Test]
        public void ApplyStats_FasterAndAttacksMoreOften_WindupUnchanged_SpeedCapped()
        {
            var goblin = ScriptableObject.CreateInstance<EnemyDefinition>();
            goblin.moveSpeed = 3f;
            goblin.attackCooldown = 1f;
            goblin.attackRecovery = 0.4f;
            goblin.attackWindup = 0.4f;
            var bat = ScriptableObject.CreateInstance<EnemyDefinition>();
            bat.moveSpeed = 4f;

            var balance = new DefaultBalance();
            try
            {
                Assert.IsTrue(EnemyElite.ApplyStats(goblin, EliteElement.Air));
                Assert.AreEqual(3f * 1.45f, goblin.moveSpeed, 1e-4f);
                Assert.AreEqual(0.6f, goblin.attackCooldown, 1e-4f);
                Assert.AreEqual(0.24f, goblin.attackRecovery, 1e-4f);
                Assert.AreEqual(0.4f, goblin.attackWindup, 1e-4f, "Uyarı süresi kısalmaz");

                EnemyElite.ApplyStats(bat, EliteElement.Air);
                Assert.AreEqual(4f * 1.15f, bat.moveSpeed, 1e-4f, "Oyuncunun 1.15 katını geçmez");

                var health = goblin.maxHealth;
                Assert.IsTrue(EnemyElite.ApplyStats(goblin, EliteElement.Fire));
                Assert.AreEqual(health * 2, goblin.maxHealth, "Her elit 2 kat canlı");
                Assert.AreEqual(3f * 1.45f, goblin.moveSpeed, 1e-4f, "Ateş hızı değiştirmez");
            }
            finally
            {
                balance.Dispose();
                Object.DestroyImmediate(goblin);
                Object.DestroyImmediate(bat);
            }
        }

        [Test]
        public void AirElite_UsesOwnCopy_SharedDefinitionUnchanged()
        {
            // Kodun varsayılan dengesiyle (Unity'deki ayar dosyasından bağımsız).
            using (new DefaultBalance())
            {
                var shared = ScriptableObject.CreateInstance<EnemyDefinition>();
                shared.moveSpeed = 2f;
                var go = new GameObject("Goblin", typeof(Rigidbody2D));
                go.AddComponent<Health>();
                var controller = go.AddComponent<EnemyController>();
                controller.SetDefinition(shared);

                try
                {
                    go.AddComponent<EnemyElite>().Configure(EliteElement.Air, null);
                    Assert.AreNotSame(shared, controller.Definition);
                    Assert.AreEqual(2.9f, controller.Definition.moveSpeed, 1e-4f);
                    Assert.AreEqual(2f, shared.moveSpeed, 1e-4f, "Ortak tanım değişmez");
                }
                finally
                {
                    Object.DestroyImmediate(go);
                    Object.DestroyImmediate(shared);
                }
            }
        }
    }
}
