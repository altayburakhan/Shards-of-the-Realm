using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SecretRoomBuilderTests
    {
        private static GenerationSettings AlwaysSecret() =>
            new GenerationSettings { secretChance = 1f, branchCount = 6, roomCount = 2 };

        [Test]
        public void ZeroChance_MapIsUnchanged()
        {
            var plain = MapGenerator.Generate(5UL, new GenerationSettings());
            var zero = MapGenerator.Generate(5UL, new GenerationSettings { secretChance = 0f });

            Assert.AreEqual(plain.ComputeHash(), zero.ComputeHash());
            Assert.IsEmpty(zero.SecretRooms);
            Assert.IsEmpty(zero.SecretDoors);
        }

        [Test]
        public void SecretRooms_AreCreatedAndValid_100Seeds()
        {
            var total = 0;
            for (ulong seed = 0; seed < 100; seed++)
            {
                var map = MapGenerator.Generate(seed, AlwaysSecret());
                Assert.AreEqual(map.SecretRooms.Count, map.SecretDoors.Count, $"seed {seed}");
                CollectionAssert.IsEmpty(MapValidator.Validate(map), $"seed {seed}\n{map.ToAscii()}");
                total += map.SecretRooms.Count;
            }
            Assert.Greater(total, 30, "Şans 1 iken bolca gizli oda çıkmalı");
        }

        [Test]
        public void SecretRoom_IsHidden_OnlyDoorTouchesIt()
        {
            for (ulong seed = 0; seed < 100; seed++)
            {
                var map = MapGenerator.Generate(seed, AlwaysSecret());
                for (var i = 0; i < map.SecretRooms.Count; i++)
                {
                    var room = map.SecretRooms[i];
                    var door = map.SecretDoors[i];

                    foreach (var cell in room.allPositionsWithin)
                        Assert.AreEqual(CellType.Floor, map.Get(cell), $"seed {seed}");
                    Assert.AreEqual(CellType.Door, map.Get(door));

                    // Odanın etrafındaki halkada kapı dışında yürünebilir hücre olmamalı.
                    for (var y = room.yMin - 1; y < room.yMax + 1; y++)
                    {
                        for (var x = room.xMin - 1; x < room.xMax + 1; x++)
                        {
                            var cell = new Vector2Int(x, y);
                            if (room.Contains(cell) || cell == door)
                                continue;
                            Assert.IsFalse(map.IsWalkable(cell), $"seed {seed}: gizli oda {cell} hücresinden görünür");
                        }
                    }
                }
            }
        }

        [Test]
        public void Door_ConnectsADeadEndToTheRoom()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var map = MapGenerator.Generate(seed, AlwaysSecret());
                var deadEnds = new HashSet<Vector2Int>(map.DeadEnds);
                for (var i = 0; i < map.SecretDoors.Count; i++)
                {
                    var door = map.SecretDoors[i];
                    var touchesDeadEnd = false;
                    var touchesRoom = false;
                    foreach (var dir in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
                    {
                        touchesDeadEnd |= deadEnds.Contains(door + dir);
                        touchesRoom |= map.SecretRooms[i].Contains(door + dir);
                    }
                    Assert.IsTrue(touchesDeadEnd && touchesRoom, $"seed {seed}: kapı {door}");
                }
            }
        }

        [Test]
        public void Room_IsReachableOnlyThroughDoor()
        {
            for (ulong seed = 0; seed < 30; seed++)
            {
                var map = MapGenerator.Generate(seed, AlwaysSecret());
                if (map.SecretRooms.Count == 0)
                    continue;

                var center = MapCarving.Center(map.SecretRooms[0]);
                Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, center));

                map.Set(map.SecretDoors[0], CellType.Wall);
                Assert.IsFalse(MapConnectivity.IsReachable(map, map.Start, center), $"seed {seed}: oda başka yoldan da erişilebiliyor");
                return;
            }
            Assert.Fail("Test için gizli odalı harita bulunamadı");
        }

        [Test]
        public void TryCarve_FailsWhenThereIsNoSpace()
        {
            // 8x8 harita: (2,2) çıkmaz uç, yukarıda oda için yer yok.
            var map = new MapData(8, 8);
            map.Set(2, 2, CellType.Corridor);
            Assert.IsFalse(SecretRoomBuilder.TryCarve(map, new Vector2Int(2, 2), Vector2Int.up));
            Assert.AreEqual(1, map.CountWalkable(), "Başarısız denemede hiçbir şey oyulmamalı");
        }

        [Test]
        public void TryCarve_FailsNextToOtherCorridor()
        {
            var map = new MapData(16, 16);
            map.Set(3, 3, CellType.Corridor);
            // Kapı (4,3), oda x5-7 y2-4, halka x4-8 y1-5. Halkaya değen başka koridor:
            map.Set(8, 5, CellType.Corridor);
            Assert.IsFalse(SecretRoomBuilder.TryCarve(map, new Vector2Int(3, 3), Vector2Int.right));

            // Kontrol: o koridor yokken aynı yere oda oyulabiliyor.
            map.Set(8, 5, CellType.Wall);
            Assert.IsTrue(SecretRoomBuilder.TryCarve(map, new Vector2Int(3, 3), Vector2Int.right));
        }

        [Test]
        public void SameSeed_SameSecretRooms()
        {
            var a = MapGenerator.Generate(9UL, AlwaysSecret());
            var b = MapGenerator.Generate(9UL, AlwaysSecret());
            Assert.AreEqual(a.ComputeHash(), b.ComputeHash());
            CollectionAssert.AreEqual(a.SecretDoors, b.SecretDoors);
        }
    }
}
