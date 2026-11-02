using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Lanetli Şövalye (Dusman_Listesi.txt, boss 3): ön kalkan, yankılı kılıç, hayalet yansımalar, lanetli kılıç yağmuru,
    /// ruh zinciri ve öfkede kalkan fırlatma.
    /// </summary>
    public class CursedKnightTests
    {
        private static BossTuning Tuning() => new BossTuning
        {
            slashIsBasic = true,
            slashReach = 2.2f,
            slashTelegraph = 0.6f,
            basicRecoverSeconds = 1.2f,
            specialCooldown = 4f,
            specials = new[] { BossAttack.SoulChain },
            chainTelegraph = 0.8f,
            chainReach = 8f,
            recoverSeconds = 1f,
            throwShieldOnEnrage = true,
            throwTelegraph = 0.8f,
            enragedTimeScale = 1f,
        };

        private static GameObject Player(Vector2 at, int health = 200)
        {
            var player = new GameObject("Player", typeof(Rigidbody2D));
            player.GetComponent<Rigidbody2D>().gravityScale = 0f;
            player.AddComponent<Health>().Configure(health, Faction.Player, 0f);
            player.AddComponent<CircleCollider2D>().radius = 0.3f;
            player.transform.position = at;
            Physics2D.SyncTransforms();
            return player;
        }

        [Test]
        public void Enrage_ThrowsShieldFirst_ThenSoulChainWhenReady()
        {
            var pattern = new BossPattern(Tuning());
            Assert.AreEqual(BossEvent.None, pattern.Tick(1f, 6f, true), "kılıç menzili dışında, özel saldırı hazır değil");
            Assert.AreEqual(BossEvent.TelegraphStarted, pattern.Tick(4f, 6f, true));
            Assert.AreEqual(BossAttack.SoulChain, pattern.CurrentAttack);
            Assert.AreEqual(BossEvent.Strike, pattern.Tick(4.81f, 6f, true));
            Assert.AreEqual(BossEvent.None, pattern.Tick(5f, 9f, true), "zincir menzili dışında");

            var enraged = new BossPattern(Tuning());
            enraged.Enrage();
            Assert.AreEqual(BossEvent.TelegraphStarted, enraged.Tick(0f, 1f, true));
            Assert.AreEqual(BossAttack.ShieldThrow, enraged.CurrentAttack);
        }

        [Test]
        public void SlashEcho_HitsTheSameConeLater()
        {
            var player = Player(Vector2.right * 1.5f);
            SlashEcho echo = null;
            try
            {
                var health = player.GetComponent<Health>();
                echo = SlashEcho.Create(Vector2.zero, Vector2.right, 2.2f, 120f, 0.7f, 20, 0f, null);
                echo.Tick(0.5f);
                Assert.AreEqual(200, health.Current, "yankı henüz inmedi");
                echo.Tick(0.25f);
                Assert.IsTrue(echo.HasStruck);
                Assert.AreEqual(180, health.Current, "aynı koniye 20 hasar");
            }
            finally
            {
                Object.DestroyImmediate(player);
                if (echo != null)
                    Object.DestroyImmediate(echo.gameObject);
            }
        }

        [Test]
        public void Phantoms_SurroundThePlayer_AndCrossThroughIt()
        {
            var points = PhantomKnight.Ring(Vector2.zero, 3, 2.6f, 0f);
            Assert.AreEqual(3, points.Length);
            foreach (var point in points)
                Assert.AreEqual(2.6f, point.magnitude, 1e-4f, "oyuncudan eşit uzaklıkta");
            Assert.AreEqual(120f, Vector2.Angle(points[0], points[1]), 0.01f, "eşit aralıklı");

            var player = Player(Vector2.zero);
            PhantomKnight phantom = null;
            try
            {
                var health = player.GetComponent<Health>();
                phantom = PhantomKnight.Create(new Vector2(-2.6f, 0f), new Vector2(2.6f, 0f), 1.2f, 0.25f, 25, 0f, null, false, null);
                phantom.Tick(1f);
                Assert.AreEqual(200, health.Current, "uyarı sürüyor");
                for (var i = 0; i < 30 && !phantom.IsDone; i++)
                    phantom.Tick(0.02f);
                Assert.AreEqual(175, health.Current, "geçerken bir kez vurur");
            }
            finally
            {
                Object.DestroyImmediate(player);
                if (phantom != null)
                    Object.DestroyImmediate(phantom.gameObject);
            }
        }

        [Test]
        public void BladeRain_MarksWhereThePlayerStands_AndHexesOnHit()
        {
            var player = Player(Vector2.zero);
            BladeRain rain = null;
            try
            {
                var health = player.GetComponent<Health>();
                rain = BladeRain.Begin(player.transform, null, 3, 0.35f, 0.8f, 0.8f, 20, 5f, 0.2f);
                Assert.AreEqual(1, rain.Marked, "ilk işaret hemen");
                rain.Tick(0.4f);
                Assert.AreEqual(2, rain.Marked);
                // Oyuncu ilk işaretten kaçar: ikinci ve üçüncü kılıç onu izler.
                player.transform.position = Vector3.right * 3f;
                Physics2D.SyncTransforms();
                rain.Tick(0.45f);
                Assert.AreEqual(1, rain.Landed);
                Assert.AreEqual(200, health.Current, "ilk kılıç boş yere düştü");
                rain.Tick(0.35f);
                Assert.AreEqual(3, rain.Marked);
                Assert.AreEqual(2, rain.Landed);
                Assert.AreEqual(200, health.Current, "ikinci işaret eski yerindeydi");
                rain.Tick(0.4f);
                Assert.AreEqual(3, rain.Landed);
                Assert.AreEqual(180, health.Current, "üçüncü kılıç yeni yerine düştü");
                Assert.IsTrue(player.GetComponent<Hex>().IsActive, "isabet lanetler");
            }
            finally
            {
                Object.DestroyImmediate(player);
                if (rain != null)
                    Object.DestroyImmediate(rain.gameObject);
            }
        }

        [Test]
        public void SoulChain_BindsPlayer_WhoCannotGoFartherThanItsLength()
        {
            var knight = new GameObject("Knight");
            var player = Player(Vector2.right * 2f);
            SoulChain chain = null;
            try
            {
                var health = player.GetComponent<Health>();
                chain = SoulChain.Launch(knight.transform, Vector2.right, 11f, 8f, 3f, 3.5f, 5);
                for (var i = 0; i < 40 && chain != null && chain.Caught == null; i++)
                    chain.Tick(0.02f);
                var tether = player.GetComponent<SoulTether>();
                Assert.IsNotNull(tether, "zincir değdi");
                Assert.IsTrue(tether.IsActive);

                player.GetComponent<Rigidbody2D>().position = Vector2.right * 5f;
                tether.Step(0.02f);
                Assert.AreEqual(3f, player.GetComponent<Rigidbody2D>().position.magnitude, 1e-3f, "zincir boyuna çekilir");
                Assert.AreEqual(195, health.Current, "gerilince hasar");

                tether.Step(3.5f);
                Assert.IsFalse(tether.IsActive, "süre bitince kopar");
                Assert.AreEqual(new Vector2(4f, 0f), SoulTether.Clamp(new Vector2(4f, 0f), Vector2.zero, 5f), "boyu içinde serbest");
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(knight);
                if (chain != null)
                    Object.DestroyImmediate(chain.gameObject);
            }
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
        public void ThrownShield_GoesOut_ComesBack_HitsOncePerPass()
        {
            var owner = new GameObject("Knight");
            var player = Player(Vector2.right * 3f);
            ShieldBoomerang shield = null;
            try
            {
                var health = player.GetComponent<Health>();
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
