using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    public class DungeonLevelTests
    {
        private TestWorld world;
        private DungeonLevel level;
        private MapTilePainter painter;
        private GameObject player;
        private ExitPortal exit;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();

            var set = world.Track(ScriptableObject.CreateInstance<MapTileSet>());
            set.floor = world.Track(ScriptableObject.CreateInstance<Tile>());
            set.wall = world.Track(ScriptableObject.CreateInstance<Tile>());

            var grid = world.Track(new GameObject("Grid", typeof(Grid)));
            painter = grid.AddComponent<MapTilePainter>();
            painter.Configure(CreateTilemap(grid, "Floor"), CreateTilemap(grid, "Walls"), set);

            player = world.CreateBody("Player", Vector2.zero);
            player.tag = "Player";

            // Kapı oyuncudan uzakta başlamalı; üst üste başlarlarsa test başlamadan tetiklenir.
            var exitGo = world.Track(new GameObject("Exit"));
            exitGo.transform.position = new Vector3(-100f, -100f, 0f);
            exitGo.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 0.8f);
            exit = exitGo.AddComponent<ExitPortal>();

            level = world.Track(new GameObject("Level")).AddComponent<DungeonLevel>();
            level.Configure(painter, player.transform, exit, null, buildAtStart: false);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private static Tilemap CreateTilemap(GameObject grid, string name)
        {
            var go = new GameObject(name, typeof(Tilemap));
            go.transform.SetParent(grid.transform, false);
            return go.GetComponent<Tilemap>();
        }

        private Vector3 CenterOf(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

        [Test]
        public void Build_PaintsMapAndPlacesPlayerAndExit()
        {
            var map = level.Build(7UL);

            Assert.AreSame(map, level.CurrentMap);
            Assert.IsTrue(painter.FloorTilemap.HasTile(new Vector3Int(map.Start.x, map.Start.y, 0)));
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
            var map = level.Build(5UL);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, reached, "Başlangıçta çıkış tetiklenmemeli");
            Assert.IsFalse(exit.IsActivated);

            player.GetComponent<Rigidbody2D>().position = CenterOf(map.Exit);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(1, reached);
        }

        [UnityTest]
        public IEnumerator Rebuild_ResetsExit()
        {
            var map = level.Build(5UL);
            yield return new WaitForFixedUpdate();
            player.GetComponent<Rigidbody2D>().position = CenterOf(map.Exit);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(exit.IsActivated);

            level.Build(6UL);
            Assert.IsFalse(exit.IsActivated);
        }

        [Test]
        public void Build_WithoutPainter_Throws()
        {
            level.Configure(null, player.transform, exit, null, buildAtStart: false);
            Assert.Throws<System.InvalidOperationException>(() => level.Build(1UL));
        }
    }
}
