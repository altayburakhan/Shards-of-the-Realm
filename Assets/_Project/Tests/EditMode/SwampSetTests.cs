using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Bataklık takımı (Ekipman_Listesi.txt 22): hastalık, bulaşma, blokla yavaşlatma, takımda fazla hasar.</summary>
    public class SwampSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void SwampSword_DiseasesFromGreen()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.right);
            equipment.Equip(Load("swamp_sword"), EquipmentTier.White);
            effects.OnSwordHit(enemy, 5);
            Assert.IsFalse(Disease.IsDiseasedNow(enemy), "Beyazda yok");
            equipment.Equip(Load("swamp_sword"), EquipmentTier.Orange);
            effects.OnSwordHit(enemy, 5);
            var disease = enemy.GetComponent<Disease>();
            Assert.AreEqual(6f, disease.Remaining, 0.01f);
            Assert.AreEqual(4, disease.DamagePerTick);
        }

        [Test]
        public void DiseasedEnemyDies_SpreadsWithinRadius()
        {
            Player(out var equipment, out var effects);
            var dying = Enemy(Origin + new Vector2(3f, 0f));
            var near = Enemy(Origin + new Vector2(5f, 0f));
            var far = Enemy(Origin + new Vector2(7f, 0f));
            Disease.Infect(dying, 3f, 1, null);
            equipment.Equip(Load("swamp_sword"), EquipmentTier.Blue);
            Assert.AreEqual(1, effects.SpreadDisease(dying), "Mavide bir düşmana");
            equipment.Equip(Load("swamp_sword"), EquipmentTier.Purple);
            Assert.AreEqual(1, effects.SpreadDisease(dying), "Morda 3 birim içindekilere (yalnız yakın)");
            equipment.Equip(Load("swamp_sword"), EquipmentTier.Orange);
            Assert.AreEqual(2, effects.SpreadDisease(dying), "Turuncuda 5 birim");
            Assert.IsTrue(Disease.IsDiseasedNow(far));
        }

        [Test]
        public void SwampShield_ThreeBlocksSlowTheAttacker()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("swamp_shield"), EquipmentTier.Green);
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsTrue(Disease.IsDiseasedNow(attacker), "Blok hastalık bulaştırır");
            effects.OnBlocked(HitFrom(attacker));
            Assert.IsFalse(Chill.IsSlowedNow(attacker));
            effects.OnBlocked(HitFrom(attacker));
            Assert.AreEqual(0.40f, attacker.GetComponent<Chill>().Slow, 0.001f, "3 yükte %40 yavaşlar");
        }

        [Test]
        public void SwampSet_MoreDamageToDiseased()
        {
            Player(out var equipment, out var effects);
            var sick = Enemy(Origin + Vector2.up);
            var healthy = Enemy(Origin + Vector2.down);
            Disease.Infect(sick, 3f, 1, null);
            equipment.Equip(Load("swamp_sword"), EquipmentTier.Orange);
            Assert.AreEqual(100, effects.ModifyOutgoing(sick, 100), "Kalkan yokken yok");
            equipment.Equip(Load("swamp_shield"), EquipmentTier.Purple);
            Assert.AreEqual(125, effects.ModifyOutgoing(sick, 100), "Takımda %25 (turuncu kılıç)");
            Assert.AreEqual(100, effects.ModifyOutgoing(healthy, 100));
            Assert.AreEqual(2, effects.ModifyOutgoing(sick, 1), "En az 1");
        }
    }
}
