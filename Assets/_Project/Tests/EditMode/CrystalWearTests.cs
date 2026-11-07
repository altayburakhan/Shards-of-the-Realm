using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kristal takımı: Kristal Parçaları, Kristalleşme, Kristal Kayma.</summary>
    public class CrystalWearTests : WearTestBase
    {
        [Test]
        public void Shards_AbsorbHits_Break_Regrow()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("crystal_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            Assert.AreEqual(2, wear.Shards);
            Assert.AreEqual(0, wear.Filter(new DamageInfo(40, Vector2.down)).Amount, "Turuncu: tamamen emer");
            Assert.AreEqual(0, wear.Filter(new DamageInfo(40, Vector2.down)).Amount);
            Assert.AreEqual(0, wear.Shards);
            Assert.AreEqual(40, wear.Filter(new DamageInfo(40, Vector2.down)).Amount, "Parça kalmadı");
            now = 13f;
            wear.Tick();
            Assert.AreEqual(2, wear.Shards, "12 sn'de büyür");
        }

        [Test]
        public void Crystallize_ShattersAfterHits_NextHitBonus()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("crystal_gauntlets"), EquipmentTier.Orange);
            var wear = Wear(player);
            var enemy = Enemy(Origin + Vector2.right, 200);
            for (var i = 0; i < 4; i++)
                Invoke(wear, "CrystallizeOnHit", enemy);
            Assert.AreEqual(100 + 30 + 6, wear.ModifyOutgoing(enemy, 100), "+30 ve azami canın %3'ü");
            Assert.AreEqual(100, wear.ModifyOutgoing(enemy, 100), "Bir kez");
        }
    }
}
