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
        private const ulong GoldenHash12345 = 9027912953772767734UL;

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
