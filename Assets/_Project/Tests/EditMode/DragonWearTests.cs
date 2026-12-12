using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Ejder Pulu takımı: Ejder Kanı, Ejder Pençesi, Ateş İzi.</summary>
    public class DragonWearTests : WearTestBase
    {
        [Test]
        public void DragonBlood_IgnitesOnHit_BurningEnemiesHurtLess()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("dragonscale_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            var enemy = Enemy(Origin + Vector2.right);
            Invoke(wear, "DragonOnHit", enemy);
            Assert.IsTrue(Burn.IsBurningNow(enemy), "Zar 0: yakar");
            Assert.AreEqual(90, wear.Filter(new DamageInfo(100, Vector2.left, 0f, enemy.gameObject)).Amount, "Yanandan %10 az");
        }

        [Test]
        public void DragonClaw_MoreDamageToBurning_DeathBlast()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("dragonscale_gauntlets"), EquipmentTier.Orange);
            var wear = Wear(player);
            var burning = Enemy(Origin + Vector2.right);
            Burn.Ignite(burning, 3f, 2, player);
            Assert.AreEqual(120, wear.ModifyOutgoing(burning, 100), "Yanana %20");
            var near = Enemy(Origin + new Vector2(2f, 0f));
            burning.TakeDamage(new DamageInfo(1000, Vector2.right));
            Invoke(wear, "DragonOnEnemyDeath", burning);
            Assert.AreEqual(near.Max - 22, near.Current, "Patlama 22");
            Assert.IsTrue(Burn.IsBurningNow(near), "Turuncu: patlama yakar");
        }

        [Test]
        public void Roar_OncePerRoom_BelowThirtyPercent()
        {
            var player = Player(out var equipment, out _);
            equipment.Equip(Load("dragonscale_armor"), EquipmentTier.Orange);
            var wear = Wear(player);
            var health = player.GetComponent<Health>();
            health.Configure(100, Faction.Player, 0f);
            var enemy = Enemy(Origin + Vector2.right);
            wear.Tick();
            health.TakeDamageOverTime(75, null);
            wear.Tick();
            Assert.AreEqual(enemy.Max - 25, enemy.Current, "Kükreme 25");
            health.Heal(50);
            wear.Tick();
            health.TakeDamageOverTime(50, null);
            wear.Tick();
            Assert.AreEqual(enemy.Max - 25, enemy.Current, "Bölümde bir kez");
        }
    }
}
