using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    public class DungeonTilingTests
    {
        /// <summary>
        /// 7x7, ortada 3x2 oda (x 2..4, y 2..3):
        ///   y6 .......
        ///   y5 .#####.   üst duvar (y4) yüz alt sırası, y5 üst sırası
        ///   y4 .#####.
        ///   y3 .#...#.
        ///   y2 .#...#.
        ///   y1 .#####.
        ///   y0 .......
        /// </summary>
        private static MapData Room()
        {
            var map = new MapData(7, 7);
            map.Fill(new RectInt(2, 2, 3, 2), CellType.Floor);
            return map;
        }

        private static WallPiece Piece(MapData map, int x, int y) => DungeonTiling.PieceAt(map, new Vector2Int(x, y));

        [Test]
        public void TopWall_ShowsTwoRowBrickFace()
        {
            var map = Room();
            Assert.AreEqual(WallPiece.FaceLower, Piece(map, 3, 4));
            Assert.AreEqual(WallPiece.FaceUpper, Piece(map, 3, 5));
            Assert.AreEqual(WallPiece.None, Piece(map, 3, 6), "Yüzün üstü karanlık kalır");
        }

        [Test]
        public void SideAndBottomWalls_AreTops_OpenCellsAndDeepRockAreNone()
        {
            var map = Room();
            Assert.AreEqual(WallPiece.Top, Piece(map, 1, 2), "sol duvar");
            Assert.AreEqual(WallPiece.Top, Piece(map, 5, 3), "sağ duvar");
            Assert.AreEqual(WallPiece.Top, Piece(map, 3, 1), "alt duvar");
            Assert.AreEqual(WallPiece.Top, Piece(map, 1, 4), "köşe");
            Assert.AreEqual(WallPiece.None, Piece(map, 3, 3), "zemin");
            Assert.AreEqual(WallPiece.None, Piece(map, 0, 0), "derin kaya");
        }

        [Test]
        public void ThinWallBetweenOpenCells_IsSingleFace()
        {
            var map = new MapData(5, 5);
            map.Set(2, 1, CellType.Floor);
            map.Set(2, 3, CellType.Corridor);
            Assert.AreEqual(WallPiece.FaceSingle, Piece(map, 2, 2));
        }

        [Test]
        public void PitsCountAsOpen_SoWallAbovePitHasFace()
        {
            var map = Room();
            map.Set(3, 3, CellType.Pit);
            Assert.AreEqual(WallPiece.FaceLower, Piece(map, 3, 4));
        }

        [Test]
        public void TopMask_OutlinesSidesThatAreNotWallTop()
        {
            var map = Room();
            // Sol duvar (1,2): doğusu zemin, batısı karanlık, kuzey/güney duvar üstü.
            Assert.AreEqual(DungeonTiling.East | DungeonTiling.West, DungeonTiling.TopMask(map, new Vector2Int(1, 2)));
            // Köşenin üstü (1,5): kuzeyi karanlık, doğusu tuğla yüz, batısı karanlık; güneyi duvar üstü.
            Assert.AreEqual(DungeonTiling.North | DungeonTiling.East | DungeonTiling.West,
                DungeonTiling.TopMask(map, new Vector2Int(1, 5)));
        }

        [Test]
        public void RoomCorner_SideWallRisesToFaceTop_NoNotch()
        {
            var map = Room();
            Assert.AreEqual(WallPiece.Top, Piece(map, 1, 5), "sol köşe yüzün üst sırası hizasında");
            Assert.AreEqual(WallPiece.Top, Piece(map, 5, 5), "sağ köşe");
            Assert.AreEqual(WallPiece.None, Piece(map, 1, 6));
            Assert.AreEqual(WallPiece.None, Piece(map, 0, 5));
        }

        [Test]
        public void Noise_IsStableAndInRange()
        {
            for (var i = 0; i < 200; i++)
            {
                var cell = new Vector2Int(i * 7 - 300, i * 13);
                var n = DungeonTiling.Noise(cell, 1);
                Assert.AreEqual(n, DungeonTiling.Noise(cell, 1));
                Assert.That(n, Is.InRange(0f, 0.9999999f));
            }
            Assert.AreNotEqual(DungeonTiling.Noise(new Vector2Int(3, 4), 1), DungeonTiling.Noise(new Vector2Int(3, 4), 2));
        }

        [Test]
        public void Pick_EmptyOrNull_ReturnsNull()
        {
            Assert.IsNull(DungeonTiling.Pick<Object>(null, Vector2Int.zero, 0));
            Assert.IsNull(DungeonTiling.Pick(new Object[0], Vector2Int.zero, 0));
        }
    }

    public class DungeonTileSetPaintTests
    {
        private GameObject root;
        private MapTilePainter painter;
        private MapTileSet set;
        private Tilemap floorMap, wallMap;
        private Tile floor, detail, wall, lower, upper, single;
        private TileBase[] tops;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Grid", typeof(Grid));
            floorMap = CreateTilemap("Floor");
            wallMap = CreateTilemap("Walls");

            set = ScriptableObject.CreateInstance<MapTileSet>();
            set.floor = floor = ScriptableObject.CreateInstance<Tile>();
            set.wall = wall = ScriptableObject.CreateInstance<Tile>();
            detail = ScriptableObject.CreateInstance<Tile>();
            set.floorDetails = new TileBase[] { detail };
            set.wallFaceLower = new TileBase[] { lower = ScriptableObject.CreateInstance<Tile>() };
            set.wallFaceUpper = new TileBase[] { upper = ScriptableObject.CreateInstance<Tile>() };
            set.wallFaceSingle = single = ScriptableObject.CreateInstance<Tile>();
            tops = new TileBase[MapTileSet.WallTopCount];
            for (var i = 0; i < tops.Length; i++)
                tops[i] = ScriptableObject.CreateInstance<Tile>();
            set.wallTops = tops;

            painter = root.AddComponent<MapTilePainter>();
            painter.Configure(floorMap, wallMap, set);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            foreach (var t in tops)
                Object.DestroyImmediate(t);
            foreach (var obj in new Object[] { floor, detail, wall, lower, upper, single, set })
                Object.DestroyImmediate(obj);
        }

        private Tilemap CreateTilemap(string name)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(root.transform, false);
            return go.GetComponent<Tilemap>();
        }

        private static Vector3Int Cell(int x, int y) => new Vector3Int(x, y, 0);

        [Test]
        public void Room_GetsFacesAndOutlinedTops()
        {
            var map = new MapData(7, 7);
            map.Fill(new RectInt(2, 2, 3, 2), CellType.Floor);
            painter.Paint(map);

            Assert.AreSame(lower, wallMap.GetTile(Cell(3, 4)));
            Assert.AreSame(upper, wallMap.GetTile(Cell(3, 5)));
            Assert.AreSame(tops[DungeonTiling.East | DungeonTiling.West], wallMap.GetTile(Cell(1, 2)));
            Assert.IsFalse(wallMap.HasTile(Cell(0, 0)), "derin kaya boş");
            Assert.IsFalse(wallMap.HasTile(Cell(3, 6)), "yüzün üstü boş");
        }

        [Test]
        public void TopRoomFace_SpillsOneRowAboveTheMap()
        {
            var map = new MapData(5, 4);
            map.Fill(new RectInt(1, 1, 3, 2), CellType.Floor);
            painter.Paint(map);

            Assert.AreSame(lower, wallMap.GetTile(Cell(2, 3)));
            Assert.AreSame(upper, wallMap.GetTile(Cell(2, 4)), "Haritanın üst kenarındaki yüzün üst sırası da çizilir");
        }

        [Test]
        public void Floor_MostlyPlainWithSomeDetails_Deterministic()
        {
            var map = MapGenerator.Generate(7UL, null);
            painter.Paint(map);
            int plain = 0, details = 0;
            foreach (var pos in floorMap.cellBounds.allPositionsWithin)
            {
                var tile = floorMap.GetTile(pos);
                if (tile == floor) plain++;
                else if (tile == detail) details++;
            }
            Assert.Greater(details, 0, "Süslü zemin hiç çıkmadı");
            Assert.Greater(plain, details * 4, "Zeminin çoğu düz olmalı");

            var first = floorMap.GetTile(Cell(map.Start.x, map.Start.y));
            painter.Paint(map);
            Assert.AreSame(first, floorMap.GetTile(Cell(map.Start.x, map.Start.y)), "Aynı harita aynı zemin");
        }

        [Test]
        public void EveryEdgeWall_IsStillPainted_SoCollisionHasNoGaps()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                var map = MapGenerator.Generate(seed, null);
                painter.Paint(map);
                for (var y = 0; y < map.Height; y++)
                {
                    for (var x = 0; x < map.Width; x++)
                    {
                        if (map.IsEdgeWall(new Vector2Int(x, y)))
                            Assert.IsTrue(wallMap.HasTile(Cell(x, y)), $"seed {seed}: ({x},{y}) kenar duvarı çizilmedi");
                    }
                }
            }
        }
    }
}
