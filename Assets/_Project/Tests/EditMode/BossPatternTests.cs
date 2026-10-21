using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class BossPatternTests
    {
        private const float Near = 1f;
        private const float Far = 10f;

        private BossTuning tuning;
        private BossPattern pattern;
        private float now;

        [SetUp]
        public void SetUp()
        {
            tuning = new BossTuning();
            pattern = new BossPattern(tuning);
            now = 0f;
        }

        private BossEvent TickAt(float time, float distance = Near)
        {
            now = time;
            return pattern.Tick(now, distance, true);
        }

        /// <summary>Uyarıyı başlatır ve sonuna kadar bekler; uyarının sonunda dönen olayı verir.</summary>
        private BossEvent RunAttack(BossAttack expected, float distance = Near)
        {
            Assert.AreEqual(BossEvent.TelegraphStarted, TickAt(now, distance));
            Assert.AreEqual(expected, pattern.CurrentAttack);
            Assert.AreEqual(BossEvent.None, TickAt(now + pattern.CurrentTelegraphSeconds * 0.5f, distance), "Uyarı bitmeden saldırmamalı");
            return TickAt(now + pattern.CurrentTelegraphSeconds, distance);
        }

        private void FinishRecovery() => TickAt(now + tuning.stunSeconds + tuning.recoverSeconds + 0.01f);

        [Test]
        public void Rotation_SlashSlamCharge_EachAfterTelegraph()
        {
            Assert.AreEqual(BossEvent.Strike, RunAttack(BossAttack.Slash));
            FinishRecovery();
            Assert.AreEqual(BossEvent.Strike, RunAttack(BossAttack.Slam));
            FinishRecovery();
            Assert.AreEqual(BossEvent.ChargeStarted, RunAttack(BossAttack.Charge));
            Assert.AreEqual(BossState.Charging, pattern.State);
        }

        [Test]
        public void RandomOrder_PicksEveryAttack_NotAFixedCycle()
        {
            var random = new BossPattern(new BossTuning { randomOrder = true }, 0f, 1234);
            var seen = new System.Collections.Generic.HashSet<BossAttack>();
            var repeated = false;
            var previous = random.NextAttack;
            var t = 0f;
            for (var i = 0; i < 60; i++)
            {
                // Hep yakında: sıradaki saldırı hemen başlar; toparlanma/hücum bitene kadar ilerlet.
                Assert.AreEqual(BossEvent.TelegraphStarted, random.Tick(t, Near, true));
                var attack = random.CurrentAttack;
                seen.Add(attack);
                if (i > 0 && attack == previous)
                    repeated = true;
                previous = attack;
                while (random.State != BossState.Chase)
                {
                    t += 0.1f;
                    random.Tick(t, Near, true);
                }
            }
            Assert.AreEqual(3, seen.Count, "üç saldırı da çıkar");
            Assert.IsTrue(repeated, "sabit Kılıç-Yere Vuruş-Hücum döngüsü değil");
        }

        [Test]
        public void FleeingTarget_GetsChargedAfterChaseTimeout()
        {
            Assert.AreEqual(BossEvent.None, TickAt(0f, Far));
            Assert.IsTrue(pattern.WantsToMove);
            Assert.AreEqual(BossEvent.TelegraphStarted, TickAt(tuning.maxChaseSeconds, Far));
            Assert.AreEqual(BossAttack.Charge, pattern.CurrentAttack);
            Assert.AreEqual(BossAttack.Slash, pattern.NextAttack, "Hücumdan sonra sıra başa döner");
        }

        [Test]
        public void ChargeIntoWall_Stuns_OtherwiseRecoversSooner()
        {
            pattern.Tick(0f, Far, true);
            TickAt(tuning.maxChaseSeconds, Far);
            TickAt(now + tuning.chargeTelegraph, Far);
            Assert.AreEqual(BossState.Charging, pattern.State);

            pattern.EndCharge(now, hitWall: true);
            Assert.AreEqual(BossState.Stunned, pattern.State);
            TickAt(now + tuning.stunSeconds - 0.01f);
            Assert.AreEqual(BossState.Stunned, pattern.State);
            TickAt(now + 0.02f);
            Assert.AreEqual(BossState.Chase, pattern.State);
        }

        [Test]
        public void ChargeWithoutHittingAnything_EndsByItself()
        {
            TickAt(0f, Far);
            TickAt(tuning.maxChaseSeconds, Far);
            TickAt(now + tuning.chargeTelegraph, Far);
            TickAt(now + tuning.chargeMaxSeconds, Far);
            Assert.AreEqual(BossState.Recover, pattern.State);
        }

        [Test]
        public void Enraged_ShortensTelegraph()
        {
            pattern.Enrage();
            TickAt(0f);
            Assert.AreEqual(tuning.slashTelegraph * tuning.enragedTimeScale, pattern.CurrentTelegraphSeconds, 1e-5f);
        }

        [Test]
        public void Dead_StopsActing()
        {
            pattern.Kill();
            Assert.AreEqual(BossEvent.None, TickAt(5f));
            Assert.IsFalse(pattern.WantsToMove);
        }

        [Test]
        public void WallStun_OnlyWhenHittingHeadOn()
        {
            Assert.IsTrue(BossController.IsHeadOn(Vector2.left, Vector2.right));
            Assert.IsFalse(BossController.IsHeadOn(Vector2.right, Vector2.right), "Arkadaki duvardan uzaklaşmak");
            Assert.IsFalse(BossController.IsHeadOn(Vector2.up, Vector2.right), "Duvarı sıyırmak");
        }

        [Test]
        public void HealthBarFraction()
        {
            Assert.AreEqual(0.5f, BossHealthBar.Fraction(150, 300));
            Assert.AreEqual(0f, BossHealthBar.Fraction(-5, 300));
            Assert.AreEqual(0f, BossHealthBar.Fraction(1, 0));
        }
    }
}
