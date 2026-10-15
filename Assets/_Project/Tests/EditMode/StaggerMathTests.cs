using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class StaggerMathTests
    {
        [Test]
        public void AtStart_FullPush()
        {
            Assert.AreEqual(new Vector2(6f, 0f), StaggerMath.VelocityAt(new Vector2(6f, 0f), 0f, 0.2f));
        }

        [Test]
        public void Halfway_HalfPush()
        {
            var velocity = StaggerMath.VelocityAt(new Vector2(6f, 0f), 0.1f, 0.2f);
            Assert.AreEqual(3f, velocity.x, 0.0001f);
        }

        [Test]
        public void AfterPush_ZeroVelocity()
        {
            Assert.AreEqual(Vector2.zero, StaggerMath.VelocityAt(new Vector2(6f, 0f), 0.3f, 0.2f));
        }

        [Test]
        public void ZeroDuration_ZeroVelocity()
        {
            Assert.AreEqual(Vector2.zero, StaggerMath.VelocityAt(new Vector2(6f, 0f), 0f, 0f));
        }
    }
}
