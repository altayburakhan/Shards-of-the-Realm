using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PlayerUpgradesTests
    {
        private TestWorld world;
        private PlayerUpgrades upgrades;
        private Health health;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            var player = world.CreatePlayer(Vector2.zero);
            upgrades = player.gameObject.AddComponent<PlayerUpgrades>();
            health = player.GetComponent<Health>();
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private UpgradeDefinition Make(string id, params StatModifier[] modifiers) =>
            world.Track(UpgradeDefinition.Create(id, id, modifiers));

        [Test]
        public void MaxHealthUpgrade_RaisesMaxAndCurrent()
        {
            upgrades.Apply(Make("vitality", StatModifier.Add(PlayerStat.MaxHealth, 20f)));
            Assert.AreEqual(120, health.Max);
            Assert.AreEqual(120, health.Current);
        }

        [Test]
        public void DamageAndSpeedUpgrades_ReachCombatAndMovement()
        {
            var combat = upgrades.GetComponent<PlayerCombat>();
            var movement = upgrades.GetComponent<PlayerMovement>();
            var baseCooldown = combat.AttackCooldownSeconds;

            upgrades.Apply(Make("strength", StatModifier.Multiply(PlayerStat.AttackDamage, 2f),
                StatModifier.Multiply(PlayerStat.AttackSpeed, 2f), StatModifier.Multiply(PlayerStat.MoveSpeed, 2f)));

            Assert.AreEqual(combat.BaseAttackDamage * 2f, combat.AttackDamage, 0.001f);
            Assert.AreEqual(baseCooldown / 2f, combat.AttackCooldownSeconds, 0.001f);
            Assert.AreEqual(10f, movement.MoveSpeed, 0.001f);
        }

        [Test]
        public void Stacks_AndClassFilter_AreRespected()
        {
            var once = Make("once", StatModifier.Add(PlayerStat.MaxHealth, 1f));
            once.maxStacks = 1;
            var mageOnly = Make("mage", StatModifier.Add(PlayerStat.MaxHealth, 1f));
            mageOnly.classId = "mage";

            Assert.IsTrue(upgrades.Apply(once));
            Assert.IsFalse(upgrades.Apply(once), "Sınıra ulaşıldı");
            Assert.IsFalse(upgrades.Apply(mageOnly), "Warrior'a Mage yükseltmesi çıkmaz");
            Assert.AreEqual(1, upgrades.Owned.Count);
        }

        [Test]
        public void HealingUpgrade_Heals()
        {
            health.TakeDamage(new DamageInfo(60, Vector2.right));
            var heal = Make("healing");
            heal.healPercent = 0.4f;

            upgrades.Apply(heal);
            Assert.AreEqual(80, health.Current);
        }
    }
}
