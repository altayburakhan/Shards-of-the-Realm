using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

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
    }
}
