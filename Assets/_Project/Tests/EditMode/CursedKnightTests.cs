using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Lanetli Şövalye (Dusman_Listesi.txt, boss 3): kılıç serisi, hamle, mühür, kalkan ve kalkan fırlatma.</summary>
    public class CursedKnightTests
    {
        private static BossTuning Tuning() => new BossTuning
        {
            slashIsBasic = true,
            slashReach = 2.2f,
            slashTelegraph = 0.6f,
            basicComboHits = 3,
            enragedComboHits = 4,
            comboGapSeconds = 0.4f,
            basicRecoverSeconds = 1.2f,
            specialCooldown = 4f,
            specials = new[] { BossAttack.Lunge },
            lungeTelegraph = 1f,
            lungeSeconds = 0.4f,
            enragedLungeRepeats = 1,
            recoverSeconds = 1f,
            throwShieldOnEnrage = true,
            throwTelegraph = 0.8f,
            enragedSeconds = 0f,
            enragedTimeScale = 1f,
        };

        [Test]
        public void SwordSeries_StrikesThreeTimes_ThenRecovers_FourWhenEnraged()
        {
            var pattern = new BossPattern(Tuning());
            int Series(BossPattern p, float start)
            {
                var strikes = 0;
                for (var t = start; t < start + 4f; t += 0.05f)
                {
                    if (p.Tick(t, 1f, true) == BossEvent.Strike)
                        strikes++;
                    if (p.State == BossState.Recover)
                        return strikes;
                }
                return strikes;
            }
            Assert.AreEqual(3, Series(pattern, 0f), "3 vuruşluk seri, sonra toparlanma");

            var enraged = new BossPattern(Tuning());
            enraged.Enrage();
            // Öfkenin ilk saldırısı kalkan fırlatmadır.
            Assert.AreEqual(BossEvent.TelegraphStarted, enraged.Tick(0f, 1f, true));
            Assert.AreEqual(BossAttack.ShieldThrow, enraged.CurrentAttack);
            Assert.AreEqual(BossEvent.Strike, enraged.Tick(0.81f, 1f, true));
            Assert.AreEqual(4, Series(enraged, 3f), "öfkede 4 vuruş");
        }

        [Test]
        public void Lunge_IsShort_AndRepeatsOnceWhenEnraged()
        {
            var pattern = new BossPattern(Tuning());
            // Özel saldırı hazır olana kadar uzaktaki oyuncuya bir şey yapmaz (kılıç menzili dışında).
            Assert.AreEqual(BossEvent.None, pattern.Tick(1f, 6f, true));
            Assert.AreEqual(BossEvent.TelegraphStarted, pattern.Tick(4f, 6f, true));
            Assert.AreEqual(BossAttack.Lunge, pattern.CurrentAttack);
            Assert.AreEqual(BossEvent.ChargeStarted, pattern.Tick(5.01f, 6f, true));
            pattern.Tick(5.42f, 6f, true);
            Assert.AreEqual(BossState.Recover, pattern.State, "öfkesiz: tek hamle (0.4 sn)");

            var enraged = new BossPattern(Tuning());
            enraged.Enrage();
            enraged.Tick(0f, 6f, true);
            enraged.Tick(0.81f, 6f, true);
            for (var t = 0.81f; t < 7f && enraged.State != BossState.Charging; t += 0.05f)
                enraged.Tick(t, 6f, true);
            Assert.AreEqual(BossState.Charging, enraged.State);
            enraged.EndCharge(10f, hitWall: false);
            Assert.AreEqual(BossState.Telegraph, enraged.State, "öfkede ikinci hamle gelir");
            Assert.IsTrue(enraged.TakeRelunge());
            Assert.IsFalse(enraged.TakeRelunge(), "bir kez bildirilir");
            Assert.AreEqual(BossEvent.ChargeStarted, enraged.Tick(11f, 6f, true));
            enraged.EndCharge(11.2f, hitWall: true);
            Assert.AreEqual(BossState.Recover, enraged.State, "iki hamleden sonra toparlanır");
        }

        [Test]
        public void Hex_AmplifiesHits_ForItsDuration()
        {
            var go = new GameObject("Player");
            try
            {
                var health = go.AddComponent<Health>();
                health.Configure(100, Faction.Player, 0f);
                var hex = Hex.Apply(go, 5f, 0.2f);
                Assert.AreEqual(12, health.TakeDamage(new DamageInfo(10, Vector2.right)), "+%20");
                hex.Tick(5f);
                Assert.IsFalse(hex.IsActive);
                Assert.AreEqual(10, health.TakeDamage(new DamageInfo(10, Vector2.right)), "süre bitti");
                Assert.AreEqual(30, Hex.Amplify(25, 0.2f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Shield_BlocksOnlyFromTheFront()
        {
            Assert.IsTrue(BossShield.IsFrontal(Vector2.left, Vector2.right, 140f), "önden (saldıran sağda, boss sağa bakıyor)");
            Assert.IsFalse(BossShield.IsFrontal(Vector2.right, Vector2.right, 140f), "arkadan");
            Assert.IsFalse(BossShield.IsFrontal(Vector2.up, Vector2.right, 140f), "yandan");
        }

        [Test]
        public void CursedGround_HurtsPlayerStandingInIt_ThenFades()
        {
            var player = new GameObject("Player");
            CursedGround ground = null;
            try
            {
                var health = player.AddComponent<Health>();
                health.Configure(100, Faction.Player, 0f);
                player.AddComponent<CircleCollider2D>().radius = 0.3f;
                ground = CursedGround.Create(Vector2.zero, 0.6f, 3f, 4, 0.5f, null);
                Physics2D.SyncTransforms();
                ground.Tick(0.3f);
                Assert.AreEqual(100, health.Current, "ilk vuruş bir tick sonra");
                ground.Tick(0.25f);
                Assert.AreEqual(96, health.Current, "0.5 sn'de bir 4 hasar");
                player.transform.position = Vector3.right * 3f;
                Physics2D.SyncTransforms();
                ground.Tick(0.5f);
                Assert.AreEqual(96, health.Current, "dışarıda vurmaz");
            }
            finally
            {
                Object.DestroyImmediate(player);
                if (ground != null)
                    Object.DestroyImmediate(ground.gameObject);
            }
        }

        [Test]
        public void ThrownShield_GoesOut_ComesBack_HitsOncePerPass()
        {
            var owner = new GameObject("Knight");
            var player = new GameObject("Player");
            ShieldBoomerang shield = null;
            try
            {
                var health = player.AddComponent<Health>();
                health.Configure(200, Faction.Player, 0f);
                player.AddComponent<CircleCollider2D>().radius = 0.3f;
                player.transform.position = Vector3.right * 3f;
                shield = ShieldBoomerang.Launch(owner.transform, Vector2.right, 7f, 10f, 30, 0f, null);
                for (var i = 0; i < 200 && shield != null && !shield.IsReturning; i++)
                {
                    shield.Tick(0.02f);
                    Physics2D.SyncTransforms();
                }
                Assert.IsTrue(shield.IsReturning, "7 birim sonra döner");
                Assert.AreEqual(170, health.Current, "gidişte bir kez");
                for (var i = 0; i < 200 && shield != null && shield.transform.position.x > 0.5f; i++)
                {
                    shield.Tick(0.02f);
                    Physics2D.SyncTransforms();
                }
                Assert.AreEqual(140, health.Current, "dönüşte bir kez daha");
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(player);
                if (shield != null)
                    Object.DestroyImmediate(shield.gameObject);
            }
        }
    }
}
