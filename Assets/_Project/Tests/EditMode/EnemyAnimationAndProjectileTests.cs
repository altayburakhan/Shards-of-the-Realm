using System.Linq;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyAnimationAndProjectileTests
    {
        private static Projectile NewArrow()
        {
            var go = new GameObject("Arrow", typeof(Rigidbody2D), typeof(CircleCollider2D));
            var arrow = go.AddComponent<Projectile>();
            arrow.Launch(Vector2.right, 8f, 10, 2f, Faction.Player, null);
            return arrow;
        }

        private static Health NewTarget(Faction faction, int max = 50)
        {
            var go = new GameObject("Target", typeof(BoxCollider2D));
            var health = go.AddComponent<Health>();
            health.Configure(max, faction, 0f);
            return health;
        }

        [Test]
        public void AttackClip_HoldsRaisedFrame_ThenSwingsFast()
        {
            // 0.5 sn hazırlık: ilk kare beklenir, savurma hızlı akar ve vuruş karesi (2) tam 0.5 sn'de gelir.
            var hold = EnemyAnimationDriver.HoldSeconds(0.5f);
            Assert.AreEqual(0.5f, hold + EnemyAnimationDriver.StrikeFrame / EnemyAnimationDriver.AttackFps, 0.0001f);
            Assert.Greater(EnemyAnimationDriver.AttackFps, 8f, "savurma ağır çekim gibi durmasın");
            Assert.AreEqual(0f, EnemyAnimationDriver.HoldSeconds(0.05f), "çok kısa hazırlıkta beklemez");
            Assert.AreEqual(0.7f, EnemyAnimationDriver.HoldSeconds(0.7f, 4, 18f) + 4f / 18f, 0.0001f, "kendi hızıyla akan klip");
        }

        [Test]
        public void Animator_HoldsFirstFrame_BeforePlayingOnce()
        {
            var go = new GameObject("Animated");
            var renderer = go.AddComponent<SpriteRenderer>();
            var animator = go.AddComponent<ShardsOfTheRealm.Gameplay.Animation.SpriteFrameAnimator>();
            var frames = new Sprite[4];
            for (var i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.zero);
            animator.Configure(renderer, new[] { frames[0] }, new Sprite[0]);

            animator.PlayOnce(frames, 10f, 0.3f);
            animator.Tick(0.25f, 0f);
            Assert.AreSame(frames[0], renderer.sprite, "beklerken ilk kare");
            animator.Tick(0.1f, 0f);
            animator.Tick(0.2f, 0f);
            Assert.AreSame(frames[2], renderer.sprite, "bekleme bitince klip akar");

            foreach (var frame in frames)
                Object.DestroyImmediate(frame);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Animator_RaisesToHoldFrame_WaitsThere_ThenStrikesOnTime()
        {
            var go = new GameObject("Animated");
            var renderer = go.AddComponent<SpriteRenderer>();
            var animator = go.AddComponent<ShardsOfTheRealm.Gameplay.Animation.SpriteFrameAnimator>();
            var frames = new Sprite[8];
            for (var i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.zero);
            animator.Configure(renderer, new[] { frames[0] }, new Sprite[0]);

            // 10 fps: 0.3 sn kılıcı kaldırır, 3. karede 0.55 sn bekler, sonra 4. kareye iner.
            animator.PlayOnce(frames, 10f, 0.55f, 3);
            for (var i = 0; i < 4; i++)
                animator.Tick(0.1f, 0f);
            Assert.AreSame(frames[3], renderer.sprite, "kılıcı kaldırdı");
            for (var i = 0; i < 5; i++)
                animator.Tick(0.1f, 0f);
            Assert.AreSame(frames[3], renderer.sprite, "uyarı boyunca havada bekler");
            animator.Tick(0.1f, 0f);
            animator.Tick(0.05f, 0f);
            Assert.AreSame(frames[4], renderer.sprite, "uyarı bitince iner");

            foreach (var frame in frames)
                Object.DestroyImmediate(frame);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Arrow_DamagesPlayer_AndDisappears()
        {
            var arrow = NewArrow();
            var player = NewTarget(Faction.Player);

            Assert.IsTrue(arrow.Hit(player.GetComponent<Collider2D>()));
            Assert.AreEqual(40, player.Current);
            Assert.IsTrue(arrow == null, "ok yok olmalı");
            Object.DestroyImmediate(player.gameObject);
        }

        [Test]
        public void Arrow_PassesThroughEnemies_AndTriggers()
        {
            var arrow = NewArrow();
            var goblin = NewTarget(Faction.Enemy);
            var trigger = new GameObject("Trigger").AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;

            Assert.IsFalse(arrow.Hit(goblin.GetComponent<Collider2D>()));
            Assert.IsFalse(arrow.Hit(trigger));
            Assert.AreEqual(50, goblin.Current);
            Assert.IsTrue(arrow.IsLaunched);

            Object.DestroyImmediate(arrow.gameObject);
            Object.DestroyImmediate(goblin.gameObject);
            Object.DestroyImmediate(trigger.gameObject);
        }

        [Test]
        public void Arrow_StopsAtWalls()
        {
            var arrow = NewArrow();
            var wall = new GameObject("Wall").AddComponent<BoxCollider2D>();

            Assert.IsTrue(arrow.Hit(wall));
            Assert.IsTrue(arrow == null);
            Object.DestroyImmediate(wall.gameObject);
        }

        [Test]
        public void RangedEnemy_HoldsPosition_InsideItsRange()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.ranged = true;
            definition.attackRange = 5f;
            var go = new GameObject("Archer", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            var archer = go.AddComponent<EnemyController>();
            archer.SetDefinition(definition);

            Assert.IsTrue(archer.HoldsPosition(3f));
            Assert.IsFalse(archer.HoldsPosition(4.9f), "menzilin ucunda biraz daha yaklaşır");
            definition.ranged = false;
            Assert.IsFalse(archer.HoldsPosition(0.5f), "yakın dövüşçü hep yaklaşır");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void Hunting_SurvivesNewDefinition()
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var go = new GameObject("Goblin", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            var enemy = go.AddComponent<EnemyController>();
            enemy.SetDefinition(definition);
            enemy.Hunt();
            // Elit yapılınca tanım (ve beyin) yenilenir; avlanma kalmalı.
            enemy.SetDefinition(Object.Instantiate(definition));
            Assert.IsTrue(enemy.IsHunting);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void BossEffects_SlamPlaysOnceAtFeet_WallImpactThrowsDebris_StunShowsStars()
        {
            var go = new GameObject("Boss", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            go.AddComponent<BossController>();
            var effects = go.AddComponent<BossEffects>();
            var texture = new Texture2D(4, 4);
            var frame = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            effects.ConfigureSlam(new[] { frame, frame, frame }, new[] { frame, frame }, 2f);
            effects.ConfigureStun(new[] { frame, frame }, new[] { frame, frame });

            effects.PlaySlam();
            Assert.IsTrue(effects.IsSlamVisible, "yere vuruş efekti oynar");
            Assert.AreEqual(2f, effects.SlamBehindRenderer.transform.localScale.x, 1e-4f, "menzile göre ölçeklenir");
            effects.UpdateSlam(Time.time + 3f / BossEffects.SlamFps + 0.01f);
            Assert.IsFalse(effects.IsSlamVisible, "bir kez oynayıp biter");

            var before = effects.DebrisEmitted;
            effects.PlayWallImpact(Vector2.right);
            Assert.Greater(effects.DebrisEmitted, before, "duvara çarpınca taşlar seker");

            // Sersemleyince başının üstünde yıldızlar döner.
            var boss = go.GetComponent<BossController>();
            boss.SetTuning(new BossTuning());
            effects.UpdateStars(0f);
            Assert.IsFalse(effects.AreStarsVisible);
            var pattern = boss.Pattern;
            // Düzen Time.time ile kurulur (editörde açık kalma süresi): zamanlar ona göre.
            var t0 = Time.time;
            pattern.Tick(t0, 10f, true);
            // Sınırın biraz ötesi: t0 büyükken (t0 + 3) - t0 kayan noktada 3'ün altına düşebiliyor.
            pattern.Tick(t0 + boss.Tuning.maxChaseSeconds + 0.01f, 10f, true);
            pattern.Tick(t0 + boss.Tuning.maxChaseSeconds + boss.Tuning.chargeTelegraph + 0.02f, 10f, true);
            pattern.EndCharge(t0 + 5f, hitWall: true);
            Assert.AreEqual(BossState.Stunned, boss.State);
            effects.UpdateStars(t0 + 5f);
            Assert.IsTrue(effects.AreStarsVisible, "sersemken yıldızlar görünür");

            Object.DestroyImmediate(texture);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void BossEffects_StompWave_BurstsRippleAlongTheColumn()
        {
            var go = new GameObject("Minotaur", typeof(Rigidbody2D));
            go.AddComponent<Health>();
            var boss = go.AddComponent<BossController>();
            boss.SetTuning(new BossTuning { stompLength = 8f, stompWidth = 2.5f });
            var effects = go.AddComponent<BossEffects>();
            var texture = new Texture2D(4, 4);
            var frame = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            effects.ConfigureStomp(new[] { frame, frame, frame, frame }, 1.3f);
            Assert.IsTrue(effects.HasStompEffect);

            effects.PlayStompWave(Vector2.right, 0f);
            Assert.AreEqual(5, effects.ActiveStompBursts, "8 birimlik sütun boyunca 1.5 birim arayla");
            effects.UpdateStomp(0f);
            var visible = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude)
                .Where(r => r.name == "StompBurst" && r.enabled).ToList();
            Assert.AreEqual(1, visible.Count, "patlamalar boss'tan uzağa doğru sırayla başlar");
            Assert.Greater(visible[0].transform.position.x, 0f, "nişan yönünde");
            effects.UpdateStomp(10f);
            Assert.AreEqual(0, effects.ActiveStompBursts, "bir kez oynayıp kaybolur");

            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(go);
        }
}
}
