using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ThinWallAndStatusTests
    {
        /// <summary>7x7 harita: ortadaki sıra (y = 3) duvar, üstü ve altı açık.</summary>
        private static MapData Strip(int wallRows)
        {
            var map = new MapData(7, 9);
            map.Fill(new RectInt(1, 1, 5, 7), CellType.Floor);
            for (var y = 0; y < wallRows; y++)
                map.Fill(new RectInt(1, 3 + y, 5, 1), CellType.Wall);
            return map;
        }

        [Test]
        public void Clean_OpensWallsUpToMaxThickness_KeepsThickerAndEdges()
        {
            for (var rows = 1; rows <= ThinWallCleaner.MaxThickness; rows++)
            {
                var map = Strip(rows);
                ThinWallCleaner.Clean(map);
                Assert.AreEqual(CellType.Floor, map.Get(3, 3), $"{rows} sıralık duvar açılır");
                Assert.AreEqual(CellType.Wall, map.Get(0, 3), "Haritanın kenarı açılmaz");
            }
            var thick = Strip(ThinWallCleaner.MaxThickness + 1);
            ThinWallCleaner.Clean(thick);
            Assert.AreEqual(CellType.Wall, thick.Get(3, 3), "Kalın duvar kalır");
        }

        [Test]
        public void GeneratedMaps_HaveNoThinWalls()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                var map = MapGenerator.Generate(seed, new GenerationSettings());
                for (var y = 0; y < map.Height; y++)
                {
                    for (var x = 0; x < map.Width; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (!map.SecretDoors.Contains(cell))
                            Assert.IsFalse(ThinWallCleaner.IsThin(map, cell), $"seed {seed}, {cell}");
                    }
                }
            }
        }

        [Test]
        public void PickCell_PrefersFrontOfTopWall()
        {
            var front = 0;
            for (ulong seed = 0; seed < 20; seed++)
            {
                var settings = new GenerationSettings();
                var map = MapGenerator.Generate(seed, settings);
                var cell = AngelPlacement.PickCell(map, SpawnPlanner.Plan(map, seed, settings), seed);
                if (cell.HasValue && AngelPlacement.IsInFrontOfWall(map, cell.Value))
                    front++;
            }
            Assert.Greater(front, 15, "Nesneler yan duvara değil, üst duvarın önüne konur");
        }

        [Test]
        public void StatusCountText_ToggleEmpty_MaxShown()
        {
            var counted = System.Array.Find(StatusBar.All, s => s.Id == "war");
            var toggle = System.Array.Find(StatusBar.All, s => s.Id == "fire_aura");
            Assert.AreEqual("3/5", StatusBar.CountText(counted, 3, 5));
            Assert.AreEqual("4", StatusBar.CountText(counted, 4, 0));
            Assert.AreEqual(string.Empty, StatusBar.CountText(toggle, 1, 0));
            foreach (var status in StatusBar.All)
                Assert.IsTrue(Core.Localization.Loc.Has("status." + status.Id), status.Id);
        }
    }
}
