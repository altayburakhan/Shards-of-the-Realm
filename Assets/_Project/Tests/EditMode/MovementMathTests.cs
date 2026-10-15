using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MovementMathTests
    {
        private const float Speed = 5f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void NoInput_GivesZeroVelocity()
        {
            Assert.AreEqual(Vector2.zero, MovementMath.ComputeVelocity(Vector2.zero, Speed));
        }

        [Test]
        public void InputInsideDeadZone_GivesZeroVelocity()
        {
            Assert.AreEqual(Vector2.zero, MovementMath.ComputeVelocity(new Vector2(0.05f, 0.05f), Speed));
        }

        [Test]
        public void FullRightInput_MovesRightAtFullSpeed()
        {
            var velocity = MovementMath.ComputeVelocity(Vector2.right, Speed);
            Assert.AreEqual(Speed, velocity.x, Tolerance);
            Assert.AreEqual(0f, velocity.y, Tolerance);
        }

        [Test]
        public void DiagonalInput_IsNotFasterThanStraight()
        {
            var velocity = MovementMath.ComputeVelocity(new Vector2(1f, 1f), Speed);
            Assert.AreEqual(Speed, velocity.magnitude, Tolerance);
        }

        [Test]
        public void HalfStickInput_GivesHalfSpeed()
        {
            var velocity = MovementMath.ComputeVelocity(new Vector2(0.5f, 0f), Speed);
            Assert.AreEqual(Speed / 2f, velocity.x, Tolerance);
        }

        [Test]
        public void Facing_FollowsInputDirection()
        {
            var facing = MovementMath.UpdateFacing(Vector2.down, new Vector2(-3f, 0f));
            Assert.AreEqual(Vector2.left, facing);
        }

        [Test]
        public void Facing_IsKeptWhenThereIsNoInput()
        {
            var facing = MovementMath.UpdateFacing(Vector2.left, Vector2.zero);
            Assert.AreEqual(Vector2.left, facing);
        }
    }
}
