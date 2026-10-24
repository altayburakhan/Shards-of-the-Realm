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
            goblin.moveSpeed = 3.2f;
            goblin.attackCooldown = 1f;
            goblin.attackRecovery = 0.4f;
            goblin.attackWindup = 0.4f;
            var bat = ScriptableObject.CreateInstance<EnemyDefinition>();
            bat.moveSpeed = 4f;

            try
            {
                Assert.IsTrue(EnemyElite.ApplyStats(goblin, EliteElement.Air));
                Assert.AreEqual(3.2f * 1.35f, goblin.moveSpeed, 1e-4f);
                Assert.AreEqual(0.65f, goblin.attackCooldown, 1e-4f);
                Assert.AreEqual(0.26f, goblin.attackRecovery, 1e-4f);
                Assert.AreEqual(0.4f, goblin.attackWindup, 1e-4f, "Uyarı süresi kısalmaz");

                EnemyElite.ApplyStats(bat, EliteElement.Air);
                Assert.AreEqual(4f * 1.15f, bat.moveSpeed, 1e-4f, "Oyuncunun 1.15 katını geçmez");

                Assert.IsFalse(EnemyElite.ApplyStats(goblin, EliteElement.Fire), "Ateş değerleri değiştirmez");
            }
            finally
            {
                Object.DestroyImmediate(goblin);
                Object.DestroyImmediate(bat);
            }
        }

        [Test]
        public void AirElite_UsesOwnCopy_SharedDefinitionUnchanged()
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
                Assert.AreEqual(2.7f, controller.Definition.moveSpeed, 1e-4f);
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
