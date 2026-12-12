using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kor takımı (Ekipman_Listesi.txt 21): köz yükleri ve patlaması, kalkanla ateş direnci düşürme, takımda hasar artışı.</summary>
    public class EmberSetTests : EquipmentEffectTestBase
    {
        private static void Swing(EquipmentEffects effects, params Health[] hits)
        {
            effects.OnAttacked(1);
            foreach (var h in hits)
                effects.OnSwordHit(h, 5);
        }

        [Test]
        public void EmberSword_FourStacksBurst_MainTargetOnlyUntilBlue()
        {
            Player(out var equipment, out var effects);
            var main = Enemy(Origin + Vector2.right);
            var other = Enemy(Origin + new Vector2(1f, 0.5f));
            equipment.Equip(Load("ember_sword"), EquipmentTier.White);
            for (var i = 0; i < 3; i++)
                Swing(effects, main, other);
            Assert.AreEqual(3, effects.EmberStacks(main));
            Assert.AreEqual(0, effects.EmberStacks(other), "Yalnız ana hedef");
            Swing(effects, main, other);
            Assert.AreEqual(90, main.Current, "4. yükte 10 hasarla patlar");
            Assert.AreEqual(0, effects.EmberStacks(main), "Yükler sıfırlanır");

            equipment.Equip(Load("ember_sword"), EquipmentTier.Blue);
            Swing(effects, main, other);
            Assert.AreEqual(1, effects.EmberStacks(other), "Mavide vurulan herkese");
        }

        [Test]
        public void EmberSword_OrangeBurstAddsMaxHealthPercent()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right, 500);
            equipment.Equip(Load("ember_sword"), EquipmentTier.Orange);
            Assert.AreEqual(42, effects.EmberBurst(enemy), "32 + azami canın %2'si (10)");
        }

        [Test]
        public void EmberShield_HurtLeavesStacks_LoweringFireResistance()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("ember_shield"), EquipmentTier.Green);
            effects.EmberOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(0, effects.EmberStacks(attacker), "Yeşilde yok");
            equipment.Equip(Load("ember_shield"), EquipmentTier.Orange);
            for (var i = 0; i < 7; i++)
                effects.EmberOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(5, effects.EmberStacks(attacker), "Turuncuda en fazla 5");
            Assert.AreEqual(2f, effects.FireVulnerabilityOf(attacker), 0.001f, "Yük başına %20: 5 yük = 2x ateş hasarı");

            typeof(EquipmentEffects).GetMethod("UpdateEmberSet", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(effects, null);
            var burn = Burn.Ignite(attacker, 3f, 3, null);
            burn.Tick(1f);
            Assert.AreEqual(94, attacker.Current, "Yanma da 2 kat (3 -> 6)");
        }

        [Test]
        public void EmberSet_BurstBoostsDamage()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("ember_sword"), EquipmentTier.Purple);
            effects.EmberBurst(enemy);
            Assert.IsFalse(effects.IsBoosted(EquipmentEffects.EmberBoostKey), "Kalkan yokken yok");
            equipment.Equip(Load("ember_shield"), EquipmentTier.Purple);
            effects.EmberBurst(enemy);
            Assert.IsTrue(effects.IsBoosted(EquipmentEffects.EmberBoostKey), "Takımda patlamadan sonra hasar artışı");
        }
    }
}
