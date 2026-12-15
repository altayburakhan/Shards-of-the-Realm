using System.Diagnostics;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Çok sayıda seed ve farklı ayarlarla harita üretiminin sağlamlığı ve hızı.
    /// </summary>
    public class GenerationStressTests
    {
        private const int SeedCount = 300;

        /// <summary>Hedef 50 ms; ölçülen ~0,1 ms. Sınır, yavaşlamayı erken yakalayacak kadar sıkı tutuldu.</summary>
        private const double MaxAverageMilliseconds = 5.0;

        private static GenerationSettings Preset(string name)
        {
            switch (name)
            {
                case "tiny":
                    return new GenerationSettings { width = 16, height = 12, mainPathWidth = 1 };
                case "extreme":
                    return new GenerationSettings
                    {
                        width = 20, height = 14, mainPathWidth = 3, mainPathWander = 0.8f,
                        roomCount = 12, roomMaxSize = 20, branchCount = 12, branchMaxLength = 40, branchRoomChance = 1f,
                    };
                case "mobile":
                    return MobileLayout.Shape(new GenerationSettings());
                case "mobile_exploration":
                    // Keşif parşömeni (×1,3 boy, +2 oda, +2 dal) telefonda: 3 oda, 1 dal (SHA-238).
                    return MobileLayout.Shape(new GenerationSettings { width = 91, height = 57, roomCount = 6, branchCount = 5 });
                default:
                    return new GenerationSettings();
            }
        }

        [TestCase("default")]
        [TestCase("tiny")]
        [TestCase("extreme")]
        [TestCase("mobile")]
        [TestCase("mobile_exploration")]
        public void ManySeeds_AllValidOnFirstAttempt(string preset)
        {
            var settings = Preset(preset);
            for (ulong seed = 0; seed < SeedCount; seed++)
            {
                var map = MapGenerator.Generate(seed, settings, null, out var report);

                Assert.IsFalse(report.UsedFallback, $"{preset} seed {seed}");
                Assert.AreEqual(1, report.Attempts, $"{preset} seed {seed}: ilk deneme geçersizdi");
                CollectionAssert.IsEmpty(MapValidator.Validate(map), $"{preset} seed {seed}\n{map.ToAscii()}");
            }
        }

        [Test]
        public void AverageGenerationTime_IsWellUnderTarget()
        {
            MapGenerator.Generate(0UL, null); // ilk çağrıdaki JIT süresini ölçüme katma

            const int count = 200;
            var watch = Stopwatch.StartNew();
            for (ulong seed = 0; seed < count; seed++)
                MapGenerator.Generate(seed, null);
            watch.Stop();

            var average = watch.Elapsed.TotalMilliseconds / count;
            Assert.Less(average, MaxAverageMilliseconds, $"Ortalama {average:0.000} ms");
        }
    }
}
