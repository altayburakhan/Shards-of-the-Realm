using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kristal takımı (Ekipman_Listesi.txt 24): zırhı yoksayan kılıç, %10 zırhlı kalkan, takımda bosslara fazla hasar.</summary>
    public class CrystalSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void ArmorPiercingHit_SkipsArmorFilters()
        {
            var enemy = Enemy(Origin + Vector2.right);
            enemy.gameObject.AddComponent<DamageReduction>().Fraction = 0.5f;
            enemy.TakeDamage(new DamageInfo(20, Vector2.zero));
            Assert.AreEqual(90, enemy.Current, "Zırh yarıya indirir");
            enemy.TakeDamage(new DamageInfo(20, Vector2.zero, 0f, null, false, DamageKind.Hit, true));
            Assert.AreEqual(70, enemy.Current, "Zırhı yoksayan vuruş tam hasar");
            Assert.IsTrue(enemy.TakeDamageOverTime(0, null) == 0);
        }

        [Test]
        public void CrystalSword_IgnoresArmor_ShieldIsArmor()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("crystal_sword"), EquipmentTier.White);
            Assert.AreEqual(1f, equipment.Effect(EquipmentEffect.IgnoreArmor));
            Assert.AreEqual(100, effects.Filter(HitFrom(attacker, 100)).Amount);
            equipment.Equip(Load("crystal_shield"), EquipmentTier.White);
            Assert.AreEqual(90, effects.Filter(HitFrom(attacker, 100)).Amount, "%10 zırh");
        }

        [Test]
        public void CrystalSet_MoreDamageToBosses()
        {
            Player(out var equipment, out var effects);
            Health.IncomingAmplifier = effects.CrystalAmplify;
            var boss = Enemy(Origin + Vector2.right * 3f, 1000);
            boss.gameObject.AddComponent<BossController>();
            var minion = Enemy(Origin + Vector2.left * 3f);
            equipment.Equip(Load("crystal_sword"), EquipmentTier.Orange);
            boss.TakeDamageOverTime(100, null);
            Assert.AreEqual(900, boss.Current, "Kalkan yokken yok");
            equipment.Equip(Load("crystal_shield"), EquipmentTier.Purple);
            boss.TakeDamageOverTime(100, null);
            Assert.AreEqual(900 - 125, boss.Current, "Takımda %25 (turuncu kılıç), süreli hasar da");
            minion.TakeDamageOverTime(10, null);
            Assert.AreEqual(90, minion.Current, "Boss olmayana yok");
        }
    }
}
