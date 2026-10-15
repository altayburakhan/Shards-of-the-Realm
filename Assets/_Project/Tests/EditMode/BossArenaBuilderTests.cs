using NUnit.Framework;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    public class BossArenaBuilderTests
    {
        [Test]
        public void Arena_IsValidAndBossSpotReachable_ForManySeeds()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var map = BossArenaBuilder.Build(seed);
                CollectionAssert.IsEmpty(MapValidator.Validate(map), $"seed {seed}");
                Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, BossArenaBuilder.BossSpawn), $"seed {seed}");
                Assert.Greater(BossArenaBuilder.BossSpawn.y - map.Start.y, 8, "Boss oyuncunun dibinde başlamamalı");
            }
        }

        [Test]
        public void SameSeed_SameArena_DifferentSeedsVary()
        {
            Assert.AreEqual(BossArenaBuilder.Build(7).ComputeHash(), BossArenaBuilder.Build(7).ComputeHash());

            var first = BossArenaBuilder.Build(0).ComputeHash();
            var varied = false;
            for (ulong seed = 1; seed < 10 && !varied; seed++)
                varied = BossArenaBuilder.Build(seed).ComputeHash() != first;
            Assert.IsTrue(varied, "Sütun yerleşimi seed'e göre değişmeli");
        }

        [Test]
        public void Arena_IsMirrored()
        {
            var map = BossArenaBuilder.Build(3);
            for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                    Assert.AreEqual(map.Get(x, y), map.Get(map.Width - 1 - x, y), $"({x},{y})");
        }
    }
}
