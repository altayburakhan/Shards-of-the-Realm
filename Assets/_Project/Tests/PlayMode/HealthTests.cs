using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class HealthTests
    {
        /// <summary>Test için: gelen hasarı yarıya indiren filtre.</summary>
        private class HalfDamageFilter : MonoBehaviour, IIncomingDamageFilter
        {
            public DamageInfo Filter(DamageInfo hit) => hit.With(hit.Amount / 2, hit.Knockback);
        }

        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void TakeDamage_ReducesHealthAndRaisesEvent()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy);
            var reported = -1;
            health.Damaged += (hit, dealt) => reported = dealt;

            Assert.AreEqual(12, health.TakeDamage(new DamageInfo(12, Vector2.right)));
            Assert.AreEqual(38, health.Current);
            Assert.AreEqual(12, reported);
        }

        [Test]
        public void Invulnerability_BlocksSecondHitRightAfter()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy, invulnerability: 0.5f);

            health.TakeDamage(new DamageInfo(10, Vector2.right));
            Assert.AreEqual(0, health.TakeDamage(new DamageInfo(10, Vector2.right)));
            Assert.AreEqual(40, health.Current);
        }

        [UnityTest]
        public IEnumerator Invulnerability_WearsOff()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy, invulnerability: 0.1f);
            health.TakeDamage(new DamageInfo(10, Vector2.right));

            yield return TestWorld.WaitPhysics(0.15f);

            Assert.AreEqual(10, health.TakeDamage(new DamageInfo(10, Vector2.right)));
        }

        [Test]
        public void Died_FiresOnceWhenHealthRunsOut()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy, maxHealth: 20);
            var deaths = 0;
            health.Died += () => deaths++;

            health.TakeDamage(new DamageInfo(50, Vector2.right));
            health.TakeDamage(new DamageInfo(50, Vector2.right));

            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(1, deaths);
        }

        [Test]
        public void Filters_ChangeIncomingDamage()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Player);
            health.gameObject.AddComponent<HalfDamageFilter>();

            Assert.AreEqual(5, health.TakeDamage(new DamageInfo(10, Vector2.right)));
        }

        [Test]
        public void Knockback_StaggersTarget()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy);
            health.TakeDamage(new DamageInfo(1, Vector2.right, 5f));
            Assert.IsTrue(health.GetComponent<Stagger>().IsStaggered);
        }

        [Test]
        public void Heal_RestoresAndRaisesChanged()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Player);
            health.TakeDamage(new DamageInfo(20, Vector2.right));
            var changed = false;
            health.Changed += (current, max) => changed = true;

            Assert.AreEqual(20, health.Heal(50));
            Assert.AreEqual(50, health.Current);
            Assert.IsTrue(changed);
        }
    }
}
