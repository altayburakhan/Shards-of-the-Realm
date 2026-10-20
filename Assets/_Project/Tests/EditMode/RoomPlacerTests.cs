using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class RoomPlacerTests
    {
        private static (MapData map, List<RectInt> rooms) Build(ulong seed, GenerationSettings settings)
        {
            settings.Validate();
            var map = new MapData(settings.width, settings.height);
            var path = MainPathBuilder.Build(map, settings, new SeededRandom(seed));
            var rooms = RoomPlacer.Place(map, path, settings, new SeededRandom(seed + 1000));
            return (map, rooms);
        }

        [Test]
        public void PlacesRequestedNumberOfRooms()
        {
            for (var count = 0; count <= 6; count++)
                Assert.AreEqual(count, Build(1, new GenerationSettings { roomCount = count }).rooms.Count);
        }

        [Test]
        public void RoomsAreFloorAndInsideInterior()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (map, rooms) = Build(seed, new GenerationSettings { roomMaxSize = 10 });
                foreach (var room in rooms)
                {
                    Assert.GreaterOrEqual(room.xMin, 1, $"seed {seed}");
                    Assert.GreaterOrEqual(room.yMin, 1, $"seed {seed}");
                    Assert.LessOrEqual(room.xMax, map.Width - 1, $"seed {seed}");
                    Assert.LessOrEqual(room.yMax, map.Height - 1, $"seed {seed}");
                    Assert.AreEqual(CellType.Floor, map.Get(MapCarving.Center(room)), $"seed {seed}");
                }
            }
        }

        [Test]
        public void RoomSizesRespectSettings()
        {
            var settings = new GenerationSettings { roomMinSize = 5, roomMaxSize = 6, roomCount = 6 };
            for (ulong seed = 0; seed < 30; seed++)
            {
                foreach (var room in Build(seed, settings.Clone()).rooms)
                {
                    Assert.That(room.width, Is.InRange(5, 6), $"seed {seed}");
                    Assert.That(room.height, Is.InRange(5, 6), $"seed {seed}");
                }
            }
        }

        [Test]
        public void EveryRoomIsConnectedToStart()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (map, rooms) = Build(seed, new GenerationSettings { roomCount = 8 });
                foreach (var room in rooms)
                    Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, MapCarving.Center(room)), $"seed {seed}, oda {room}");
            }
        }

        [Test]
        public void DefaultRooms_AreLarge_AndAlmostNeverTouch()
        {
            var settings = new GenerationSettings();
            Assert.GreaterOrEqual(settings.roomMinSize, 7, "Gerçek oda gibi büyük");
            var touching = 0;
            const int maps = 100;
            for (ulong seed = 0; seed < maps; seed++)
            {
                var rooms = Build(seed, settings.Clone()).rooms;
                for (var i = 1; i < rooms.Count; i++)
                {
                    if (RoomPlacer.Overlap(rooms[i], rooms.GetRange(0, i)) > 0)
                    {
                        touching++;
                        break;
                    }
                }
            }
            // Aralarında en az RoomGap kaya kalır; çok nadiren (yer yoksa) yaklaşabilirler.
            Assert.LessOrEqual(touching, maps / 10, "Odalar birbirine binmez");
        }

        [Test]
        public void BiggerRooms_MoreFloor()
        {
            var small = Build(3, new GenerationSettings { roomMinSize = 3, roomMaxSize = 3 }).map.Count(CellType.Floor);
            var big = Build(3, new GenerationSettings { roomMinSize = 9, roomMaxSize = 10 }).map.Count(CellType.Floor);
            Assert.Greater(big, small);
        }
    }
}
