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
        public void Catalog_HasFourBaseUpgrades_WithDesignValues()
        {
            var catalog = MetaUpgradeBuilder.GetOrCreateCatalog(SandboxSceneBuilder.DefaultRoot);
            var health = catalog.Find(MetaUpgradeBuilder.Health);
            Assert.IsNotNull(health);
            CollectionAssert.AreEqual(new[] { 30, 85, 155, 240, 335 }, health.costs);
            Assert.AreEqual("+10 azami can", health.Describe());
            Assert.AreEqual("+%10 altın", catalog.Find(MetaUpgradeBuilder.Treasure).Describe());
            Assert.AreEqual("Yuvarlanma bekleme -0.2 sn", catalog.Find(MetaUpgradeBuilder.Roll).Describe());
            Assert.AreEqual(5, catalog.Find(MetaUpgradeBuilder.Attack).MaxLevel);
        }
    }
}
