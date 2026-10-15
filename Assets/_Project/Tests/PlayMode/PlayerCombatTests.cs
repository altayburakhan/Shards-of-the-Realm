using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerCombatTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Attack_DamagesEnemyInFront()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var enemy = world.CreateTarget(new Vector2(0.8f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.TryAttack());
            Assert.AreEqual(1, player.LastHitCount);
            Assert.AreEqual(40, enemy.Current);
        }

        [UnityTest]
        public IEnumerator Attack_MissesEnemyBehind()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var enemy = world.CreateTarget(new Vector2(-0.8f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();

            player.TryAttack();
            Assert.AreEqual(50, enemy.Current);
        }

        [UnityTest]
        public IEnumerator Attack_HasCooldown()
        {
            var player = world.CreatePlayer(Vector2.zero);
            yield return null;

            Assert.IsTrue(player.TryAttack());
            Assert.IsFalse(player.TryAttack(), "Bekleme süresi dolmadan ikinci saldırı olmamalı");

            yield return TestWorld.WaitPhysics(0.4f);
            Assert.IsTrue(player.TryAttack());
        }

        [Test]
        public void Blocking_ReducesDamageFromFrontOnly()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var health = player.GetComponent<Health>();
            player.SetBlocking(true);

            // Oyuncu sağa bakıyor; sağdaki düşmanın vuruşu sola doğru gelir.
            Assert.AreEqual(5, health.TakeDamage(new DamageInfo(20, Vector2.left)));
            Assert.AreEqual(20, health.TakeDamage(new DamageInfo(20, Vector2.right)), "Arkadan gelen vuruş bloklanmamalı");
        }

        [Test]
        public void Blocking_SlowsMovementAndPreventsAttacking()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var movement = player.GetComponent<PlayerMovement>();

            player.SetBlocking(true);
            Assert.Less(movement.SpeedMultiplier, 1f);
            Assert.IsFalse(player.TryAttack());

            player.SetBlocking(false);
            Assert.AreEqual(1f, movement.SpeedMultiplier);
        }

        [UnityTest]
        public IEnumerator ShieldBash_StunsEnemyAndHasCooldown()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var enemy = world.CreateTarget(new Vector2(0.9f, 0f), Faction.Enemy);
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(player.TryShieldBash());
            Assert.AreEqual(1, player.LastHitCount);
            Assert.IsFalse(player.TryShieldBash(), "Kalkan Darbesi bekleme süresinde");

            yield return TestWorld.WaitPhysics(0.6f);
            Assert.IsTrue(enemy.GetComponent<Stagger>().IsStaggered, "Düşman hâlâ sersem olmalı");
            Assert.Greater(enemy.transform.position.x, 1.2f, "Düşman geri itilmiş olmalı");
        }
    }
}
