using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class WallStrikeTests
    {
        private GameObject player;
        private GameObject wall;
        private GameObject enemy;
        private GameObject solidTarget;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("Player", typeof(Rigidbody2D));
            player.AddComponent<Health>();
            player.AddComponent<PlayerCombat>();

            // Oyuncu (0,0) ile düşman (2,0) arasında duvar.
            wall = new GameObject("Wall", typeof(BoxCollider2D));
            wall.transform.position = new Vector3(1f, 0f, 0f);
            wall.GetComponent<BoxCollider2D>().size = new Vector2(0.3f, 2f);

            enemy = new GameObject("Enemy", typeof(Rigidbody2D), typeof(CircleCollider2D));
            enemy.transform.position = new Vector3(2f, 0f, 0f);
            enemy.AddComponent<Health>().Configure(10, Faction.Enemy, 0f);

            // Gizli duvar gibi: kendisi katı, sabit bir çarpıştırıcı.
            solidTarget = new GameObject("SecretWall", typeof(BoxCollider2D));
            solidTarget.transform.position = new Vector3(0f, 1.5f, 0f);
            solidTarget.AddComponent<Health>().Configure(10, Faction.Enemy, 0f);
            Physics2D.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(enemy);
            Object.DestroyImmediate(solidTarget);
        }

        [Test]
        public void WallBlocksSword_UnlessUpgradeTaken()
        {
            var combat = player.GetComponent<PlayerCombat>();
            Assert.IsFalse(combat.CanReach(Vector2.zero, enemy.GetComponent<Health>()), "Duvar kılıcı engeller");
            combat.AttackThroughWalls = true;
            Assert.IsTrue(combat.CanReach(Vector2.zero, enemy.GetComponent<Health>()), "Duvar Arkası ile ulaşır");
        }

        [Test]
        public void SolidTargetItself_DoesNotBlock()
        {
            var combat = player.GetComponent<PlayerCombat>();
            Assert.IsTrue(combat.CanReach(Vector2.zero, solidTarget.GetComponent<Health>()), "Gizli duvara vurulabilir");
        }
    }
}
