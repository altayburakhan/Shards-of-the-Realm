using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Cüce takımı (Ekipman_Listesi.txt 28): her N. saldırı ve blokta sersemletme, yer vuruşları, sersemlemişe fazla hasar.</summary>
    public class DwarvenSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void DwarvenSword_EveryThirdSwingStuns_EverySecondFromBlue()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("dwarven_sword"), EquipmentTier.White);
            for (var i = 1; i <= 2; i++)
            {
                effects.OnAttacked(i);
                effects.OnSwordHit(enemy, 1);
            }
            Assert.IsFalse(EquipmentEffects.IsStunnedNow(enemy));
            effects.OnAttacked(3);
            effects.OnSwordHit(enemy, 1);
            Assert.IsTrue(EquipmentEffects.IsStunnedNow(enemy), "3. saldırı sersemletir");

            equipment.Equip(Load("dwarven_sword"), EquipmentTier.Blue);
            Assert.AreEqual(2f, equipment.Effect(EquipmentEffect.DwarvenStunEvery), "Mavide her 2.");
        }

        [Test]
        public void DwarfSlam_DamagesArea_StunsNonBosses()
        {
            Player(out var equipment, out var effects);
            var inFront = Enemy(Origin + Vector2.right * 1.5f);
            var boss = Enemy(Origin + Vector2.right * 1.2f + Vector2.up * 0.5f, 500);
            boss.gameObject.AddComponent<BossController>();
            var behind = Enemy(Origin + Vector2.left * 2f);
            equipment.Equip(Load("dwarven_sword"), EquipmentTier.Orange);
            Assert.AreEqual(2, effects.DwarfSlam(Origin, Vector2.right));
            Assert.AreEqual(55, inFront.Current, "Turuncuda 45");
            Assert.AreEqual(455, boss.Current);
            Assert.IsTrue(EquipmentEffects.IsStunnedNow(inFront));
            Assert.IsFalse(EquipmentEffects.IsStunnedNow(boss), "Boss sersemlemez");
            Assert.AreEqual(100, behind.Current);
        }

        [Test]
        public void DwarvenShield_BlockStuns_AndRSlamStuns()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("dwarven_shield"), EquipmentTier.Purple);
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsFalse(EquipmentEffects.IsStunnedNow(attacker));
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsTrue(EquipmentEffects.IsStunnedNow(attacker), "Morda her 2. blok");
            Assert.AreEqual(1, effects.ShieldSlam(Origin, Vector2.right));
            Assert.AreEqual(3f, attacker.GetComponent<Stagger>().StunRemaining, 0.05f, "Morda 3 sn");
        }

        [Test]
        public void DwarvenSet_MoreDamageToStunned()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("dwarven_sword"), EquipmentTier.Orange);
            enemy.GetComponent<Stagger>().Apply(Vector2.zero, 0f, 2f);
            Assert.AreEqual(100, effects.ModifyOutgoing(enemy, 100), "Kalkan yokken yok");
            equipment.Equip(Load("dwarven_shield"), EquipmentTier.Purple);
            Assert.AreEqual(125, effects.ModifyOutgoing(enemy, 100), "Takımda %25 (turuncu kılıç)");
        }
    }
}
