using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class AimMathTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void DirectionTo_PointsAtTarget()
        {
            var direction = AimMath.DirectionTo(new Vector2(1f, 1f), new Vector2(1f, 5f), Vector2.right);
            Assert.AreEqual(Vector2.up, direction);
        }

        [Test]
        public void DirectionTo_SamePoint_UsesFallback()
        {
            Assert.AreEqual(Vector2.left, AimMath.DirectionTo(Vector2.one, Vector2.one, Vector2.left));
        }

        [Test]
        public void AngleAndFromAngle_RoundTrip()
        {
            Assert.AreEqual(90f, AimMath.Angle(Vector2.up), Tolerance);
            var back = AimMath.FromAngle(AimMath.Angle(new Vector2(-1f, 1f).normalized));
            Assert.AreEqual(-0.7071f, back.x, 0.001f);
            Assert.AreEqual(0.7071f, back.y, 0.001f);
        }

        [Test]
        public void Swing_SweepsFromOneSideOfAimToTheOther()
        {
            // Sağa (0°) nişan, 120° yay: +60°'den -60°'ye süpürür.
            Assert.AreEqual(60f, AimMath.SwingAngle(0f, 120f, 0f), Tolerance);
            Assert.AreEqual(0f, AimMath.SwingAngle(0f, 120f, 0.5f), Tolerance, "Ortada tam nişan yönünde");
            Assert.AreEqual(-60f, AimMath.SwingAngle(0f, 120f, 1f), Tolerance);
        }

        [Test]
        public void Swing_ProgressIsClamped()
        {
            Assert.AreEqual(-60f, AimMath.SwingAngle(0f, 120f, 5f), Tolerance);
            Assert.AreEqual(60f, AimMath.SwingAngle(0f, 120f, -1f), Tolerance);
        }

        [Test]
        public void SweepSamples_CoverPathInSmallSteps()
        {
            var samples = new System.Collections.Generic.List<float>();
            AimMath.SweepSamples(0f, 1f, 120f, 10f, samples);
            Assert.AreEqual(12, samples.Count, "120 derece / 10 derecelik adım");
            Assert.AreEqual(1f, samples[samples.Count - 1]);

            AimMath.SweepSamples(0.5f, 0.5f, 120f, 10f, samples);
            Assert.AreEqual(0, samples.Count, "İlerleme yoksa bakılacak nokta yok");
        }
    }
}
