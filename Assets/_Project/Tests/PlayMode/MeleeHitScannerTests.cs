using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class MeleeHitScannerTests
    {
        private readonly List<Health> results = new List<Health>();
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        private int Scan() => MeleeHitScanner.FindTargets(Vector2.zero, Vector2.right, 1.2f, 120f, Faction.Enemy, results);

        [UnityTest]
        public IEnumerator FindsEnemyInFront()
        {
            var enemy = world.CreateTarget(new Vector2(1f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, Scan());
            Assert.AreSame(enemy, results[0]);
        }

        [UnityTest]
        public IEnumerator IgnoresEnemyBehind()
        {
            world.CreateTarget(new Vector2(-1f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, Scan());
        }

        [UnityTest]
        public IEnumerator IgnoresEnemyOutOfRange()
        {
            world.CreateTarget(new Vector2(3f, 0f), Faction.Enemy, kinematic: true);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, Scan());
        }

        [UnityTest]
        public IEnumerator IgnoresOtherFaction()
        {
            world.CreateTarget(new Vector2(1f, 0f), Faction.Player, kinematic: true);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, Scan());
        }

        [UnityTest]
        public IEnumerator IgnoresDeadEnemy()
        {
            var enemy = world.CreateTarget(new Vector2(1f, 0f), Faction.Enemy, kinematic: true);
            enemy.TakeDamage(new DamageInfo(999, Vector2.right));
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, Scan());
        }

        [UnityTest]
        public IEnumerator EnemyWithTwoColliders_IsCountedOnce()
        {
            var enemy = world.CreateTarget(new Vector2(1f, 0f), Faction.Enemy, kinematic: true);
            var child = new GameObject("ExtraCollider");
            child.transform.SetParent(enemy.transform, false);
            child.AddComponent<BoxCollider2D>();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, Scan());
        }
    }
}
