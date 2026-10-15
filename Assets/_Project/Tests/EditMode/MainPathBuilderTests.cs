using NUnit.Framework;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class MainPathBuilderTests
    {
        private static (MapData map, System.Collections.Generic.List<Vector2Int> path) Build(ulong seed, GenerationSettings settings)
        {
            settings.Validate();
            var map = new MapData(settings.width, settings.height);
            var path = MainPathBuilder.Build(map, settings, new SeededRandom(seed));
            return (map, path);
        }

        [Test]
        public void StartIsOnLeftAndExitOnRight()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (map, _) = Build(seed, new GenerationSettings());
                Assert.Less(map.Start.x, map.Width / 4, $"seed {seed}");
                Assert.Greater(map.Exit.x, map.Width * 3 / 4, $"seed {seed}");
            }
        }

        [Test]
        public void PathGoesFromStartToExitInSingleSteps()
        {
            var (map, path) = Build(7, new GenerationSettings());

            Assert.AreEqual(map.Start, path[0]);
            Assert.AreEqual(map.Exit, path[path.Count - 1]);
            for (var i = 1; i < path.Count; i++)
                Assert.AreEqual(1, Mathf.Abs(path[i].x - path[i - 1].x) + Mathf.Abs(path[i].y - path[i - 1].y), $"adım {i}");
        }

        [Test]
        public void PathNeverMovesLeft()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                var (_, path) = Build(seed, new GenerationSettings { mainPathWander = GenerationSettings.MaxWander });
                for (var i = 1; i < path.Count; i++)
                    Assert.GreaterOrEqual(path[i].x, path[i - 1].x, $"seed {seed}, adım {i}");
            }
        }

        [Test]
        public void NoWander_GivesShortestPath()
        {
            var settings = new GenerationSettings { mainPathWander = 0f, mainPathWidth = 1 };
            for (ulong seed = 0; seed < 20; seed++)
            {
                var (map, path) = Build(seed, settings.Clone());
                var shortest = Mathf.Abs(map.Exit.x - map.Start.x) + Mathf.Abs(map.Exit.y - map.Start.y) + 1;

                Assert.AreEqual(shortest, path.Count, $"seed {seed}");
                Assert.AreEqual(shortest, map.Count(CellType.Corridor), $"seed {seed}: 1 kalınlıkta yol = yol uzunluğu kadar hücre");
            }
        }

        [Test]
        public void MoreWander_GivesLongerPathsOnAverage()
        {
            int TotalLength(float wander)
            {
                var total = 0;
                for (ulong seed = 0; seed < 50; seed++)
                    total += Build(seed, new GenerationSettings { mainPathWander = wander }).path.Count;
                return total;
            }

            Assert.Greater(TotalLength(0.6f), TotalLength(0.1f));
        }

        [Test]
        public void WiderPath_CarvesMoreCells()
        {
            var thin = Build(5, new GenerationSettings { mainPathWidth = 1 }).map.CountWalkable();
            var wide = Build(5, new GenerationSettings { mainPathWidth = 3 }).map.CountWalkable();
            Assert.Greater(wide, thin);
        }

        [Test]
        public void Carve_NeverTouchesBorder()
        {
            var map = new MapData(5, 5);
            MainPathBuilder.Carve(map, new Vector2Int(0, 0), 3, CellType.Floor);

            Assert.AreEqual(CellType.Floor, map.Get(1, 1));
            Assert.AreEqual(CellType.Wall, map.Get(0, 0));
            Assert.AreEqual(CellType.Wall, map.Get(0, 1));
            Assert.AreEqual(1, map.CountWalkable());
        }
    }
}
