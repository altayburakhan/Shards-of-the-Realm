using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class LineOfSightTests
    {
        [Test]
        public void SolidStaticThings_BlockSight_MovingAndTriggersDoNot()
        {
            var wall = new GameObject("Wall").AddComponent<BoxCollider2D>();
            var staticBody = new GameObject("Pillar", typeof(Rigidbody2D)).AddComponent<BoxCollider2D>();
            staticBody.attachedRigidbody.bodyType = RigidbodyType2D.Static;
            var mover = new GameObject("Goblin", typeof(Rigidbody2D)).AddComponent<CircleCollider2D>();
            var pit = new GameObject("Pit").AddComponent<BoxCollider2D>();
            pit.isTrigger = true;

            Assert.IsTrue(LineOfSight.Blocks(wall));
            Assert.IsTrue(LineOfSight.Blocks(staticBody));
            Assert.IsFalse(LineOfSight.Blocks(mover), "düşmanlar ve oyuncu görüşü kesmez");
            Assert.IsFalse(LineOfSight.Blocks(pit), "çukur/tuzak görüşü kesmez");

            Object.DestroyImmediate(wall.gameObject);
            Object.DestroyImmediate(staticBody.gameObject);
            Object.DestroyImmediate(mover.gameObject);
            Object.DestroyImmediate(pit.gameObject);
        }
    }
}
