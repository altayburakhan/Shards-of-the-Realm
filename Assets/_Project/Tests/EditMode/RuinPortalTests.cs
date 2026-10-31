using NUnit.Framework;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class RuinPortalTests
    {
        [Test]
        public void Portal_SendsToPartner_ThenBothRest()
        {
            var a = new GameObject("A", typeof(CircleCollider2D)).AddComponent<RuinPortal>();
            var b = new GameObject("B", typeof(CircleCollider2D)).AddComponent<RuinPortal>();
            var player = new GameObject("Player");
            try
            {
                a.transform.position = new Vector3(1f, 1f, 0f);
                b.transform.position = new Vector3(30f, 12f, 0f);
                RuinPortal.Link(a, b);
                Assert.AreSame(b, a.Partner);
                Assert.IsTrue(a.Teleport(player.transform));
                Assert.AreEqual(b.transform.position, player.transform.position, "Eşine ışınlanır");
                Assert.IsFalse(b.Teleport(player.transform), "Hemen geri dönmez (iki kapı da dinlenir)");
            }
            finally
            {
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(b.gameObject);
                Object.DestroyImmediate(player);
            }
        }
    }
}
