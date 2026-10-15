using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Gerçek fizik motoruyla hareket testleri: oyun çalışırken oyuncu yürüyor mu, duvardan geçiyor mu?
    /// </summary>
    public class PlayerMovementTests
    {
        private GameObject player;
        private GameObject wall;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("TestPlayer");
            player.AddComponent<Rigidbody2D>();
            player.AddComponent<CircleCollider2D>().radius = 0.3f;
            player.AddComponent<PlayerMovement>().MoveSpeed = 5f;
        }

        [TearDown]
        public void TearDown()
        {
            // Hemen sil: bir sonraki testin oyuncusu aynı noktada doğup buna çarpmasın.
            Object.DestroyImmediate(player);
            if (wall != null)
                Object.DestroyImmediate(wall);
        }

        private static IEnumerator WaitPhysics(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end)
                yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator RightInput_MovesPlayerRight()
        {
            player.GetComponent<PlayerMovement>().SetMoveInput(Vector2.right);
            yield return WaitPhysics(0.5f);

            Assert.Greater(player.transform.position.x, 1.5f);
            Assert.AreEqual(0f, player.transform.position.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator NoInput_PlayerStaysStill()
        {
            yield return WaitPhysics(0.3f);
            Assert.AreEqual(Vector3.zero, player.transform.position);
        }

        [UnityTest]
        public IEnumerator Gravity_DoesNotPullPlayerDown()
        {
            yield return WaitPhysics(0.5f);
            Assert.AreEqual(0f, player.GetComponent<Rigidbody2D>().gravityScale);
            Assert.AreEqual(0f, player.transform.position.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator Wall_BlocksPlayer()
        {
            wall = new GameObject("TestWall");
            wall.transform.position = new Vector3(2f, 0f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 10f);

            player.GetComponent<PlayerMovement>().SetMoveInput(Vector2.right);
            yield return WaitPhysics(1.5f);

            // Duvarın sol kenarı x=1.5, oyuncu yarıçapı 0.3 -> en fazla ~1.2'ye gelebilir.
            Assert.Less(player.transform.position.x, 1.3f);
            Assert.Greater(player.transform.position.x, 1f);
        }

        [Test]
        public void Facing_UpdatesWithInput()
        {
            var movement = player.GetComponent<PlayerMovement>();
            movement.SetMoveInput(Vector2.left);
            Assert.AreEqual(Vector2.left, movement.Facing);
        }

        [Test]
        public void Look_FlipsSpriteAndOverridesWalkingDirection()
        {
            var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(player.transform, false);
            var movement = player.GetComponent<PlayerMovement>();
            var field = typeof(PlayerMovement).GetField("spriteRenderer",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(movement, sprite);

            movement.SetLook(Vector2.left);
            Assert.IsTrue(sprite.flipX, "Fare solda: sola bakmalı");

            movement.SetMoveInput(Vector2.right);
            Assert.IsTrue(sprite.flipX, "Sağa yürürken bile fareye bakmalı");
        }

        [Test]
        public void MoveSpeed_CannotBeNegative()
        {
            var movement = player.GetComponent<PlayerMovement>();
            movement.MoveSpeed = -3f;
            Assert.AreEqual(0f, movement.MoveSpeed);
        }
    }
}
