using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    public class RockFillTests
    {
        private static MapData Room()
        {
            // 12x10 kaya, ortada 4x3 oda.
            var map = new MapData(12, 10);
            map.Fill(new RectInt(4, 3, 4, 3), CellType.Floor);
            return map;
        }

        [Test]
        public void ConcaveCorners_OnlyTheBottomCornersOfARoom()
        {
            var map = Room();
            Assert.AreEqual(DungeonTiling.CornerSouthWest, DungeonTiling.ConcaveCorners(map, new Vector2Int(4, 3)));
            Assert.AreEqual(DungeonTiling.CornerSouthEast, DungeonTiling.ConcaveCorners(map, new Vector2Int(7, 3)));
            Assert.AreEqual(0, DungeonTiling.ConcaveCorners(map, new Vector2Int(5, 3)), "Alt kenarın ortası köşe değil");
            Assert.AreEqual(0, DungeonTiling.ConcaveCorners(map, new Vector2Int(4, 5)), "Üst köşede tuğla yüz var");
            Assert.AreEqual(0, DungeonTiling.ConcaveCorners(map, new Vector2Int(0, 0)), "Duvar hücresi");
        }

        [Test]
        public void SolidRock_TopEdgesFacingRockHaveNoRim()
        {
            var map = Room();
            // Odanın solundaki duvar üstü: solu derin kaya, sağı zemin.
            var cell = new Vector2Int(3, 4);
            Assert.AreEqual(WallPiece.Top, DungeonTiling.PieceAt(map, cell));
            Assert.AreNotEqual(0, DungeonTiling.TopMask(map, cell) & DungeonTiling.West, "Kaya çizilmiyorsa kenar çizgili");
            Assert.AreEqual(0, DungeonTiling.TopMask(map, cell, true) & DungeonTiling.West, "Kaya doluysa çizgisiz");
            Assert.AreNotEqual(0, DungeonTiling.TopMask(map, cell, true) & DungeonTiling.East, "Zemine bakan kenar çizgili");
            Assert.AreEqual(DungeonTiling.OpenEast, DungeonTiling.OpenEdges(map, cell));
        }

        [Test]
        public void Painter_FillsDeepRockAndAMarginOutsideTheMap_WithoutCollision()
        {
            var root = new GameObject("Grid", typeof(Grid));
            var set = ScriptableObject.CreateInstance<MapTileSet>();
            var floor = ScriptableObject.CreateInstance<Tile>();
            var wall = ScriptableObject.CreateInstance<Tile>();
            var rock = ScriptableObject.CreateInstance<Tile>();
            try
            {
                set.floor = floor;
                set.wall = wall;
                set.rockFill = rock;
                Tilemap Map(string name)
                {
                    var go = new GameObject(name, typeof(Tilemap));
                    go.transform.SetParent(root.transform);
                    return go.GetComponent<Tilemap>();
                }
                var floorMap = Map("Floor");
                var wallMap = Map("Walls");
                var painter = root.AddComponent<MapTilePainter>();
                painter.Configure(floorMap, wallMap, set);
                painter.Paint(Room());

                Assert.AreSame(rock, wallMap.GetTile(new Vector3Int(0, 0, 0)), "Derin kaya");
                Assert.AreSame(rock, wallMap.GetTile(new Vector3Int(-MapTileSet.RockMargin, -MapTileSet.RockMargin, 0)),
                    "Harita dışı da kaya");
                Assert.IsNull(wallMap.GetTile(new Vector3Int(5, 4, 0)), "Oda boş");
                Assert.AreSame(wall, wallMap.GetTile(new Vector3Int(3, 4, 0)), "Odanın kenarı duvar");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(set);
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(rock);
            }
        }
    }
}
