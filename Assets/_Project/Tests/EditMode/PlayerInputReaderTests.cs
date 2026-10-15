using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// InputTestFixture sanal klavye/gamepad oluşturur; gerçek tuşa basmadan girişi test ederiz.
    /// </summary>
    public class PlayerInputReaderTests : InputTestFixture
    {
        private const float Tolerance = 0.001f;

        private InputAction move;

        public override void Setup()
        {
            base.Setup();
            move = PlayerInputReader.CreateMoveAction();
            move.Enable();
        }

        public override void TearDown()
        {
            move.Dispose();
            base.TearDown();
        }

        [Test]
        public void DKey_MovesRight()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.dKey);
            Assert.AreEqual(Vector2.right, move.ReadValue<Vector2>());
        }

        [Test]
        public void UpArrow_MovesUp()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.upArrowKey);
            Assert.AreEqual(Vector2.up, move.ReadValue<Vector2>());
        }

        [Test]
        public void WAndD_GiveNormalizedDiagonal()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.wKey);
            Press(keyboard.dKey);

            var value = move.ReadValue<Vector2>();
            Assert.AreEqual(1f, value.magnitude, Tolerance);
            Assert.Greater(value.x, 0f);
            Assert.Greater(value.y, 0f);
        }

        [Test]
        public void GamepadLeftStick_MovesLeft()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            Set(gamepad.leftStick, new Vector2(-1f, 0f));

            var value = move.ReadValue<Vector2>();
            Assert.Less(value.x, -0.9f);
            Assert.AreEqual(0f, value.y, Tolerance);
        }

        [Test]
        public void NoKeys_GiveZero()
        {
            InputSystem.AddDevice<Keyboard>();
            Assert.AreEqual(Vector2.zero, move.ReadValue<Vector2>());
        }

        private void AssertPressedBy(InputAction action, ButtonControl button)
        {
            action.Enable();
            Assert.IsFalse(action.IsPressed());
            Press(button);
            Assert.IsTrue(action.IsPressed(), $"{action.name} {button.path} ile tetiklenmeli");
            action.Dispose();
        }

        [Test]
        public void Attack_LeftMouseAndJ()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            AssertPressedBy(PlayerInputReader.CreateAttackAction(), mouse.leftButton);
            AssertPressedBy(PlayerInputReader.CreateAttackAction(), keyboard.jKey);
        }

        [Test]
        public void Block_RightMouseAndK()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            AssertPressedBy(PlayerInputReader.CreateBlockAction(), mouse.rightButton);
            AssertPressedBy(PlayerInputReader.CreateBlockAction(), keyboard.kKey);
        }

        [Test]
        public void Ability_EKey()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            AssertPressedBy(PlayerInputReader.CreateAbilityAction(), keyboard.eKey);
        }

        [Test]
        public void Aim_MouseIsUsedWhenStickIsIdle()
        {
            var aim = PlayerInputReader.ResolveAim(Vector2.zero, Vector2.zero, new Vector2(-3f, 0f));
            Assert.AreEqual(Vector2.left, aim);
        }

        [Test]
        public void Aim_PushedStickWinsOverMouse()
        {
            var aim = PlayerInputReader.ResolveAim(Vector2.zero, new Vector2(0f, 0.8f), new Vector2(-3f, 0f));
            Assert.AreEqual(Vector2.up, aim);
        }

        [Test]
        public void Aim_SlightStickIsIgnored_NoMouseGivesNull()
        {
            Assert.IsNull(PlayerInputReader.ResolveAim(Vector2.zero, new Vector2(0.1f, 0f), null));
            Assert.IsNull(PlayerInputReader.ResolveAim(Vector2.one, Vector2.zero, Vector2.one), "İmleç tam oyuncunun üstünde");
        }

        [Test]
        public void AimStick_ReadsGamepadRightStick()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            var aim = PlayerInputReader.CreateAimStickAction();
            aim.Enable();

            Set(gamepad.rightStick, new Vector2(0f, 1f));
            Assert.Greater(aim.ReadValue<Vector2>().y, 0.9f);
            aim.Dispose();
        }

        [Test]
        public void GamepadButtons_AttackBlockAbility()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            AssertPressedBy(PlayerInputReader.CreateAttackAction(), gamepad.buttonWest);
            AssertPressedBy(PlayerInputReader.CreateBlockAction(), gamepad.leftTrigger);
            AssertPressedBy(PlayerInputReader.CreateAbilityAction(), gamepad.buttonNorth);
        }
    }
}
