using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class DamageNumberStyleTests
    {
        [Test]
        public void Color_GoesGreenToRed_CritAlwaysRed()
        {
            Assert.AreEqual(DamageNumberStyle.Green, DamageNumberStyle.ColorFor(5, false));
            Assert.AreEqual(DamageNumberStyle.Yellow, DamageNumberStyle.ColorFor(25, false));
            Assert.AreEqual(DamageNumberStyle.Red, DamageNumberStyle.ColorFor(99, false));
            Assert.AreEqual(DamageNumberStyle.CritColor, DamageNumberStyle.ColorFor(5, true));
            Assert.AreEqual("12!", DamageNumberStyle.TextFor(12, true));
            Assert.Greater(DamageNumberStyle.BaseScale(true), DamageNumberStyle.BaseScale(false));
        }

        [Test]
        public void Motion_PopsRisesAndFades()
        {
            Assert.Less(DamageNumberStyle.PopScale(0f), 1f);
            Assert.Greater(DamageNumberStyle.PopScale(0.12f), 1f, "Pop taşmalı");
            Assert.AreEqual(1f, DamageNumberStyle.PopScale(0.5f));
            Assert.Greater(DamageNumberStyle.Offset(0.3f, 0f).y, 0f, "Yukarı sıçramalı");
            Assert.AreEqual(1f, DamageNumberStyle.Alpha(0.1f));
            Assert.AreEqual(0f, DamageNumberStyle.Alpha(DamageNumberStyle.Lifetime));
        }

        [Test]
        public void ShownAmount_IsFullHit_NotClampedToRemainingHealth()
        {
            Assert.AreEqual(10, DamageNumberStyle.ShownAmount(10, 5), "15 canlı düşmana ikinci vuruş 10 yazar, 5 değil");
            Assert.AreEqual(10, DamageNumberStyle.ShownAmount(10, 10));
            Assert.AreEqual(0, DamageNumberStyle.ShownAmount(10, 0), "can düşmediyse yazı yok");
        }

        [Test]
        public void CritFlag_SurvivesDamageFilters()
        {
            var hit = new DamageInfo(10, Vector2.right, 0f, null, critical: true);
            Assert.IsTrue(hit.With(5, 0f).IsCritical);
        }
    }
}
