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
        public void NoChaseTimeout_ChargeReach_WalksToFarTargetInsteadOfCharging()
        {
            var t = new BossTuning { maxChaseSeconds = 0f, chargeReach = 7f };
            var walker = new BossPattern(t);
            // Sıradaki saldırı Hücum olsa bile uzaktaki oyuncuya yürür.
            walker.Tick(0f, Near, true);
            walker.Tick(t.slashTelegraph, Near, true);
            walker.Tick(t.slashTelegraph + t.recoverSeconds + 0.01f, Near, true);
            walker.Tick(5f, Near, true);
            walker.Tick(5f + t.slamTelegraph, Near, true);
            walker.Tick(5f + t.slamTelegraph + t.recoverSeconds + 0.01f, Near, true);
            Assert.AreEqual(BossAttack.Charge, walker.NextAttack);
            Assert.AreEqual(BossEvent.None, walker.Tick(10f, 20f, true));
            Assert.AreEqual(BossEvent.None, walker.Tick(60f, 20f, true), "kaçan oyuncuya da hücum etmez, kovalar");
            Assert.IsTrue(walker.WantsToMove);
            Assert.AreEqual(BossEvent.TelegraphStarted, walker.Tick(61f, 6f, true), "7 birim içine girince hücum eder");
            Assert.AreEqual(BossAttack.Charge, walker.CurrentAttack);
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
        public void StunOnWallOff_ChargeIntoWall_JustRecovers()
        {
            var t = new BossTuning { stunOnWall = false, recoverSeconds = 2f };
            var calm = new BossPattern(t);
            calm.Tick(0f, Far, true);
            calm.Tick(t.maxChaseSeconds, Far, true);
            calm.Tick(t.maxChaseSeconds + t.chargeTelegraph + 0.01f, Far, true);
            Assert.AreEqual(BossState.Charging, calm.State);
            calm.EndCharge(5f, hitWall: true);
            Assert.AreEqual(BossState.Recover, calm.State, "sersemlemez, 2 sn duraksar");
            calm.Tick(6.99f, Far, true);
            Assert.AreEqual(BossState.Recover, calm.State);
            calm.Tick(7.01f, Far, true);
            Assert.AreEqual(BossState.Chase, calm.State);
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
        public void EnragedSeconds_CapsTelegraphAndRecovery_ChargeAlwaysStuns()
        {
            var t = new BossTuning
            {
                slashTelegraph = 1f, chargeTelegraph = 1f, recoverSeconds = 2f, stunOnWall = false,
                enragedSeconds = 0.8f, enragedChargeStunSeconds = 3f,
            };
            var enraged = new BossPattern(t);
            enraged.Enrage();
            Assert.AreEqual(BossEvent.TelegraphStarted, enraged.Tick(0f, Near, true));
            Assert.AreEqual(0.8f, enraged.CurrentTelegraphSeconds, 1e-5f);
            Assert.AreEqual(BossEvent.Strike, enraged.Tick(0.8f, Near, true));
            enraged.Tick(0.8f + 0.79f, Near, true);
            Assert.AreEqual(BossState.Recover, enraged.State, "toparlanma da 0.8 sn");
            enraged.Tick(0.8f + 0.81f, Near, true);
            Assert.AreEqual(BossState.Chase, enraged.State);

            // Kaçan oyuncuya hücum: duvara çarpmasa da 3 sn sersemler.
            enraged.Tick(1.61f, Far, true);
            Assert.AreEqual(BossEvent.TelegraphStarted, enraged.Tick(1.61f + t.maxChaseSeconds, Far, true));
            Assert.AreEqual(BossEvent.ChargeStarted, enraged.Tick(1.61f + t.maxChaseSeconds + 0.81f, Far, true));
            var chargeEnd = 6f;
            enraged.EndCharge(chargeEnd, hitWall: false);
            Assert.AreEqual(BossState.Stunned, enraged.State);
            enraged.Tick(chargeEnd + 2.99f, Far, true);
            Assert.AreEqual(BossState.Stunned, enraged.State);
            enraged.Tick(chargeEnd + 3.01f, Far, true);
            Assert.AreEqual(BossState.Chase, enraged.State);
        }

        private static BossTuning MinotaurLike(BossAttack special) => new BossTuning
        {
            slashIsBasic = true,
            slashReach = 2.5f,
            slashTelegraph = 0.4f,
            basicRecoverSeconds = 0.4f,
            specials = new[] { special },
            specialCooldown = 3f,
            recoverSeconds = 2f,
            maxChaseSeconds = 0f,
            enragedTimeScale = 1f,
        };

        [Test]
        public void BasicSlash_EveryPointEightSeconds_SpecialWaitsForCooldown()
        {
            var t = MinotaurLike(BossAttack.Stomp);
            var boss = new BossPattern(t, 0f, 1);
            var strikes = 0;
            // FixedUpdate adımlarıyla 3 sn.
            for (var i = 0; i < 150; i++)
            {
                var e = boss.Tick(i * 0.02f, Near, true);
                if (e == BossEvent.TelegraphStarted)
                    Assert.AreEqual(BossAttack.Slash, boss.CurrentAttack, "özel saldırı 3 sn dolmadan gelmez");
                if (e == BossEvent.Strike)
                    strikes++;
            }
            Assert.AreEqual(4, strikes, "~0.8 sn'de bir normal vuruş");
            Assert.AreEqual(BossEvent.None, boss.Tick(10f, Far, true), "uzaktaysa normal vuruş yok, kovalar");
            Assert.AreEqual(BossEvent.TelegraphStarted, boss.Tick(10.05f, 5f, true), "sütun menzilinde özel saldırı");
            Assert.AreEqual(BossAttack.Stomp, boss.CurrentAttack);
        }

        [Test]
        public void Stomp_FourWaves_ThenTwoSecondPause()
        {
            var t = MinotaurLike(BossAttack.Stomp);
            var boss = new BossPattern(t, 0f, 1);
            Assert.AreEqual(BossEvent.TelegraphStarted, boss.Tick(3f, 5f, true));
            Assert.AreEqual(1.5f, boss.CurrentTelegraphSeconds, 0.001f);
            Assert.AreEqual(BossEvent.Pulse, boss.Tick(4.5f, 5f, true));
            Assert.AreEqual(BossState.Stomping, boss.State);
            Assert.IsFalse(boss.WantsToMove, "sarsıntıda yerinde durur");
            var waves = 1;
            for (var i = 1; i <= 180; i++)
                if (boss.Tick(4.5f + i * 0.02f, 5f, true) == BossEvent.Pulse)
                    waves++;
            Assert.AreEqual(4, waves);
            Assert.AreEqual(BossState.Chase, boss.State, "2 sn duraksama bitti");
            Assert.AreEqual(3, boss.PulseIndex);
        }

        [Test]
        public void Spin_ChasesAndHitsEveryHalfSecond_ForFourSeconds()
        {
            var t = MinotaurLike(BossAttack.Spin);
            var boss = new BossPattern(t, 0f, 1);
            Assert.AreEqual(BossEvent.TelegraphStarted, boss.Tick(3f, Far, true), "dönme her mesafeden başlar");
            Assert.AreEqual(BossEvent.Pulse, boss.Tick(4.5f, Far, true));
            Assert.IsTrue(boss.WantsToMove, "dönerken kovalar");
            var pulses = 1;
            for (var i = 1; i <= 205; i++)
                if (boss.Tick(4.5f + i * 0.02f, Near, true) == BossEvent.Pulse)
                    pulses++;
            Assert.AreEqual(8, pulses, "4 sn, 0.5 sn'de bir darbe");
            Assert.AreEqual(BossState.Recover, boss.State);
            boss.Tick(10.6f, Far, true);
            Assert.AreEqual(BossState.Chase, boss.State);
        }

        [Test]
        public void Spin_ThenStunned_InsteadOfPause()
        {
            var t = MinotaurLike(BossAttack.Spin);
            t.spinStunSeconds = 2f;
            var boss = new BossPattern(t, 0f, 1);
            boss.Tick(3f, Far, true);
            boss.Tick(4.5f, Near, true);
            boss.Tick(8.51f, Near, true);
            Assert.AreEqual(BossState.Stunned, boss.State, "dönme bitince başı döner");
            Assert.IsFalse(boss.WantsToMove);
            boss.Tick(10.49f, Near, true);
            Assert.AreEqual(BossState.Stunned, boss.State);
            boss.Tick(10.52f, Near, true);
            Assert.AreEqual(BossState.Chase, boss.State, "2 sn sonra kendine gelir");
            Assert.AreEqual(BossEvent.TelegraphStarted, boss.Tick(10.6f, Near, true));
            Assert.AreEqual(BossAttack.Slash, boss.CurrentAttack, "sıradaki özel saldırı bekleme süresinden sonra");
        }

        private static void AssertBand(float from, float to, Vector2 band, string message)
        {
            Assert.AreEqual(from, band.x, 0.0001f, message);
            Assert.AreEqual(to, band.y, 0.0001f, message);
        }

        [Test]
        public void Charge_ThenStunned_EvenWithoutHittingAWall()
        {
            var t = MinotaurLike(BossAttack.Charge);
            t.stunOnWall = false;
            t.chargeStunSeconds = 2f;
            t.chargeTelegraph = 1f;
            var boss = new BossPattern(t, 0f, 1);
            Assert.AreEqual(BossEvent.TelegraphStarted, boss.Tick(3f, Far, true));
            Assert.AreEqual(BossEvent.ChargeStarted, boss.Tick(4f, Far, true));
            boss.EndCharge(5f, hitWall: false);
            Assert.AreEqual(BossState.Stunned, boss.State);
            boss.Tick(6.99f, Near, true);
            Assert.AreEqual(BossState.Stunned, boss.State);
            boss.Tick(7.01f, Near, true);
            Assert.AreEqual(BossState.Chase, boss.State);
            Assert.AreEqual(BossEvent.TelegraphStarted, boss.Tick(7.05f, Near, true));
            Assert.AreEqual(BossAttack.Slash, boss.CurrentAttack, "sıradaki özel saldırı bekleme süresinden sonra");
        }

        [Test]
        public void StompWave_TravelsAwayAlongTheColumn()
        {
            // 12 birim/sn, 8 birimlik sütun, 1.5 birim kalınlık.
            AssertBand(0f, 0f, BossController.StompWaveBand(0f, 12f, 8f, 1.5f), "dalga yeni çıktı");
            AssertBand(1.5f, 3f, BossController.StompWaveBand(0.25f, 12f, 8f, 1.5f), "önü 3 birimde");
            AssertBand(6.9f, 8f, BossController.StompWaveBand(0.7f, 12f, 8f, 1.5f), "önü sütunun sonunda durur");
            var done = BossController.StompWaveBand(1f, 12f, 8f, 1.5f);
            Assert.GreaterOrEqual(done.x, done.y, "sütunu geçince biter");
            Assert.AreEqual(1.5f * 0.65f / 12f, BossEffects.BurstDelay(0, 12f), 0.0001f, "patlama, dalganın önü varınca");
            Assert.AreEqual(1.5f * 2.65f / 12f, BossEffects.BurstDelay(2, 12f), 0.0001f);
            Assert.AreEqual(2 * BossEffects.StompBurstDelay, BossEffects.BurstDelay(2, 0f), 0.0001f);
        }

        [Test]
        public void ChargePush_AsideToTheTargetsSide_AndStompPushDistance()
        {
            Assert.AreEqual(Vector2.right, BossController.ChargePushDirection(Vector2.right, new Vector2(1f, 0.2f), false));
            Assert.AreEqual(Vector2.up, BossController.ChargePushDirection(Vector2.right, new Vector2(1f, 0.2f), true));
            Assert.AreEqual(Vector2.down, BossController.ChargePushDirection(Vector2.right, new Vector2(1f, -0.2f), true));
            Assert.AreEqual(2f, Gameplay.Combat.StaggerMath.Distance(BossController.PushSpeed(2f, 0.15f), 0.15f), 0.001f);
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
