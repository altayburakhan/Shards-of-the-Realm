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
        public void Spin_SidewaysTurnsInTheScreenPlane_UpAndDownSomersaultTowardTheirDirection()
        {
            Assert.AreEqual(270f, PlayerDodge.SpinRotation(0.25f, new Vector2(1f, 0.3f)).eulerAngles.z, 0.01f, "Sağa: yan takla");
            Assert.AreEqual(90f, PlayerDodge.SpinRotation(0.25f, Vector2.left).eulerAngles.z, 0.01f, "Sola ters döner");
            Assert.IsFalse(PlayerDodge.Somersaults(new Vector2(1f, 0.3f)));

            foreach (var dir in new[] { Vector2.up, Vector2.down, new Vector2(0.3f, -1f) })
            {
                Assert.IsTrue(PlayerDodge.Somersaults(dir), $"{dir}: öne takla");
                Assert.AreEqual(Quaternion.identity, PlayerDodge.SpinRotation(0.25f, dir), $"{dir}: yana yatmaz");
                Assert.AreEqual(1f, PlayerDodge.SomersaultHeight(0f, dir), 0.001f, "Başta dik");
                Assert.AreEqual(1f, PlayerDodge.SomersaultHeight(1f, dir), 0.001f, "Sonda dik");
                Assert.Less(PlayerDodge.SomersaultHeight(0.5f, dir), -0.9f, $"{dir}: yarıda baş aşağı");
            }
            // yukarı takla: baş önce yükselir (uzar); aşağı takla: hemen basılır. Yönler birbirinin tersi.
            Assert.Greater(PlayerDodge.SomersaultHeight(0.05f, Vector2.up), 1f);
            Assert.Less(PlayerDodge.SomersaultHeight(0.05f, Vector2.down), 0.9f);
            Assert.AreEqual(PlayerDodge.SomersaultHeight(0.3f, Vector2.up), PlayerDodge.SomersaultHeight(0.7f, Vector2.down), 0.001f,
                "Yukarı takla aşağının tersten oynatılmışı");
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
