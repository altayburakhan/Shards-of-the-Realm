using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EarthEliteTests
    {
        [Test]
        public void EarthDamage_ThirtyPercentLess_AtLeastOne()
        {
            Assert.AreEqual(7, EnemyElite.EarthDamage(10));
            Assert.AreEqual(14, EnemyElite.EarthDamage(20));
            Assert.AreEqual(1, EnemyElite.EarthDamage(1), "Vuruş hep en az 1 hasar verir");
            Assert.AreEqual(0, EnemyElite.EarthDamage(0));
        }

        [Test]
        public void EarthElite_MoreHealth_TakesLessDamage_SharedDefinitionUnchanged()
        {
            var shared = ScriptableObject.CreateInstance<EnemyDefinition>();
            shared.maxHealth = 30;
            var go = new GameObject("Skeleton", typeof(Rigidbody2D));
            var health = go.AddComponent<Health>();
            var controller = go.AddComponent<EnemyController>();
            controller.SetDefinition(shared);

            var balance = new DefaultBalance();
            try
            {
                go.AddComponent<EnemyElite>().Configure(EliteElement.Earth, null);
                Assert.AreEqual(84, controller.Definition.maxHealth, "30 × 2.8");
                Assert.AreEqual(30, shared.maxHealth, "Ortak tanım değişmez");

                health.Configure(controller.Definition.maxHealth, Faction.Enemy, 0f);
                health.TakeDamage(new DamageInfo(10, Vector2.right));
                Assert.AreEqual(77, health.Current, "10'luk vuruş 7 hasar verir");
            }
            finally
            {
                balance.Dispose();
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(shared);
            }
        }

        [Test]
        public void OtherElements_TakeFullDamage()
        {
            var go = new GameObject("Goblin", typeof(Rigidbody2D));
            var health = go.AddComponent<Health>();
            go.AddComponent<EnemyController>();
            health.Configure(100, Faction.Enemy, 0f);

            try
            {
                go.AddComponent<EnemyElite>().Configure(EliteElement.Fire, null);
                health.TakeDamage(new DamageInfo(10, Vector2.right));
                Assert.AreEqual(90, health.Current);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
