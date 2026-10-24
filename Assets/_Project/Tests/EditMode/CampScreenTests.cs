using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class CampScreenTests
    {
        private MetaUpgradeDefinition health;
        private MetaUpgradeDefinition armor;

        [SetUp]
        public void SetUp()
        {
            health = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            health.id = "health";
            health.displayName = "Dayanıklılık";
            health.description = "+{0} azami can";
            health.effect = MetaEffect.MaxHealth;
            health.valuePerLevel = 10f;
            health.costs = new List<int> { 30, 85, 155 };

            armor = ScriptableObject.CreateInstance<MetaUpgradeDefinition>();
            armor.id = "armor";
            armor.displayName = "Hasar Azaltma";
            armor.description = "%{0} az hasar";
            armor.effect = MetaEffect.DamageReduction;
            armor.valuePerLevel = 0.05f;
            armor.costs = new List<int> { 130 };
            armor.requires = health;
            armor.requiresLevel = 3;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(health);
            Object.DestroyImmediate(armor);
        }

        [Test]
        public void States_FollowBankPrerequisiteAndMax()
        {
            var data = new ProgressData { bank = 20 };
            Assert.AreEqual(CampScreen.NodeState.TooExpensive, CampScreen.StateOf(health, data));
            Assert.AreEqual(CampScreen.NodeState.Locked, CampScreen.StateOf(armor, data));
            data.bank = 30;
            Assert.AreEqual(CampScreen.NodeState.Affordable, CampScreen.StateOf(health, data));
            data.SetLevel("health", 3);
            Assert.AreEqual(CampScreen.NodeState.Maxed, CampScreen.StateOf(health, data));
            Assert.AreEqual(CampScreen.NodeState.TooExpensive, CampScreen.StateOf(armor, data), "Ön koşul tamam, altın yetmiyor");
        }

        [Test]
        public void Detail_ShowsNowToNext_PercentForRatios_AndLockReason()
        {
            var data = new ProgressData { bank = 100 };
            data.SetLevel("health", 2);
            Assert.AreEqual("+20 azami can", CampScreen.EffectAt(health, 2));
            StringAssert.Contains("+20 azami can  →  +30 azami can", CampScreen.Detail(health, data));
            StringAssert.Contains("Fiyat: 155", CampScreen.Detail(health, data));
            StringAssert.Contains("Kilitli: Dayanıklılık seviye 3", CampScreen.Detail(armor, data));
            Assert.AreEqual("%5 az hasar", CampScreen.EffectAt(armor, 1));
        }
    }
}
