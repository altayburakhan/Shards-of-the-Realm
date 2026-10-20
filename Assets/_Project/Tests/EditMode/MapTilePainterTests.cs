using System;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace ShardsOfTheRealm.Tests
{
    public class MapTilePainterTests
    {
        private GameObject root;
        private MapTilePainter painter;
        private MapTileSet set;
        private Tilemap floorMap;
        private Tilemap wallMap;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Grid", typeof(Grid));
            floorMap = CreateTilemap("Floor");
            wallMap = CreateTilemap("Walls");

            set = ScriptableObject.CreateInstance<MapTileSet>();
            set.floor = ScriptableObject.CreateInstance<Tile>();
            set.corridor = ScriptableObject.CreateInstance<Tile>();
            set.wall = ScriptableObject.CreateInstance<Tile>();

            painter = root.AddComponent<MapTilePainter>();
            painter.Configure(floorMap, wallMap, set);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(set.floor);
            Object.DestroyImmediate(set.corridor);
            Object.DestroyImmediate(set.wall);
            Object.DestroyImmediate(set);
        }

        private Tilemap CreateTilemap(string name)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(root.transform, false);
            return go.GetComponent<Tilemap>();
        }

        /// <summary>
        /// 6x4:  ######
        ///       #..,E#
        ///       #S.,.#
        ///       ######
        /// </summary>
        private static MapData Sample()
        {
            var map = new MapData(6, 4);
            map.Fill(new RectInt(1, 1, 4, 2), CellType.Floor);
            map.Set(3, 1, CellType.Corridor);
            map.Set(3, 2, CellType.Corridor);
            map.Start = new Vector2Int(1, 1);
            map.Exit = new Vector2Int(4, 2);
            return map;
        }

        private static Vector3Int Cell(int x, int y) => new Vector3Int(x, y, 0);

        /// <summary>
        /// 10x7: dikey koridor (1,2)-(1,3), çıkmaz ucun sağında gizli kapı (2,3), arkasında 3x3 gizli oda (3..5, 2..4).
        /// </summary>
        private static MapData SecretSample()
        {
            var map = new MapData(10, 7);
            map.Set(1, 2, CellType.Corridor);
            map.Set(1, 3, CellType.Corridor);
            map.Start = new Vector2Int(1, 3);
            map.Exit = new Vector2Int(1, 2);
            map.Set(2, 3, CellType.Door);
            var room = new RectInt(3, 2, 3, 3);
            map.Fill(room, CellType.Floor);
            map.SecretDoors.Add(new Vector2Int(2, 3));
            map.SecretRooms.Add(room);
            return map;
        }

        [Test]
        public void SecretRoom_IsPaintedAsRock_UntilRevealed()
        {
            var map = SecretSample();
            painter.Paint(map);
            Assert.IsNull(floorMap.GetTile(Cell(2, 3)), "Kapı zemin değil");
            Assert.IsNotNull(wallMap.GetTile(Cell(2, 3)), "Kapı yerinde düz duvar");
            Assert.IsNull(floorMap.GetTile(Cell(4, 3)), "Oda çizilmez (kaya)");
            Assert.IsNull(wallMap.GetTile(Cell(6, 3)), "Odanın arkasındaki duvar da çizilmez: oda hiç yokmuş gibi");
            Assert.IsTrue(painter.IsHidden(new Vector2Int(4, 3)));
            Assert.AreEqual(CellType.Door, map.Get(new Vector2Int(2, 3)), "Asıl harita değişmez");

            painter.Reveal(0);
            Assert.IsNotNull(floorMap.GetTile(Cell(2, 3)), "Kırılınca kapı açılır");
            Assert.IsNull(wallMap.GetTile(Cell(2, 3)));
            Assert.IsNotNull(floorMap.GetTile(Cell(4, 3)), "Oda görünür");
            Assert.IsNotNull(wallMap.GetTile(Cell(6, 3)), "Odanın duvarları çizilir");
            Assert.IsFalse(painter.IsHidden(new Vector2Int(4, 3)));
        }

        [Test]
        public void WalkableCells_GoToFloorLayerWithRightTile()
        {
            painter.Paint(Sample());

            Assert.AreSame(set.floor, floorMap.GetTile(Cell(1, 1)));
            Assert.AreSame(set.corridor, floorMap.GetTile(Cell(3, 1)));
            Assert.IsFalse(wallMap.HasTile(Cell(1, 1)));
        }

        [Test]
        public void WallCells_GoToWallLayerOnly()
        {
            painter.Paint(Sample());

            Assert.AreSame(set.wall, wallMap.GetTile(Cell(0, 0)));
            Assert.AreSame(set.wall, wallMap.GetTile(Cell(5, 3)));
            Assert.IsFalse(floorMap.HasTile(Cell(0, 0)));
        }

        [Test]
        public void FloorEdgeWallsAndDeepRock_ArePaintedCorrectly()
        {
            var map = MapGenerator.Generate(4UL, null);
            painter.Paint(map);

            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var pos = new Vector2Int(x, y);
                    var onFloor = floorMap.HasTile(Cell(x, y));
                    var onWall = wallMap.HasTile(Cell(x, y));

                    // Çukurun altı da zemin çizilir (çukur ayrı katmanda).
                    Assert.AreEqual(map.Get(pos) != CellType.Wall, onFloor, $"({x},{y}) zemin");
                    Assert.AreEqual(map.IsEdgeWall(pos), onWall, $"({x},{y}) duvar");
                    Assert.IsFalse(onFloor && onWall, $"({x},{y}) iki katmanda birden");
                }
            }
        }

        [Test]
        public void DeepRock_IsLeftEmpty()
        {
            var map = new MapData(9, 9);
            map.Set(4, 4, CellType.Floor);
            painter.Paint(map);

            Assert.AreEqual(8, CountTiles(wallMap), "Sadece tek zemin karesinin 8 komşusu");
            Assert.IsFalse(wallMap.HasTile(Cell(1, 1)));
        }

        [Test]
        public void NoHoles_EveryFloorNeighborIsFloorOrWall()
        {
            for (ulong seed = 0; seed < 30; seed++)
            {
                var map = MapGenerator.Generate(seed, null);
                painter.Paint(map);

                for (var y = 0; y < map.Height; y++)
                {
                    for (var x = 0; x < map.Width; x++)
                    {
                        if (!map.IsWalkable(new Vector2Int(x, y)))
                            continue;

                        for (var dy = -1; dy <= 1; dy++)
                        {
                            for (var dx = -1; dx <= 1; dx++)
                            {
                                var neighbor = Cell(x + dx, y + dy);
                                Assert.IsTrue(floorMap.HasTile(neighbor) || wallMap.HasTile(neighbor),
                                    $"seed {seed}: ({x},{y}) yanında boşluk var: {neighbor}");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Repaint_RemovesPreviousMap()
        {
            painter.Paint(MapGenerator.Generate(1UL, null));
            painter.Paint(Sample());

            Assert.AreEqual(new Vector3Int(6, 4, 1), wallMap.cellBounds.size, "Eski büyük haritanın duvarları silinmeli");
            Assert.AreEqual(new Vector3Int(4, 2, 1), floorMap.cellBounds.size);
        }

        private static int CountTiles(Tilemap tilemap)
        {
            var count = 0;
            foreach (var pos in tilemap.cellBounds.allPositionsWithin)
            {
                if (tilemap.HasTile(pos))
                    count++;
            }
            return count;
        }

        [Test]
        public void Clear_RemovesEverything()
        {
            painter.Paint(Sample());
            painter.Clear();

            Assert.AreEqual(0, floorMap.GetUsedTilesCount());
            Assert.AreEqual(0, wallMap.GetUsedTilesCount());
        }

        [Test]
        public void IncompleteTileSet_Throws()
        {
            set.wall = null;
            Assert.Throws<InvalidOperationException>(() => painter.Paint(Sample()));
        }

        [Test]
        public void MissingTilemaps_Throws()
        {
            painter.Configure(null, wallMap, set);
            Assert.Throws<InvalidOperationException>(() => painter.Paint(Sample()));
        }

        [Test]
        public void CellCenter_IsMiddleOfTile()
        {
            Assert.AreEqual(new Vector3(4.5f, 2.5f, 0f), painter.CellCenter(new Vector2Int(4, 2)));
        }
    }
}
