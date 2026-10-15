using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class DungeonSceneBuilderTests
    {
        private const string TestRoot = "Assets/_Project/__DungeonBuilderTest";
        private DungeonLevel level;

        [OneTimeSetUp]
        public void BuildOnce()
        {
            DungeonSceneBuilder.Build(TestRoot, 7UL);
            level = Object.FindAnyObjectByType<DungeonLevel>();
        }

        [OneTimeTearDown]
        public void Cleanup() => AssetDatabase.DeleteAsset(TestRoot);

        private static Vector3 CenterOf(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

        [Test]
        public void Level_IsWiredUp()
        {
            Assert.IsNotNull(level);
            Assert.IsNotNull(level.Painter);
            Assert.IsTrue(level.Painter.TileSet.IsComplete);
            Assert.IsNotNull(level.Player.GetComponent<PlayerMovement>());
            Assert.IsNotNull(level.Exit);
            Assert.AreSame(level.Player, level.FollowCamera.Follow);
        }

        [Test]
        public void Level_IsPreviewedWithRequestedSeed()
        {
            var expected = MapGenerator.Generate(7UL, new GenerationSettings());

            Assert.AreEqual(7UL, level.Seed);
            Assert.AreEqual(expected.ComputeHash(), level.CurrentMap.ComputeHash());
            Assert.Greater(level.Painter.FloorTilemap.GetUsedTilesCount(), 0);
        }

        [Test]
        public void PlayerAndExit_AreAtStartAndExit()
        {
            Assert.AreEqual(CenterOf(level.CurrentMap.Start), level.Player.position);
            Assert.AreEqual(CenterOf(level.CurrentMap.Exit), level.Exit.transform.position);
        }

        [Test]
        public void Walls_HaveCollider()
        {
            var walls = level.Painter.WallTilemap;
            Assert.IsNotNull(walls.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>());
            Assert.IsNotNull(walls.GetComponent<CompositeCollider2D>());
        }

        [Test]
        public void Exit_IsTriggerWithSprite()
        {
            Assert.IsTrue(level.Exit.GetComponent<Collider2D>().isTrigger);
            Assert.IsNotNull(level.Exit.GetComponentInChildren<SpriteRenderer>().sprite);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ExitPrefabPath(TestRoot)));
        }

        [Test]
        public void Ui_IsPresent()
        {
            Assert.IsNotNull(Object.FindAnyObjectByType<PlayerHud>());
            Assert.IsNotNull(Object.FindAnyObjectByType<GameOverScreen>());
        }
    }
}
