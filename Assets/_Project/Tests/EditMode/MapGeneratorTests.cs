using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MapGeneratorTests
    {
        /// <summary>
        /// Seed 12345 + varsayılan ayarların parmak izi. Bu test kırılırsa algoritma değişmiş demektir:
        /// bilerek yapıldıysa MapGenerator.GeneratorVersion artırılıp bu değer güncellenmeli.
        /// </summary>
        private const ulong GoldenHash12345 = 6828182902901206227UL;

        [Test]
        public void GeneratorVersion_MatchesGoldenHash()
        {
            // Sabit değer güncellendiyse sürüm de artırılmış olmalı (v2: odalar ve yan dallar).
            Assert.AreEqual(2UL, MapGenerator.GeneratorVersion);
        }

        [Test]
        public void EveryWalkableCellIsReachable_200Seeds()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var map = MapGenerator.Generate(seed, new GenerationSettings());
                Assert.AreEqual(map.CountWalkable(), MapConnectivity.CountReachable(map, map.Start), $"seed {seed}: kopuk alan var\n{map.ToAscii()}");
            }
        }

        [Test]
        public void ExtremeSettings_StillFullyConnected()
        {
            var settings = new GenerationSettings
            {
                width = 20, height = 14, mainPathWidth = 3, mainPathWander = 0.8f,
                roomCount = 12, roomMaxSize = 20, branchCount = 12, branchMaxLength = 40, branchRoomChance = 1f,
            };
            for (ulong seed = 0; seed < 100; seed++)
            {
                var map = MapGenerator.Generate(seed, settings);
                Assert.AreEqual(map.CountWalkable(), MapConnectivity.CountReachable(map, map.Start), $"seed {seed}\n{map.ToAscii()}");
            }
        }

        [Test]
        public void RoomsAndDeadEnds_AreRecorded()
        {
            var settings = new GenerationSettings { roomCount = 3, branchCount = 2, branchRoomChance = 1f };
            var map = MapGenerator.Generate(5UL, settings);

            Assert.AreEqual(3 + 2, map.Rooms.Count, "ana yol odaları + dal sonu odaları");
            Assert.AreEqual(2, map.DeadEnds.Count);
        }

        [Test]
        public void ChangingRoomOrBranchSettings_KeepsMainPath()
        {
            var original = MapGenerator.Generate(9UL, new GenerationSettings());
            var moreRooms = MapGenerator.Generate(9UL, new GenerationSettings { roomCount = 8, branchCount = 0 });

            Assert.AreEqual(original.Start, moreRooms.Start);
            Assert.AreEqual(original.Exit, moreRooms.Exit);
        }

        [Test]
        public void GoldenSeed_ProducesKnownMap()
        {
            Assert.AreEqual(GoldenHash12345, MapGenerator.Generate(12345UL, new GenerationSettings()).ComputeHash());
        }

        [Test]
        public void SameSeed_SameMap()
        {
            var a = MapGenerator.Generate(42UL, new GenerationSettings());
            var b = MapGenerator.Generate(42UL, new GenerationSettings());
            Assert.AreEqual(a.ToAscii(), b.ToAscii());
        }

        [Test]
        public void DifferentSeeds_DifferentMaps()
        {
            var hashes = new HashSet<ulong>();
            for (ulong seed = 0; seed < 10; seed++)
                hashes.Add(MapGenerator.Generate(seed, new GenerationSettings()).ComputeHash());

            Assert.AreEqual(10, hashes.Count);
        }

        [Test]
        public void ExitIsAlwaysReachable_200Seeds()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var map = MapGenerator.Generate(seed, new GenerationSettings());
                Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, map.Exit), $"seed {seed}\n{map.ToAscii()}");
            }
        }

        [Test]
        public void BorderIsAlwaysWall_200Seeds()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var map = MapGenerator.Generate(seed, new GenerationSettings { mainPathWidth = 3, mainPathWander = 0.8f });
                for (var x = 0; x < map.Width; x++)
                {
                    Assert.AreEqual(CellType.Wall, map.Get(x, 0), $"seed {seed}");
                    Assert.AreEqual(CellType.Wall, map.Get(x, map.Height - 1), $"seed {seed}");
                }
                for (var y = 0; y < map.Height; y++)
                {
                    Assert.AreEqual(CellType.Wall, map.Get(0, y), $"seed {seed}");
                    Assert.AreEqual(CellType.Wall, map.Get(map.Width - 1, y), $"seed {seed}");
                }
            }
        }

        [Test]
        public void SettingsChange_ChangesMap()
        {
            var normal = MapGenerator.Generate(1UL, new GenerationSettings());
            var wide = MapGenerator.Generate(1UL, new GenerationSettings { mainPathWidth = 3 });
            Assert.AreNotEqual(normal.ComputeHash(), wide.ComputeHash());
        }

        [Test]
        public void Generate_DoesNotModifyCallersSettings()
        {
            var settings = new GenerationSettings { width = 3, mainPathWidth = 99 };
            MapGenerator.Generate(1UL, settings);

            Assert.AreEqual(3, settings.width);
            Assert.AreEqual(99, settings.mainPathWidth);
        }

        [Test]
        public void NullSettings_UsesDefaults()
        {
            var map = MapGenerator.Generate(1UL, null);
            Assert.AreEqual(new GenerationSettings().width, map.Width);
        }

        [Test]
        public void MapSeed_DependsOnAllInputs()
        {
            var baseSeed = MapGenerator.ComputeMapSeed(100UL, 1, 7UL);

            Assert.AreEqual(baseSeed, MapGenerator.ComputeMapSeed(100UL, 1, 7UL));
            Assert.AreNotEqual(baseSeed, MapGenerator.ComputeMapSeed(101UL, 1, 7UL));
            Assert.AreNotEqual(baseSeed, MapGenerator.ComputeMapSeed(100UL, 2, 7UL));
            Assert.AreNotEqual(baseSeed, MapGenerator.ComputeMapSeed(100UL, 1, 8UL));
        }
    }
}
