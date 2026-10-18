using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class UpgradeDefinitionTests
    {
        private const string Folder = "Assets/_Project/Data/Upgrades";

        [Test]
        public void ClassFilter()
        {
            var general = UpgradeDefinition.Create("g", "G");
            var warrior = UpgradeDefinition.Create("w", "W");
            warrior.classId = PlayerUpgrades.WarriorClassId;

            Assert.IsTrue(general.IsAvailableFor("mage"));
            Assert.IsTrue(warrior.IsAvailableFor(PlayerUpgrades.WarriorClassId));
            Assert.IsFalse(warrior.IsAvailableFor("mage"));

            Object.DestroyImmediate(general);
            Object.DestroyImmediate(warrior);
        }

        [Test]
        public void Validate_FixesStacksAndHeal()
        {
            var upgrade = UpgradeDefinition.Create("u", "U");
            upgrade.maxStacks = 0;
            upgrade.healPercent = 3f;
            upgrade.Validate();

            Assert.AreEqual(1, upgrade.maxStacks);
            Assert.AreEqual(1f, upgrade.healPercent);
            Object.DestroyImmediate(upgrade);
        }

        [Test]
        public void ProjectUpgrades_AreValid()
        {
            var ids = new HashSet<string>();
            int general = 0, warrior = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { Folder }))
            {
                var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(ids.Add(upgrade.id), $"Aynı id iki kez: {upgrade.id}");
                Assert.IsTrue(upgrade.modifiers.Count > 0 || upgrade.healPercent > 0f || upgrade.effect != UpgradeEffect.None ||
                              (upgrade.IsTiered && upgrade.tiers.TrueForAll(t => t.modifiers.Count > 0)),
                    $"{upgrade.id} hiçbir şey yapmıyor");
                Assert.IsFalse(string.IsNullOrEmpty(upgrade.description), upgrade.id);

                if (string.IsNullOrEmpty(upgrade.classId))
                    general++;
                else if (upgrade.classId == PlayerUpgrades.WarriorClassId)
                    warrior++;
            }

            Assert.GreaterOrEqual(general, 5, "Tasarım: 5-8 genel yükseltme");
            Assert.GreaterOrEqual(warrior, 3, "Tasarım: Warrior'a özel yükseltmeler");
        }

        [Test]
        public void BehaviourUpgrades_ExistOnceEach()
        {
            foreach (var id in new[] { "counter_attack", "face_to_face" })
            {
                var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{Folder}/{id}.asset");
                Assert.IsNotNull(upgrade, id);
                Assert.AreNotEqual(UpgradeEffect.None, upgrade.effect, id);
                Assert.AreEqual(PlayerUpgrades.WarriorClassId, upgrade.classId);
            }
        }
    }
}
