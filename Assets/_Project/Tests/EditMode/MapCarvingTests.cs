using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapCarvingTests
    {
        [Test]
        public void Carve_NeverTouchesBorder()
        {
            var map = new MapData(5, 5);
            MapCarving.Carve(map, new Vector2Int(0, 0), 3, CellType.Floor);

            Assert.AreEqual(CellType.Floor, map.Get(1, 1));
            Assert.AreEqual(CellType.Wall, map.Get(0, 0));
            Assert.AreEqual(CellType.Wall, map.Get(0, 1));
            Assert.AreEqual(1, map.CountWalkable());
        }

        [Test]
        public void Carve_WidthTwo_CarvesTwoByTwo()
        {
            var map = new MapData(8, 8);
            MapCarving.Carve(map, new Vector2Int(3, 3), 2, CellType.Floor);
            Assert.AreEqual(4, map.Count(CellType.Floor));
        }

        [Test]
        public void CarveL_ConnectsTwoPoints()
        {
            var map = new MapData(12, 10);
            var from = new Vector2Int(2, 2);
            var to = new Vector2Int(9, 7);
            MapCarving.CarveL(map, from, to, CellType.Corridor);

            Assert.IsTrue(MapConnectivity.IsReachable(map, from, to));
            Assert.AreEqual(7 + 5 + 1, map.Count(CellType.Corridor), "Yatay 7 + dikey 5 + başlangıç hücresi");
        }

        [Test]
        public void CarveL_KeepsExistingFloor()
        {
            var map = new MapData(10, 5);
            map.Set(4, 2, CellType.Floor);
            MapCarving.CarveL(map, new Vector2Int(1, 2), new Vector2Int(8, 2), CellType.Corridor);

            Assert.AreEqual(CellType.Floor, map.Get(4, 2), "Oda zemini koridora dönmemeli");
        }

        [Test]
        public void ClampToInterior_MovesRectAwayFromBorder()
        {
            var map = new MapData(20, 10);

            var clamped = MapCarving.ClampToInterior(map, new RectInt(-5, 7, 4, 4));

            Assert.AreEqual(new RectInt(1, 5, 4, 4), clamped);
        }

        [Test]
        public void ClampToInterior_ShrinksRectThatIsTooBig()
        {
            var map = new MapData(10, 6);
            var clamped = MapCarving.ClampToInterior(map, new RectInt(0, 0, 50, 50));
            Assert.AreEqual(new RectInt(1, 1, 8, 4), clamped);
        }

        [Test]
        public void Center_IsInsideRect()
        {
            var rect = new RectInt(3, 4, 5, 2);
            Assert.IsTrue(rect.Contains(MapCarving.Center(rect)));
        }
    }
}
