using System;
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
        private const ulong GoldenHash12345 = 12726567732197460409UL;

        [Test]
        public void GeneratorVersion_MatchesGoldenHash()
        {
            // Sabit değer güncellendiyse sürüm de artırılmış olmalı (v5: dallanan, hiçbir alana değmeyen dallar).
            Assert.AreEqual(5UL, MapGenerator.GeneratorVersion);
        }

        [Test]
        public void EveryWalkableCellIsReachable()
        {
            for (ulong seed = 0; seed < 50; seed++)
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
            for (ulong seed = 0; seed < 30; seed++)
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

            // 2 dal + her birinden en çok bir ikinci kol; uç odaları başka alana değmiyorsa konur.
            Assert.That(map.DeadEnds.Count, Is.InRange(2, 4), "dal ve kol uçları");
            Assert.That(map.Rooms.Count, Is.InRange(3 + 1, 3 + map.DeadEnds.Count), "ana yol odaları + dal sonu odaları");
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
        public void ValidMap_IsAcceptedOnFirstAttempt()
        {
            MapGenerator.Generate(1UL, null, null, out var report);
            Assert.AreEqual(1, report.Attempts);
            Assert.IsFalse(report.UsedFallback);
        }

        [Test]
        public void RejectedMap_IsRetriedDeterministically()
        {
            var firstAttempt = MapGenerator.Generate(1UL, null).ComputeHash();
            Predicate<MapData> rejectFirst = map => map.ComputeHash() != firstAttempt;

            var a = MapGenerator.Generate(1UL, null, rejectFirst, out var report);
            var b = MapGenerator.Generate(1UL, null, rejectFirst, out _);

            Assert.AreEqual(2, report.Attempts);
            Assert.AreNotEqual(firstAttempt, a.ComputeHash(), "İkinci deneme farklı harita olmalı");
            Assert.AreEqual(a.ComputeHash(), b.ComputeHash(), "Yeniden deneme de deterministik olmalı");
            Assert.IsTrue(MapValidator.IsValid(a));
        }

        [Test]
        public void AllAttemptsRejected_UsesValidFallback()
        {
            var map = MapGenerator.Generate(1UL, null, _ => false, out var report);

            Assert.IsTrue(report.UsedFallback);
            Assert.AreEqual(MapGenerator.MaxAttempts, report.Attempts);
            Assert.IsTrue(MapValidator.IsValid(map));
            Assert.IsEmpty(map.Rooms, "Yedek harita sade bir koridor olmalı");
            Assert.AreEqual(map.ComputeHash(), MapGenerator.Generate(1UL, null, _ => false, out _).ComputeHash());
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
