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
                Assert.AreEqual(3, controls.GetComponentsInChildren<TouchStick>().Length, "Yürüme çubuğu + Saldırı ve Blok nişanı");
                Assert.AreEqual(MobileControls.Buttons.Length, controls.GetComponentsInChildren<OnScreenButton>().Length);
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
        public void MageButtons_DoNotOverlap()
        {
            // Telefonda büyücünün üç tuşu (SHA-146): Büyü (büyük), Takla, Kombo (küçük).
            var positions = MobileControls.MagePositions;
            Assert.AreEqual(3, positions.Length);
            float RadiusOf(string name)
            {
                foreach (var spec in MobileControls.Buttons)
                    if (spec.Name == name)
                        return spec.Radius * (name == "Special" ? MobileControls.MageCastScale : name == "ShieldSpecial" ? MobileControls.MageComboScale : 1f);
                return 0f;
            }
            for (var i = 0; i < positions.Length; i++)
                for (var j = i + 1; j < positions.Length; j++)
                {
                    var gap = Vector2.Distance(positions[i].position, positions[j].position) - RadiusOf(positions[i].name) - RadiusOf(positions[j].name);
                    Assert.Greater(gap, 4f, positions[i].name + " ile " + positions[j].name + " çakışıyor");
                }
        }
    }
}
