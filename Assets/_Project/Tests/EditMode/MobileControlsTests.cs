using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.UI;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace ShardsOfTheRealm.Tests
{
    public class MobileControlsTests
    {
        [TearDown]
        public void TearDown() => PlatformInfo.Override = null;

        [Test]
        public void TouchAim_DragWins_ElseWalkDirection_ElseNone()
        {
            Assert.AreEqual(Vector2.up, PlayerInputReader.ResolveTouchAim(new Vector2(0f, 0.8f), Vector2.right));
            Assert.AreEqual(Vector2.right, PlayerInputReader.ResolveTouchAim(new Vector2(0.1f, 0f), Vector2.right), "Az sürükleme sayılmaz");
            Assert.IsNull(PlayerInputReader.ResolveTouchAim(Vector2.zero, Vector2.zero));
        }

        [Test]
        public void TouchStick_ReachesFullAtRange_AndClamps()
        {
            Assert.AreEqual(new Vector2(0.5f, 0f), TouchStick.ValueFor(new Vector2(15f, 0f), 30f));
            Assert.AreEqual(1f, TouchStick.ValueFor(new Vector2(0f, -90f), 30f).magnitude, 0.0001f);
        }

        [Test]
        public void OnPc_NothingIsBuilt_OnMobile_SticksButtonsAndTopHud()
        {
            var player = new GameObject("Player", typeof(Rigidbody2D));
            player.AddComponent<Health>().Configure(100, Faction.Player, 0f);
            var canvas = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                HudBuilder.BuildHud(canvas, player.GetComponent<Health>(), HudBuilder.PixelFont());
                var controls = canvas.GetComponentInChildren<MobileControls>();
                Assert.IsNotNull(controls, "HUD'da kontrol katmanı var");

                PlatformInfo.Override = false;
                Assert.IsFalse(controls.BuildIfMobile(), "PC'de kurulmaz");
                Assert.IsFalse(controls.IsBuilt);
                var panel = (RectTransform)canvas.transform.Find(HudBuilder.HudPanelName);
                Assert.AreEqual(0f, panel.anchorMin.y, "PC'de HUD altta kalır");

                PlatformInfo.Override = true;
                Assert.IsTrue(controls.BuildIfMobile());
                Assert.AreEqual(1, controls.GetComponentsInChildren<TouchStick>().Length, "Yalnızca yürüme çubuğu");
                Assert.AreEqual(0, controls.ButtonCount, "Tuş yok: takla kalktı, iksir kendiliğinden (SHA-226)");
                Assert.AreEqual("<Gamepad>/leftStick", controls.MoveStick.controlPath);
                Assert.AreEqual(new Vector2(0f, 1f), panel.anchorMin, "Telefonda HUD sol üstte");
                var skillBar = panel.GetComponentInChildren<SkillBar>();
                Assert.IsTrue(skillBar.isActiveAndEnabled, "Yetenek şeridi çalışır (tuşlar ondan okur)");
                Assert.AreEqual(0f, skillBar.GetComponent<CanvasGroup>().alpha, "ama görünmez");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void MagnetToCardinals_SnapsNearAxesAndKeepsDiagonals()
        {
            // SHA-241/242: ana yöne 30° yakın yön tam ana yön; çapraz 45° aynen; arası sürekli.
            var nearUp = Core.MobileTuning.MagnetToCardinals(new Vector2(Mathf.Sin(10f * Mathf.Deg2Rad), Mathf.Cos(10f * Mathf.Deg2Rad)));
            Assert.AreEqual(0f, nearUp.x, 1e-4f);
            Assert.AreEqual(1f, nearUp.y, 1e-4f);
            var diagonal = Core.MobileTuning.MagnetToCardinals(new Vector2(1f, 1f).normalized);
            Assert.AreEqual(45f, Mathf.Atan2(diagonal.y, diagonal.x) * Mathf.Rad2Deg, 1e-3f);
            var straight = Core.MobileTuning.MagnetToCardinals(new Vector2(Mathf.Cos(28f * Mathf.Deg2Rad), Mathf.Sin(28f * Mathf.Deg2Rad)));
            Assert.AreEqual(0f, Mathf.Atan2(straight.y, straight.x) * Mathf.Rad2Deg, 1e-3f, "28° hâlâ dümdüz sağ");
            var bent = Core.MobileTuning.MagnetToCardinals(new Vector2(Mathf.Cos(40f * Mathf.Deg2Rad), Mathf.Sin(40f * Mathf.Deg2Rad)));
            Assert.AreEqual((40f - 30f) * 45f / 15f, Mathf.Atan2(bent.y, bent.x) * Mathf.Rad2Deg, 1e-3f);
        }

        [Test]
        public void FollowDirection_TurnsTowardFingerMotion()
        {
            var steered = TouchStick.FollowDirection(new Vector2(1f, 1f), new Vector2(0f, 5f));
            Assert.Greater(steered.y, new Vector2(1f, 1f).normalized.y, "parmak yukarı gidiyor: yön yukarı döner");
            Assert.AreEqual(new Vector2(1f, 1f).normalized, TouchStick.FollowDirection(new Vector2(1f, 1f), new Vector2(0f, 1f)),
                "titreme yön değiştirmez");
        }
    }
}
