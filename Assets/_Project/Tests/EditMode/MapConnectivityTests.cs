using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapConnectivityTests
    {
        /// <summary>
        /// İki oda, ortada duvar:  #######
        ///                         #..#..#
        ///                         #######
        /// </summary>
        private static MapData TwoRooms()
        {
            var map = new MapData(7, 3);
            map.Set(1, 1, CellType.Floor);
            map.Set(2, 1, CellType.Floor);
            map.Set(4, 1, CellType.Floor);
            map.Set(5, 1, CellType.Floor);
            return map;
        }

        [Test]
        public void WallBetweenRooms_BlocksPath()
        {
            Assert.IsFalse(MapConnectivity.IsReachable(TwoRooms(), new Vector2Int(1, 1), new Vector2Int(5, 1)));
        }

        [Test]
        public void DoorBetweenRooms_ConnectsThem()
        {
            var map = TwoRooms();
            map.Set(3, 1, CellType.Door);
            Assert.IsTrue(MapConnectivity.IsReachable(map, new Vector2Int(1, 1), new Vector2Int(5, 1)));
        }

        [Test]
        public void DiagonalGap_DoesNotConnect()
        {
            // .#
            // #.   köşeden köşeye geçilemez (4 yönlü hareket)
            var map = new MapData(4, 4);
            map.Set(1, 2, CellType.Floor);
            map.Set(2, 1, CellType.Floor);
            Assert.IsFalse(MapConnectivity.IsReachable(map, new Vector2Int(1, 2), new Vector2Int(2, 1)));
        }

        [Test]
        public void CountReachable_CountsOnlyConnectedCells()
        {
            Assert.AreEqual(2, MapConnectivity.CountReachable(TwoRooms(), new Vector2Int(1, 1)));
        }

        [Test]
        public void StartingInsideWall_ReachesNothing()
        {
            Assert.AreEqual(0, MapConnectivity.CountReachable(TwoRooms(), new Vector2Int(0, 0)));
        }

        [Test]
        public void WalkDistances_CountSteps()
        {
            var map = TwoRooms();
            map.Set(3, 1, CellType.Door);
            var distance = MapConnectivity.WalkDistances(map, new Vector2Int(1, 1));

            Assert.AreEqual(0, distance[1 * map.Width + 1]);
            Assert.AreEqual(4, distance[1 * map.Width + 5]);
            Assert.AreEqual(-1, distance[0], "Duvar");
        }

        [Test]
        public void TargetOutsideMap_IsNotReachable()
        {
            Assert.IsFalse(MapConnectivity.IsReachable(TwoRooms(), new Vector2Int(1, 1), new Vector2Int(99, 1)));
        }
    }
}
