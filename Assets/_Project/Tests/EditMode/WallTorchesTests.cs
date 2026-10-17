using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class WallTorchesTests
    {
        [Test]
        public void PickCells_OnTopWallsOfRooms_Spaced_AndDeterministic()
        {
            var map = new MapData(30, 12);
            map.Fill(new RectInt(1, 1, 28, 8), CellType.Floor);

            var cells = WallTorches.PickCells(map, 42UL, 7);

            Assert.Greater(cells.Count, 1);
            foreach (var cell in cells)
            {
                Assert.AreEqual(CellType.Wall, map.Get(cell));
                Assert.AreEqual(CellType.Floor, map.Get(cell + Vector2Int.down), "Altı oda zemini olmalı");
            }
            for (var i = 0; i < cells.Count; i++)
                for (var j = i + 1; j < cells.Count; j++)
                    Assert.GreaterOrEqual(Mathf.Abs(cells[i].x - cells[j].x), 7);

            CollectionAssert.AreEqual(cells, WallTorches.PickCells(map, 42UL, 7));
        }

        [Test]
        public void PickCells_OnlyOnTwoRowFaces_NotOnThinWalls()
        {
            // Alt oda (y1) ile üst koridor (y3) arasında tek sıralık ince duvar (y2).
            var map = new MapData(40, 6);
            map.Fill(new RectInt(1, 1, 38, 1), CellType.Floor);
            map.Fill(new RectInt(1, 3, 38, 1), CellType.Corridor);

            Assert.IsEmpty(WallTorches.PickCells(map, 5UL, 2), "İnce duvara 2 sıralık ocak sığmaz");

            foreach (var cell in WallTorches.PickCells(WideRoom(), 5UL, 2))
            {
                Assert.AreEqual(WallPiece.FaceLower, DungeonTiling.PieceAt(WideRoom(), cell));
                Assert.AreEqual(WallPiece.FaceUpper, DungeonTiling.PieceAt(WideRoom(), cell + Vector2Int.up));
            }
        }

        private static MapData WideRoom()
        {
            var map = new MapData(40, 8);
            map.Fill(new RectInt(1, 1, 38, 4), CellType.Floor);
            return map;
        }

        [Test]
        public void SpriteLoop_FrameAt_WrapsAndHonorsOffset()
        {
            Assert.AreEqual(0, SpriteLoop.FrameAt(0f, 10f, 5, 0));
            Assert.AreEqual(3, SpriteLoop.FrameAt(0.35f, 10f, 5, 0));
            Assert.AreEqual(0, SpriteLoop.FrameAt(0.5f, 10f, 5, 0), "5 kareden sonra başa döner");
            Assert.AreEqual(2, SpriteLoop.FrameAt(0f, 10f, 5, 7), "Başlangıç kayması");
            Assert.AreEqual(0, SpriteLoop.FrameAt(-3f, 10f, 5, 0));
            Assert.AreEqual(0, SpriteLoop.FrameAt(1f, 10f, 0, 0), "Kare yoksa 0");
        }

        [Test]
        public void PickCells_SkipsSecretRooms()
        {
            var map = new MapData(12, 8);
            var secret = new RectInt(1, 1, 10, 5);
            map.Fill(secret, CellType.Floor);
            map.SecretRooms.Add(secret);

            Assert.IsEmpty(WallTorches.PickCells(map, 1UL));
        }
    }
}
