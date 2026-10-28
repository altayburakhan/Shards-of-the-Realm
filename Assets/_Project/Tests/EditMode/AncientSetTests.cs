using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kadim takımı (Ekipman_Listesi.txt 23): dolan enerjiyle güçlenen saldırı, sıfırlanan hasar, tehlike bağışıklığı.</summary>
    public class AncientSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void AncientSword_ChargedSwingDealsBonusOnce()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("ancient_sword"), EquipmentTier.Purple);
            Assert.IsTrue(effects.IsAncientSwordCharged, "Başta dolu");
            effects.OnAttacked(1);
            Assert.IsFalse(effects.IsAncientSwordCharged, "Savurma enerjiyi harcar");
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(100 - 28, enemy.Current, "Morda 28 ek hasar");
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(100 - 28, enemy.Current, "Aynı savurmada bir kez");
            effects.OnAttacked(2);
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(100 - 28, enemy.Current, "Enerji dolmadan güçlenmez");
        }

        [Test]
        public void AncientSword_OrangeSplashesNearby()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right * 2f);
            var near = Enemy(Origin + Vector2.right * 3f);
            var far = Enemy(Origin + Vector2.right * 5f);
            Physics2D.SyncTransforms();
            equipment.Equip(Load("ancient_sword"), EquipmentTier.Orange);
            effects.OnAttacked(1);
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(100 - 40, enemy.Current);
            Assert.AreEqual(100 - 15, near.Current, "Yakındakine 15");
            Assert.AreEqual(100, far.Current);
        }

        [Test]
        public void AncientSet_ChargedSwingGrantsHazardImmunity()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            equipment.Equip(Load("ancient_sword"), EquipmentTier.Orange);
            effects.OnAttacked(1);
            Assert.IsFalse(health.IsHazardImmune, "Kalkan yokken yok");
            equipment.Equip(Load("ancient_shield"), EquipmentTier.White);
            effects.ChargeAncientNow();
            effects.OnAttacked(2);
            Assert.IsTrue(health.IsHazardImmune, "Takımda (turuncu kılıç 5 sn)");
        }

        [Test]
        public void AncientShield_ChargedShieldNegatesNextHit_AndHeals()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var attacker = Enemy(Origin + Vector2.up);
            health.TakeDamage(new DamageInfo(30, Vector2.zero, 0f, attacker.gameObject));
            equipment.Equip(Load("ancient_shield"), EquipmentTier.Orange);
            var before = health.Current;
            Assert.AreEqual(0, effects.Filter(HitFrom(attacker, 20)).Amount, "Dolu enerji hasarı sıfırlar");
            Assert.AreEqual(before + 10, health.Current, "Turuncuda 10 can");
            Assert.AreEqual(20, effects.Filter(HitFrom(attacker, 20)).Amount, "Enerji yeniden dolmalı");
        }
    }
}
