using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MeleeMathTests
    {
        [Test]
        public void TargetInFrontAndInRange_IsHit()
        {
            Assert.IsTrue(MeleeMath.IsInArc(Vector2.zero, Vector2.right, new Vector2(1f, 0f), 1.2f, 120f));
        }

        [Test]
        public void TargetBehind_IsNotHit()
        {
            Assert.IsFalse(MeleeMath.IsInArc(Vector2.zero, Vector2.right, new Vector2(-1f, 0f), 1.2f, 120f));
        }

        [Test]
        public void TargetOutOfRange_IsNotHit()
        {
            Assert.IsFalse(MeleeMath.IsInArc(Vector2.zero, Vector2.right, new Vector2(2f, 0f), 1.2f, 120f));
        }

        [Test]
        public void ArcEdge_IsInclusive()
        {
            var at59Degrees = new Vector2(Mathf.Cos(59f * Mathf.Deg2Rad), Mathf.Sin(59f * Mathf.Deg2Rad));
            var at61Degrees = new Vector2(Mathf.Cos(61f * Mathf.Deg2Rad), Mathf.Sin(61f * Mathf.Deg2Rad));

            Assert.IsTrue(MeleeMath.IsInArc(Vector2.zero, Vector2.right, at59Degrees, 1.2f, 120f));
            Assert.IsFalse(MeleeMath.IsInArc(Vector2.zero, Vector2.right, at61Degrees, 1.2f, 120f));
        }

        [Test]
        public void TargetOnTopOfAttacker_IsHit()
        {
            Assert.IsTrue(MeleeMath.IsInArc(Vector2.one, Vector2.right, Vector2.one, 1f, 10f));
        }

        [Test]
        public void HitFromFront_IsFrontal()
        {
            // Savunan sağa bakıyor, saldıran sağda: vuruş sola doğru gelir.
            Assert.IsTrue(MeleeMath.IsFrontal(Vector2.right, Vector2.left, 150f));
        }

        [Test]
        public void HitFromBehind_IsNotFrontal()
        {
            Assert.IsFalse(MeleeMath.IsFrontal(Vector2.right, Vector2.right, 150f));
        }

        [Test]
        public void Block_ReducesFrontalDamageAndKnockback()
        {
            var hit = new DamageInfo(20, Vector2.left, 8f);
            var blocked = MeleeMath.ApplyBlock(hit, Vector2.right, 0.75f, 150f);

            Assert.AreEqual(5, blocked.Amount);
            Assert.AreEqual(2f, blocked.Knockback, 0.0001f);
        }

        [Test]
        public void Block_DoesNotReduceDamageFromBehind()
        {
            var hit = new DamageInfo(20, Vector2.right, 8f);
            var blocked = MeleeMath.ApplyBlock(hit, Vector2.right, 0.75f, 150f);

            Assert.AreEqual(20, blocked.Amount);
            Assert.AreEqual(8f, blocked.Knockback);
        }
    }
}
