using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kül takımı (Ekipman_Listesi.txt 31-32): ateş direnci, yanma koruması ve iyileşmesi, takımda ateşle iyileşme.</summary>
    public class AshSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void AshSword_ResistsFire()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var start = health.Current;
            equipment.Equip(Load("ash_sword"), EquipmentTier.Green);
            health.TakeDamageOverTime(10, null, DamageKind.Burn);
            Assert.AreEqual(start - 5, health.Current, "Yeşilde %50");
            health.TakeDamageOverTime(10, null, DamageKind.Poison);
            Assert.AreEqual(start - 15, health.Current, "Zehir ateş değil");
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("ash_sword"), EquipmentTier.Orange);
            Assert.AreEqual(0, effects.Filter(new DamageInfo(10, Vector2.down, 0f, attacker.gameObject, false, DamageKind.Burn)).Amount,
                "Turuncuda ateş vuruşu da sıfır");
        }

        [Test]
        public void AshShield_HalvesBurn_ThenImmune_ThenHeals()
        {
            var player = Player(out var equipment, out _);
            var health = player.GetComponent<Health>();
            health.TakeDamageOverTime(60, null);
            equipment.Equip(Load("ash_shield"), EquipmentTier.Green);
            var start = health.Current;
            health.TakeDamageOverTime(10, null, DamageKind.Burn);
            Assert.AreEqual(start - 5, health.Current, "Yeşilde yarısı");
            equipment.Equip(Load("ash_shield"), EquipmentTier.Blue);
            start = health.Current;
            health.TakeDamageOverTime(10, null, DamageKind.Burn);
            Assert.AreEqual(start, health.Current, "Mavide bağışık");
            equipment.Equip(Load("ash_shield"), EquipmentTier.Purple);
            start = health.Current;
            health.TakeDamageOverTime(4, null, DamageKind.Burn);
            Assert.AreEqual(start + 4, health.Current, "Morda yanma 4 iyileştirir");
        }

        [Test]
        public void AshSet_FireHeals()
        {
            var player = Player(out var equipment, out _);
            var health = player.GetComponent<Health>();
            health.TakeDamageOverTime(50, null);
            equipment.Equip(Load("ash_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("ash_shield"), EquipmentTier.White);
            var start = health.Current;
            health.TakeDamageOverTime(10, null, DamageKind.Burn);
            Assert.AreEqual(start + 10, health.Current, "Takımda (turuncu kılıç) ateş 10 iyileştirir, direnç %100");
        }
    }
}
