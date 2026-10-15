using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    public class MapTileSetTests
    {
        private MapTileSet set;
        private Tile floor, corridor, door, wall;

        [SetUp]
        public void SetUp()
        {
            set = ScriptableObject.CreateInstance<MapTileSet>();
            floor = ScriptableObject.CreateInstance<Tile>();
            corridor = ScriptableObject.CreateInstance<Tile>();
            door = ScriptableObject.CreateInstance<Tile>();
            wall = ScriptableObject.CreateInstance<Tile>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in new Object[] { set, floor, corridor, door, wall })
                Object.DestroyImmediate(obj);
        }

        [Test]
        public void EachTypeUsesItsOwnTile()
        {
            set.floor = floor;
            set.corridor = corridor;
            set.door = door;
            set.wall = wall;

            Assert.AreSame(floor, set.FloorFor(CellType.Floor));
            Assert.AreSame(corridor, set.FloorFor(CellType.Corridor));
            Assert.AreSame(door, set.FloorFor(CellType.Door));
            Assert.IsNull(set.FloorFor(CellType.Wall), "Duvarın zemin tile'ı olmaz");
        }

        [Test]
        public void MissingCorridorAndDoor_FallBackToFloor()
        {
            set.floor = floor;
            set.wall = wall;

            Assert.AreSame(floor, set.FloorFor(CellType.Corridor));
            Assert.AreSame(floor, set.FloorFor(CellType.Door));
        }

        [Test]
        public void IsComplete_RequiresFloorAndWall()
        {
            Assert.IsFalse(set.IsComplete);
            set.floor = floor;
            Assert.IsFalse(set.IsComplete);
            set.wall = wall;
            Assert.IsTrue(set.IsComplete);
        }
    }
}
