using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class StaggerTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Push_MovesBodyThenStops()
        {
            var go = world.CreateBody("Body", Vector2.zero);
            var stagger = go.AddComponent<Stagger>();

            stagger.Apply(new Vector2(5f, 0f), 0.2f);
            yield return TestWorld.WaitPhysics(0.4f);

            Assert.Greater(go.transform.position.x, 0.2f);
            Assert.IsFalse(stagger.IsStaggered);
        }

        [UnityTest]
        public IEnumerator Stun_LastsLongerThanPush()
        {
            var go = world.CreateBody("Body", Vector2.zero);
            var stagger = go.AddComponent<Stagger>();

            stagger.Apply(Vector2.zero, 0.1f, 0.5f);
            yield return TestWorld.WaitPhysics(0.3f);
            Assert.IsTrue(stagger.IsStaggered);

            yield return TestWorld.WaitPhysics(0.4f);
            Assert.IsFalse(stagger.IsStaggered);
        }

        [UnityTest]
        public IEnumerator PlayerCannotWalkWhileStaggered()
        {
            var combat = world.CreatePlayer(Vector2.zero);
            var movement = combat.GetComponent<PlayerMovement>();
            var stagger = combat.GetComponent<Stagger>();

            stagger.Apply(new Vector2(-4f, 0f), 0.3f);
            movement.SetMoveInput(Vector2.right);
            yield return TestWorld.WaitPhysics(0.25f);

            Assert.Less(combat.transform.position.x, 0f, "Savrulma, yürüme girişini ezmeli");
        }
    }
}
