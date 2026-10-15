using NUnit.Framework;
using ShardsOfTheRealm.UI;
using UnityEngine.InputSystem;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// PlayerHud ve GameOverScreen'in Unity'den bağımsız parçaları.
    /// (Sahnede çalışma testleri PlayMode/UiTests.cs içinde.)
    /// </summary>
    public class UiInputTests : InputTestFixture
    {
        [Test]
        public void HealthText_Format()
        {
            Assert.AreEqual("HP 40/100", PlayerHud.FormatHealth(40, 100));
        }

        [Test]
        public void RoomText_Format()
        {
            Assert.AreEqual("Bölüm 1/8", RunHud.FormatRoom(0, 8));
            Assert.AreEqual("Bölüm 8/8", RunHud.FormatRoom(7, 8));
        }

        [Test]
        public void RestartAction_RespondsToRKey()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var restart = GameOverScreen.CreateRestartAction();
            restart.Enable();

            Press(keyboard.rKey);
            Assert.IsTrue(restart.IsPressed());

            restart.Dispose();
        }

        [Test]
        public void RestartAction_RespondsToGamepadStart()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            var restart = GameOverScreen.CreateRestartAction();
            restart.Enable();

            Press(gamepad.startButton);
            Assert.IsTrue(restart.IsPressed());

            restart.Dispose();
        }
    }
}
