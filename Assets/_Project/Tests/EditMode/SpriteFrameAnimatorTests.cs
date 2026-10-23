using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Player;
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
        public void AdvanceTimed_EachFrameLastsItsOwnSeconds()
        {
            var seconds = new[] { 0.1f, 0.2f, 0.4f };
            Assert.AreEqual(0.5f, SpriteFrameAnimator.AdvanceTimed(0f, 10f, 0.05f, seconds), 0.001f);
            Assert.AreEqual(1.5f, SpriteFrameAnimator.AdvanceTimed(0f, 10f, 0.2f, seconds), 0.001f, "0.1 + 0.2'nin yarısı");
            Assert.AreEqual(2.25f, SpriteFrameAnimator.AdvanceTimed(0f, 10f, 0.4f, seconds), 0.001f);
            Assert.AreEqual(3.5f, SpriteFrameAnimator.AdvanceTimed(3f, 10f, 0.2f, seconds), 0.001f, "sondan sonra son kare süresi");
            Assert.AreEqual(1f, SpriteFrameAnimator.AdvanceTimed(0f, 10f, 0.1f, null), 0.001f, "süre yoksa fps");
            Assert.AreEqual(0.3f, SpriteFrameAnimator.SecondsUntilFrame(2, 10f, seconds), 0.001f);
            Assert.AreEqual(0.2f, SpriteFrameAnimator.SecondsUntilFrame(2, 10f, null), 0.001f);
        }

        [Test]
        public void HoldFrameIndex_LoopsOrFreezesOnLast()
        {
            Assert.AreEqual(1, SpriteFrameAnimator.HoldFrameIndex(5.2f, 4, false), "Döngü başa sarar");
            Assert.AreEqual(3, SpriteFrameAnimator.HoldFrameIndex(5.2f, 4, true), "Donan klip son karede kalır");
            Assert.AreEqual(2, SpriteFrameAnimator.HoldFrameIndex(2.5f, 4, true));
        }

        [Test]
        public void Facing8_RoundsToNearestOfEightDirections()
        {
            Assert.AreEqual(Facing8.East, Facing8.FromVector(Vector2.right));
            Assert.AreEqual(Facing8.North, Facing8.FromVector(Vector2.up));
            Assert.AreEqual(Facing8.West, Facing8.FromVector(Vector2.left));
            Assert.AreEqual(Facing8.South, Facing8.FromVector(Vector2.down));
            Assert.AreEqual(Facing8.NorthEast, Facing8.FromVector(new Vector2(1f, 1f)));
            Assert.AreEqual(Facing8.SouthWest, Facing8.FromVector(new Vector2(-1f, -1f)));
            Assert.AreEqual(Facing8.SouthEast, Facing8.FromVector(new Vector2(1f, -0.9f)));
            Assert.AreEqual(Facing8.East, Facing8.FromVector(new Vector2(1f, 0.3f)), "Hafif yukarı yine doğu");
            Assert.AreEqual(Facing8.South, Facing8.FromVector(Vector2.zero), "Yön yoksa kameraya bakar");
            Assert.AreEqual("north-west", Facing8.Names[Facing8.NorthWest]);
        }

        [Test]
        public void Facing_DiagonalsOnByDefault_FourDirectionsWhenTurnedOff()
        {
            Assert.AreEqual(Facing8.East, Facing8.FromVector(new Vector2(1f, 1f), false), "Sağ üst çapraz: sağ");
            Assert.AreEqual(Facing8.West, Facing8.FromVector(new Vector2(-1f, -1f), false), "Sol alt çapraz: sol");
            Assert.AreEqual(Facing8.North, Facing8.FromVector(new Vector2(0.4f, 1f), false));
            Assert.AreEqual(Facing8.South, Facing8.FromVector(new Vector2(-0.4f, -1f), false));
            Assert.AreEqual(Facing8.South, Facing8.FromVector(Vector2.zero, false));
            Assert.AreEqual(Facing8.West, PlayerMovement.WalkFacing(Facing8.South, new Vector2(-0.7f, 0.7f), false));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var movement = go.GetComponent<PlayerMovement>();
                Assert.IsTrue(movement.DiagonalFacing, "Çapraz bakış açık");
                movement.SetMoveInput(new Vector2(0.7f, -0.7f));
                Assert.AreEqual(Facing8.SouthEast, movement.FacingDirection, "Sağ alta yürürken sağ alta bakar");

                movement.DiagonalFacing = false;
                movement.SetMoveInput(new Vector2(0.7f, -0.7f));
                Assert.AreEqual(Facing8.East, movement.FacingDirection, "Çapraz kapalıyken sağ alta yürürken sağa bakar");
                movement.FaceTemporarily(new Vector2(-1f, 1.1f), 1f);
                Assert.AreEqual(Facing8.North, movement.FacingDirection, "Fare sol üstteyse (dikey ağır) yukarı");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Facing_FollowsWasd_KeepsLastWhenStopped()
        {
            Assert.AreEqual(Facing8.West, PlayerMovement.WalkFacing(Facing8.East, Vector2.left));
            Assert.AreEqual(Facing8.NorthEast, PlayerMovement.WalkFacing(Facing8.South, new Vector2(0.7f, 0.7f)));
            Assert.AreEqual(Facing8.West, PlayerMovement.WalkFacing(Facing8.West, Vector2.zero), "Dururken son yön kalır");
        }

        [Test]
        public void BodyFrames_AllDirectionsPresent_FullFrames()
        {
            foreach (var (anim, perDirection) in new[] { ("idle", 4), ("run", 4), ("attack", 4), ("block", 4) })
            {
                var frames = SandboxSceneBuilder.BodyFrames(anim);
                Assert.AreEqual(Facing8.Count * perDirection, frames.Length, anim);
                for (var direction = 0; direction < Facing8.Count; direction++)
                {
                    var first = Facing8.Slice(frames, direction)[0];
                    Assert.AreEqual($"body_{anim}_{Facing8.Names[direction]}_0", first.name, "Yön sırası");
                }
                foreach (var frame in frames)
                {
                    Assert.AreEqual(PixelArtTextureImporter.CharacterPixelsPerUnit, frame.pixelsPerUnit, frame.name);
                    // Her dosya tek, tam bir kare olmalı (otomatik bölme karakteri parçalıyordu).
                    Assert.AreEqual(new Rect(0, 0, 84, 84), frame.rect, frame.name);
                    Assert.AreEqual(new Vector2(42, 42), frame.pivot, frame.name);
                }
            }
        }

        [Test]
        public void Animator_ShowsFramesOfCurrentDirection()
        {
            var go = new GameObject("Anim", typeof(SpriteRenderer));
            try
            {
                var animator = go.AddComponent<SpriteFrameAnimator>();
                animator.Configure(go.GetComponent<SpriteRenderer>(),
                    SandboxSceneBuilder.BodyFrames("idle"), SandboxSceneBuilder.BodyFrames("run"));

                animator.Direction = Facing8.West;
                animator.Tick(0.01f, 0f);
                StringAssert.StartsWith("body_idle_west_", animator.Target.sprite.name);

                animator.Direction = Facing8.NorthEast;
                animator.Tick(0.01f, 5f);
                StringAssert.StartsWith("body_run_north-east_", animator.Target.sprite.name);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ChainedAttacks_NoIdleFrameBetween_AndComboContinues()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<PlayerAnimationDriver>();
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
                Assert.IsFalse(PlayerAnimationDriver.ContinuesCombo(2f, 1f, 0.25f), "Ara verince kombo sıfırlanır");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RunAttackFrames_AllPresent_InOrder()
        {
            var frames = SandboxSceneBuilder.BodyRunAttackFrames();
            Assert.AreEqual(Facing8.Count * 4 * 4, frames.Length, "8 yön x 4 saldırı x 4 koşu");
            var west = Facing8.Slice(frames, Facing8.West);
            Assert.AreEqual("body_runattack_west_2_3", west[SpriteFrameAnimator.MovingFrameIndex(2, 3, 4)].name);
            foreach (var frame in frames)
            {
                Assert.AreEqual(PixelArtTextureImporter.CharacterPixelsPerUnit, frame.pixelsPerUnit, frame.name);
                Assert.AreEqual(new Rect(0, 0, 84, 84), frame.rect, frame.name);
            }
        }

        [Test]
        public void RunBlockFrames_AllPresent_InOrder()
        {
            var frames = SandboxSceneBuilder.BodyRunBlockFrames();
            Assert.AreEqual(Facing8.Count * 4 * 4, frames.Length, "8 yön x 4 kalkan x 4 koşu");
            var east = Facing8.Slice(frames, Facing8.East);
            Assert.AreEqual("body_runblock_east_3_1", east[SpriteFrameAnimator.MovingFrameIndex(3, 1, 4)].name);
            foreach (var frame in frames)
                Assert.AreEqual(PixelArtTextureImporter.CharacterPixelsPerUnit, frame.pixelsPerUnit, frame.name);
        }

        [Test]
        public void BlockWhileRunning_LegsKeepRunning_StandingBlockUnchanged()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<PlayerAnimationDriver>();
                const float dt = 1f / 60f;
                for (var f = 0; f < 10; f++)
                    animator.Tick(dt, 5f);

                var runSteps = new System.Collections.Generic.HashSet<string>();
                for (var f = 0; f < 60; f++)
                {
                    driver.Tick(false, true, 1f + f * dt, 0.35f, Vector2.left);
                    animator.Tick(dt, 5f);
                    var name = animator.Target.sprite.name;
                    StringAssert.StartsWith("body_runblock_west_", name, $"{f}. kare");
                    if (f > 30)
                    {
                        StringAssert.StartsWith("body_runblock_west_3_", name, "Kalkan önde bekler");
                        runSteps.Add(name);
                    }
                }
                Assert.Greater(runSteps.Count, 1, "Kalkan tutarken bacaklar koşmaya devam etmeli");

                for (var f = 0; f < 10; f++)
                {
                    driver.Tick(false, true, 3f + f * dt, 0.35f, Vector2.left);
                    animator.Tick(dt, 0f);
                }
                Assert.AreEqual("body_block_west_3", animator.Target.sprite.name, "Durunca normal kalkan duruşu");

                driver.Tick(false, false, 4f, 0.35f, Vector2.left);
                animator.Tick(dt, 5f);
                StringAssert.StartsWith("body_run_", animator.Target.sprite.name, "Kalkan inince koşu");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AttackWhileRunning_LegsKeepRunning_StandingAttackUnchanged()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<PlayerAnimationDriver>();
                const float dt = 1f / 60f;
                for (var f = 0; f < 10; f++)
                    animator.Tick(dt, 5f);

                var runSteps = new System.Collections.Generic.HashSet<string>();
                for (var f = 0; f < 18; f++)
                {
                    driver.Tick(f < 9, false, 1f + f * dt, 0.35f, Vector2.left);
                    animator.Tick(dt, 5f);
                    var name = animator.Target.sprite.name;
                    StringAssert.StartsWith("body_runattack_west_", name, $"{f}. kare");
                    runSteps.Add(name.Substring(name.LastIndexOf('_')));
                }
                Assert.Greater(runSteps.Count, 1, "Saldırı sırasında bacaklar koşmaya devam etmeli");

                for (var f = 0; f < 30; f++)
                    animator.Tick(dt, 5f);
                StringAssert.StartsWith("body_run_", animator.Target.sprite.name, "Saldırı bitince kesintisiz koşu");

                for (var f = 0; f < 5; f++)
                    animator.Tick(dt, 0f);
                driver.Tick(true, false, 3f, 0.35f, Vector2.left);
                animator.Tick(dt, 0f);
                StringAssert.StartsWith("body_attack_west_", animator.Target.sprite.name, "Dururken normal saldırı");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Attack_PlaysTowardMouse()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<PlayerAnimationDriver>();
                driver.Tick(true, false, 1f, 0.35f, Vector2.left);
                animator.Tick(1f / 60f, 0f);
                StringAssert.StartsWith("body_attack_west_", animator.Target.sprite.name, "Fare soldaysa sola savurur");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Sword_DrawnBehindWhenSwingingUp_InFrontOtherwise()
        {
            Assert.AreEqual(4, PlayerCombat.SwordSortingOrder(90f, 6, 4), "Yukarı: gövdenin arkasında");
            Assert.AreEqual(4, PlayerCombat.SwordSortingOrder(135f, 6, 4), "Sol üst: arkada");
            Assert.AreEqual(6, PlayerCombat.SwordSortingOrder(-90f, 6, 4), "Aşağı: önde");
            Assert.AreEqual(6, PlayerCombat.SwordSortingOrder(0f, 6, 4), "Yan: önde");
            Assert.AreEqual(6, PlayerCombat.SwordSortingOrder(15f, 6, 4), "Yana hafif yukarı: önde");
        }

        [Test]
        public void SwordVisible_LastsAsLongAsAttackPose()
        {
            Assert.AreEqual(0.35f, PlayerCombat.SwordVisibleSeconds(0.35f, 0.15f, 0.45f), 0.0001f, "Saldırı bekleme süresi kadar");
            Assert.AreEqual(0.45f, PlayerCombat.SwordVisibleSeconds(1f, 0.15f, 0.45f), 0.0001f, "Üst sınır");
            Assert.AreEqual(0.15f, PlayerCombat.SwordVisibleSeconds(0.1f, 0.15f, 0.45f), 0.0001f, "Savuruştan kısa olmaz");
        }

        [Test]
        public void Block_RaisesShieldThenHoldsLastFrame_AndTurnsWithoutRestarting()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(SandboxSceneBuilder.DefaultRoot));
            var go = Object.Instantiate(prefab);
            try
            {
                var animator = go.GetComponent<SpriteFrameAnimator>();
                var driver = go.GetComponent<PlayerAnimationDriver>();
                const float dt = 1f / 60f;

                driver.Tick(false, true, 1f, 0.35f, Vector2.down);
                animator.Tick(dt, 0f);
                Assert.AreEqual("body_block_south_0", animator.Target.sprite.name, "Kalkan kalkmaya başlar");

                for (var f = 0; f < 60; f++)
                {
                    driver.Tick(false, true, 1f + f * dt, 0.35f, Vector2.down);
                    animator.Tick(dt, 0f);
                }
                Assert.AreEqual("body_block_south_3", animator.Target.sprite.name, "Kalkan önde, son karede bekler");

                // Fare sola dönünce kalkan yeniden kalkmaz: aynı (son) karede batıya bakar.
                driver.Tick(false, true, 3f, 0.35f, Vector2.left);
                animator.Tick(dt, 0f);
                Assert.AreEqual("body_block_west_3", animator.Target.sprite.name);

                // Bırakınca beklemeye döner.
                driver.Tick(false, false, 3.1f, 0.35f, Vector2.left);
                animator.Tick(dt, 0f);
                StringAssert.StartsWith("body_idle_", animator.Target.sprite.name);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
