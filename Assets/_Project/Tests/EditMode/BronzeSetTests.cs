using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Bronz takımı (Ekipman_Listesi.txt 11): Savaş Yükü, hasar sonrası azaltma, takımda yük başına azaltma.</summary>
    public class BronzeSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void BronzeSword_WarStacksAddDamage_UpToTheMax()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("bronze_sword"), EquipmentTier.Green);
            effects.OnAttacked(1);
            Assert.AreEqual(0, effects.WarStacks, "Yeşilde yük yok");

            equipment.Equip(Load("bronze_sword"), EquipmentTier.Blue);
            for (var i = 0; i < 7; i++)
                effects.OnAttacked(i + 1);
            Assert.AreEqual(5, effects.WarStacks, "Mavide en fazla 5");
            Assert.AreEqual(15, effects.ModifyOutgoing(enemy, 10), "Yük başına +1");

            equipment.Equip(Load("bronze_sword"), EquipmentTier.Orange);
            for (var i = 0; i < 3; i++)
                effects.OnAttacked(i + 1);
            Assert.AreEqual(7, effects.WarStacks, "Turuncuda en fazla 7");
            Assert.AreEqual(31, effects.ModifyOutgoing(enemy, 10), "Yük başına +3");
            Assert.AreEqual(3f, equipment.Effect(EquipmentEffect.WarStackSeconds), "3 sn sonra sıfırlanır");
        }

        [Test]
        public void BronzeShield_AfterTakingDamage_LessDamageForTwoSeconds()
        {
            var player = Player(out var equipment, out var effects);
            equipment.Equip(Load("bronze_shield"), EquipmentTier.Orange);
            Assert.AreEqual(100, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Hasar almadan azaltma yok");
            effects.BronzeOnHurt(new DamageInfo(5, Vector2.down), 5);
            Assert.IsTrue(effects.HasHurtReduction);
            Assert.AreEqual(80, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Turuncuda %20");
        }

        [Test]
        public void BronzeSet_EachStackReducesIncomingDamage()
        {
            Player(out var equipment, out var effects);
            equipment.Equip(Load("bronze_sword"), EquipmentTier.Orange);
            equipment.Equip(Load("bronze_shield"), EquipmentTier.Purple);
            for (var i = 0; i < 4; i++)
                effects.OnAttacked(i + 1);
            Assert.AreEqual(100 - 4 * 2, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Yük başına 2 (turuncu)");
        }
    }
}
