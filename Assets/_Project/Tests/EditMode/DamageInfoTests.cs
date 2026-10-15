using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class DamageInfoTests
    {
        [Test]
        public void NegativeValues_AreClampedToZero()
        {
            var hit = new DamageInfo(-5, Vector2.right, -2f);
            Assert.AreEqual(0, hit.Amount);
            Assert.AreEqual(0f, hit.Knockback);
        }

        [Test]
        public void Direction_IsNormalized()
        {
            var hit = new DamageInfo(1, new Vector2(3f, 4f));
            Assert.AreEqual(1f, hit.Direction.magnitude, 0.0001f);
        }

        [Test]
        public void ZeroDirection_StaysZero()
        {
            Assert.AreEqual(Vector2.zero, new DamageInfo(1, Vector2.zero).Direction);
        }

        [Test]
        public void With_KeepsDirectionAndSource()
        {
            var source = new GameObject("Source");
            var hit = new DamageInfo(10, Vector2.up, 4f, source).With(3, 1f);

            Assert.AreEqual(3, hit.Amount);
            Assert.AreEqual(1f, hit.Knockback);
            Assert.AreEqual(Vector2.up, hit.Direction);
            Assert.AreSame(source, hit.Source);
            Object.DestroyImmediate(source);
        }
    }
}
