using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Demir takımı: Ön Levha (Göğüslük), Demir Pençe, Demir Topuk.</summary>
    public class IronWearTests : WearTestBase
    {
        [Test]
        public void FrontPlate_ReducesFrontalHits_DeflectsArrowsBackAtShooter()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("breastplate"), EquipmentTier.Orange);
            var wear = Wear(player);
            var aim = player.GetComponent<Gameplay.Player.PlayerCombat>().Aim;
            var melee = Enemy(Origin + aim);
            Assert.AreEqual(80, wear.Filter(new DamageInfo(100, -aim, 0f, melee.gameObject)).Amount, "Önden %20 az");
            Assert.AreEqual(100, wear.Filter(new DamageInfo(100, aim, 0f, melee.gameObject)).Amount, "Arkadan korumaz");
            var archer = Enemy(Origin + aim * 6f);
            Assert.AreEqual(0, wear.Filter(new DamageInfo(10, -aim, 0f, archer.gameObject)).Amount, "Ok seker (zar 0)");
            Assert.AreEqual(archer.Max - 10, archer.Current, "Seken ok atana çarpar");
        }

        [Test]
        public void IronGauntlets_BashHitDealsExtraAndHeals()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("iron_gauntlets"), EquipmentTier.Orange);
            var wear = Wear(player);
            var health = player.GetComponent<Health>();
            health.Configure(100, Faction.Player, 0f);
            health.TakeDamageOverTime(10, null);
            var enemy = Enemy(Origin + Vector2.right);
            Invoke(wear, "OnBashHit", enemy, 5);
            Assert.AreEqual(enemy.Max - 12, enemy.Current, "Turuncu: +12");
            Assert.AreEqual(92, health.Current, "Vurulan başına 2 can");
        }

        [Test]
        public void IronSet_BackPlateNeedsBreastplate()
        {
            Player(out var equipment, out _);
            equipment.Equip(Load("breastplate"), EquipmentTier.Orange);
            Assert.AreEqual(0f, equipment.WearSetEffect(EquipmentEffect.WearSetBackPlate));
            equipment.Equip(Load("iron_boots"), EquipmentTier.White);
            equipment.Equip(Load("iron_gauntlets"), EquipmentTier.White);
            Assert.AreEqual(0.12f, equipment.WearSetEffect(EquipmentEffect.WearSetBackPlate), 0.001f);
        }
    }
}
