using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Halkalı takımı: İletken Halkalar, Kıvılcım Kıvrımı, Statik Adım.</summary>
    public class RingWearTests : WearTestBase
    {
        [Test]
        public void Sparks_BuildFromHits_DischargeAsLightning_Jump()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("ring_mail"), EquipmentTier.Orange);
            var wear = Wear(player);
            for (var i = 0; i < 12; i++)
                Invoke(wear, "RingOnHurt", new DamageInfo(5, Vector2.down), false);
            Assert.AreEqual(3, wear.Sparks, "Turuncu: her 3 darbede, en fazla 3");
            var target = Enemy(Origin + Vector2.right);
            var near = Enemy(Origin + new Vector2(2f, 0f));
            Invoke(wear, "RingOnHit", target);
            Assert.AreEqual(target.Max - 45, target.Current, "3 Kıvılcım x 15");
            Assert.AreEqual(near.Max - 22, near.Current, "Yakındakine yarısı");
            Assert.AreEqual(0, wear.Sparks);
            Invoke(wear, "RingOnHurt", new DamageInfo(5, Vector2.down, kind: DamageKind.Lightning), false);
            Assert.AreEqual(1, wear.Sparks, "Yıldırım hasarı hemen Kıvılcım (sayaçta da biri)");
        }

        [Test]
        public void Blocks_CountOnlyWithTheSet()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("ring_mail"), EquipmentTier.Orange);
            var wear = Wear(player);
            for (var i = 0; i < 3; i++)
                Invoke(wear, "RingOnHurt", new DamageInfo(5, Vector2.down), true);
            Assert.AreEqual(0, wear.Sparks, "Takım yokken blok sayılmaz");
            equipment.Equip(Load("ring_mail_boots"), EquipmentTier.White);
            equipment.Equip(Load("ring_mail_gloves"), EquipmentTier.White);
            for (var i = 0; i < 3; i++)
                Invoke(wear, "RingOnHurt", new DamageInfo(5, Vector2.down), true);
            Assert.AreEqual(1, wear.Sparks);
        }

        [Test]
        public void Arc_EveryFourthHit_HitsNearbyEnemies()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("ring_mail_gloves"), EquipmentTier.Orange);
            var wear = Wear(player);
            var target = Enemy(Origin + Vector2.right);
            var near = Enemy(Origin + new Vector2(2f, 0f));
            for (var i = 0; i < 3; i++)
                Invoke(wear, "RingOnHit", target);
            Assert.AreEqual(near.Max, near.Current);
            Invoke(wear, "RingOnHit", target);
            Assert.AreEqual(near.Max - 15, near.Current, "Turuncu: her 4. isabette 15");
        }
    }
}
