using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.Tests
{
    public class SandboxSceneBuilderTests
    {
        private const string TestRoot = "Assets/_Project/__SandboxBuilderTest";

        [OneTimeSetUp]
        public void BuildOnce()
        {
            SandboxSceneBuilder.Build(TestRoot);
        }

        [OneTimeTearDown]
        public void Cleanup()
        {
            AssetDatabase.DeleteAsset(TestRoot);
        }

        private static Tilemap FindTilemap(string name)
        {
            var go = GameObject.Find("Grid/" + name);
            Assert.IsNotNull(go, $"{name} tilemap bulunamadı");
            return go.GetComponent<Tilemap>();
        }

        [Test]
        public void Room_HasWallsOnBorderAndFloorInside()
        {
            var walls = FindTilemap("Walls");
            var floor = FindTilemap("Floor");
            var w = SandboxSceneBuilder.RoomWidth;
            var h = SandboxSceneBuilder.RoomHeight;

            Assert.IsTrue(walls.HasTile(new Vector3Int(0, 0, 0)));
            Assert.IsTrue(walls.HasTile(new Vector3Int(w - 1, h - 1, 0)));
            Assert.IsTrue(floor.HasTile(new Vector3Int(1, 1, 0)));
            Assert.IsFalse(walls.HasTile(new Vector3Int(1, 1, 0)));
            foreach (var pillar in SandboxSceneBuilder.Pillars)
                Assert.IsTrue(walls.HasTile(pillar));
        }

        [Test]
        public void Walls_HaveMergedCollider()
        {
            var walls = FindTilemap("Walls");
            var tilemapCollider = walls.GetComponent<TilemapCollider2D>();

            Assert.IsNotNull(tilemapCollider);
            Assert.AreEqual(Collider2D.CompositeOperation.Merge, tilemapCollider.compositeOperation);
            Assert.IsNotNull(walls.GetComponent<CompositeCollider2D>());
            Assert.AreEqual(RigidbodyType2D.Static, walls.GetComponent<Rigidbody2D>().bodyType);
        }

        [Test]
        public void Player_IsPlacedInsideRoomWithMovement()
        {
            var player = Object.FindFirstObjectByType<PlayerMovement>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(player.GetComponent<PlayerInputReader>());
            Assert.IsNotNull(player.GetComponent<Collider2D>());
            Assert.IsNotNull(player.GetComponentInChildren<SpriteRenderer>().sprite);

            var cell = FindTilemap("Walls").WorldToCell(player.transform.position);
            Assert.IsFalse(FindTilemap("Walls").HasTile(cell), "Oyuncu duvarın içinde doğmamalı");
            Assert.IsTrue(FindTilemap("Floor").HasTile(cell));
        }

        [Test]
        public void PlayerPrefab_IsSaved()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(TestRoot));
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<PlayerMovement>());
        }

        [Test]
        public void Camera_IsPixelPerfectAndFollowsPlayer()
        {
            var camera = Camera.main;
            Assert.IsNotNull(camera);

            var pixelPerfect = camera.GetComponent<PixelPerfectCamera>();
            Assert.IsNotNull(pixelPerfect);
            Assert.AreEqual(SandboxSceneBuilder.PixelsPerUnit, pixelPerfect.assetsPPU);
            Assert.IsNotNull(camera.GetComponent<CinemachineBrain>());

            var follow = Object.FindFirstObjectByType<CinemachineCamera>();
            var player = Object.FindFirstObjectByType<PlayerMovement>();
            Assert.AreEqual(player.transform, follow.Follow);
        }

        [Test]
        public void Scene_HasGlobalLight()
        {
            var light = Object.FindFirstObjectByType<Light2D>();
            Assert.IsNotNull(light);
            Assert.AreEqual(Light2D.LightType.Global, light.lightType);
        }
    }
}
