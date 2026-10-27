using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Gümüş takımı (Ekipman_Listesi.txt 10): tam canlıya ek hasar, tam canlıdan az hasar, takımda dokunulmazlık.</summary>
    public class SilverSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void SilverSword_ExtraDamageOnlyToFullHealth()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("silver_sword"), EquipmentTier.White);
            Assert.AreEqual(110, effects.ModifyOutgoing(enemy, 100), "Temel %10");
            enemy.TakeDamageOverTime(1, null);
            Assert.AreEqual(100, effects.ModifyOutgoing(enemy, 100), "Yaralıya ek yok");

            var fresh = Enemy(Origin + Vector2.down);
            equipment.Equip(Load("silver_sword"), EquipmentTier.Blue);
            Assert.AreEqual(115, effects.ModifyOutgoing(fresh, 100), "Mavide %15");
            equipment.Equip(Load("silver_sword"), EquipmentTier.Orange);
            Assert.AreEqual(150, effects.ModifyOutgoing(fresh, 100), "Turuncuda %50");
        }

        [Test]
        public void SilverShield_LessDamageFromFullHealthEnemies()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("silver_shield"), EquipmentTier.Orange);
            Assert.AreEqual(75, effects.Filter(HitFrom(attacker, 100)).Amount, "Turuncuda %25");
            attacker.TakeDamageOverTime(1, null);
            Assert.AreEqual(100, effects.Filter(HitFrom(attacker, 100)).Amount, "Yaralıdan azaltmaz");
            equipment.Equip(Load("silver_shield"), EquipmentTier.White);
            Assert.AreEqual(0.05f, equipment.Effect(EquipmentEffect.FullHealthDamageReduction), 0.001f);
        }

        [Test]
        public void SilverSet_KillingAFullHealthEnemyGivesInvulnerability()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var wounded = Enemy(Origin + Vector2.up);
            var full = Enemy(Origin + Vector2.down);
            equipment.Equip(Load("silver_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("silver_shield"), EquipmentTier.Purple);

            wounded.TakeDamageOverTime(1, null);
            effects.ModifyOutgoing(wounded, 999);
            effects.SilverOnKill(wounded);
            Assert.IsFalse(health.IsInvulnerable, "Yaralıyı öldürmek saymaz");

            effects.ModifyOutgoing(full, 999);
            effects.SilverOnKill(full);
            Assert.IsTrue(health.IsInvulnerable, "Tam canlıyı öldürünce hasar almaz");
        }
    }
}
