using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEngine;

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
        public void BuildsRequestedNumberOfBranches_PlusForks()
        {
            for (var count = 0; count <= 6; count++)
            {
                var branches = Build(1, new GenerationSettings { branchCount = count }).branches;
                Assert.AreEqual(count, branches.FindAll(b => !b.IsFork).Count);
                Assert.LessOrEqual(branches.Count, 2 * count, "Her daldan en çok bir ikinci kol");
            }
        }

        [Test]
        public void LongBranches_UsuallyFork()
        {
            var forks = 0;
            for (ulong seed = 0; seed < 30; seed++)
                forks += Build(seed, new GenerationSettings { branchCount = 3 }).branches.FindAll(b => b.IsFork).Count;
            Assert.Greater(forks, 30, "Dallar kendi içinde dallanır");
        }

        [Test]
        public void Branches_DoNotTouchOtherOpenAreas()
        {
            // Dal hücreleri (ilk adım hariç) yalnızca kendi izine komşudur: ana yolla aralarında kaya kalır.
            for (ulong seed = 0; seed < 30; seed++)
            {
                var settings = new GenerationSettings { branchCount = 3, branchRoomChance = 0f };
                settings.Validate();
                var bare = new MapData(settings.width, settings.height);
                MainPathBuilder.Build(bare, settings, new SeededRandom(seed));
                var (map, branches) = Build(seed, settings);
                var added = 0;
                var touching = 0;
                for (var y = 1; y < map.Height - 1; y++)
                {
                    for (var x = 1; x < map.Width - 1; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (!map.IsWalkable(cell) || bare.IsWalkable(cell))
                            continue;
                        added++;
                        // Ana yola değen dal hücreleri yalnızca dalın ilk bloğu olabilir.
                        foreach (var n in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                        {
                            if (bare.IsWalkable(cell + n))
                            {
                                touching++;
                                break;
                            }
                        }
                    }
                }
                Assert.Greater(added, 0, $"seed {seed}");
                Assert.LessOrEqual(touching, branches.Count * BranchBuilder.Width * BranchBuilder.Width, $"seed {seed}: dal ana yola yalnızca çıktığı yerde değer\n{map.ToAscii()}");
            }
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
        public void RoomChanceOne_MostBranchesHaveRoom()
        {
            // Oda, başka bir alana değecekse konmaz; yine de çoğu dalın ucunda olur.
            var branches = Build(4, new GenerationSettings { branchCount = 6, branchRoomChance = 1f }).branches;
            Assert.GreaterOrEqual(branches.FindAll(b => b.Room.HasValue).Count, branches.Count / 2);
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
                {
                    if (branch.Room.HasValue)
                        Assert.IsTrue(MapConnectivity.IsReachable(map, map.Start, MapCarving.Center(branch.Room.Value)), $"seed {seed}");
                }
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
