using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SpriteFrameAnimatorTests
    {
        [Test]
        public void RunFps_FollowsSpeed_WithinLimits()
        {
            Assert.AreEqual(10f, SpriteFrameAnimator.RunFps(10f, 5f, 5f), 0.001f);
            Assert.AreEqual(15f, SpriteFrameAnimator.RunFps(10f, 7.5f, 5f), 0.001f, "Hız yükseltmesiyle adımlar hızlanır");
            Assert.AreEqual(5f, SpriteFrameAnimator.RunFps(10f, 0.5f, 5f), 0.001f, "En az yarı hız");
            Assert.AreEqual(20f, SpriteFrameAnimator.RunFps(10f, 50f, 5f), 0.001f, "En çok iki kat (yuvarlanma)");
        }

        [Test]
        public void Advance_WrapsAroundFrames()
        {
            Assert.AreEqual(1f, SpriteFrameAnimator.Advance(0f, 10f, 0.1f, 4), 0.001f);
            Assert.AreEqual(0.5f, SpriteFrameAnimator.Advance(3.5f, 10f, 0.1f, 4), 0.001f);
            Assert.AreEqual(0f, SpriteFrameAnimator.Advance(2f, 10f, 0.1f, 0));
        }

        [Test]
        public void WarriorFrames_AllPresent()
        {
            Assert.AreEqual(8, SandboxSceneBuilder.WarriorFrames("idle").Length);
            Assert.AreEqual(6, SandboxSceneBuilder.WarriorFrames("run").Length);
            Assert.AreEqual(4, SandboxSceneBuilder.WarriorFrames("attack1").Length);
            Assert.AreEqual(4, SandboxSceneBuilder.WarriorFrames("attack2").Length);
            Assert.AreEqual(6, SandboxSceneBuilder.WarriorFrames("guard").Length);
            Assert.AreEqual(64f, SandboxSceneBuilder.WarriorFrames("idle")[0].pixelsPerUnit, "Tiny Swords 64 px = 1 birim");

            // Her dosya tek, tam bir kare olmalı: otomatik bölme (Multiple) bir karede karakter yerine
            // küçük bir parça gösteriyordu (ikinci saldırıda karakter "yok oluyordu").
            Assert.AreEqual(4, SandboxSceneBuilder.WarriorFrames("slash1").Length);
            Assert.AreEqual(4, SandboxSceneBuilder.WarriorFrames("slash2").Length);
            foreach (var anim in new[] { "idle", "run", "attack1", "attack2", "guard", "slash1", "slash2" })
            {
                foreach (var frame in SandboxSceneBuilder.WarriorFrames(anim))
                {
                    Assert.AreEqual(new Rect(0, 0, 192, 192), frame.rect, frame.name);
                    Assert.AreEqual(new Vector2(96, 96), frame.pivot, frame.name);
                }
            }
        }

        [Test]
        public void RunningAttackFrames_AllPresent_FullFrames()
        {
            var run = SandboxSceneBuilder.WarriorFrames("run").Length;
            foreach (var attack in new[] { 1, 2 })
            {
                var frames = SandboxSceneBuilder.WarriorRunAttackFrames(attack);
                Assert.AreEqual(SandboxSceneBuilder.WarriorFrames("attack" + attack).Length * run, frames.Length);
                foreach (var frame in frames)
                {
                    Assert.AreEqual(new Rect(0, 0, 192, 192), frame.rect, frame.name);
                    Assert.AreEqual(new Vector2(96, 96), frame.pivot, frame.name);
                }
                // Sıra: [saldırı karesi * koşu sayısı + koşu karesi]
                Assert.AreEqual($"warrior_runattack{attack}_2_3", frames[SpriteFrameAnimator.MovingFrameIndex(2, 3, run)].name);
            }
        }

        [Test]
        public void AttackWhileRunning_FeetKeepRunning_StandingAttackUnchanged()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver>();
                const float dt = 1f / 60f;

                // Önce koşuya başla.
                for (var f = 0; f < 10; f++)
                    animator.Tick(dt, 5f);

                // Koşarken saldır: birleşik kareler, koşu adımı (son sayı) değişmeli.
                var runSteps = new System.Collections.Generic.HashSet<string>();
                for (var f = 0; f < 20; f++)
                {
                    var t = 1f + f * dt;
                    driver.Tick(f < 9, false, t, 0.35f, Vector2.right);
                    animator.Tick(dt, 5f);
                    var name = animator.Target.sprite.name;
                    StringAssert.StartsWith("warrior_runattack1_", name, $"{f}. kare");
                    runSteps.Add(name.Substring(name.LastIndexOf('_')));
                }
                Assert.Greater(runSteps.Count, 1, "Saldırı sırasında ayaklar koşmaya devam etmeli");

                // Saldırı bitince kesintisiz koşu.
                for (var f = 0; f < 20; f++)
                    animator.Tick(dt, 5f);
                StringAssert.StartsWith("warrior_run_", animator.Target.sprite.name);

                // Dururken saldırı: eski (ayakları sabit) saldırı kareleri.
                for (var f = 0; f < 5; f++)
                    animator.Tick(dt, 0f);
                for (var f = 0; f < 10; f++)
                {
                    var t = 3f + f * dt;
                    driver.Tick(f < 9, false, t, 0.35f, Vector2.right);
                    animator.Tick(dt, 0f);
                    StringAssert.StartsWith("warrior_attack1_", animator.Target.sprite.name, $"dururken {f}. kare");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Attacks_Alternate()
        {
            Assert.AreEqual(0, ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.AttackVariant(0));
            Assert.AreEqual(1, ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.AttackVariant(1));
            Assert.AreEqual(0, ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.AttackVariant(2));
        }

        [Test]
        public void Facing_FollowsWasd_NotMouse()
        {
            Assert.IsTrue(ShardsOfTheRealm.Gameplay.Player.PlayerMovement.FacesLeft(false, Vector2.left));
            Assert.IsFalse(ShardsOfTheRealm.Gameplay.Player.PlayerMovement.FacesLeft(true, Vector2.right));
            Assert.IsTrue(ShardsOfTheRealm.Gameplay.Player.PlayerMovement.FacesLeft(true, Vector2.zero), "Dururken son yön kalır");
            Assert.IsTrue(ShardsOfTheRealm.Gameplay.Player.PlayerMovement.FacesLeft(true, Vector2.up), "Dikey yürürken son yön kalır");
        }

        [Test]
        public void ChainedAttacks_NoIdleFrameBetween_AndComboAlternates()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver>();
                const float dt = 1f / 60f, cooldown = 0.35f, swing = 0.15f;
                var swingStart = float.NegativeInfinity;
                var readyAt = 0.1f;
                var seenAttack = false;

                for (var f = 0; f < 90; f++)
                {
                    var t = f * dt;
                    // Oyuncu tuşa basılı tutar gibi: saldırı hazır olur olmaz yeniden vurur.
                    if (t >= readyAt && t < 1.1f)
                    {
                        swingStart = t;
                        readyAt = t + cooldown;
                    }
                    driver.Tick(t < swingStart + swing, false, t, cooldown, Vector2.up);
                    animator.Tick(dt, 0f);

                    var name = animator.Target.sprite.name;
                    if (name.Contains("attack"))
                        seenAttack = true;
                    else if (seenAttack && t < 1.1f)
                        Assert.Fail($"{t:0.00} sn: art arda saldırılar arasında bekleme karesi ({name}) göründü");
                }

                Assert.IsTrue(seenAttack);
                Assert.Greater(driver.ComboIndex, 1, "Art arda saldırılar komboyu sürdürmeli");
                Assert.IsFalse(ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.ContinuesCombo(2f, 1f, 0.25f), "Ara verince kombo sıfırlanır");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Slash_RotatesTowardMouse_AndStaysUprightWhenLeft()
        {
            var (right, rightFlip) = ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.SlashRotation(Vector2.right);
            Assert.AreEqual(0f, right, 0.01f);
            Assert.IsFalse(rightFlip);
            var (up, _) = ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.SlashRotation(Vector2.up);
            Assert.AreEqual(90f, up, 0.01f);
            var (left, leftFlip) = ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.SlashRotation(Vector2.left);
            Assert.AreEqual(180f, Mathf.Abs(left), 0.01f);
            Assert.IsTrue(leftFlip, "Sola vururken iz ters dönmesin");

            // Çizim sağ-aşağı (-65°) yaslıysa: sağa vururken +65° döndürülür; sola vururken aynalanıp 180-65.
            var (r65, _) = ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.SlashRotation(Vector2.right, -65f);
            Assert.AreEqual(65f, r65, 0.01f);
            var (l65, _) = ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver.SlashRotation(Vector2.left, -65f);
            Assert.AreEqual(115f, l65, 0.01f);
            Assert.Less(SandboxSceneBuilder.ArtDirection(SandboxSceneBuilder.WarriorFrames("slash1")), -30f, "1. iz sağ-aşağı yaslı");
        }

        [Test]
        public void Attack_ShowsSlashOverlay_OnlyDuringAttack()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<ShardsOfTheRealm.Gameplay.Player.PlayerAnimationDriver>();
                Assert.IsNotNull(animator.Overlay, "Kılıç izi katmanı olmalı");

                var sawSlash = false;
                for (var f = 0; f < 40; f++)
                {
                    var t = f / 60f;
                    driver.Tick(t < 0.15f, false, t, 0.35f, Vector2.up);
                    animator.Tick(1f / 60f, 0f);
                    sawSlash |= animator.Overlay.sprite != null;
                }
                Assert.IsTrue(sawSlash, "Saldırıda iz görünmeli");
                var expected = Mathf.Repeat(90f - SandboxSceneBuilder.ArtDirection(SandboxSceneBuilder.WarriorFrames("slash1")), 360f);
                Assert.AreEqual(expected, animator.Overlay.transform.localEulerAngles.z, 0.5f, "İz fareye (yukarı) dönük olmalı");

                for (var f = 0; f < 30; f++)
                    animator.Tick(1f / 60f, 0f);
                Assert.IsNull(animator.Overlay.sprite, "Saldırı bitince iz kaybolmalı");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
