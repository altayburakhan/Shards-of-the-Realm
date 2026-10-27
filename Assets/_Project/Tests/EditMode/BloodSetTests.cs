using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Kan takımı (Ekipman_Listesi.txt 15): can çalma, kan kaybı, Z kan dalgası, kalkanın düşük can etkileri.</summary>
    public class BloodSetTests : EquipmentEffectTestBase
    {
        private static void SetHealth(Health health, float fraction)
        {
            var target = Mathf.RoundToInt(health.Max * fraction);
            if (target > health.Current)
                health.Heal(target - health.Current);
            else
                health.TakeDamageOverTime(health.Current - target, null);
        }

        [Test]
        public void BloodSword_Lifesteal_GrowsWithMissingHealth()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var enemy = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("blood_sword"), EquipmentTier.White);
            Assert.AreEqual(0.05f, effects.LifestealRate, 0.001f, "Tam canda %5");

            SetHealth(health, 0.5f);
            Assert.AreEqual(0.15f, effects.LifestealRate, 0.001f, "Eksik canın her %5'i +%1");
            var before = health.Current;
            effects.OnSwordHit(enemy, 20);
            Assert.AreEqual(before + 3, health.Current, "20 hasarın %15'i");

            equipment.Equip(Load("blood_sword"), EquipmentTier.Orange);
            Assert.AreEqual(0.15f, equipment.Effect(EquipmentEffect.Lifesteal), 0.001f, "Turuncuda %5 + %10");
        }

        [Test]
        public void BloodSword_DrainsWhenNotHitting_OnlyNearEnemies()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            equipment.Equip(Load("blood_sword"), EquipmentTier.White);
            Assert.AreEqual(0, effects.TickBloodDrain(), "Yakında düşman yokken kan kaybı yok");

            var enemy = Enemy(Origin + new Vector2(3f, 0f));
            var expected = Mathf.Max(EquipmentEffects.BloodDrainMinimum, Mathf.RoundToInt(health.Max * 0.02f));
            var before = health.Current;
            Assert.AreEqual(expected, effects.TickBloodDrain(), "Vurmadan 2 sn: azami canın %2'si (en az 2)");
            Assert.AreEqual(before - expected, health.Current);

            effects.OnSwordHit(enemy, 5);
            effects.ResetBloodDrain();
            Assert.AreEqual(0, effects.TickBloodDrain(), "Yeni vurduysan kan kaybı yok");
        }

        [Test]
        public void BloodWave_FromPurple_DamagesAndHeals()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var ahead = Enemy(Origin + new Vector2(2f, 0f));
            SetHealth(health, 0.5f);
            equipment.Equip(Load("blood_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("blood_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.BloodWave, effects.Special);
            var before = health.Current;
            Assert.AreEqual(1, effects.BloodWave(Origin, Vector2.right));
            Assert.AreEqual(80, ahead.Current, "20 hasar");
            Assert.AreEqual(before + 2, health.Current, "Hasarın %10'u can");
        }

        [Test]
        public void BloodShield_StrongerBelowHalf_WeakerAbove_HealsOnBlock()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("blood_shield"), EquipmentTier.Green);
            Assert.AreEqual(-0.10f, effects.BloodBlockChange, 0.001f, "Can %50'nin üstündeyken blok -%10");

            SetHealth(health, 0.4f);
            Assert.AreEqual(0.05f, effects.BloodBlockChange, 0.001f, "Altında +%5");
            var missing = health.Max - health.Current;
            var before = health.Current;
            effects.OnBlocked(HitFrom(attacker));
            Assert.AreEqual(before + Mathf.RoundToInt(missing * 0.05f), health.Current, "Blok kayıp canın %5'ini verir");

            equipment.Equip(Load("blood_shield"), EquipmentTier.Purple);
            SetHealth(health, 0.9f);
            Assert.AreEqual(0f, effects.BloodBlockChange, 0.001f, "Morda üstteyken ceza yok (listede yalnız yeşil ve mavide)");
        }

        [Test]
        public void BloodSet_LowHealthTakesLessDamage()
        {
            var player = Player(out var equipment, out var effects);
            var health = player.GetComponent<Health>();
            equipment.Equip(Load("blood_shield"), EquipmentTier.Purple);
            SetHealth(health, 0.25f);
            Assert.AreEqual(90, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Kalkan: %30 altında -%10");

            equipment.Equip(Load("blood_sword"), EquipmentTier.Purple);
            Assert.AreEqual(81, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Takım: bir -%10 daha");

            equipment.Equip(Load("blood_sword"), EquipmentTier.Orange);
            SetHealth(health, 0.45f);
            Assert.AreEqual(80, effects.Filter(new DamageInfo(100, Vector2.down)).Amount, "Turuncu takım: %50 altında -%20");
        }
    }
}
