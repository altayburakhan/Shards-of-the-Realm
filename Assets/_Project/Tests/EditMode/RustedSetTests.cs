using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Paslı takımı (Ekipman_Listesi.txt 16): çürüme, bulaşma, çürümüşlerden az hasar, öldürünce azaltma.</summary>
    public class RustedSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void RustedSword_RotsWhatItHits_LongerAndStrongerWithTier()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("rusted_sword"), EquipmentTier.White);
            effects.OnSwordHit(enemy, 5);
            var rot = enemy.GetComponent<Rot>();
            Assert.AreEqual(2f, rot.Remaining, 0.01f, "Temel 2 sn");
            Assert.AreEqual(3, rot.DamagePerTick);

            equipment.Equip(Load("rusted_sword"), EquipmentTier.Orange);
            effects.OnSwordHit(enemy, 5);
            Assert.AreEqual(6f, rot.Remaining, 0.01f, "Turuncuda 6 sn");
            Assert.AreEqual(9, rot.DamagePerTick, "saniyede 9");
            rot.Tick(1f);
            Assert.AreEqual(91, enemy.Current, "Çürüme hasarı");
        }

        [Test]
        public void RottedEnemyDies_RotSpreadsToNearby()
        {
            Player(out var equipment, out var effects);
            var dying = Enemy(Origin + new Vector2(3f, 0f));
            var near = Enemy(Origin + new Vector2(4f, 0f));
            var near2 = Enemy(Origin + new Vector2(3f, 1.5f));
            equipment.Equip(Load("rusted_sword"), EquipmentTier.Blue);
            Rot.Infect(dying, 3f, 2, null);
            Assert.AreEqual(1, effects.SpreadRot(dying), "Mavide bir düşmana");
            equipment.Equip(Load("rusted_sword"), EquipmentTier.Orange);
            Assert.AreEqual(2, effects.SpreadRot(dying), "Turuncuda yakındakilerin hepsine");
            Assert.IsTrue(Rot.IsRottingNow(near) && Rot.IsRottingNow(near2));
        }

        [Test]
        public void RustedShield_LessDamageFromRotted_AndAfterKillingRotted()
        {
            Player(out var equipment, out var effects);
            var rotted = Enemy(Origin + Vector2.up);
            var clean = Enemy(Origin + Vector2.down);
            Rot.Infect(rotted, 3f, 1, null);
            equipment.Equip(Load("rusted_shield"), EquipmentTier.Orange);
            Assert.AreEqual(80, effects.Filter(HitFrom(rotted, 100)).Amount, "Turuncuda %20");
            Assert.AreEqual(100, effects.Filter(HitFrom(clean, 100)).Amount, "Çürümemişten azaltma yok");

            effects.RustOnKill(rotted);
            Assert.IsTrue(effects.HasRotKillReduction);
            Assert.AreEqual(85, effects.Filter(HitFrom(clean, 100)).Amount, "Çürümüş öldürünce 4 sn %15");
        }

        [Test]
        public void RustedSet_RottedEnemiesHitEvenWeaker()
        {
            Player(out var equipment, out var effects);
            var rotted = Enemy(Origin + Vector2.up);
            Rot.Infect(rotted, 3f, 1, null);
            equipment.Equip(Load("rusted_shield"), EquipmentTier.Purple);
            Assert.AreEqual(85, effects.Filter(HitFrom(rotted, 100)).Amount, "Kalkan %15");
            equipment.Equip(Load("rusted_sword"), EquipmentTier.Orange);
            Assert.AreEqual(68, effects.Filter(HitFrom(rotted, 100)).Amount, "Takım: bir %20 daha (iki parçanın büyüğü)");
        }
    }
}
