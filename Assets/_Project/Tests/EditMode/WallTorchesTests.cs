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
