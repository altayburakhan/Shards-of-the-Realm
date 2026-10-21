using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollSynergyTests
    {
        private const string SynergyFolder = "Assets/_Project/Data/Synergies";
        private const string ScrollFolder = "Assets/_Project/Data/Scrolls";

        private readonly List<Object> created = new List<Object>();
        private ScrollDefinition war, treasure, mystery;

        [SetUp]
        public void SetUp()
        {
            war = Track(ScrollDefinition.Create("war", "Savaş"));
            treasure = Track(ScrollDefinition.Create("treasure", "Hazine"));
            mystery = Track(ScrollDefinition.Create("mystery", "Gizem"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in created)
                Object.DestroyImmediate(obj);
            created.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        [Test]
        public void Matches_WhenAllRequiredPresent_InAnyOrder()
        {
            var synergy = Track(ScrollSynergy.Create("s", "S", new[] { "treasure", "war" }));

            Assert.IsTrue(synergy.Matches(new[] { treasure, war }));
            Assert.IsTrue(synergy.Matches(new[] { war, treasure }));
            Assert.IsTrue(synergy.Matches(new[] { mystery, war, treasure }), "Fazladan parşömen sorun değil");
        }

        [Test]
        public void DoesNotMatch_WhenSomethingMissing()
        {
            var synergy = Track(ScrollSynergy.Create("s", "S", new[] { "treasure", "war" }));

            Assert.IsFalse(synergy.Matches(new[] { treasure, treasure }));
            Assert.IsFalse(synergy.Matches(new[] { war }));
            Assert.IsFalse(synergy.Matches(null));
        }

        [Test]
        public void RepeatedRequirement_NeedsThatManyCopies()
        {
            var synergy = Track(ScrollSynergy.Create("s", "S", new[] { "war", "war" }));

            Assert.IsFalse(synergy.Matches(new[] { war, treasure }));
            Assert.IsTrue(synergy.Matches(new[] { war, war }));
        }

        [Test]
        public void EmptyRequirement_NeverMatches()
        {
            var synergy = Track(ScrollSynergy.Create("s", "S", new string[0]));
            Assert.IsFalse(synergy.Matches(new[] { war, treasure }));
        }

        [Test]
        public void ProjectSynergies_FromDesignDocument()
        {
            var expected = new Dictionary<string, string[]>
            {
                { "guarded_treasure", new[] { "treasure", "war" } },
                { "dangerous_mystery", new[] { "war", "mystery" } },
                { "hidden_riches", new[] { "treasure", "exploration" } },
                { "dangerous_labyrinth", new[] { "war", "exploration", "mystery" } },
            };

            foreach (var pair in expected)
            {
                var synergy = AssetDatabase.LoadAssetAtPath<ScrollSynergy>($"{SynergyFolder}/{pair.Key}.asset");
                Assert.IsNotNull(synergy, pair.Key);
                CollectionAssert.AreEquivalent(pair.Value, synergy.requiredScrollIds, pair.Key);
            }
        }

        [Test]
        public void ProjectSynergies_ReferToRealScrollsAndDoSomething()
        {
            var ids = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScrollSynergy", new[] { SynergyFolder }))
            {
                var synergy = AssetDatabase.LoadAssetAtPath<ScrollSynergy>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(ids.Add(synergy.id), $"Aynı sinerji id'si iki kez: {synergy.id}");
                Assert.That(synergy.requiredScrollIds.Count, Is.InRange(2, ScrollInventory.MaxCombine), synergy.id);
                Assert.IsTrue(synergy.modifiers.Count > 0 || synergy.feature != SynergyFeature.None, $"{synergy.id} hiçbir şey yapmıyor");

                foreach (var scrollId in synergy.requiredScrollIds)
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ScrollDefinition>($"{ScrollFolder}/{scrollId}.asset"),
                        $"{synergy.id} olmayan bir parşömen istiyor: {scrollId}");
            }
        }

        [Test]
        public void HiddenRiches_AndDangerousLabyrinth_HaveTheirSpecials()
        {
            Assert.AreEqual(SynergyFeature.HiddenChest,
                AssetDatabase.LoadAssetAtPath<ScrollSynergy>($"{SynergyFolder}/hidden_riches.asset").feature);
            Assert.AreEqual(SynergyFeature.HuntingEnemies,
                AssetDatabase.LoadAssetAtPath<ScrollSynergy>($"{SynergyFolder}/dangerous_labyrinth.asset").feature);
        }

        [Test]
        public void GuardedTreasure_FlagsChestsForFaz6()
        {
            var synergy = AssetDatabase.LoadAssetAtPath<ScrollSynergy>($"{SynergyFolder}/guarded_treasure.asset");
            Assert.AreEqual(SynergyFeature.GuardedChests, synergy.feature);
        }
    }
}
