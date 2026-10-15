using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class DungeonLevelTests
    {
        private TestWorld world;
        private DungeonLevel level;
        private GameObject player;
        private ExitPortal exit;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            level = world.CreateLevel(out player, out exit);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private static Vector3 CenterOf(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

        [Test]
        public void Build_PaintsMapAndPlacesPlayerAndExit()
        {
            var map = level.Build(7UL);

            Assert.AreSame(map, level.CurrentMap);
            Assert.IsTrue(level.Painter.FloorTilemap.HasTile(new Vector3Int(map.Start.x, map.Start.y, 0)));
            Assert.AreEqual(CenterOf(map.Start), player.transform.position);
            Assert.AreEqual(CenterOf(map.Exit), exit.transform.position);
        }

        [Test]
        public void Build_UsesSeedDeterministically()
        {
            var expected = MapGenerator.Generate(99UL, new GenerationSettings()).ComputeHash();

            Assert.AreEqual(expected, level.Build(99UL).ComputeHash());
            Assert.AreEqual(99UL, level.Seed);
            Assert.AreNotEqual(expected, level.Build(100UL).ComputeHash());
        }

        [Test]
        public void Build_RaisesLevelBuilt()
        {
            MapData built = null;
            level.LevelBuilt += map => built = map;

            level.Build(3UL);

            Assert.AreSame(level.CurrentMap, built);
        }

        [UnityTest]
        public IEnumerator WalkingIntoExit_RaisesExitReached()
        {
            var reached = 0;
            level.ExitReached += () => reached++;
            level.Build(5UL);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, reached, "Başlangıçta çıkış tetiklenmemeli");
            Assert.IsFalse(exit.IsActivated);

            yield return TestWorld.WalkIntoExit(level, player);

            Assert.AreEqual(1, reached);
        }

        [UnityTest]
        public IEnumerator Rebuild_ResetsExit()
        {
            level.Build(5UL);
            yield return TestWorld.WalkIntoExit(level, player);
            Assert.IsTrue(exit.IsActivated);

            level.Build(6UL);
            Assert.IsFalse(exit.IsActivated);
        }

        [Test]
        public void ApplySettings_ChangesNextBuild()
        {
            level.ApplySettings(new GenerationSettings { width = 30, height = 20 });
            var map = level.Build(1UL);

            Assert.AreEqual(30, map.Width);
            Assert.AreEqual(20, map.Height);
        }

        [Test]
        public void ApplySettings_StoresACopy()
        {
            var settings = new GenerationSettings { width = 30 };
            level.ApplySettings(settings);
            settings.width = 99;

            Assert.AreEqual(30, level.Settings.width);
        }

        [Test]
        public void Build_WithoutPainter_Throws()
        {
            level.Configure(null, player.transform, exit, null, buildAtStart: false);
            Assert.Throws<System.InvalidOperationException>(() => level.Build(1UL));
        }
    }
}
