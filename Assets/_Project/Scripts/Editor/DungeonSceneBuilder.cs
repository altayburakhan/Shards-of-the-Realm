using System.IO;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        public static string ScenePath(string root) => root + "/Scenes/Dungeon.unity";
        public static string ExitPrefabPath(string root) => root + "/Prefabs/ExitPortal.prefab";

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
            SandboxSceneBuilder.BuildUi(player.GetComponent<Health>());

            var level = new GameObject("DungeonLevel").AddComponent<DungeonLevel>();
            level.Configure(painter, player.transform, exit.GetComponent<ExitPortal>(), followCamera);
            level.Build(seed);

            return scene;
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
