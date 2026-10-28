using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Büyü takımı (Ekipman_Listesi.txt 32-33): bütün çevreye vuruş, büyü dalgası, her yönden blok, hassaslaştırma.</summary>
    public class ArcaneSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void ArcaneSword_HitsAllAround_WithTierDamage()
        {
            var player = Player(out var equipment, out _);
            var combat = player.GetComponent<PlayerCombat>();
            var range = combat.AttackRange;
            equipment.Equip(Load("arcane_sword"), EquipmentTier.White);
            Assert.AreEqual(360f, combat.SwingArc);
            Assert.AreEqual(range, combat.AttackRange, 0.001f, "Açı artmadıysa yarıçap aynı");
            Assert.AreEqual(0.8f, combat.SwingDamageMultiplier, 0.001f);
            equipment.Equip(Load("arcane_sword"), EquipmentTier.Orange);
            Assert.AreEqual(1.2f, combat.SwingDamageMultiplier, 0.001f, "Turuncuda %120");
            combat.ApplyReach(combat.Knockback, combat.BaseAttackArc * 1.5f, range, 1f);
            Assert.AreEqual(range * 1.25f, combat.AttackRange, 0.001f, "Açı %50 artınca yarıçap %25");
        }

        [Test]
        public void ArcaneWave_PassesThrough_SlowsAndEchoes()
        {
            Player(out var equipment, out var effects);
            var a = Enemy(Origin + Vector2.right * 2f, 200);
            var b = Enemy(Origin + Vector2.right * 4f, 200);
            var behind = Enemy(Origin + Vector2.right * 3f + Vector2.up * 1.2f, 200);
            equipment.Equip(Load("arcane_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.ArcaneWave, effects.Special);
            Assert.AreEqual(2, effects.ArcaneWave(Origin, Vector2.right));
            Assert.AreEqual(160, a.Current);
            Assert.AreEqual(160, b.Current);
            Assert.IsTrue(Chill.IsSlowedNow(a), "Morda yavaşlatır");
            Assert.AreEqual(200, behind.Current, "Morda ikinci dalga yok");
            equipment.Equip(Load("arcane_sword"), EquipmentTier.Orange);
            effects.ArcaneWave(Origin, Vector2.right);
            Assert.AreEqual(200 - 25, behind.Current, "Turuncuda ikinci dalga 25");
        }

        [Test]
        public void ArcaneSet_WaveHitsMayGiveShieldPoints()
        {
            Player(out var equipment, out var effects);
            Enemy(Origin + Vector2.right * 2f, 500);
            equipment.Equip(Load("arcane_sword"), EquipmentTier.Purple);
            effects.Roll = () => 0.05f;
            effects.ArcaneWave(Origin, Vector2.right);
            Assert.AreEqual(0, effects.ShieldPoints, "Kalkan yokken yok");
            equipment.Equip(Load("arcane_shield"), EquipmentTier.White);
            effects.ArcaneWave(Origin, Vector2.right);
            Assert.AreEqual(5, effects.ShieldPoints, "Takımda %10 tuttu: 5 puan");
        }

        [Test]
        public void ArcaneShield_BlocksAllAround_EfficiencyAndSensitize()
        {
            var player = Player(out var equipment, out var effects);
            var combat = player.GetComponent<PlayerCombat>();
            var baseReduction = combat.BlockReduction;
            equipment.Equip(Load("arcane_shield"), EquipmentTier.Blue);
            Assert.AreEqual(360f, combat.BlockArc);
            Assert.AreEqual(Mathf.Clamp01(baseReduction * 0.7f), combat.BlockReduction, 0.001f, "Mavide %70 verim");
            equipment.Equip(Load("arcane_shield"), EquipmentTier.Orange);
            var attacker = Enemy(Origin + Vector2.up);
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsTrue(effects.IsSensitized(attacker));
            Health.IncomingAmplifier = effects.AmplifyIncoming;
            attacker.TakeDamageOverTime(10, null);
            Assert.AreEqual(88, attacker.Current, "%20 fazla hasar");
        }
    }
}
