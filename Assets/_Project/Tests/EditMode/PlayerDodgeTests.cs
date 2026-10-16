using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerDodgeTests
    {
        [Test]
        public void Direction_FollowsMovement_ElseAim()
        {
            Assert.AreEqual(Vector2.left, PlayerDodge.ChooseDirection(Vector2.left, Vector2.up));
            Assert.AreEqual(Vector2.up, PlayerDodge.ChooseDirection(Vector2.zero, Vector2.up), "Duruyorsa fareye doğru");
            Assert.AreEqual(Vector2.down, PlayerDodge.ChooseDirection(Vector2.zero, Vector2.zero));
        }

        [Test]
        public void Spin_IsOneFullTurn_MirroredWhenGoingLeft()
        {
            Assert.AreEqual(0f, PlayerDodge.SpinAngle(0f, 1f));
            Assert.AreEqual(-360f, PlayerDodge.SpinAngle(1f, 1f));
            Assert.AreEqual(360f, PlayerDodge.SpinAngle(1f, -1f));
        }

        [Test]
        public void DodgeKey_IsSpace_AndClearHealIs15Percent()
        {
            var action = PlayerInputReader.CreateDodgeAction();
            try
            {
                Assert.AreEqual("<Keyboard>/space", action.bindings[0].path);
            }
            finally
            {
                action.Dispose();
            }
            Assert.AreEqual(0.15f, DungeonRun.RoomClearHealFraction);
        }
    }
}
