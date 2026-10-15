using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEditor;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Tasarım kabul kriteri: "Her kombinasyon görünür biçimde farklı harita üretiyor."
    /// Gerçek parşömen dosyalarıyla çok sayıda seed üretip ortalamaları karşılaştırır.
    /// </summary>
    public class ScrollEffectStatisticsTests
    {
        private const int SeedCount = 100;
        private static readonly string[] ScrollIds = { "war", "treasure", "mystery", "exploration" };

        private static ScrollDefinition Load(string id) =>
            AssetDatabase.LoadAssetAtPath<ScrollDefinition>($"Assets/_Project/Data/Scrolls/{id}.asset");

        private static List<ScrollSynergy> Synergies()
        {
            var list = new List<ScrollSynergy>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScrollSynergy", new[] { "Assets/_Project/Data/Synergies" }))
                list.Add(AssetDatabase.LoadAssetAtPath<ScrollSynergy>(AssetDatabase.GUIDToAssetPath(guid)));
            return list;
        }

        private static (double walkable, double rooms, double deadEnds) Average(params string[] scrollIds)
        {
            var scrolls = new List<ScrollDefinition>();
            foreach (var id in scrollIds)
                scrolls.Add(Load(id));

            var settings = ScrollCombiner.Combine(new GenerationSettings(), scrolls, Synergies());
            double walkable = 0, rooms = 0, deadEnds = 0;
            for (ulong seed = 0; seed < SeedCount; seed++)
            {
                var map = MapGenerator.Generate(seed, settings);
                walkable += map.CountWalkable();
                rooms += map.Rooms.Count;
                deadEnds += map.DeadEnds.Count;
            }
            return (walkable / SeedCount, rooms / SeedCount, deadEnds / SeedCount);
        }

        [Test]
        public void Exploration_MakesNoticeablyLargerMaps()
        {
            var plain = Average();
            var exploration = Average("exploration", "exploration");

            Assert.Greater(exploration.walkable, plain.walkable * 1.3, $"sade {plain.walkable:0}, keşif {exploration.walkable:0}");
            Assert.Greater(exploration.deadEnds, plain.deadEnds);
        }

        [Test]
        public void Mystery_AddsRoomsAndBranches()
        {
            var plain = Average();
            var mystery = Average("mystery", "mystery");

            Assert.Greater(mystery.rooms, plain.rooms);
            Assert.Greater(mystery.deadEnds, plain.deadEnds);
        }

        [Test]
        public void TreasureExploration_Synergy_AddsExtraBranches()
        {
            // Saklı Zenginlik: Hazine + Keşif fazladan yan yol getirir; tek Keşif'ten daha çok çıkmaz uç olmalı.
            var exploration = Average("exploration", "war");
            var riches = Average("exploration", "treasure");

            Assert.Greater(riches.deadEnds, exploration.deadEnds);
        }

        [Test]
        public void EveryTwoScrollCombination_GivesDifferentNextRoom()
        {
            // 4 türden 2'li (tekrarlı) kombinasyonlar: 10 adet. Aynı run'ın aynı bölümü için hepsi farklı harita.
            var hashes = new HashSet<ulong>();
            var combinations = 0;
            for (var i = 0; i < ScrollIds.Length; i++)
            {
                for (var j = i; j < ScrollIds.Length; j++)
                {
                    var scrolls = new[] { Load(ScrollIds[i]), Load(ScrollIds[j]) };
                    var seed = MapGenerator.ComputeMapSeed(12345UL, 1, ScrollCombiner.RecipeId(scrolls));
                    var settings = ScrollCombiner.Combine(new GenerationSettings(), scrolls, Synergies());

                    hashes.Add(MapGenerator.Generate(seed, settings).ComputeHash());
                    combinations++;
                }
            }

            Assert.AreEqual(10, combinations);
            Assert.AreEqual(combinations, hashes.Count, "Her kombinasyon farklı harita vermeli");
        }

        [Test]
        public void EveryCombination_StillProducesValidMaps()
        {
            for (var i = 0; i < ScrollIds.Length; i++)
            {
                for (var j = i; j < ScrollIds.Length; j++)
                {
                    for (var k = j; k < ScrollIds.Length; k++)
                    {
                        var scrolls = new[] { Load(ScrollIds[i]), Load(ScrollIds[j]), Load(ScrollIds[k]) };
                        var settings = ScrollCombiner.Combine(new GenerationSettings(), scrolls, Synergies());

                        for (ulong seed = 0; seed < 20; seed++)
                        {
                            MapGenerator.Generate(seed, settings, null, out var report);
                            Assert.IsFalse(report.UsedFallback, $"{ScrollIds[i]}+{ScrollIds[j]}+{ScrollIds[k]} seed {seed}");
                        }
                    }
                }
            }
        }
    }
}
