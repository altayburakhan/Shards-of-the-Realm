using System;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using Object = UnityEngine.Object;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollPreviewTests
    {
        private ScrollDefinition exploration, treasure;
        private readonly GenerationSettings baseSettings = new GenerationSettings
        {
            roomCount = 4, chestChance = 0.35f, enemyDensity = 3f,
        };

        [SetUp]
        public void SetUp()
        {
            exploration = ScrollDefinition.Create("exploration", "Keşif", GenerationModifier.Add(GenerationParameter.RoomCount, 3f));
            treasure = ScrollDefinition.Create("treasure", "Hazine",
                GenerationModifier.Multiply(GenerationParameter.ChestChance, 2f),
                GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 0.5f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(exploration);
            Object.DestroyImmediate(treasure);
        }

        [Test]
        public void ListsOnlyChangedSettings()
        {
            var changes = ScrollPreview.Changes(baseSettings, new[] { exploration });

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(GenerationParameter.RoomCount, changes[0].Parameter);
            Assert.AreEqual(4f, changes[0].Before);
            Assert.AreEqual(7f, changes[0].After);
        }

        [Test]
        public void Describe_IsHumanReadable()
        {
            Assert.AreEqual("Oda: 4 → 7", ScrollPreview.Describe(baseSettings, new[] { exploration }));

            var lines = ScrollPreview.Describe(baseSettings, new[] { treasure }).Split('\n');
            CollectionAssert.Contains(lines, "Düşman: 3 → 1.5");
            CollectionAssert.Contains(lines, "Sandık: %35 → %70");
        }

        [Test]
        public void ActiveSynergy_IsListedFirst()
        {
            var synergy = ScrollSynergy.Create("riches", "Saklı Zenginlik", new[] { "exploration", "treasure" });
            synergy.description = "Daha fazla ganimet.";

            var lines = ScrollPreview.Describe(baseSettings, new[] { exploration, treasure }, new[] { synergy }).Split('\n');

            Assert.AreEqual("Sinerji: Saklı Zenginlik - Daha fazla ganimet.", lines[0]);
            Object.DestroyImmediate(synergy);
        }

        [Test]
        public void InactiveSynergy_IsNotListed()
        {
            var synergy = ScrollSynergy.Create("riches", "Saklı Zenginlik", new[] { "exploration", "treasure" });
            StringAssert.DoesNotContain("Sinerji", ScrollPreview.Describe(baseSettings, new[] { exploration }, new[] { synergy }));
            Object.DestroyImmediate(synergy);
        }

        [Test]
        public void NoSelection_NoChanges()
        {
            Assert.AreEqual(string.Empty, ScrollPreview.Describe(baseSettings, new ScrollDefinition[0]));
        }

        [Test]
        public void EveryParameter_HasTurkishLabel()
        {
            foreach (GenerationParameter parameter in Enum.GetValues(typeof(GenerationParameter)))
                Assert.AreNotEqual(parameter.ToString(), ScrollPreview.Label(parameter), parameter.ToString());
        }

        [TestCase(GenerationParameter.Width, 62.4f, "62")]
        [TestCase(GenerationParameter.ChestChance, 0.904f, "%90")]
        [TestCase(GenerationParameter.EnemyDensity, 4.5f, "4.5")]
        [TestCase(GenerationParameter.EnemyDensity, 3f, "3")]
        public void Format(GenerationParameter parameter, float value, string expected)
        {
            Assert.AreEqual(expected, ScrollPreview.Format(parameter, value));
        }
    }
}
