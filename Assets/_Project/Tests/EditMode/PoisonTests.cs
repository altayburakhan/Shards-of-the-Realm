using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PoisonTests
    {
        private static Health Target(int max)
        {
            var health = new GameObject("Player").AddComponent<Health>();
            health.Configure(max, Faction.Player, 0f);
            return health;
        }

        [Test]
        public void Poison_TwoDamageEveryHalfSecond_ForThreeSeconds()
        {
            var target = Target(100);
            var poison = target.gameObject.AddComponent<Poison>();
            poison.Apply(3f, 2, 0.5f, null);
            Assert.IsTrue(poison.IsPoisoned);

            poison.Tick(0.5f);
            Assert.AreEqual(98, target.Current);
            for (var i = 0; i < 10; i++)
                poison.Tick(0.5f);
            Assert.AreEqual(88, target.Current, "3 sn: 6 tik × 2 = 12");
            Assert.IsFalse(poison.IsPoisoned);

            Object.DestroyImmediate(target.gameObject);
        }

        [Test]
        public void Poison_ReapplyRefreshes_DoesNotStack()
        {
            var target = Target(100);
            var poison = target.gameObject.AddComponent<Poison>();
            poison.Apply(3f, 2, 0.5f, null);
            poison.Tick(2.5f);
            poison.Apply(3f, 2, 0.5f, null);
            poison.Tick(3f);
            Assert.AreEqual(100 - 10 - 12, target.Current, "süre yenilenir, hasar katlanmaz");

            Object.DestroyImmediate(target.gameObject);
        }

        [Test]
        public void PoisonousEnemy_PoisonsWhatItBites()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var go = new GameObject("Bat", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            var bat = go.AddComponent<EnemyController>();
            bat.SetDefinition(definition);
            var target = Target(100);

            bat.Poisons(target);
            Assert.IsFalse(target.TryGetComponent(out Poison _), "zehirsiz düşman zehirlemez");

            definition.poisonSeconds = 3f;
            bat.Poisons(target);
            Assert.IsTrue(target.GetComponent<Poison>().IsPoisoned);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(target.gameObject);
            Object.DestroyImmediate(definition);
        }
    }
}
