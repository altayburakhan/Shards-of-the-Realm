using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Pirinç takımı (Ekipman_Listesi.txt 18): yankı, Z ses dalgası, bloktan sonra ses hasarı, takımda saldıramama.</summary>
    public class BrassSetTests : EquipmentEffectTestBase
    {
        [Test]
        public void BrassSword_EchoAddsPercentOfPreviousHit()
        {
            Player(out var equipment, out var effects);
            var enemy = Enemy(Origin + Vector2.up);
            var near = Enemy(Origin + new Vector2(1f, 1f));
            equipment.Equip(Load("brass_sword"), EquipmentTier.White);
            effects.OnSwordHit(enemy, 100);
            Assert.IsTrue(effects.HasEcho(enemy), "İz kalır");
            Assert.AreEqual(100, enemy.Current, "İlk vuruşta yankı yok");
            effects.OnSwordHit(enemy, 40);
            Assert.AreEqual(95, enemy.Current, "Önceki vuruşun (100) %5'i");

            equipment.Equip(Load("brass_sword"), EquipmentTier.Orange);
            effects.OnSwordHit(enemy, 100);
            Assert.AreEqual(89, enemy.Current, "Turuncuda %15: önceki 40 -> 6");
            Assert.AreEqual(90, near.Current, "Turuncuda yakındakilere 10");
        }

        [Test]
        public void SoundWave_FromPurple_DamagesAndStunsAWideCone()
        {
            Player(out var equipment, out var effects);
            var ahead = Enemy(Origin + new Vector2(1.5f, 1.2f));
            var behind = Enemy(Origin + new Vector2(-2f, 0f));
            equipment.Equip(Load("brass_sword"), EquipmentTier.Blue);
            Assert.IsFalse(effects.HasSpecial);
            equipment.Equip(Load("brass_sword"), EquipmentTier.Purple);
            Assert.AreEqual(EquipmentEffects.SwordSpecial.SoundWave, effects.Special);
            Assert.AreEqual(1, effects.SoundWave(Origin, Vector2.right));
            Assert.AreEqual(90, ahead.Current, "10 hasar");
            Assert.IsTrue(ahead.GetComponent<Stagger>().IsStunned, "Sersemler");
            Assert.AreEqual(100, behind.Current);
        }

        [Test]
        public void BrassShield_BlockThenFirstAttack_AddsSoundDamage()
        {
            Player(out var equipment, out var effects);
            var main = Enemy(Origin + Vector2.right);
            var near = Enemy(Origin + new Vector2(2f, 0f));
            equipment.Equip(Load("brass_shield"), EquipmentTier.Blue);
            effects.OnAttacked(1);
            effects.OnSwordHit(main, 100);
            Assert.AreEqual(100, main.Current, "Bloksuz ek ses hasarı yok");

            effects.OnBlocked(HitFrom(main));
            Assert.IsTrue(effects.HasCounterReady);
            effects.OnAttacked(1);
            effects.OnSwordHit(main, 100);
            Assert.AreEqual(90, main.Current, "Mavide %10");
            Assert.AreEqual(95, near.Current, "Yakındakilere yarısı");
            effects.OnSwordHit(near, 100);
            Assert.AreEqual(95, near.Current, "Mavide yalnız ana hedef (yayılmaz)");
        }

        [Test]
        public void BrassSet_EchoDisarmsTheEnemy()
        {
            Player(out var equipment, out var effects);
            var skeleton = Object.Instantiate(effects.SkeletonPrefab, (Vector3)(Origin + Vector2.up), Quaternion.identity);
            try
            {
                var enemy = skeleton.GetComponent<EnemyController>();
                typeof(EnemyController).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(enemy, null);
                var health = skeleton.GetComponent<Health>();
                equipment.Equip(Load("brass_sword"), EquipmentTier.Purple);
                effects.OnSwordHit(health, 10);
                effects.OnSwordHit(health, 10);
                Assert.IsFalse(enemy.IsDisarmed, "Kalkan yokken saldırabilir");

                equipment.Equip(Load("brass_shield"), EquipmentTier.Purple);
                effects.OnSwordHit(health, 10);
                Assert.IsTrue(enemy.IsDisarmed, "Takımda yankı tetiklenince 3 sn saldıramaz");
            }
            finally
            {
                Object.DestroyImmediate(skeleton);
            }
        }
    }
}
