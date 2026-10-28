using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Hayalet takımı (Ekipman_Listesi.txt 25): düşmanlardan geçme, Z duvar geçişi, R hayalet atılması.</summary>
    public class GhostSetTests : EquipmentEffectTestBase
    {
        private static Collider2D BodyOf(GameObject player)
        {
            foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                if (!collider.isTrigger)
                    return collider;
            return null;
        }

        /// <summary>EditMode'da Awake çalışmaz: hareket ve savaş bileşenleri (nişan) elle başlatılır.</summary>
        private static void Awaken(GameObject player)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            foreach (var component in new MonoBehaviour[] { player.GetComponent<PlayerMovement>(), player.GetComponent<PlayerCombat>() })
                component.GetType().GetMethod("Awake", flags)?.Invoke(component, null);
        }

        private BoxCollider2D Wall(Vector2 position, Vector2 size)
        {
            var go = new GameObject("Wall");
            created.Add(go);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            Physics2D.SyncTransforms();
            return box;
        }

        [Test]
        public void GhostSword_PassesThroughEnemies()
        {
            var player = Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right);
            var body = BodyOf(player);
            var enemyBody = enemy.GetComponent<Collider2D>();
            equipment.Equip(Load("ghost_sword"), EquipmentTier.White);
            effects.RefreshGhostCollisions();
            Assert.IsTrue(Physics2D.GetIgnoreCollision(body, enemyBody), "Beyazda bile düşmandan geçer");
            equipment.Equip(Load("swamp_sword"), EquipmentTier.White);
            effects.RefreshGhostCollisions();
            Assert.IsFalse(Physics2D.GetIgnoreCollision(body, enemyBody), "Başka kılıçta geri gelir");
        }

        [Test]
        public void GhostPhase_PassesWalls_EndsOnFreeGround()
        {
            var player = Player(out var equipment, out var effects);
            var body = BodyOf(player);
            Awaken(player);
            var wall = Wall(Origin, new Vector2(2f, 2f));
            equipment.Equip(Load("ghost_sword"), EquipmentTier.Purple);
            Assert.IsTrue(effects.TrySpecial());
            Assert.IsTrue(effects.IsGhostPhasing);
            Assert.IsTrue(Physics2D.GetIgnoreCollision(body, wall), "Z sürerken duvardan geçer");
            effects.EndGhostPhase();
            Assert.IsFalse(Physics2D.GetIgnoreCollision(body, wall));
            var at = (Vector2)player.transform.position;
            Assert.Greater(Mathf.Max(Mathf.Abs(at.x - Origin.x), Mathf.Abs(at.y - Origin.y)), 1f, "Duvarın dışına çıkar");
            Assert.Less(Vector2.Distance(at, Origin), 2.5f, "En yakın boş yere");
        }

        [Test]
        public void GhostPhase_OrangeHitsEnemiesPassedThroughOnce()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin);
            equipment.Equip(Load("ghost_sword"), EquipmentTier.Purple);
            effects.StartGhostPhase();
            Assert.AreEqual(0, effects.GhostPhaseStrike(), "Morda hasar yok");
            effects.EndGhostPhase();
            equipment.Equip(Load("ghost_sword"), EquipmentTier.Orange);
            effects.StartGhostPhase();
            Assert.AreEqual(1, effects.GhostPhaseStrike());
            Assert.AreEqual(0, effects.GhostPhaseStrike(), "Z başına bir kez");
            Assert.AreEqual(80, enemy.Current);
        }

        [Test]
        public void GhostShield_DashLeavesGhost_RecallFromPurple()
        {
            var player = Player(out var equipment, out var effects);
            Awaken(player);
            equipment.Equip(Load("ghost_shield"), EquipmentTier.Blue);
            Assert.IsTrue(effects.TryShieldSpecial());
            Assert.IsTrue(effects.HasGhostImage);
            Assert.AreEqual(3f, Vector2.Distance(player.transform.position, Origin), 0.01f, "Mavide 3 birim");
            Assert.IsFalse(effects.TryShieldSpecial(), "Mavide R hayalete döndürmez (beklemede)");
            Assert.IsTrue(effects.HasGhostImage);
            effects.ReturnToGhost();
            Assert.AreEqual(0f, Vector2.Distance(player.transform.position, Origin), 0.01f, "Süre bitince hayalete döner");

            equipment.Equip(Load("ghost_shield"), EquipmentTier.Orange);
            effects.GhostDash(Vector2.right);
            Assert.AreEqual(Origin.x + 4f, player.transform.position.x, 0.01f, "Turuncuda 4 birim");
            Assert.IsTrue(effects.TryShieldSpecial(), "Mordan itibaren R hemen döndürür");
            Assert.IsFalse(effects.HasGhostImage);
            Assert.AreEqual(Origin.x, player.transform.position.x, 0.01f);
        }
    }
}
