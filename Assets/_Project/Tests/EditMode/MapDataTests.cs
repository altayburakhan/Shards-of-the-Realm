using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapDataTests
    {
        [Test]
        public void NewMap_IsAllWalls()
        {
            var map = new MapData(10, 6);

            Assert.AreEqual(10, map.Width);
            Assert.AreEqual(6, map.Height);
            Assert.AreEqual(60, map.Count(CellType.Wall));
            Assert.AreEqual(0, map.CountWalkable());
            Assert.IsEmpty(map.Rooms);
            Assert.IsEmpty(map.DeadEnds);
            Assert.IsEmpty(map.SecretRooms);
            Assert.IsEmpty(map.SecretDoors);
        }

        [TestCase(2, 10)]
        [TestCase(10, 2)]
        [TestCase(0, 0)]
        public void TooSmallMap_Throws(int width, int height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MapData(width, height));
        }

        [Test]
        public void SetAndGet_RoundTrip()
        {
            var map = new MapData(5, 5);
            map.Set(2, 3, CellType.Door);

            Assert.AreEqual(CellType.Door, map.Get(2, 3));
            Assert.AreEqual(CellType.Wall, map.Get(3, 2), "x ve y karışmamalı");
        }

        [Test]
        public void OutOfBounds_GetIsWallAndSetThrows()
        {
            var map = new MapData(5, 5);

            Assert.AreEqual(CellType.Wall, map.Get(-1, 0));
            Assert.AreEqual(CellType.Wall, map.Get(5, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.Set(5, 0, CellType.Floor));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.Set(0, -1, CellType.Floor));
        }

        [Test]
        public void Walkable_IsEverythingExceptWall()
        {
            var map = new MapData(5, 5);
            map.Set(1, 1, CellType.Floor);
            map.Set(2, 1, CellType.Corridor);
            map.Set(3, 1, CellType.Door);

            Assert.IsTrue(map.IsWalkable(new Vector2Int(1, 1)));
            Assert.IsTrue(map.IsWalkable(new Vector2Int(2, 1)));
            Assert.IsTrue(map.IsWalkable(new Vector2Int(3, 1)));
            Assert.IsFalse(map.IsWalkable(new Vector2Int(1, 2)));
            Assert.IsFalse(map.IsWalkable(new Vector2Int(-1, 1)));
            Assert.AreEqual(3, map.CountWalkable());
        }

        [Test]
        public void EdgeWall_IncludesStraightAndDiagonalNeighbors()
        {
            var map = new MapData(7, 7);
            map.Set(3, 3, CellType.Floor);

            Assert.IsTrue(map.IsEdgeWall(new Vector2Int(3, 4)), "üst");
            Assert.IsTrue(map.IsEdgeWall(new Vector2Int(2, 3)), "sol");
            Assert.IsTrue(map.IsEdgeWall(new Vector2Int(4, 4)), "çapraz köşe");
        }

        [Test]
        public void EdgeWall_ExcludesDeepRockFloorAndOutside()
        {
            var map = new MapData(7, 7);
            map.Set(3, 3, CellType.Floor);

            Assert.IsFalse(map.IsEdgeWall(new Vector2Int(1, 1)), "uzaktaki kaya");
            Assert.IsFalse(map.IsEdgeWall(new Vector2Int(3, 3)), "zeminin kendisi");
            Assert.IsFalse(map.IsEdgeWall(new Vector2Int(-1, 3)), "harita dışı");
        }

        [Test]
        public void Interior_ExcludesBorder()
        {
            var map = new MapData(5, 5);
            Assert.IsTrue(map.IsInterior(new Vector2Int(1, 1)));
            Assert.IsTrue(map.IsInterior(new Vector2Int(3, 3)));
            Assert.IsFalse(map.IsInterior(new Vector2Int(0, 2)));
            Assert.IsFalse(map.IsInterior(new Vector2Int(4, 2)));
            Assert.IsFalse(map.IsInterior(new Vector2Int(2, 4)));
        }

        [Test]
        public void Fill_FillsRectangle()
        {
            var map = new MapData(10, 10);
            map.Fill(new RectInt(2, 3, 4, 2), CellType.Floor);

            Assert.AreEqual(8, map.Count(CellType.Floor));
            Assert.AreEqual(CellType.Floor, map.Get(2, 3));
            Assert.AreEqual(CellType.Floor, map.Get(5, 4));
            Assert.AreEqual(CellType.Wall, map.Get(6, 4), "xMax hariç olmalı");
            Assert.AreEqual(CellType.Wall, map.Get(2, 5), "yMax hariç olmalı");
        }

        [Test]
        public void Fill_IsClippedToMap()
        {
            var map = new MapData(5, 5);
            map.Fill(new RectInt(-3, -3, 100, 100), CellType.Floor);
            Assert.AreEqual(25, map.Count(CellType.Floor));
        }

        [Test]
        public void Neighbors_CornerHasTwoCenterHasFour()
        {
            var map = new MapData(5, 5);
            var neighbors = new List<Vector2Int>();

            map.GetNeighbors4(new Vector2Int(0, 0), neighbors);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(1, 0), new Vector2Int(0, 1) }, neighbors);

            map.GetNeighbors4(new Vector2Int(2, 2), neighbors);
            Assert.AreEqual(4, neighbors.Count);
        }

        [Test]
        public void StartAndExit_MustBeInsideMap()
        {
            var map = new MapData(5, 5) { Start = new Vector2Int(1, 1), Exit = new Vector2Int(3, 3) };

            Assert.AreEqual(new Vector2Int(1, 1), map.Start);
            Assert.AreEqual(new Vector2Int(3, 3), map.Exit);
            Assert.Throws<ArgumentOutOfRangeException>(() => map.Exit = new Vector2Int(5, 5));
        }

        [Test]
        public void Hash_SameForIdenticalMaps()
        {
            Assert.AreEqual(BuildSample().ComputeHash(), BuildSample().ComputeHash());
        }

        [Test]
        public void Hash_ChangesWhenOneCellChanges()
        {
            var changed = BuildSample();
            Assert.AreEqual(CellType.Floor, changed.Get(2, 2), "Test gerçekten bir şey değiştirmeli");
            changed.Set(2, 2, CellType.Corridor);
            Assert.AreNotEqual(BuildSample().ComputeHash(), changed.ComputeHash());
        }

        [Test]
        public void Hash_ChangesWhenStartOrExitMoves()
        {
            var original = BuildSample().ComputeHash();

            var movedStart = BuildSample();
            movedStart.Start = new Vector2Int(2, 1);
            var movedExit = BuildSample();
            movedExit.Exit = new Vector2Int(3, 1);

            Assert.AreNotEqual(original, movedStart.ComputeHash());
            Assert.AreNotEqual(original, movedExit.ComputeHash());
        }

        [Test]
        public void Hash_DependsOnSize()
        {
            Assert.AreNotEqual(new MapData(4, 6).ComputeHash(), new MapData(6, 4).ComputeHash());
        }

        [Test]
        public void Ascii_DrawsTopRowFirst()
        {
            const string expected =
                "######\n" +
                "#..,E#\n" +
                "#S.+.#\n" +
                "######";

            Assert.AreEqual(expected, BuildSample().ToAscii());
        }

        /// <summary>6x4 örnek: alt satırda S, üst satırda E.</summary>
        private static MapData BuildSample()
        {
            var map = new MapData(6, 4);
            map.Fill(new RectInt(1, 1, 4, 2), CellType.Floor);
            map.Set(3, 1, CellType.Door);
            map.Set(3, 2, CellType.Corridor);
            map.Start = new Vector2Int(1, 1);
            map.Exit = new Vector2Int(4, 2);
            return map;
        }

        [Test]
        public void WithWalls_CopiesWithGivenCellsAsRock_AndLeavesOriginal()
        {
            var map = new MapData(6, 4);
            map.Fill(new RectInt(1, 1, 4, 2), CellType.Floor);
            map.Start = new Vector2Int(1, 1);
            map.Exit = new Vector2Int(4, 2);
            map.DeadEnds.Add(new Vector2Int(4, 1));

            var copy = map.WithWalls(new[] { new Vector2Int(2, 1), new Vector2Int(99, 99) });
            Assert.AreEqual(CellType.Wall, copy.Get(new Vector2Int(2, 1)));
            Assert.AreEqual(CellType.Floor, map.Get(new Vector2Int(2, 1)), "Asıl harita değişmez");
            Assert.AreEqual(CellType.Floor, copy.Get(new Vector2Int(3, 1)));
            Assert.AreEqual(map.Start, copy.Start);
            Assert.AreEqual(map.Exit, copy.Exit);
            CollectionAssert.AreEqual(map.DeadEnds, copy.DeadEnds);
        }
    }
}
