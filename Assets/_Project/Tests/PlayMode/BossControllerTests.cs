using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Lanetli Şövalye: uyarı görünür, sonra saldırı oyuncuya iner; can yarıya inince öfkelenir.</summary>
    public class BossControllerTests
    {
        private TestWorld world;
        private PlayerCombat player;
        private BossController boss;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            player = world.CreatePlayer(Vector2.zero);

            var go = world.Track(new GameObject("Boss"));
            go.transform.position = new Vector3(1.5f, 0f, 0f);
            go.AddComponent<Rigidbody2D>();
            go.AddComponent<CircleCollider2D>().radius = 0.6f;
            go.AddComponent<Health>();
            new GameObject("Sprite").AddComponent<SpriteRenderer>().transform.SetParent(go.transform, false);
            boss = go.AddComponent<BossController>();
            boss.Target = player.transform;
            boss.Tuning.slashTelegraph = 0.1f;
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Slash_ShowsTelegraphThenDamagesPlayer()
        {
            var playerHealth = player.GetComponent<Health>();
            var before = playerHealth.Current;
            var telegraphSeen = false;
            boss.TelegraphStarted += attack => telegraphSeen = boss.IsTelegraphVisible && attack == BossAttack.Slash;

            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(telegraphSeen);
            Assert.IsFalse(boss.IsTelegraphVisible, "Saldırı inince uyarı kalkmalı");
            Assert.AreEqual(before - boss.SlashDamage, playerHealth.Current);
        }

        [Test]
        public void HalfHealth_Enrages()
        {
            var enraged = 0;
            boss.Enraged += () => enraged++;
            boss.Health.TakeDamage(new DamageInfo(boss.Health.Max / 2, Vector2.right));
            Assert.IsTrue(boss.Pattern.IsEnraged);
            Assert.AreEqual(1, enraged);
        }
    }
}
