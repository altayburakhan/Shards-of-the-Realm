using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>SHA-14: karanlıkta görülmeyen çukura düşülmesin.</summary>
    public class DarknessPitsTests
    {
        [Test]
        public void DarknessScroll_CarvesNoPits()
        {
            var darkness = AssetDatabase.LoadAssetAtPath<ScrollDefinition>(DungeonSceneBuilder.ScrollFolder + "/darkness.asset");
            Assert.IsNotNull(darkness);
            var baseSettings = new GenerationSettings();
            Assert.Greater(baseSettings.pitChance, 0f, "Normalde çukur olur");
            var settings = ScrollCombiner.Combine(baseSettings, new List<ScrollDefinition> { darkness });
            Assert.AreEqual(0f, settings.pitChance, "Karanlık parşömeniyle çukur oyulmaz");
        }

        [Test]
        public void Oracle_DoesNotBringDarkness_WhenTheLevelHasPits()
        {
            var go = new GameObject("Rules");
            try
            {
                var rules = go.AddComponent<RoomRuleDirector>();
                // Her tohumda: çukurlu bölümde kehanet hiçbir zaman Karanlık seçmez.
                for (var seed = 0UL; seed < 40UL; seed++)
                {
                    rules.Prepare(new List<RoomRule> { RoomRule.Mystery });
                    rules.LevelHasPits = true;
                    rules.Begin(0, seed);
                    rules.CastOracle();
                    Assert.AreNotEqual(RoomRule.Darkness, rules.OracleRule);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
