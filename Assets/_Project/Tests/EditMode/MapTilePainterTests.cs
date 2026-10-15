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
        public void EveryCellIsPaintedExactlyOnce()
        {
            var map = MapGenerator.Generate(4UL, null);
            painter.Paint(map);

            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var onFloor = floorMap.HasTile(Cell(x, y));
                    var onWall = wallMap.HasTile(Cell(x, y));
                    Assert.AreNotEqual(onFloor, onWall, $"({x},{y}) tam olarak bir katmanda olmalı");
                    Assert.AreEqual(map.IsWalkable(new Vector2Int(x, y)), onFloor, $"({x},{y})");
                }
            }
        }

        [Test]
        public void Repaint_RemovesPreviousMap()
        {
            painter.Paint(new MapData(40, 30));
            painter.Paint(Sample());

            Assert.IsFalse(wallMap.HasTile(Cell(30, 20)), "Eski büyük haritanın duvarları silinmeli");
            Assert.AreEqual(new Vector3Int(6, 4, 1), wallMap.cellBounds.size);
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
