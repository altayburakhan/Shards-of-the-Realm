using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>HitFlash ve DeathHandler testleri.</summary>
    public class HitFlashAndDeathTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        private SpriteRenderer AddSprite(Health health)
        {
            var child = new GameObject("Sprite");
            child.transform.SetParent(health.transform, false);
            return child.AddComponent<SpriteRenderer>();
        }

        [UnityTest]
        public IEnumerator HitFlash_TintsThenRestores()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy);
            var sprite = AddSprite(health);
            var flash = health.gameObject.AddComponent<HitFlash>();

            health.TakeDamage(new DamageInfo(5, Vector2.right));
            Assert.IsTrue(flash.IsFlashing);
            Assert.AreNotEqual(Color.white, sprite.color);

            yield return TestWorld.WaitPhysics(0.2f);
            yield return null;
            Assert.AreEqual(Color.white, sprite.color);
        }

        [UnityTest]
        public IEnumerator HitFlash_ReturnsToCustomBaseColor()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy);
            var sprite = AddSprite(health);
            var flash = health.gameObject.AddComponent<HitFlash>();
            var tint = new Color(1f, 0.5f, 0.5f);

            flash.SetBaseColor(tint);
            Assert.AreEqual(tint, sprite.color);

            health.TakeDamage(new DamageInfo(5, Vector2.right));
            yield return TestWorld.WaitPhysics(0.2f);
            yield return null;

            Assert.AreEqual(tint, sprite.color);
        }

        [Test]
        public void HitFlash_IgnoresZeroDamage()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy);
            AddSprite(health);
            var flash = health.gameObject.AddComponent<HitFlash>();

            health.TakeDamage(new DamageInfo(0, Vector2.right));
            Assert.IsFalse(flash.IsFlashing);
        }

        [UnityTest]
        public IEnumerator Death_WithDelay_DestroysObject()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Enemy);
            health.gameObject.AddComponent<DeathHandler>().Configure(0f);

            health.TakeDamage(new DamageInfo(999, Vector2.right));
            Assert.IsFalse(health.GetComponent<Collider2D>().enabled, "Ceset yolu tıkamamalı");
            yield return null;

            Assert.IsTrue(health == null, "Nesne yok edilmeli");
        }

        [UnityTest]
        public IEnumerator Death_WithoutDelay_DisablesBehavioursButKeepsObject()
        {
            var health = world.CreateTarget(Vector2.zero, Faction.Player);
            var flash = health.gameObject.AddComponent<HitFlash>();
            health.gameObject.AddComponent<DeathHandler>().Configure(-1f, flash);
            health.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(3f, 0f);

            health.TakeDamage(new DamageInfo(999, Vector2.right));
            yield return null;

            Assert.IsTrue(health != null);
            Assert.IsFalse(flash.enabled);
            Assert.AreEqual(Vector2.zero, health.GetComponent<Rigidbody2D>().linearVelocity);
        }
    }
}
