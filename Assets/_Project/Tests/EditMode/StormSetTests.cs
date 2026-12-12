using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Şimşek takımı (Ekipman_Listesi.txt 14): zincirleme ve düşen yıldırım, Z fırtına, blok yükleri, bağ.</summary>
    public class StormSetTests : EquipmentEffectTestBase
    {
        private Health[] Row(int count)
        {
            var enemies = new Health[count];
            for (var i = 0; i < count; i++)
                enemies[i] = Enemy(Origin + new Vector2(1f + i * 1.2f, 0f));
            return enemies;
        }

        [Test]
        public void StormSword_ChainLightning_JumpsBetweenFiveForHalfDamage()
        {
            Player(out var equipment, out var effects);
            var row = Row(7);
            equipment.Equip(Load("storm_sword"), EquipmentTier.White);
            effects.Roll = () => 0.5f;
            effects.OnSwordHit(row[0], 20);
            Assert.AreEqual(100, row[1].Current, "%10'un dışında zincir yok");

            effects.Roll = () => 0f;
            effects.OnSwordHit(row[0], 20);
            Assert.AreEqual(100, row[0].Current, "Vurulan zincirden ayrıca hasar almaz");
            for (var i = 1; i < 5; i++)
                Assert.AreEqual(90, row[i].Current, $"{i}: vuruşun yarısı");
            Assert.AreEqual(100, row[5].Current, "En fazla 5 düşman (vurulan dahil)");
            Assert.IsNotNull(Object.FindAnyObjectByType<EffectFlipbook>(), "Yıldırım efekti");
        }

        [Test]
        public void LightningStrike_FromBlue_HitsTargetAndJumpsToNearest()
        {
            Player(out var equipment, out var effects);
            var row = Row(4);
            equipment.Equip(Load("storm_sword"), EquipmentTier.Blue);
            Assert.AreEqual(0.20f, equipment.Effect(EquipmentEffect.ChainLightningChance), 0.001f, "Zincir %10 artar");
            Assert.AreEqual(3, effects.LightningStrike(row[0]), "Hedef ve en yakın 2 düşman");
            Assert.AreEqual(88, row[0].Current, "12 ek hasar");
            Assert.AreEqual(94, row[1].Current, "Yarısı");
            Assert.AreEqual(94, row[2].Current);
            Assert.AreEqual(100, row[3].Current);
        }

        [Test]
        public void StormSurge_FromPurple_RaisesBothChances()
        {
            Player(out var equipment, out var effects);
            equipment.Equip(Load("storm_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("storm_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.StormSurge, effects.Special);
            Assert.AreEqual(0.30f, effects.ChainChance, 0.001f);
            Assert.AreEqual(0.25f, effects.StrikeChance, 0.001f);
            effects.StormSurge();
            Assert.IsTrue(effects.IsSurging);
            Assert.AreEqual(0.50f, effects.ChainChance, 0.001f, "6 sn %20 artar");
            Assert.AreEqual(0.45f, effects.StrikeChance, 0.001f);
        }

        [Test]
        public void StormShield_BlocksStackLightningDamage_AndResistsLightning()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("storm_shield"), EquipmentTier.Green);
            for (var i = 0; i < 5; i++)
                effects.OnBlocked(HitFrom(attacker));
            Assert.AreEqual(3, effects.BlockLightningStacks, "Yeşilde en fazla 3");
            Assert.AreEqual(1.06f, effects.LightningMultiplier, 0.001f, "Yük başına %2");

            var lightning = new DamageInfo(100, Vector2.down, 0f, null, false, DamageKind.Lightning);
            Assert.AreEqual(50, effects.Filter(lightning).Amount, "Yıldırım direnci %50");
            Assert.AreEqual(100, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Normal vuruşa direnç yok");
        }

        [Test]
        public void StormSet_ChainedEnemiesShareDamage()
        {
            Player(out var equipment, out var effects);
            var row = Row(3);
            equipment.Equip(Load("storm_sword"), EquipmentTier.Purple);
            equipment.Equip(Load("storm_shield"), EquipmentTier.Purple);
            effects.ChainLightning(row[0], 10);
            Assert.IsTrue(EquipmentEffects.AreLinked(row[0], row[2]), "Takımda zincirdekiler bağlanır");

            var before = row[2].Current;
            row[0].TakeDamage(new DamageInfo(15, Vector2.right));
            Assert.AreEqual(before - 15, row[2].Current, "Birine verilen hasar hepsine");
        }
    }
}
