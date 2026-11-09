using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    public class PitTests
    {
        [Test]
        public void Pits_NeverBlockPaths_AndKeepAwayFromStartAndWalls()
        {
            var settings = new GenerationSettings { pitChance = 1f };
            var totalPits = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var map = MapGenerator.Generate(seed, settings);
                Assert.IsTrue(MapValidator.IsValid(map), $"seed {seed}: harita geçersiz");

                for (var y = 0; y < map.Height; y++)
                {
                    for (var x = 0; x < map.Width; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (map.Get(cell) != CellType.Pit)
                            continue;
                        totalPits++;
                        Assert.IsFalse(map.IsWalkable(cell), "Çukur yürünebilir sayılmamalı (düşmanlar kaçınsın)");
                        Assert.GreaterOrEqual(Mathf.Max(Mathf.Abs(x - map.Start.x), Mathf.Abs(y - map.Start.y)), PitCarver.StartSafeDistance);
                        for (var dy = -1; dy <= 1; dy++)
                            for (var dx = -1; dx <= 1; dx++)
                                if (dx != 0 || dy != 0)
                                    Assert.AreEqual(CellType.Floor, map.Get(x + dx, y + dy), $"seed {seed}: çukurun etrafı zemin olmalı");
                    }
                }
            }
            Assert.Greater(totalPits, 0, "Hiç çukur açılmadı");
        }

        [Test]
        public void PitTile_IsTheBiomeArt_OneCellWide()
        {
            var tile = UnityEditor.AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Art/Tiles/Pit.asset");
            Assert.AreEqual(ShardsOfTheRealm.EditorTools.DungeonSceneBuilder.PitSpritePath,
                UnityEditor.AssetDatabase.GetAssetPath(tile.sprite), "zeminle aynı setten çukur");
            Assert.AreEqual(1f, tile.sprite.bounds.size.x, 1e-4f, "bir hücre (32 piksel = 1 birim)");
            Assert.AreEqual(Tile.ColliderType.Grid, tile.colliderType, "düşme alanı bütün hücre");
        }

        [Test]
        public void NoPits_WhenChanceIsZero()
        {
            var map = MapGenerator.Generate(5UL, new GenerationSettings { pitChance = 0f });
            Assert.AreEqual(0, map.Count(CellType.Pit));
        }

        [Test]
        public void IsOverPit_OnlyInsidePitCells()
        {
            var grid = new GameObject("Grid", typeof(Grid));
            try
            {
                var tilemap = new GameObject("Pits", typeof(Tilemap)).GetComponent<Tilemap>();
                tilemap.transform.SetParent(grid.transform, false);
                tilemap.SetTile(new Vector3Int(2, 3, 0), ScriptableObject.CreateInstance<Tile>());

                Assert.IsTrue(PitHazard.IsOverPit(tilemap, new Vector3(2.5f, 3.5f, 0f)));
                Assert.IsTrue(PitHazard.IsOverPit(tilemap, new Vector3(2.9f, 3.1f, 0f)));
                Assert.IsFalse(PitHazard.IsOverPit(tilemap, new Vector3(3.1f, 3.5f, 0f)), "Kenarın dışı güvenli");
                Assert.AreEqual(0f, PitFall.ScaleAt(1f));
                Assert.AreEqual(1f, PitFall.ScaleAt(PitFall.SlipPart), "Kenarda kayarken küçülmez");
                Assert.Less(PitFall.ScaleAt(0.9f), PitFall.ScaleAt(0.6f));
                Assert.AreEqual(Color.white, PitFall.TintAt(0f));
                Assert.Less(PitFall.TintAt(0.8f).r, 0.6f, "Düşerken kararır");
                Assert.AreEqual(0f, PitFall.TintAt(1f).a, 1e-4f, "Sonunda kaybolur");
                Assert.AreEqual(PitFall.FallSpin, PitFall.AngleAt(1f), 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(grid);
            }
        }

        [Test]
        public void OnlyTheMiddleOfThePit_MakesYouFall()
        {
            var grid = new GameObject("Grid", typeof(Grid));
            try
            {
                var tilemap = new GameObject("Pits", typeof(Tilemap)).GetComponent<Tilemap>();
                tilemap.transform.SetParent(grid.transform, false);
                // İki hücrelik çukur: (2,3) ve (3,3).
                tilemap.SetTile(new Vector3Int(2, 3, 0), ScriptableObject.CreateInstance<Tile>());
                tilemap.SetTile(new Vector3Int(3, 3, 0), ScriptableObject.CreateInstance<Tile>());

                Assert.IsTrue(PitHazard.NearestSafePoint(tilemap, new Vector3(2.15f, 3.5f, 0f), out var edge, out var depth));
                Assert.AreEqual(0.15f, depth, 1e-4f, "Sol kenardan 0.15 içeride");
                Assert.AreEqual(2f, edge.x, 1e-4f);
                Assert.IsFalse(PitHazard.IsDeepInPit(tilemap, new Vector3(2.15f, 3.5f, 0f)), "Kenardaki şerit basılabilir");
                Assert.IsTrue(PitHazard.IsDeepInPit(tilemap, new Vector3(3f, 3.5f, 0f)), "Çukurun ortası düşürür");
                Assert.IsTrue(PitHazard.IsDeepInPit(tilemap, new Vector3(2.5f, 3.5f, 0f)));
                Assert.IsFalse(PitHazard.IsDeepInPit(tilemap, new Vector3(2.5f, 3.9f, 0f)), "Üst kenar da şerit");
            }
            finally
            {
                Object.DestroyImmediate(grid);
            }
        }
    }
}
