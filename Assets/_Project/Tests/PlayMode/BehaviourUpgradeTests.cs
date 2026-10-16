using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Karşı Saldırı, Kana Kana ve StatusTint.</summary>
    public class BehaviourUpgradeTests
    {
        private TestWorld world;
        private PlayerCombat player;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            player = world.CreatePlayer(Vector2.zero); // sağa bakıyor
            player.SetAim(Vector2.right);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator CounterAttack_SuccessfulBlockDoublesNextHit()
        {
            player.gameObject.AddComponent<CounterAttack>();
            var enemy = world.CreateTarget(new Vector2(0.8f, 0f), Faction.Enemy, maxHealth: 100, kinematic: true);
            yield return new WaitForFixedUpdate();

            player.SetBlocking(true);
            player.GetComponent<Health>().TakeDamage(new DamageInfo(10, Vector2.left)); // önden
            player.SetBlocking(false);
            Assert.IsTrue(player.GetComponent<CounterAttack>().IsReady);

            player.TryAttack();
            yield return new WaitForSeconds(player.SwingVisualSeconds + 0.05f); // kılıç savrulurken vurur
            Assert.AreEqual(100 - player.BaseAttackDamage * 2, enemy.Current);
            Assert.IsFalse(player.GetComponent<CounterAttack>().IsReady, "Çarpan tek vuruşta tükenmeli");
        }

        [Test]
        public void CounterAttack_HitFromBehindDoesNotArm()
        {
            var counter = player.gameObject.AddComponent<CounterAttack>();
            player.SetBlocking(true);
            player.GetComponent<Health>().TakeDamage(new DamageInfo(10, Vector2.right)); // arkadan
            Assert.IsFalse(counter.IsReady);
        }

        [UnityTest]
        public IEnumerator KillShield_KillHalvesIncomingDamageBriefly()
        {
            var shield = player.gameObject.AddComponent<KillShield>();
            world.CreateTarget(new Vector2(0.8f, 0f), Faction.Enemy, maxHealth: 1, kinematic: true);
            yield return new WaitForFixedUpdate();

            player.TryAttack();
            yield return new WaitForSeconds(player.SwingVisualSeconds + 0.05f); // kılıç savrulurken vurur
            Assert.IsTrue(shield.IsActive);

            var health = player.GetComponent<Health>();
            Assert.AreEqual(10, health.TakeDamage(new DamageInfo(20, Vector2.left)));
        }

        [Test]
        public void StatusTint_LatestRequestWinsAndReleaseRestores()
        {
            var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(player.transform, false);
            var tint = player.gameObject.AddComponent<StatusTint>();
            var a = new object();
            var b = new object();

            tint.Request(a, Color.red);
            tint.Request(b, Color.blue);
            Assert.AreEqual(Color.blue, tint.Current);

            tint.Release(b);
            Assert.AreEqual(Color.red, tint.Current);
            tint.Release(a);
            Assert.AreEqual(Color.white, tint.Current);
        }

        [Test]
        public void ApplyingBehaviourUpgrade_AddsItsComponent()
        {
            var upgrades = player.gameObject.AddComponent<PlayerUpgrades>();
            var counter = world.Track(UpgradeDefinition.Create("counter_attack", "Karşı Saldırı"));
            counter.effect = UpgradeEffect.CounterAttack;

            upgrades.Apply(counter);
            Assert.IsNotNull(player.GetComponent<CounterAttack>());
        }
    }
}
