using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using UnityEditor;

namespace ShardsOfTheRealm.Tests
{
    public class ProgressionCatalogTests
    {
        [Test]
        public void Catalog_HoldsCampUpgradesScrollsSynergiesAndUpgrades()
        {
            var catalog = ProgressionCatalogEditor.GetOrCreate();
            Assert.AreEqual(29, catalog.campUpgrades.Count, "Kamp ağacındaki 29 gelişim");
            Assert.AreEqual("health", catalog.campUpgrades[0].id, "Ağaç sırasıyla");
            Assert.AreEqual(AssetDatabase.FindAssets("t:ScrollDefinition", new[] { DungeonSceneBuilder.ScrollFolder }).Length,
                catalog.scrolls.Count, "Her parşömen");
            Assert.AreEqual("war", catalog.scrolls[0].id, "Önce başlangıç parşömenleri");
            Assert.AreEqual(AssetDatabase.FindAssets("t:ScrollSynergy", new[] { DungeonSceneBuilder.SynergyFolder }).Length,
                catalog.synergies.Count, "Her sinerji");
            Assert.AreEqual(AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { DungeonSceneBuilder.UpgradeFolder }).Length,
                catalog.upgrades.Count, "Her özellik");
        }
    }
}
