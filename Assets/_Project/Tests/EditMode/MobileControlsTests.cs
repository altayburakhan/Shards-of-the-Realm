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
        public void AimStick_AttacksOnlyWhenPushedFarEnough()
        {
            Assert.IsFalse(PlayerInputReader.StickAttacks(new Vector2(0.4f, 0f)));
            Assert.IsTrue(PlayerInputReader.StickAttacks(new Vector2(0f, -0.8f)));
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
                Assert.AreEqual(2, controls.GetComponentsInChildren<OnScreenStick>().Length, "İki çubuk");
                Assert.AreEqual(MobileControls.Buttons.Length, controls.GetComponentsInChildren<OnScreenButton>().Length);
                Assert.AreEqual("<Gamepad>/leftStick", controls.GetComponentsInChildren<OnScreenStick>()[0].controlPath);
                Assert.AreEqual(1f, panel.anchorMin.y, "Telefonda HUD üstte");
                foreach (var text in panel.GetComponentsInChildren<Text>())
                    Assert.AreNotEqual("Key", text.name, "Tuş yazıları gizli");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(player);
            }
        }
    }
}
