using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>
    /// Gerçek fizik ve gerçek duvar çarpışmasıyla yol bulma: U koridorunda düşman duvarı dolanıyor mu?
    /// </summary>
    public class EnemyNavigationTests
    {
        private TestWorld world;
        private MapData map;
        private DungeonLevel level;
        private PlayerFlowField flowField;
        private GameObject player;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();

            // Çarpışmalı duvarlar: Grid tipli tile + TilemapCollider2D.
            var set = world.Track(ScriptableObject.CreateInstance<MapTileSet>());
            set.floor = world.Track(ScriptableObject.CreateInstance<Tile>());
            var wallTile = world.Track(ScriptableObject.CreateInstance<Tile>());
            wallTile.colliderType = Tile.ColliderType.Grid;
            set.wall = wallTile;

            var grid = world.Track(new GameObject("Grid", typeof(Grid)));
            var floor = new GameObject("Floor", typeof(Tilemap)).GetComponent<Tilemap>();
            floor.transform.SetParent(grid.transform, false);
            var walls = new GameObject("Walls", typeof(Tilemap), typeof(TilemapCollider2D)).GetComponent<Tilemap>();
            walls.transform.SetParent(grid.transform, false);
            var painter = grid.AddComponent<MapTilePainter>();
            painter.Configure(floor, walls, set);

            map = UShape();
            painter.Paint(map);

            player = world.CreateBody("Player", new Vector2(9.5f, 9.5f), kinematic: true);
            player.tag = "Player";

            level = world.Track(new GameObject("Level")).AddComponent<DungeonLevel>();
            level.Configure(painter, player.transform, null, null, buildAtStart: false);
            flowField = level.gameObject.AddComponent<PlayerFlowField>();
            flowField.Configure(level, player.transform);
            flowField.Rebuild(map);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        /// <summary>FlowFieldTests ile aynı U: sol kol x=2, alt kol y=2, sağ kol x=9.</summary>
        private static MapData UShape()
        {
            var m = new MapData(12, 12);
            m.Fill(new RectInt(2, 2, 1, 8), CellType.Corridor);
            m.Fill(new RectInt(2, 2, 8, 1), CellType.Corridor);
            m.Fill(new RectInt(9, 2, 1, 8), CellType.Corridor);
            return m;
        }

        private EnemyController CreateEnemy(bool withNavigation)
        {
            var definition = world.CreateDefinition(aggro: 30f, damage: 0);
            definition.moveSpeed = 6f;
            var enemy = world.CreateEnemy(new Vector2(2.5f, 9.5f), definition, player.transform);
            enemy.GetComponent<CircleCollider2D>().radius = 0.3f;
            if (withNavigation)
                enemy.Navigation = flowField;
            return enemy;
        }

        [Test]
        public void FlowField_TargetsPlayerCell()
        {
            Assert.AreEqual(new Vector2Int(9, 9), flowField.Field.Target);
        }

        [Test]
        public void Direction_PointsDownFromTopOfLeftArm()
        {
            Assert.IsTrue(flowField.TryGetDirection(new Vector2(2.5f, 9.5f), out var direction));
            Assert.AreEqual(0f, direction.x, 0.01f);
            Assert.AreEqual(-1f, direction.y, 0.01f, "Oyuncu sağda ama yol aşağıdan");
        }

        [UnityTest]
        public IEnumerator PlayerMovingToNewCell_RecomputesOnlyThen()
        {
            var before = flowField.RecomputeCount;

            yield return TestWorld.WaitPhysics(0.1f);
            Assert.AreEqual(before, flowField.RecomputeCount, "Aynı hücrede yeniden hesaplanmamalı");

            player.GetComponent<Rigidbody2D>().position = new Vector2(9.5f, 5.5f);
            yield return TestWorld.WaitPhysics(0.1f);
            Assert.AreEqual(before + 1, flowField.RecomputeCount);
            Assert.AreEqual(new Vector2Int(9, 5), flowField.Field.Target);
        }

        [UnityTest]
        public IEnumerator WithoutNavigation_EnemyIsStuckBehindWall()
        {
            var enemy = CreateEnemy(withNavigation: false);
            yield return TestWorld.WaitPhysics(2f);

            Assert.Less(enemy.transform.position.x, 3.2f, "Dümdüz yürüyen düşman duvara dayanıp kalmalı");
            Assert.Greater(enemy.transform.position.y, 8f);
        }

        [UnityTest]
        public IEnumerator WithNavigation_EnemyWalksAroundAndReachesPlayer()
        {
            var enemy = CreateEnemy(withNavigation: true);
            yield return TestWorld.WaitPhysics(6f);

            var distance = Vector2.Distance(enemy.transform.position, player.transform.position);
            Assert.Less(distance, 1.5f, $"Düşman oyuncuya ulaşmalı (mesafe {distance:0.0}, konum {enemy.transform.position})");
        }
    }
}
