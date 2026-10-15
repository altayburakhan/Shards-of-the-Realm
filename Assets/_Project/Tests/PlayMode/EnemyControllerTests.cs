using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyControllerTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void Definition_SetsHealthAndFaction()
        {
            var enemy = world.CreateEnemy(Vector2.zero, world.CreateDefinition(), null);
            var health = enemy.GetComponent<Health>();

            Assert.AreEqual(30, health.Max);
            Assert.AreEqual(Faction.Enemy, health.Faction);
        }

        [UnityTest]
        public IEnumerator ChasesPlayerInAggroRange()
        {
            var player = world.CreateTarget(new Vector2(3f, 0f), Faction.Player, kinematic: true);
            var enemy = world.CreateEnemy(Vector2.zero, world.CreateDefinition(), player.transform);

            yield return TestWorld.WaitPhysics(0.3f);

            Assert.AreEqual(EnemyState.Chase, enemy.State);
            Assert.Greater(enemy.transform.position.x, 0.3f);
        }

        [UnityTest]
        public IEnumerator IgnoresPlayerOutOfAggroRange()
        {
            var player = world.CreateTarget(new Vector2(10f, 0f), Faction.Player, kinematic: true);
            var enemy = world.CreateEnemy(Vector2.zero, world.CreateDefinition(), player.transform);

            yield return TestWorld.WaitPhysics(0.3f);

            Assert.AreEqual(EnemyState.Idle, enemy.State);
            Assert.AreEqual(0f, enemy.transform.position.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator AttacksPlayerInRange()
        {
            var player = world.CreateTarget(new Vector2(0.7f, 0f), Faction.Player, kinematic: true);
            world.CreateEnemy(Vector2.zero, world.CreateDefinition(), player.transform);

            yield return TestWorld.WaitPhysics(0.5f);

            Assert.AreEqual(40, player.Current);
        }

        [UnityTest]
        public IEnumerator Stun_CancelsAttack()
        {
            var player = world.CreateTarget(new Vector2(0.7f, 0f), Faction.Player, kinematic: true);
            var enemy = world.CreateEnemy(Vector2.zero, world.CreateDefinition(windup: 0.3f), player.transform);

            for (var i = 0; i < 20 && enemy.State != EnemyState.Windup; i++)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(EnemyState.Windup, enemy.State);

            enemy.GetComponent<Stagger>().Apply(Vector2.zero, 0f, 0.4f);
            yield return TestWorld.WaitPhysics(0.35f);

            Assert.AreEqual(50, player.Current, "Sersemleyen düşman vurmamalı");
        }

        [UnityTest]
        public IEnumerator StopsWhenPlayerDies()
        {
            var player = world.CreateTarget(new Vector2(3f, 0f), Faction.Player, kinematic: true);
            var enemy = world.CreateEnemy(Vector2.zero, world.CreateDefinition(), player.transform);
            player.TakeDamage(new DamageInfo(999, Vector2.right));

            yield return TestWorld.WaitPhysics(0.3f);

            Assert.AreNotEqual(EnemyState.Chase, enemy.State);
        }

        [Test]
        public void Death_SwitchesToDeadState()
        {
            var enemy = world.CreateEnemy(Vector2.zero, world.CreateDefinition(), null);
            enemy.GetComponent<Health>().TakeDamage(new DamageInfo(999, Vector2.right));
            Assert.AreEqual(EnemyState.Dead, enemy.State);
        }
    }
}
