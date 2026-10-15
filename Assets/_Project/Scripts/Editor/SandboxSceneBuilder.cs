using System.IO;
using System.Linq;
using ShardsOfTheRealm.Gameplay.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Tools > Shards > Create Sandbox Scene: elle çizilmiş küçük bir oda,
    /// oyuncu prefab'ı ve pixel-perfect takip kamerası içeren test sahnesini kurar.
    /// </summary>
    public static class SandboxSceneBuilder
    {
        public const string DefaultRoot = "Assets/_Project";

        private const string KenneyTiles = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/";
        public const string FloorSpritePath = KenneyTiles + "tile_0048.png";
        public const string WallSpritePath = KenneyTiles + "tile_0040.png";
        public const string PlayerSpritePath = KenneyTiles + "tile_0096.png";

        public const int RoomWidth = 24;
        public const int RoomHeight = 14;
        public const int PixelsPerUnit = 16;
        public const int ReferenceWidth = 320;
        public const int ReferenceHeight = 180;

        public static readonly Vector3Int[] Pillars =
        {
            new Vector3Int(6, 4, 0), new Vector3Int(6, 9, 0),
            new Vector3Int(17, 4, 0), new Vector3Int(17, 9, 0),
        };

        public static string TilesFolder(string root) => root + "/Art/Tiles";
        public static string PrefabPath(string root) => root + "/Prefabs/Player.prefab";
        public static string ScenePath(string root) => root + "/Scenes/Sandbox.unity";

        [MenuItem("Tools/Shards/Create Sandbox Scene")]
        private static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scenePath = ScenePath(DefaultRoot);
            if (File.Exists(scenePath) &&
                !EditorUtility.DisplayDialog("Sandbox", "Sandbox sahnesi zaten var. Yeniden oluşturulsun mu?", "Evet", "Vazgeç"))
                return;

            var scene = Build(DefaultRoot);
            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath);
            Debug.Log($"Sandbox sahnesi oluşturuldu: {scenePath}");
        }

        /// <summary>
        /// Sahneyi ve gerekli asset'leri root altında oluşturur, sahneyi kaydetmeden döner.
        /// </summary>
        public static Scene Build(string root)
        {
            // Sahne önce açılmalı: NewScene kullanılmayan asset'leri bellekten atar,
            // önceden yüklenen tile/sprite referansları geçersiz kalır.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floorSprite = LoadSprite(FloorSpritePath);
            var wallSprite = LoadSprite(WallSpritePath);
            var playerSprite = LoadSprite(PlayerSpritePath);

            EnsureFolder(TilesFolder(root));
            EnsureFolder(Path.GetDirectoryName(PrefabPath(root)).Replace('\\', '/'));
            EnsureFolder(Path.GetDirectoryName(ScenePath(root)).Replace('\\', '/'));

            var floorTile = GetOrCreateTile(TilesFolder(root) + "/Floor.asset", floorSprite, Tile.ColliderType.None);
            var wallTile = GetOrCreateTile(TilesFolder(root) + "/Wall.asset", wallSprite, Tile.ColliderType.Grid);
            var playerPrefab = CreatePlayerPrefab(PrefabPath(root), playerSprite);

            BuildRoom(floorTile, wallTile);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(RoomWidth / 2f, RoomHeight / 2f, 0f);

            BuildCamera(player.transform);
            BuildGlobalLight();

            return scene;
        }

        private static void BuildRoom(TileBase floorTile, TileBase wallTile)
        {
            var grid = new GameObject("Grid", typeof(Grid));
            var floor = CreateTilemap(grid.transform, "Floor", 0);
            var walls = CreateTilemap(grid.transform, "Walls", 1);

            for (var x = 0; x < RoomWidth; x++)
            {
                for (var y = 0; y < RoomHeight; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    var isBorder = x == 0 || y == 0 || x == RoomWidth - 1 || y == RoomHeight - 1;

                    if (isBorder)
                        walls.SetTile(cell, wallTile);
                    else
                        floor.SetTile(cell, floorTile);
                }
            }

            foreach (var pillar in Pillars)
                walls.SetTile(pillar, wallTile);

            var wallBody = walls.gameObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
            var tilemapCollider = walls.gameObject.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            walls.gameObject.AddComponent<CompositeCollider2D>();
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
            return go.GetComponent<Tilemap>();
        }

        private static GameObject CreatePlayerPrefab(string path, Sprite sprite)
        {
            var player = new GameObject("Player");

            var body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var collider = player.AddComponent<CircleCollider2D>();
            collider.radius = 0.3f;
            collider.offset = new Vector2(0f, -0.15f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(player.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 5;

            player.AddComponent<PlayerMovement>();
            player.AddComponent<PlayerInputReader>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(player, path);
            Object.DestroyImmediate(player);
            return prefab;
        }

        private static void BuildCamera(Transform target)
        {
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(target.position.x, target.position.y, -10f);

            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = ReferenceHeight / 2f / PixelsPerUnit;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.08f, 0.1f);

            var pixelPerfect = cameraGo.AddComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = PixelsPerUnit;
            pixelPerfect.refResolutionX = ReferenceWidth;
            pixelPerfect.refResolutionY = ReferenceHeight;

            cameraGo.AddComponent<CinemachineBrain>();

            var followGo = new GameObject("Follow Camera");
            followGo.transform.position = cameraGo.transform.position;
            var follow = followGo.AddComponent<CinemachineCamera>();
            follow.Follow = target;
            follow.Lens.OrthographicSize = camera.orthographicSize;

            var composer = followGo.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            composer.Damping = new Vector3(0.3f, 0.3f, 0f);

            followGo.AddComponent<CinemachinePixelPerfect>();
        }

        private static void BuildGlobalLight()
        {
            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new FileNotFoundException($"Sprite bulunamadı veya Sprite olarak import edilmemiş: {path}");
            return sprite;
        }

        private static Tile GetOrCreateTile(string path, Sprite sprite, Tile.ColliderType colliderType)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            AssetDatabase.SaveAssetIfDirty(tile);
            return tile;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static void AddToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == scenePath))
                return;

            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
