using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Yıldız takımı (Ekipman_Listesi.txt 17): Yıldız Enerjisi ve patlaması, Z yıldız düşüşü, öldürünce kalkan puanı.</summary>
    public class StarSetTests : EquipmentEffectTestBase
    {
        private static void Swing(EquipmentEffects effects, Health target)
        {
            effects.OnAttacked(1);
            effects.OnSwordHit(target, 5);
        }

        [Test]
        public void StarSword_EnergyFills_NextAttackBursts()
        {
            Player(out var equipment, out var effects);
            var target = Enemy(Origin + new Vector2(1f, 0f));
            var near = Enemy(Origin + new Vector2(2f, 0f));
            equipment.Equip(Load("star_sword"), EquipmentTier.White);
            for (var i = 0; i < 5; i++)
                Swing(effects, target);
            Assert.AreEqual(5, effects.StarEnergy, "Her saldırı 1 enerji");
            Assert.AreEqual(100, target.Current, "Henüz patlama yok");
            Swing(effects, target);
            Assert.AreEqual(90, target.Current, "Dolunca sonraki saldırı 10 ek hasar");
            Assert.AreEqual(95, near.Current, "Yakındakilere yarısı (5)");
            Assert.AreEqual(0, effects.StarEnergy);

            equipment.Equip(Load("star_sword"), EquipmentTier.Orange);
            Assert.AreEqual(3, effects.StarEnergyMax, "Turuncuda 3 saldırıda dolar");
            Assert.AreEqual(32f, equipment.Effect(EquipmentEffect.StarBurstDamage), 0.01f);
        }

        [Test]
        public void StarFall_FromPurple_HitsTheTargetArea()
        {
            Player(out var equipment, out var effects);
            var at = Origin + new Vector2(4f, 2f);
            var under = Enemy(at + new Vector2(0.5f, 0f));
            var away = Enemy(at + new Vector2(3f, 0f));
            equipment.Equip(Load("star_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("star_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.StarFall, effects.Special);
            Assert.IsTrue(effects.StarFall(at));
            Assert.AreEqual(100, under.Current, "Yıldız yere inince vurur");
            Assert.AreEqual(1, effects.LandFallingStars(true));
            Assert.AreEqual(75, under.Current, "25 hasar");
            Assert.AreEqual(100, away.Current);
            var far = effects.StarFallTarget(Vector2.right);
            Assert.LessOrEqual(Vector2.Distance(far, Origin), EquipmentEffects.StarFallReach + 0.01f);
        }

        [Test]
        public void StarShield_KillsGiveCappedShieldPoints()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("star_shield"), EquipmentTier.White);
            for (var i = 0; i < 8; i++)
                effects.StarOnKill(enemy);
            Assert.AreEqual(5, effects.ShieldPoints, "Beyazda öldürme başına 1, en fazla 5");

            var player2 = Player(out var equipment2, out var effects2);
            equipment2.Equip(Load("star_shield"), EquipmentTier.Purple);
            effects2.StarOnKill(enemy);
            Assert.AreEqual(3, effects2.ShieldPoints, "Morda 3 puan");
            Assert.AreEqual(10f, equipment2.Effect(EquipmentEffect.KillShieldSeconds), 0.01f);
            Assert.AreEqual(10f, equipment2.Effect(EquipmentEffect.ShieldPointCap), 0.01f);
        }

        [Test]
        public void StarSet_BurstsGiveShieldPoints()
        {
            Player(out var equipment, out var effects);
            var target = Enemy(Origin + new Vector2(1f, 0f));
            equipment.Equip(Load("star_sword"), EquipmentTier.Orange);
            effects.StarBurst(target);
            Assert.AreEqual(0, effects.ShieldPoints, "Kalkan yokken yok");
            equipment.Equip(Load("star_shield"), EquipmentTier.Purple);
            effects.StarBurst(target);
            Assert.AreEqual(3, effects.ShieldPoints, "Patlama başına 3 (turuncu kılıç)");
        }
    }
}
