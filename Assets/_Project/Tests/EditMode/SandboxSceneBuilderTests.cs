using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.UI;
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
        public void DamageNumbers_ShownInSandbox()
        {
            var numbers = Object.FindAnyObjectByType<ShardsOfTheRealm.UI.DamageNumbers>();
            Assert.IsNotNull(numbers, "Düşmanlara verilen hasar yazısı Sandbox'ta da çıkar");
            Assert.IsNotNull(numbers.Font);
        }

        [Test]
        public void GameMenu_AndMapExploration_InSandbox()
        {
            var menu = Object.FindAnyObjectByType<GameMenu>(FindObjectsInactive.Include);
            Assert.IsNotNull(menu, "Menü şeridi ve M haritası Sandbox'ta da var");
            Assert.AreEqual(4, menu.BarButtons.Count, "Envanter, Harita, Yetenekler, Ayarlar");
            foreach (var button in menu.BarButtons)
                Assert.IsNotNull(button.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite, "Her düğmenin simgesi var");
            Assert.IsNotNull(Object.FindAnyObjectByType<ShardsOfTheRealm.World.MapExploration>());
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
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(player.GetComponent<PlayerInputReader>());
            Assert.IsNotNull(player.GetComponent<PlayerDodge>(), "Yuvarlanma (Space)");
            Assert.IsNotNull(player.GetComponent<Collider2D>());
            Assert.IsNotNull(player.GetComponentInChildren<SpriteRenderer>().sprite);

            var cell = FindTilemap("Walls").WorldToCell(player.transform.position);
            Assert.IsFalse(FindTilemap("Walls").HasTile(cell), "Oyuncu duvarın içinde doğmamalı");
            Assert.IsTrue(FindTilemap("Floor").HasTile(cell));
        }

        [Test]
        public void HasEventSystem_SoHudTipsOpenOnHover()
        {
            var events = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            Assert.IsNotNull(events, "Fare HUD simgesinin üstüne gelince açıklama için EventSystem gerekli");
            Assert.IsNotNull(events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>());
        }

        [Test]
        public void PlayerPrefab_IsSaved()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.PrefabPath(TestRoot));
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<PlayerMovement>());
            Assert.IsNotNull(prefab.GetComponent<ShardsOfTheRealm.Gameplay.Animation.SpriteFrameAnimator>(), "Koşma animasyonu olmalı");
            Assert.IsNotNull(prefab.GetComponent<PlayerAnimationDriver>(), "Saldırı/kalkan animasyonları olmalı");
            var body = prefab.transform.Find("Sprite");
            Assert.AreEqual(SandboxSceneBuilder.CharacterSpriteOffsetY, body.localPosition.y, 0.001f, "Ayaklar çarpışmayla hizalı");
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

            var follow = Object.FindAnyObjectByType<CinemachineCamera>();
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            Assert.AreEqual(player.transform, follow.Follow);
            Assert.IsNotNull(follow.GetComponent<CinemachineImpulseListener>(), "ağır vuruşlarda kamera sarsılır");
        }

        [Test]
        public void Player_HasCombatSetup()
        {
            var player = Object.FindAnyObjectByType<PlayerMovement>().gameObject;
            var health = player.GetComponent<Health>();

            Assert.AreEqual("Player", player.tag);
            Assert.AreEqual(Faction.Player, health.Faction);
            Assert.AreEqual(SandboxSceneBuilder.PlayerMaxHealth, health.Max);
            Assert.IsNotNull(player.GetComponent<PlayerCombat>());
            Assert.IsNotNull(player.GetComponent<Stagger>());
            Assert.IsNotNull(player.GetComponent<HitFlash>());
            Assert.IsNotNull(player.GetComponent<DeathHandler>());
        }

        [Test]
        public void Enemies_ArePlacedOnFloorWithDefinitions()
        {
            var enemies = Object.FindObjectsByType<EnemyController>();
            Assert.AreEqual(SandboxSceneBuilder.EnemySpawns.Length, enemies.Length);

            var walls = FindTilemap("Walls");
            foreach (var enemy in enemies)
            {
                Assert.IsNotNull(enemy.Definition, $"{enemy.name} tanımsız");
                Assert.AreEqual(Faction.Enemy, enemy.GetComponent<Health>().Faction);
                Assert.IsFalse(walls.HasTile(walls.WorldToCell(enemy.transform.position)), $"{enemy.name} duvarın içinde");
            }
        }

        [Test]
        public void EnemyDefinitions_AreSavedAsAssets()
        {
            foreach (var (id, _, _) in SandboxSceneBuilder.EnemyTypes)
            {
                var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SandboxSceneBuilder.EnemyDefinitionPath(TestRoot, id));
                Assert.IsNotNull(definition, id);
                Assert.IsNotNull(definition.sprite, id);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.EnemyPrefabPath(TestRoot, id)), id);
            }
        }

        [Test]
        public void EnemyPrefabs_AreAnimatedIn8Directions()
        {
            foreach (var (id, folder, prefix) in SandboxSceneBuilder.EnemyTypes)
            {
                // Tek çizimli türler (balçık) yönsüz.
                if (System.Array.IndexOf(SandboxSceneBuilder.StaticSpriteIds, id) >= 0)
                    continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxSceneBuilder.EnemyPrefabPath(TestRoot, id));
                Assert.IsNotNull(prefab.GetComponent<ShardsOfTheRealm.Gameplay.Animation.SpriteFrameAnimator>(), id);
                Assert.IsNotNull(prefab.GetComponent<EnemyAnimationDriver>(), id);
                Assert.AreEqual(8 * 4, SandboxSceneBuilder.EnemyFrames(folder, prefix, "run").Length, id + " koşu");
                Assert.AreEqual(8 * 4, SandboxSceneBuilder.EnemyFrames(folder, prefix, "attack").Length, id + " saldırı");
                var idle = SandboxSceneBuilder.EnemyFrames(folder, prefix, "idle").Length;
                Assert.IsTrue(idle >= 8 && idle % 8 == 0, id + " bekleme: yön başına eşit kare");
            }
        }

        [Test]
        public void GoblinArcher_ShootsArrows_AndBatFlies()
        {
            var archer = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                SandboxSceneBuilder.EnemyDefinitionPath(TestRoot, SandboxSceneBuilder.GoblinArcherId));
            Assert.IsTrue(archer.ranged);
            Assert.IsNotNull(archer.projectile);
            Assert.IsNotNull(archer.projectile.GetComponent<Projectile>());
            Assert.Greater(archer.attackRange, 3f);

            var bat = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                SandboxSceneBuilder.EnemyDefinitionPath(TestRoot, SandboxSceneBuilder.BatId));
            Assert.IsTrue(bat.flying);
            Assert.IsFalse(bat.ranged);
        }

        [Test]
        public void Enemies_StartOutsideAggroRange()
        {
            var player = Object.FindAnyObjectByType<PlayerMovement>().transform.position;
            foreach (var enemy in Object.FindObjectsByType<EnemyController>())
            {
                var distance = Vector2.Distance(player, enemy.transform.position);
                Assert.Greater(distance, enemy.Definition.aggroRange, $"{enemy.name} oyuncuya çok yakın doğuyor");
            }
        }

        [Test]
        public void Ui_ShowsHealthAndHidesGameOver()
        {
            var hud = Object.FindAnyObjectByType<PlayerHud>();
            var gameOver = Object.FindAnyObjectByType<GameOverScreen>();

            Assert.IsNotNull(hud);
            Assert.AreEqual(PlayerHud.FormatHealth(SandboxSceneBuilder.PlayerMaxHealth, SandboxSceneBuilder.PlayerMaxHealth), hud.HealthText);
            Assert.IsNotNull(gameOver);
            Assert.IsFalse(gameOver.IsShown);
        }

        [Test]
        public void Scene_IsDim_AndPlayerCarriesFlickeringTorch()
        {
            var lights = Object.FindObjectsByType<Light2D>();
            var ambient = System.Array.Find(lights, l => l.lightType == Light2D.LightType.Global);
            Assert.IsNotNull(ambient);
            Assert.Less(ambient.intensity, 0.5f, "Ortam loş olmalı");
            Assert.Greater(ambient.intensity, 0f, "Ama tamamen karanlık değil");

            var player = GameObject.FindWithTag("Player");
            var torch = player.GetComponentInChildren<Light2D>();
            Assert.IsNotNull(torch, "Karakterde meşale ışığı olmalı");
            Assert.AreEqual(Light2D.LightType.Point, torch.lightType);
            Assert.Greater(torch.falloffIntensity, 0.5f, "Kenarlar yumuşak geçmeli");
            Assert.IsNotNull(torch.GetComponent<ShardsOfTheRealm.World.LightFlicker>());
        }

        [Test]
        public void Flicker_StaysWithinAmount()
        {
            for (var t = 0f; t < 5f; t += 0.1f)
            {
                var f = ShardsOfTheRealm.World.LightFlicker.Factor(t, 3f, 0.08f, 3f);
                Assert.That(f, Is.InRange(0.92f - 0.001f, 1.08f + 0.001f));
            }
        }
    }
}
