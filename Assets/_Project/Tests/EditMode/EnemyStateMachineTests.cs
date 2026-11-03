using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Enemies;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyStateMachineTests
    {
        private const float Aggro = 5f;
        private const float Range = 1f;
        private const float Windup = 0.4f;
        private const float Recovery = 0.3f;
        private const float AttackCooldown = 1f;
        private const float Epsilon = 0.001f;

        private EnemyStateMachine brain;

        [SetUp]
        public void SetUp() => brain = new EnemyStateMachine(Aggro, Range, Windup, Recovery, AttackCooldown);

        [Test]
        public void StartsIdle()
        {
            Assert.AreEqual(EnemyState.Idle, brain.State);
            Assert.IsFalse(brain.WantsToMove);
        }

        [Test]
        public void TargetFarAway_StaysIdle()
        {
            brain.Tick(0f, 10f, true);
            Assert.AreEqual(EnemyState.Idle, brain.State);
        }

        [Test]
        public void NoiseAlert_ChasesFromFarAndBehindWalls_ThenGivesUp()
        {
            brain.Alert(0f, 6f);
            Assert.AreEqual(EnemyState.Chase, brain.State, "Gürültüyü duyunca gelir");
            brain.Tick(1f, Aggro * 4f, true, canSee: false);
            Assert.AreEqual(EnemyState.Chase, brain.State, "Süre içinde uzaktan ve görmeden de bırakmaz");
            brain.Tick(7f, Aggro * 4f, true, canSee: false);
            Assert.AreEqual(EnemyState.Idle, brain.State, "Süre dolunca uzaktaki oyuncuyu bırakır");
        }

        [Test]
        public void TargetBehindWall_IsNotNoticed()
        {
            brain.Tick(0f, 2f, true, canSee: false);
            Assert.AreEqual(EnemyState.Idle, brain.State);
        }

        [Test]
        public void OnceNoticed_KeepsChasingBehindWalls()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0.1f, 4f, true, canSee: false);
            Assert.AreEqual(EnemyState.Chase, brain.State);
            // Çok uzaklaşınca yine bırakır.
            brain.Tick(0.2f, Aggro * EnemyStateMachine.LeashMultiplier + 0.1f, true, canSee: false);
            Assert.AreEqual(EnemyState.Idle, brain.State);
        }

        [Test]
        public void Alert_StartsChasing_WithoutSight()
        {
            brain.Alert(0f);
            Assert.AreEqual(EnemyState.Chase, brain.State);
        }

        [Test]
        public void Hunting_ChasesFromAnywhere_WithoutSight_AndNeverGivesUp()
        {
            brain.Hunting = true;
            brain.Tick(0f, 40f, true, canSee: false);
            Assert.AreEqual(EnemyState.Chase, brain.State);
            brain.Tick(0.1f, 100f, true, canSee: false);
            Assert.AreEqual(EnemyState.Chase, brain.State, "çok uzakta da bırakmaz");
            brain.Tick(0.2f, 0f, false);
            Assert.AreEqual(EnemyState.Idle, brain.State, "oyuncu öldüyse durur");
        }

        [Test]
        public void CannotAttack_KeepsChasingInsteadOfWindingUp()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0.1f, 0.5f, true, canSee: false, canAttack: false);
            Assert.AreEqual(EnemyState.Chase, brain.State);
            brain.Tick(0.2f, 0.5f, true);
            Assert.AreEqual(EnemyState.Windup, brain.State);
        }

        [Test]
        public void TargetInAggroRange_StartsChasing()
        {
            brain.Tick(0f, 4f, true);
            Assert.AreEqual(EnemyState.Chase, brain.State);
            Assert.IsTrue(brain.WantsToMove);
        }

        [Test]
        public void TargetEscapesBeyondLeash_GivesUp()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0.1f, Aggro * EnemyStateMachine.LeashMultiplier + 0.1f, true);
            Assert.AreEqual(EnemyState.Idle, brain.State);
        }

        [Test]
        public void TargetInAttackRange_WindsUpThenHitsOnce()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0.1f, 0.5f, true);
            Assert.AreEqual(EnemyState.Windup, brain.State);
            Assert.IsFalse(brain.WantsToMove, "Hazırlanırken durmalı");

            Assert.IsFalse(brain.Tick(0.1f + Windup - 0.01f, 0.5f, true), "Hazırlık bitmeden vurmamalı");
            Assert.IsTrue(brain.Tick(0.1f + Windup + Epsilon, 0.5f, true), "Hazırlık bitince vurmalı");
            Assert.AreEqual(EnemyState.Recover, brain.State);
        }

        [Test]
        public void AfterRecovery_ReturnsToChase()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0f, 0.5f, true);
            brain.Tick(Windup + Epsilon, 0.5f, true);
            brain.Tick(Windup + Recovery + 2 * Epsilon, 0.5f, true);
            Assert.AreEqual(EnemyState.Chase, brain.State);
        }

        [Test]
        public void Cooldown_PreventsImmediateSecondAttack()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0f, 0.5f, true);
            brain.Tick(Windup + Epsilon, 0.5f, true);
            brain.Tick(Windup + Recovery + 2 * Epsilon, 0.5f, true);

            brain.Tick(Windup + Recovery + 3 * Epsilon, 0.5f, true);
            Assert.AreEqual(EnemyState.Chase, brain.State, "Bekleme süresi dolmadan yeniden hazırlanmamalı");

            brain.Tick(AttackCooldown, 0.5f, true);
            Assert.AreEqual(EnemyState.Windup, brain.State);
        }

        [Test]
        public void Interrupt_CancelsWindup()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0f, 0.5f, true);
            brain.Interrupt(0.1f);

            Assert.AreEqual(EnemyState.Recover, brain.State);
            Assert.IsFalse(brain.Tick(Windup, 0.5f, true), "İptal edilen saldırı isabet etmemeli");
        }

        [Test]
        public void LosingTarget_ReturnsToIdle()
        {
            brain.Tick(0f, 4f, true);
            brain.Tick(0.1f, 0f, false);
            Assert.AreEqual(EnemyState.Idle, brain.State);
        }

        [Test]
        public void Dead_StaysDead()
        {
            brain.Kill();
            Assert.IsFalse(brain.Tick(0f, 0.5f, true));
            Assert.AreEqual(EnemyState.Dead, brain.State);
        }
    }
}
