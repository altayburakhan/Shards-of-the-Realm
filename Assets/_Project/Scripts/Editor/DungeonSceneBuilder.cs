using System.Collections.Generic;
using System.IO;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Tools > Shards > Create Dungeon Scene: prosedürel haritalı zindan sahnesini kurar
    /// (Tilemap'ler, harita çizici, oyuncu, çıkış kapısı, kamera, ışık, arayüz).
    /// Kamera/arayüz/oyuncu kurulumu SandboxSceneBuilder ile paylaşılır.
    /// </summary>
    public static class DungeonSceneBuilder
    {
        public const string TileSetPath = "Assets/_Project/Data/Tiles/DungeonTileSet.asset";
        public const string ExitSpritePath = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/tile_0045.png";
        public const ulong DefaultSeed = 12345;
        public const string ScrollFolder = "Assets/_Project/Data/Scrolls";
        public const string SynergyFolder = "Assets/_Project/Data/Synergies";
        public static readonly string[] StartingScrollIds = { "war", "treasure", "mystery", "exploration" };

        public static string ScenePath(string root) => root + "/Scenes/Dungeon.unity";
        public static string ExitPrefabPath(string root) => root + "/Prefabs/ExitPortal.prefab";
        public static string ChestPrefabPath(string root) => root + "/Prefabs/Chest.prefab";
        public static string TrapPrefabPath(string root) => root + "/Prefabs/Trap.prefab";
        public static string SecretWallPrefabPath(string root) => root + "/Prefabs/SecretWall.prefab";
        public const string ChestSpritePath = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/tile_0089.png";
        public const string ChestOpenSpritePath = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/tile_0091.png";
        public const string TrapSpritePath = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/tile_0062.png";

        [MenuItem("Tools/Shards/Create Dungeon Scene")]
        private static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var root = SandboxSceneBuilder.DefaultRoot;
            var scenePath = ScenePath(root);
            if (File.Exists(scenePath) &&
                !EditorUtility.DisplayDialog("Dungeon", "Dungeon sahnesi zaten var. Yeniden oluşturulsun mu?", "Evet", "Vazgeç"))
                return;

            var scene = Build(root, DefaultSeed);
            EditorSceneManager.SaveScene(scene, scenePath);
            SandboxSceneBuilder.AddToBuildSettings(scenePath);
            Debug.Log($"Dungeon sahnesi oluşturuldu: {scenePath}");
        }

        /// <summary>Sahneyi kurar ve haritayı editörde önizleme olarak çizer; kaydetmez.</summary>
        public static Scene Build(string root, ulong seed = DefaultSeed)
        {
            // Sahne önce açılmalı: NewScene kullanılmayan asset'leri bellekten atar.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var tileSet = AssetDatabase.LoadAssetAtPath<MapTileSet>(TileSetPath);
            if (tileSet == null || !tileSet.IsComplete)
                throw new FileNotFoundException($"Tile seti bulunamadı veya eksik: {TileSetPath}");

            SandboxSceneBuilder.EnsureFolder(root + "/Prefabs");
            SandboxSceneBuilder.EnsureFolder(root + "/Scenes");
            var playerPrefab = SandboxSceneBuilder.CreatePlayerPrefab(SandboxSceneBuilder.PrefabPath(root));
            var exitPrefab = CreateExitPrefab(ExitPrefabPath(root));
            var enemyPrefabs = SandboxSceneBuilder.CreateEnemyPrefabs(root);
            var chestPrefab = CreateChestPrefab(ChestPrefabPath(root));
            var trapPrefab = CreateTrapPrefab(TrapPrefabPath(root));
            var secretWallPrefab = CreateSecretWallPrefab(SecretWallPrefabPath(root));

            var grid = new GameObject("Grid", typeof(Grid));
            var floor = SandboxSceneBuilder.CreateTilemap(grid.transform, "Floor", 0);
            var walls = SandboxSceneBuilder.CreateTilemap(grid.transform, "Walls", 1);
            SandboxSceneBuilder.AddWallCollider(walls);
            var painter = grid.AddComponent<MapTilePainter>();
            painter.Configure(floor, walls, tileSet);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            var exit = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab, scene);

            var followCamera = SandboxSceneBuilder.BuildCamera(player.transform);
            SandboxSceneBuilder.BuildGlobalLight();
            var canvas = SandboxSceneBuilder.BuildUi(player.GetComponent<Health>(), withGameOver: false);

            var levelGo = new GameObject("DungeonLevel");
            var level = levelGo.AddComponent<DungeonLevel>();
            level.Configure(painter, player.transform, exit.GetComponent<ExitPortal>(), followCamera, buildAtStart: false);

            var run = levelGo.AddComponent<DungeonRun>();
            run.Configure(level, DungeonRun.DefaultRoomCount, 0.6f, true, player.GetComponent<PlayerInputReader>());
            run.PlaytestRequest = MapPreviewPlaytest.GetOrCreateRequest();
            run.SetStartingScrolls(LoadStartingScrolls());
            run.SetSynergies(LoadSynergies());
            run.SetUpgradePool(LoadUpgrades());
            run.PlayerUpgrades = player.GetComponent<PlayerUpgrades>();
            run.HasBossRoom = true;

            var spawnedRoot = new GameObject("Spawned");
            spawnedRoot.transform.SetParent(levelGo.transform, false);
            var director = spawnedRoot.AddComponent<SpawnDirector>();
            director.Configure(painter, enemyPrefabs, chestPrefab, trapPrefab);
            director.SetLootTable(LoadStartingScrolls());
            director.SetSecretWallPrefab(secretWallPrefab);
            run.SpawnDirector = director;

            var flowField = levelGo.AddComponent<PlayerFlowField>();
            flowField.Configure(level, player.transform);
            director.Navigation = flowField;

            BuildRunUi(canvas, run, player);
            BuildLootToast(canvas, run);

            // Editörde önizleme: run seed'inin ilk bölümü. Oyunda DungeonRun kendi seed'iyle yeniden kurar.
            level.Build(new RunProgress(seed, DungeonRun.DefaultRoomCount).CurrentMapSeed);

            return scene;
        }

        private static void BuildRunUi(GameObject canvas, DungeonRun run, GameObject player)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var roomLabel = SandboxSceneBuilder.CreateText(canvas.transform, "RoomLabel", font, 18, TextAnchor.UpperRight);
            var rect = roomLabel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-8f, -6f);
            rect.sizeDelta = new Vector2(240f, 28f);
            roomLabel.text = RunHud.FormatRoom(0, run.RoomCount);
            canvas.AddComponent<RunHud>().Bind(run, roomLabel);

            var screenGo = new GameObject("ScrollCombineScreen", typeof(RectTransform));
            screenGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)screenGo.transform);
            screenGo.AddComponent<ScrollCombineScreen>().Bind(run, font);

            var upgradeGo = new GameObject("UpgradeChoiceScreen", typeof(RectTransform));
            upgradeGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)upgradeGo.transform);
            upgradeGo.AddComponent<UpgradeChoiceScreen>().Bind(run, font);

            // Fare ile butonlara tıklanabilmesi için (yeni Input System uyumlu).
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Kararma en üstte çizilsin diye en son eklenir.
            var fade = new GameObject("ScreenFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fade.transform.SetParent(canvas.transform, false);
            fade.GetComponent<Image>().color = Color.black;
            fade.GetComponent<Image>().raycastTarget = false;
            SandboxSceneBuilder.Stretch(fade.GetComponent<RectTransform>());
            fade.AddComponent<ScreenFader>().Bind(run);

            // Zafer / ölüm ekranı: kendi alt Canvas'ı ile kararmanın da üstünde çizilir.
            var endGo = new GameObject("RunEndScreen", typeof(RectTransform));
            endGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)endGo.transform);
            endGo.AddComponent<RunEndScreen>().Bind(run, player.GetComponent<Health>(), player.GetComponent<PlayerCombat>(), font,
                MainMenuSceneBuilder.ScenePath(SandboxSceneBuilder.DefaultRoot));
        }

        /// <summary>Başlangıçta her türden birer parşömen (Data/Scrolls altında bulunanlar).</summary>
        public static List<ScrollDefinition> LoadStartingScrolls()
        {
            var scrolls = new List<ScrollDefinition>();
            foreach (var id in StartingScrollIds)
            {
                var scroll = AssetDatabase.LoadAssetAtPath<ScrollDefinition>($"{ScrollFolder}/{id}.asset");
                if (scroll != null)
                    scrolls.Add(scroll);
            }
            return scrolls;
        }

        public const string UpgradeFolder = "Assets/_Project/Data/Upgrades";

        /// <summary>Data/Upgrades altındaki tüm yükseltmeler, id sırasıyla.</summary>
        public static List<UpgradeDefinition> LoadUpgrades()
        {
            var upgrades = new List<UpgradeDefinition>();
            foreach (var guid in AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { UpgradeFolder }))
                upgrades.Add(AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            upgrades.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return upgrades;
        }

        /// <summary>Data/Synergies altındaki tüm sinerjiler, id sırasıyla.</summary>
        public static List<ScrollSynergy> LoadSynergies()
        {
            var synergies = new List<ScrollSynergy>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScrollSynergy", new[] { SynergyFolder }))
                synergies.Add(AssetDatabase.LoadAssetAtPath<ScrollSynergy>(AssetDatabase.GUIDToAssetPath(guid)));
            synergies.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return synergies;
        }

        private static GameObject CreateChestPrefab(string path)
        {
            var chest = new GameObject("Chest");
            var collider = chest.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.8f, 0.8f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(chest.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(ChestSpritePath);
            renderer.sortingOrder = 3;

            chest.AddComponent<Chest>().Configure(renderer, SandboxSceneBuilder.LoadSprite(ChestOpenSpritePath));
            return SandboxSceneBuilder.SavePrefab(chest, path);
        }

        /// <summary>Normal duvar gibi görünen, tek kılıç vuruşuyla kırılan duvar (gizli oda kapısı).</summary>
        private static GameObject CreateSecretWallPrefab(string path)
        {
            var wall = new GameObject("SecretWall");
            wall.AddComponent<BoxCollider2D>().size = Vector2.one;
            wall.AddComponent<Health>().Configure(1, Faction.Enemy, 0f);
            wall.AddComponent<SecretWall>();

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(wall.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(SandboxSceneBuilder.WallSpritePath);
            // Odayı saklayan karartmanın (20) üstünde görünsün.
            renderer.sortingOrder = 21;

            return SandboxSceneBuilder.SavePrefab(wall, path);
        }

        private static GameObject CreateTrapPrefab(string path)
        {
            var trap = new GameObject("Trap");
            var collider = trap.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.7f, 0.7f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(trap.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(TrapSpritePath);
            renderer.sortingOrder = 1;

            trap.AddComponent<Trap>();
            return SandboxSceneBuilder.SavePrefab(trap, path);
        }

        private static void BuildLootToast(GameObject canvas, DungeonRun run)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var label = SandboxSceneBuilder.CreateText(canvas.transform, "LootToast", font, 18, TextAnchor.UpperCenter);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -36f);
            rect.sizeDelta = new Vector2(400f, 28f);
            label.color = new Color(1f, 0.9f, 0.5f);
            canvas.AddComponent<LootToast>().Bind(run, label);
        }

        private static GameObject CreateExitPrefab(string path)
        {
            var exit = new GameObject("ExitPortal");
            var trigger = exit.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(0.8f, 0.8f);
            exit.AddComponent<ExitPortal>();

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(exit.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(ExitSpritePath);
            renderer.sortingOrder = 2;

            return SandboxSceneBuilder.SavePrefab(exit, path);
        }
    }
}
