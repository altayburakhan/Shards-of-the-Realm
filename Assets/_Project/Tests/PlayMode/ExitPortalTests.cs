using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class ExitPortalTests
    {
        private TestWorld world;
        private ExitPortal portal;
        private int reachedCount;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            var go = world.Track(new GameObject("Exit"));
            go.transform.position = new Vector3(5f, 0f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 0.8f);
            portal = go.AddComponent<ExitPortal>();
            reachedCount = 0;
            portal.Reached += () => reachedCount++;
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private GameObject CreateWalker(string tag)
        {
            var walker = world.CreateBody("Walker", Vector2.zero);
            walker.tag = tag;
            return walker;
        }

        private static IEnumerator MoveTo(GameObject walker, Vector2 position)
        {
            walker.GetComponent<Rigidbody2D>().position = position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        [Test]
        public void Collider_IsForcedToTrigger()
        {
            Assert.IsTrue(portal.GetComponent<Collider2D>().isTrigger);
        }

        [UnityTest]
        public IEnumerator Player_TriggersOnce()
        {
            var player = CreateWalker("Player");
            yield return MoveTo(player, new Vector2(5f, 0f));
            yield return MoveTo(player, new Vector2(0f, 0f));
            yield return MoveTo(player, new Vector2(5f, 0f));

            Assert.IsTrue(portal.IsActivated);
            Assert.AreEqual(1, reachedCount, "İkinci girişte tekrar tetiklenmemeli");
        }

        [UnityTest]
        public IEnumerator NonPlayer_DoesNotTrigger()
        {
            var other = CreateWalker("Untagged");
            yield return MoveTo(other, new Vector2(5f, 0f));

            Assert.IsFalse(portal.IsActivated);
            Assert.AreEqual(0, reachedCount);
        }

        [UnityTest]
        public IEnumerator Reset_AllowsTriggeringAgain()
        {
            var player = CreateWalker("Player");
            yield return MoveTo(player, new Vector2(5f, 0f));
            yield return MoveTo(player, new Vector2(0f, 0f));

            portal.ResetPortal();
            yield return MoveTo(player, new Vector2(5f, 0f));

            Assert.AreEqual(2, reachedCount);
        }

        [UnityTest]
        public IEnumerator PlayerWithColliderOnChild_StillCounts()
        {
            var body = world.Track(new GameObject("Player"));
            body.tag = "Player";
            body.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var child = new GameObject("Hitbox");
            child.transform.SetParent(body.transform, false);
            child.AddComponent<CircleCollider2D>().radius = 0.3f;

            yield return MoveTo(body, new Vector2(5f, 0f));
            Assert.AreEqual(1, reachedCount);
        }
    }
}
