using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Şövalye takımı (Ekipman_Listesi.txt 29-30): can ve hasar, takımda bloklarken duvara kadar hücum.</summary>
    public class KnightSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void KnightParts_GiveHealthAndDamage()
        {
            var sword = Load("knight_sword");
            var shield = Load("knight_shield");
            Assert.AreEqual(1, sword.modifiers.Count);
            Assert.AreEqual(PlayerStat.MaxHealth, sword.modifiers[0].stat, "Kılıç tabanı azami can");
            Assert.AreEqual(PlayerStat.AttackDamage, shield.modifiers[0].stat, "Kalkan tabanı hasar");
        }

        [Test]
        public void KnightCharge_NeedsSetAndBlocking()
        {
            Player(out var equipment, out var effects);
            equipment.Equip(Load("knight_sword"), EquipmentTier.Orange);
            Assert.IsFalse(effects.HasSpecial, "Kalkan yokken Z yok");
            equipment.Equip(Load("knight_shield"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.KnightCharge, effects.Special);
            Assert.IsFalse(effects.TrySpecial(), "Bloklamıyorken başlamaz");
        }

        [Test]
        public void KnightCharge_RunsToWall_HittingEachEnemyOnce()
        {
            var player = Player(out var equipment, out var effects);
            var first = Enemy(Origin + Vector2.right * 1.5f);
            var second = Enemy(Origin + Vector2.right * 3f);
            var wall = new GameObject("Wall");
            created.Add(wall);
            wall.transform.position = Origin + Vector2.right * 5.5f;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 4f);
            Physics2D.SyncTransforms();
            equipment.Equip(Load("knight_sword"), EquipmentTier.Purple);
            equipment.Equip(Load("knight_shield"), EquipmentTier.Purple);
            Assert.IsTrue(effects.StartKnightCharge(Vector2.right));
            var steps = 0;
            while (effects.IsKnightCharging && steps++ < 100)
            {
                effects.KnightChargeStep(0.05f);
                Physics2D.SyncTransforms();
            }
            Assert.IsFalse(effects.IsKnightCharging, "Duvarda durur");
            Assert.AreEqual(80, first.Current, "Morda 20 hasar, bir kez");
            Assert.AreEqual(80, second.Current);
            Assert.IsTrue(EquipmentEffects.IsStunnedNow(second));
            Assert.Greater(player.transform.position.x, Origin.x + 4f, "Duvarın önüne kadar koştu");
            Assert.Less(player.transform.position.x, Origin.x + 5f, "Duvardan geçmez");
        }

        [Test]
        public void KnightCharge_OrangeIsInvulnerable()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up * 3f);
            equipment.Equip(Load("knight_sword"), EquipmentTier.Purple);
            equipment.Equip(Load("knight_shield"), EquipmentTier.Purple);
            effects.StartKnightCharge(Vector2.right);
            Assert.AreEqual(10, effects.Filter(HitFrom(attacker)).Amount, "Morda hasar alınır");
            effects.EndKnightCharge();
            equipment.Equip(Load("knight_shield"), EquipmentTier.Orange);
            effects.StartKnightCharge(Vector2.right);
            Assert.AreEqual(0, effects.Filter(HitFrom(attacker)).Amount, "Turuncuda hücumda hasar yok");
            effects.EndKnightCharge();
            Assert.AreEqual(10, effects.Filter(HitFrom(attacker)).Amount);
        }
    }
}
