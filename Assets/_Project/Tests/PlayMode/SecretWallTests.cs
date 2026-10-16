using System.Collections;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShardsOfTheRealm.Tests
{
    public class SecretWallTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        private SecretWall CreateWall(Vector2 position, out GameObject fog)
        {
            var go = world.Track(new GameObject("SecretWall"));
            go.transform.position = position;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var wall = go.AddComponent<SecretWall>();
            fog = world.Track(new GameObject("Fog"));
            wall.SetFog(fog);
            return wall;
        }

        [Test]
        public void Wall_IsOneHitBreakableForPlayerSword()
        {
            var wall = CreateWall(Vector2.zero, out _);
            var health = wall.GetComponent<Health>();

            Assert.AreEqual(1, health.Max);
            Assert.AreEqual(Faction.Enemy, health.Faction, "Oyuncunun kılıcı Enemy hedefler");
            Assert.IsFalse(wall.GetComponent<Collider2D>().isTrigger, "İçinden geçilmemeli");
        }

        [UnityTest]
        public IEnumerator SwordSwing_BreaksWallAndLiftsFog()
        {
            var player = world.CreatePlayer(Vector2.zero);
            var wall = CreateWall(new Vector2(0.9f, 0f), out var fog);
            var revealed = 0;
            wall.Revealed += w => revealed++;
            yield return new WaitForFixedUpdate();

            player.SetAim(Vector2.right);
            Assert.IsTrue(player.TryAttack());
            yield return new WaitForSeconds(player.SwingVisualSeconds + 0.05f); // kılıç savrulurken vurur


            Assert.AreEqual(1, revealed);
            Assert.IsTrue(wall == null, "Duvar yok olmalı");
            Assert.IsTrue(fog == null, "Karartma kalkmalı");
        }

        [UnityTest]
        public IEnumerator Wall_BlocksMovementUntilBroken()
        {
            var walker = world.CreateBody("Walker", Vector2.zero);
            CreateWall(new Vector2(2f, 0f), out _);
            walker.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(5f, 0f);

            yield return TestWorld.WaitPhysics(0.6f);
            Assert.Less(walker.transform.position.x, 1.5f);
        }

        [UnityTest]
        public IEnumerator Director_SpawnsWallAndFogForEverySecretDoor()
        {
            var level = world.CreateLevel(out _, out _);
            var settings = new GenerationSettings { secretChance = 1f, branchCount = 6 };
            level.ApplySettings(settings);

            MapData map = null;
            for (ulong seed = 0; seed < 30 && (map == null || map.SecretDoors.Count == 0); seed++)
                map = level.Build(seed);
            Assert.Greater(map.SecretDoors.Count, 0);

            var wallTemplate = world.Track(new GameObject("SecretWallTemplate"));
            wallTemplate.AddComponent<BoxCollider2D>();
            wallTemplate.AddComponent<SecretWall>();
            wallTemplate.SetActive(false);

            var director = world.Track(new GameObject("Director")).AddComponent<SpawnDirector>();
            director.Configure(level.Painter, new GameObject[0], null, null);
            director.SetSecretWallPrefab(wallTemplate);
            director.Spawn(map, level.Seed, settings, null);
            yield return null;

            var walls = director.GetComponentsInChildren<SecretWall>();
            Assert.AreEqual(map.SecretDoors.Count, walls.Length);
            foreach (var wall in walls)
                Assert.IsNotNull(wall.Fog, "Her duvarın odasını saklayan karartması olmalı");
        }
    }
}
