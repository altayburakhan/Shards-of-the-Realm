using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MetaUpgradeTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in created)
                Object.DestroyImmediate(obj);
            created.Clear();
        }

        private MetaUpgradeDefinition Upgrade(string id, MetaEffect effect, float value, params int[] costs)
        {
            var upgrade = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            upgrade.id = id;
            upgrade.effect = effect;
            upgrade.valuePerLevel = value;
            upgrade.costs = new List<int>(costs);
            created.Add(upgrade);
            return upgrade;
        }

        [Test]
        public void Shop_PaysNextLevel_RespectsPrerequisiteAndMax()
        {
            var health = Upgrade("health", MetaEffect.MaxHealth, 10f, 30, 85, 155);
            var armor = Upgrade("armor", MetaEffect.DamageReduction, 0.05f, 130);
            armor.requires = health;
            armor.requiresLevel = 3;
            var data = new ProgressData { bank = 300 };

            Assert.IsFalse(MetaShop.IsUnlocked(armor, data), "Ön koşul: Dayanıklılık sv.3");
            Assert.IsTrue(MetaShop.Buy(health, data));
            Assert.AreEqual(270, data.bank);
            Assert.AreEqual(85, MetaShop.NextCost(health, data));
            Assert.IsTrue(MetaShop.Buy(health, data));
            Assert.IsTrue(MetaShop.Buy(health, data));
            Assert.AreEqual(30, data.bank);
            Assert.IsTrue(MetaShop.IsMaxed(health, data));
            Assert.IsFalse(MetaShop.Buy(health, data), "Son seviyeden sonra alınmaz");

            Assert.IsTrue(MetaShop.IsUnlocked(armor, data));
            Assert.IsFalse(MetaShop.CanBuy(armor, data), "Altın yetmiyor");
            data.bank = 130;
            Assert.IsTrue(MetaShop.Buy(armor, data));
            Assert.AreEqual(0, data.bank);
        }

        [Test]
        public void Modifiers_FromLevels()
        {
            var catalog = ScriptableObject.CreateInstance<MetaUpgradeCatalog>();
            created.Add(catalog);
            catalog.upgrades.Add(Upgrade("health", MetaEffect.MaxHealth, 10f, 1, 1, 1, 1, 1));
            catalog.upgrades.Add(Upgrade("attack", MetaEffect.AttackDamage, 1f, 1, 1, 1, 1, 1));
            catalog.upgrades.Add(Upgrade("roll", MetaEffect.DodgeCooldown, -0.2f, 1, 1, 1));
            catalog.upgrades.Add(Upgrade("treasure", MetaEffect.GoldBonus, 0.1f, 1, 1, 1));
            var levels = new Dictionary<string, int> { { "health", 2 }, { "attack", 5 }, { "roll", 3 }, { "treasure", 2 } };
            int LevelOf(string id) => levels.TryGetValue(id, out var level) ? level : 0;

            var modifiers = MetaProgression.Modifiers(catalog, LevelOf);
            Assert.That(modifiers, Has.Exactly(1).Matches<StatModifier>(m => m.stat == PlayerStat.MaxHealth && Mathf.Approximately(m.value, 20f)));
            Assert.That(modifiers, Has.Exactly(1).Matches<StatModifier>(m => m.stat == PlayerStat.AttackDamage && Mathf.Approximately(m.value, 5f)));
            Assert.That(modifiers, Has.Exactly(1).Matches<StatModifier>(m => m.stat == PlayerStat.DodgeCooldown && Mathf.Approximately(m.value, -0.6f)));
            Assert.AreEqual(0.2f, MetaProgression.Total(catalog, MetaEffect.GoldBonus, LevelOf), 1e-4f);
        }

        [Test]
        public void GoldBonus_CarriesFractions()
        {
            var carry = 0f;
            var total = 0;
            for (var i = 0; i < 10; i++)
                total += RunGoldKeeper.WithBonus(1, 0.1f, ref carry);
            Assert.AreEqual(11, total, "On tane 1'lik para %10 bonusla 11 eder");
            Assert.AreEqual(5, RunGoldKeeper.WithBonus(5, 0f, ref carry));
        }

        [Test]
        public void DamageReduction_FivePercentSteps_AtLeastOne()
        {
            Assert.AreEqual(19, Gameplay.Combat.DamageReduction.Reduce(20, 0.05f));
            Assert.AreEqual(17, Gameplay.Combat.DamageReduction.Reduce(20, 0.15f));
            Assert.AreEqual(1, Gameplay.Combat.DamageReduction.Reduce(1, 0.15f), "Vuruş hep en az 1 hasar verir");
            Assert.AreEqual(0, Gameplay.Combat.DamageReduction.Reduce(0, 0.15f));
        }

        [Test]
        public void OfferSize_FourthOptionAtChance()
        {
            Assert.AreEqual(3, DungeonRun.OfferSize(0f, 1UL));
            var four = 0;
            for (ulong seed = 0; seed < 1000; seed++)
                four += DungeonRun.OfferSize(0.25f, seed) == 4 ? 1 : 0;
            Assert.That(four, Is.InRange(200, 300), "~%25");
            Assert.AreEqual(DungeonRun.OfferSize(0.5f, 7UL), DungeonRun.OfferSize(0.5f, 7UL), "Aynı seed aynı sonuç");
        }

        [Test]
        public void Catalog_BranchNodes_RequireTheirBaseAtLevelThree()
        {
            var catalog = MetaUpgradeBuilder.GetOrCreateCatalog(SandboxSceneBuilder.DefaultRoot);
            foreach (var (id, parent) in new[]
                     {
                         (MetaUpgradeBuilder.DamageReduction, MetaUpgradeBuilder.Health),
                         (MetaUpgradeBuilder.Recovery, MetaUpgradeBuilder.Health),
                         (MetaUpgradeBuilder.Prepared, MetaUpgradeBuilder.Treasure),
                         (MetaUpgradeBuilder.LuckyChest, MetaUpgradeBuilder.Treasure),
                     })
            {
                var node = catalog.Find(id);
                Assert.IsNotNull(node, id);
                Assert.AreEqual(parent, node.requires.id, id);
                Assert.AreEqual(3, node.requiresLevel, id);
                Assert.AreEqual(1, node.tier, id);
                Assert.IsNotNull(node.icon, id + " simgesi");
            }
            Assert.AreEqual("Sandıkta %25 şansla fazladan bir seçenek", catalog.Find(MetaUpgradeBuilder.LuckyChest).Describe());
        }

        [Test]
        public void Tackle_HitsEachEnemyOncePerDodge()
        {
            var player = new GameObject("Player", typeof(Rigidbody2D));
            player.AddComponent<Gameplay.Combat.Health>();
            player.AddComponent<Gameplay.Player.PlayerMovement>();
            player.AddComponent<Gameplay.Player.PlayerDodge>();
            var tackle = player.AddComponent<Gameplay.Player.DodgeTackle>();
            tackle.Damage = 10;
            var enemy = new GameObject("Enemy", typeof(CircleCollider2D));
            var health = enemy.AddComponent<Gameplay.Combat.Health>();
            health.Configure(50, Gameplay.Combat.Faction.Enemy, 0f);
            created.Add(player);
            created.Add(enemy);
            Physics2D.SyncTransforms();

            tackle.Begin(Vector2.right, 0.2f);
            tackle.Strike(Vector2.zero);
            tackle.Strike(Vector2.zero);
            Assert.AreEqual(40, health.Current, "Bir yuvarlanmada bir kez");
            tackle.Begin(Vector2.right, 0.2f);
            tackle.Strike(Vector2.zero);
            Assert.AreEqual(30, health.Current, "Yeni yuvarlanmada yeniden");
        }

        [Test]
        public void Catalog_AttackAndTreasureBranches_NoRollBranch()
        {
            var catalog = MetaUpgradeBuilder.GetOrCreateCatalog(SandboxSceneBuilder.DefaultRoot);
            Assert.AreEqual(MetaUpgradeBuilder.Attack, catalog.Find(MetaUpgradeBuilder.ThirdHit).requires.id);
            Assert.AreEqual(MetaUpgradeBuilder.Treasure, catalog.Find(MetaUpgradeBuilder.LuckyChest).requires.id);
            Assert.IsNull(catalog.Find(MetaUpgradeBuilder.RollGuard), "Takla dalı kalktı (SHA-178)");
            Assert.IsNull(catalog.Find(MetaUpgradeBuilder.RollTackle));
            Assert.IsEmpty(catalog.upgrades.FindAll(u => u != null && u.branch > 2), "3 dal: 0, 1, 2");
        }

        [Test]
        public void Catalog_HasThreeBaseUpgrades_WithDesignValues()
        {
            var catalog = MetaUpgradeBuilder.GetOrCreateCatalog(SandboxSceneBuilder.DefaultRoot);
            var health = catalog.Find(MetaUpgradeBuilder.Health);
            Assert.IsNotNull(health);
            CollectionAssert.AreEqual(new[] { 30, 85, 155, 240, 335 }, health.costs);
            Assert.AreEqual("+10 azami can", health.Describe());
            Assert.AreEqual("+%10 altın", catalog.Find(MetaUpgradeBuilder.Treasure).Describe());
            Assert.AreEqual(3, catalog.upgrades.FindAll(u => u != null && u.tier == 0).Count, "Can, Saldırı, Hazine");
            Assert.AreEqual(5, catalog.Find(MetaUpgradeBuilder.Attack).MaxLevel);
        }
    }
}
