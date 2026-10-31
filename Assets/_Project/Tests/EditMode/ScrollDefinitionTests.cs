using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollDefinitionTests
    {
        public const string ScrollFolder = "Assets/_Project/Data/Scrolls";
        private static readonly string[] DesignScrollIds = { "war", "treasure", "mystery", "exploration" };

        [Test]
        public void Create_SetsFields()
        {
            var scroll = ScrollDefinition.Create("war", "Savaş", GenerationModifier.Add(GenerationParameter.RoomCount, 1f));

            Assert.AreEqual("war", scroll.id);
            Assert.AreEqual("Savaş", scroll.displayName);
            Assert.AreEqual(1, scroll.modifiers.Count);
            Object.DestroyImmediate(scroll);
        }

        [Test]
        public void ProjectScrolls_DesignDocumentFourExist()
        {
            foreach (var id in DesignScrollIds)
                Assert.IsNotNull(Load(id), $"{ScrollFolder}/{id}.asset bulunamadı");
        }

        [Test]
        public void ProjectScrolls_HaveUniqueIdsAndEffects()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScrollDefinition", new[] { ScrollFolder }))
            {
                var scroll = AssetDatabase.LoadAssetAtPath<ScrollDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsFalse(string.IsNullOrEmpty(scroll.id), scroll.name);
                Assert.IsTrue(seen.Add(scroll.id), $"Aynı id iki kez: {scroll.id}");
                Assert.IsTrue(scroll.modifiers.Count > 0 || scroll.rules.Count > 0, $"{scroll.id} hiçbir şeyi değiştirmiyor");
                Assert.IsFalse(string.IsNullOrEmpty(scroll.displayName), scroll.id);
            }
        }

        [Test]
        public void War_IncreasesEnemies_Treasure_IncreasesChests()
        {
            var baseSettings = new GenerationSettings();

            var war = ScrollCombiner.Combine(baseSettings, new[] { Load("war") });
            var treasure = ScrollCombiner.Combine(baseSettings, new[] { Load("treasure") });

            Assert.Greater(war.enemyDensity, baseSettings.enemyDensity);
            Assert.Greater(treasure.chestChance, baseSettings.chestChance);
            Assert.Less(treasure.enemyDensity, baseSettings.enemyDensity);
        }

        [Test]
        public void Exploration_MakesBiggerMapWithMoreRooms()
        {
            var baseSettings = new GenerationSettings();
            var result = ScrollCombiner.Combine(baseSettings, new[] { Load("exploration") });

            Assert.Greater(result.width, baseSettings.width);
            Assert.Greater(result.roomCount, baseSettings.roomCount);
            Assert.Greater(result.branchCount, baseSettings.branchCount);
        }

        [Test]
        public void Mystery_AddsSecretsAndTraps()
        {
            var baseSettings = new GenerationSettings();
            var result = ScrollCombiner.Combine(baseSettings, new[] { Load("mystery") });

            Assert.Greater(result.secretChance, baseSettings.secretChance);
            Assert.Greater(result.trapChance, baseSettings.trapChance);
        }

        private static ScrollDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<ScrollDefinition>($"{ScrollFolder}/{id}.asset");
    }
}
