using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    public class BranchBuilderTests
    {
        private static (MapData map, List<Branch> branches) Build(ulong seed, GenerationSettings settings)
        {
            settings.Validate();
            var map = new MapData(settings.width, settings.height);
            var path = MainPathBuilder.Build(map, settings, new SeededRandom(seed));
            var branches = BranchBuilder.Build(map, path, settings, new SeededRandom(seed + 2000));
            return (map, branches);
        }

        [Test]
        public void BuildsRequestedNumberOfBranches()
        {
            for (var count = 0; count <= 6; count++)
                Assert.AreEqual(count, Build(1, new GenerationSettings { branchCount = count }).branches.Count);
        }

        [Test]
        public void BranchEndsAreWalkableAndConnected()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (map, branches) = Build(seed, new GenerationSettings { branchCount = 8 });
                foreach (var branch in branches)
                {
                    Assert.IsTrue(map.IsWalkable(branch.End), $"seed {seed}");
                    Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, branch.End), $"seed {seed}");
                }
            }
        }

        [Test]
        public void RoomChanceOne_EveryBranchHasRoom()
        {
            foreach (var branch in Build(4, new GenerationSettings { branchCount = 6, branchRoomChance = 1f }).branches)
                Assert.IsTrue(branch.Room.HasValue);
        }

        [Test]
        public void RoomChanceZero_NoBranchHasRoom()
        {
            foreach (var branch in Build(4, new GenerationSettings { branchCount = 6, branchRoomChance = 0f }).branches)
                Assert.IsFalse(branch.Room.HasValue);
        }

        [Test]
        public void EndRoomsAreConnected()
        {
            for (ulong seed = 0; seed < 30; seed++)
            {
                var (map, branches) = Build(seed, new GenerationSettings { branchCount = 6, branchRoomChance = 1f });
                foreach (var branch in branches)
                    Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, MapCarving.Center(branch.Room.Value)), $"seed {seed}");
            }
        }

        [Test]
        public void LongerBranches_CarveMoreCells()
        {
            int Walkable(int min, int max)
            {
                var total = 0;
                for (ulong seed = 0; seed < 20; seed++)
                {
                    var settings = new GenerationSettings { branchCount = 5, branchMinLength = min, branchMaxLength = max, branchRoomChance = 0f };
                    total += Build(seed, settings).map.CountWalkable();
                }
                return total;
            }

            Assert.Greater(Walkable(12, 16), Walkable(2, 3));
        }
    }
}
