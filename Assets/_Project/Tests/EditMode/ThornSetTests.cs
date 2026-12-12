using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Diken takımı (Ekipman_Listesi.txt 26): saldırana hasar ve yavaşlık, kanama, saldırı yavaşlığı, dikenler.</summary>
    public class ThornSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void ThornSword_HurtsAndSlowsAttacker()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("thorn_sword"), EquipmentTier.White);
            effects.ThornOnHurt(HitFrom(attacker), 0);
            Assert.AreEqual(97, attacker.Current, "Bloklansa da 3 hasar");
            Assert.IsFalse(Chill.IsSlowedNow(attacker), "Beyazda yavaşlatmaz");
            equipment.Equip(Load("thorn_sword"), EquipmentTier.Purple);
            effects.ThornOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(0.5f, attacker.GetComponent<Chill>().Slow, 0.001f, "Morda %50");
        }

        [Test]
        public void ThornSword_MoreDamageToRecentAttackers()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            var other = Enemy(Origin + Vector2.down);
            equipment.Equip(Load("thorn_sword"), EquipmentTier.Orange);
            effects.ThornOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(112, effects.ModifyOutgoing(attacker, 100), "Turuncuda +12");
            Assert.AreEqual(100, effects.ModifyOutgoing(other, 100));
        }

        [Test]
        public void ThornShield_BleedsAttacker_AndSlowsItsAttacks()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("thorn_shield"), EquipmentTier.White);
            effects.ThornOnHurt(HitFrom(attacker), 5);
            var bleed = attacker.GetComponent<ThornBleed>();
            Assert.AreEqual(1f, bleed.Remaining, 0.01f);
            Assert.AreEqual(2, bleed.DamagePerTick);
            Assert.IsFalse(AttackSlow.IsSlowedNow(attacker), "Beyazda saldırı yavaşlamaz");
            equipment.Equip(Load("thorn_shield"), EquipmentTier.Orange);
            effects.ThornOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(5f, bleed.Remaining, 0.01f, "Turuncuda 5 sn");
            Assert.AreEqual(6, bleed.DamagePerTick, "saniyede 6");
            Assert.AreEqual(5f, AttackSlow.TimeMultiplierOf(attacker), 0.01f, "%80 yavaş: saldırı 5 kat uzun");
        }

        [Test]
        public void ThornSet_MeleeHurtGrowsSpikes()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up, 200);
            equipment.Equip(Load("thorn_shield"), EquipmentTier.Purple);
            effects.ThornOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(200, attacker.Current, "Kılıç yokken diken yok");
            equipment.Equip(Load("thorn_sword"), EquipmentTier.White);
            effects.ThornOnHurt(HitFrom(attacker), 0);
            Assert.AreEqual(197, attacker.Current, "Bloklanan vuruşta (hasar yok) diken çıkmaz, yalnız kılıç dikeni");
            effects.ThornOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(197 - 10 - 3, attacker.Current, "Takımda 10 diken hasarı (mor kalkan)");
            var poison = attacker.GetComponent<Poison>();
            Assert.AreEqual(2f, poison.Remaining, 0.01f);
            Assert.AreEqual(2, poison.DamagePerTick);
        }
    }
}
