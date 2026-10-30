using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyNecromancerTests
    {
        [Test]
        public void Summon_RaisesTwo_CapsAtThree_MinionsCrumbleWhenItDies()
        {
            var parent = new GameObject("Spawned");
            var minion = new GameObject("Minion");
            minion.SetActive(false);
            minion.AddComponent<Health>().Configure(20, Faction.Enemy, 0f);
            var go = new GameObject("Necromancer", typeof(Rigidbody2D));
            go.transform.SetParent(parent.transform);
            var health = go.AddComponent<Health>();
            health.Configure(30, Faction.Enemy, 0f);
            go.AddComponent<EnemyController>();
            var necromancer = go.AddComponent<EnemyNecromancer>();
            necromancer.Configure(minion, null, null);
            // EditMode'da OnEnable çalışmaz: ölüm olayına elle bağlanır.
            typeof(EnemyNecromancer).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance |
                                                           System.Reflection.BindingFlags.NonPublic).Invoke(necromancer, null);
            try
            {
                Assert.AreEqual(EnemyNecromancer.SummonCount, necromancer.Summon());
                Assert.AreEqual(1, necromancer.Summon(), "En fazla 3 yardımcı");
                Assert.AreEqual(0, necromancer.Summon());
                Assert.AreEqual(EnemyNecromancer.MaxMinions, necromancer.AliveMinions);

                health.TakeDamage(new DamageInfo(100, Vector2.right));
                Assert.AreEqual(0, necromancer.AliveMinions, "Efendisi ölünce dağılırlar");
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(minion);
            }
        }
    }
}
