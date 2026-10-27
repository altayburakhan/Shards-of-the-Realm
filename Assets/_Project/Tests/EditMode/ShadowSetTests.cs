using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Gölge takımı (Ekipman_Listesi.txt 7): kritik ihtimali ve hasarı, bloktan sonra kritik, takımda kritikle can.</summary>
    public class ShadowSetTests : EquipmentEffectTestBase
    {
        private static float Crit(EquipmentDefinition item, EquipmentTier tier)
        {
            var total = 0f;
            foreach (var modifier in item.ModifiersFor(tier))
                if (modifier.stat == PlayerStat.CritChance)
                    total += modifier.value;
            return total;
        }

        [Test]
        public void ShadowSword_CritChanceAndDamage_OnTopOfTheGeneralCrit()
        {
            var player = Player(out var equipment, out _);
            var combat = player.GetComponent<PlayerCombat>();
            var sword = Load("shadow_sword");
            Assert.AreEqual(0.05f, Crit(sword, EquipmentTier.White), 0.001f, "Temel %5");
            Assert.AreEqual(0.10f, Crit(sword, EquipmentTier.Blue), 0.001f);
            Assert.AreEqual(0.20f, Crit(sword, EquipmentTier.Orange), 0.001f);

            Assert.AreEqual(PlayerCombat.CritMultiplier, combat.CritDamageMultiplier, 0.001f, "Gölgesiz ×2");
            equipment.Equip(sword, EquipmentTier.White);
            Assert.AreEqual(2.5f, combat.CritDamageMultiplier, 0.001f, "Beyazda ×2.5");
            equipment.Equip(sword, EquipmentTier.Orange);
            Assert.AreEqual(3f, combat.CritDamageMultiplier, 0.001f, "Turuncuda ×3");
            equipment.Equip(Load("shadow_shield"), EquipmentTier.Orange);
            Assert.AreEqual(3.25f, combat.CritDamageMultiplier, 0.001f, "Kalkan da ekler");
        }

        [Test]
        public void ShadowShield_BlockGivesCritChanceForASecond()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsFalse(effects.HasBlockCrit, "Gölge Kalkanı yokken yok");

            equipment.Equip(Load("shadow_shield"), EquipmentTier.Orange);
            Assert.AreEqual(0.40f, equipment.Effect(EquipmentEffect.BlockCritChance), 0.001f, "Turuncuda %40");
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsTrue(effects.HasBlockCrit);
        }

        [Test]
        public void ShadowSet_CriticalHitsHeal()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var combat = player.GetComponent<PlayerCombat>();
            var enemy = Enemy(Origin + Vector2.up);
            health.TakeDamageOverTime(20, null);
            var hurt = health.Current;

            equipment.Equip(Load("shadow_sword"), EquipmentTier.Purple);
            equipment.Equip(Load("shadow_shield"), EquipmentTier.Orange);
            typeof(PlayerCombat).GetProperty(nameof(PlayerCombat.LastHitWasCritical)).SetValue(combat, false);
            effects.OnSwordHit(enemy, 10);
            Assert.AreEqual(hurt, health.Current, "Kritik değilse can yok");
            typeof(PlayerCombat).GetProperty(nameof(PlayerCombat.LastHitWasCritical)).SetValue(combat, true);
            effects.OnSwordHit(enemy, 10);
            Assert.AreEqual(hurt + 2, health.Current, "Takımda kritik başına 2 can (turuncu kalkan)");
        }
    }
}
