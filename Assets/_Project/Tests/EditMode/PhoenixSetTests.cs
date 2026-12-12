using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Anka takımı (Ekipman_Listesi.txt 27): Alevler ve patlama, Anka (Z), diriliş, ölüm patlaması, kül yansıması (R).</summary>
    public class PhoenixSetTests : EquipmentEffectTestBase
    {
        private static void Swing(EquipmentEffects effects, Health target, int index)
        {
            effects.OnAttacked(index);
            effects.OnSwordHit(target, 1);
        }

        [Test]
        public void FourFlames_ThenNextSwingBlasts()
        {
            Player(out var equipment, out var effects);
            var target = Enemy(Origin + Vector2.right * 2f, 500);
            var near = Enemy(Origin + Vector2.right * 3f, 500);
            equipment.Equip(Load("phoenix_sword"), EquipmentTier.White);
            for (var i = 1; i <= 4; i++)
                Swing(effects, target, i);
            Assert.AreEqual(4, effects.PhoenixFlames);
            effects.OnSwordHit(target, 1);
            Assert.AreEqual(4, effects.PhoenixFlames, "Aynı savurmada bir kez sayılır");
            Assert.AreEqual(500, target.Current);
            Swing(effects, target, 5);
            Assert.AreEqual(0, effects.PhoenixFlames, "Patlama Alevleri tüketir");
            Assert.AreEqual(475, target.Current, "Beyazda 25 ateş");
            Assert.AreEqual(475, near.Current, "Çevresine de");
        }

        [Test]
        public void BlueCapsAtThree_KillsRefundFlames_OrangeBoostsNextBlast()
        {
            Player(out var equipment, out var effects);
            var weak = Enemy(Origin + Vector2.right * 2f, 10);
            equipment.Equip(Load("phoenix_sword"), EquipmentTier.Blue);
            Assert.AreEqual(3, effects.PhoenixFlameMax);
            Assert.AreEqual(1, effects.PhoenixBlast(weak));
            Assert.IsTrue(weak.IsDead);
            Assert.AreEqual(1, effects.PhoenixFlames, "Ölen başına 1 Alev geri");

            equipment.Equip(Load("phoenix_sword"), EquipmentTier.Orange);
            var victim = Enemy(Origin + Vector2.right * 6f, 10);
            effects.PhoenixBlast(victim);
            Assert.AreEqual(1, effects.PhoenixKillBoosts);
            var big = Enemy(Origin + Vector2.right * 10f, 500);
            effects.PhoenixBlast(big);
            Assert.AreEqual(500 - 98, big.Current, "Turuncu 85, bir yükle %15 fazla");
            Assert.AreEqual(0, effects.PhoenixKillBoosts, "Yükler sonraki patlamada harcanır");
        }

        [Test]
        public void PhoenixBolt_HitsLine_Burns()
        {
            Player(out var equipment, out var effects);
            var a = Enemy(Origin + Vector2.right * 2f, 200);
            var b = Enemy(Origin + Vector2.right * 5f, 200);
            var off = Enemy(Origin + Vector2.up * 3f, 200);
            equipment.Equip(Load("phoenix_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.PhoenixBolt, effects.Special);
            Assert.AreEqual(2, effects.PhoenixBolt(Origin, Vector2.right));
            Assert.AreEqual(110, a.Current);
            Assert.AreEqual(110, b.Current);
            Assert.AreEqual(200, off.Current);
            Assert.AreEqual(15, a.GetComponent<Burn>().DamagePerTick);
        }

        [Test]
        public void PhoenixBolt_IgnoresEnemiesDestroyedSinceAnEarlierAbility()
        {
            Player(out var equipment, out var effects);
            var gone = Enemy(Origin + Vector2.right * 1.2f, 500);
            equipment.Equip(Load("dwarven_sword"), EquipmentTier.Purple);
            Assert.AreEqual(1, effects.DwarfSlam(Origin, Vector2.right), "Ortak hedef listesi dolar");
            Object.DestroyImmediate(gone.gameObject);
            equipment.Equip(Load("phoenix_sword"), EquipmentTier.Purple);
            Assert.DoesNotThrow(() => effects.PhoenixBolt(Origin, Vector2.left), "Yok edilmiş düşmana erişmez");
            Assert.AreEqual(0, effects.PhoenixBolt(Origin, Vector2.left));
        }

        [Test]
        public void PhoenixSword_RevivesOnce_UntilBossFalls()
        {
            var player = Player(out var equipment, out _);
            var health = player.GetComponent<Health>();
            var attacker = Enemy(Origin + Vector2.up);
            equipment.Equip(Load("phoenix_sword"));
            health.TakeDamageOverTime(health.Current - 5, attacker.gameObject);
            health.TakeDamageOverTime(50, attacker.gameObject);
            Assert.IsFalse(health.IsDead, "Dirilir");
            Assert.AreEqual(Mathf.CeilToInt(health.Max * 0.5f), health.Current, "Canın yarısıyla");
            health.TakeDamageOverTime(health.Current, attacker.gameObject);
            Assert.IsTrue(health.IsDead, "İkinci kez dirilmez");
        }

        [Test]
        public void BossDefeat_RechargesRevive()
        {
            Player(out var equipment, out var effects);
            var boss = Enemy(Origin + Vector2.right * 3f, 10);
            boss.gameObject.AddComponent<BossController>();
            equipment.Equip(Load("phoenix_sword"));
            effects.PreventDeath(effects.GetComponent<Health>());
            Assert.IsFalse(effects.PhoenixReviveReady);
            var method = typeof(EquipmentEffects).GetMethod("PhoenixOnAnyDamage",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var dealt = boss.TakeDamageOverTime(10, null);
            method.Invoke(effects, new object[] { boss, new DamageInfo(10, Vector2.zero), dealt });
            Assert.IsTrue(effects.PhoenixReviveReady);
        }

        [Test]
        public void PhoenixShield_DeathBlastHitsAround()
        {
            var player = Player(out var equipment, out _);
            var health = player.GetComponent<Health>();
            var near = Enemy(Origin + Vector2.right * 2.5f, 1000);
            var far = Enemy(Origin + Vector2.right * 4.5f, 1000);
            equipment.Equip(Load("phoenix_shield"), EquipmentTier.Green);
            health.TakeDamageOverTime(health.Current, near.gameObject);
            Assert.IsTrue(health.IsDead, "Kalkan diriltmez");
            Assert.AreEqual(800, near.Current, "Yeşilde 200, 3 birim");
            Assert.AreEqual(1000, far.Current);
        }

        [Test]
        public void AshEnergy_FeedsReflect()
        {
            Player(out var equipment, out var effects);
            var attacker = Enemy(Origin + Vector2.up, 500);
            equipment.Equip(Load("phoenix_shield"), EquipmentTier.Orange);
            for (var i = 0; i < 7; i++)
                effects.PhoenixOnHurt(HitFrom(attacker), 5);
            Assert.AreEqual(5, effects.AshEnergy, "En fazla 5");
            Assert.AreEqual(500, attacker.Current, "Yansıma yokken hasar dönmez");
            Assert.AreEqual(5f + 5 * 2f, effects.StartAshReflect(), 0.01f, "Turuncuda 5 + yük başına 2 sn");
            Assert.AreEqual(0, effects.AshEnergy);
            effects.PhoenixOnHurt(HitFrom(attacker), 20);
            Assert.AreEqual(500 - 30, attacker.Current, "%100 ve 5 yükle %50 fazla: 30");
        }
    }
}
