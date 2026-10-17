using System;
using System.IO;
using System.Linq;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Tools > Shards > Create Sandbox Scene: elle çizilmiş küçük bir oda, oyuncu, düşmanlar,
    /// pixel-perfect takip kamerası ve basit arayüz içeren test sahnesini kurar.
    /// </summary>
    public static class SandboxSceneBuilder
    {
        public const string DefaultRoot = "Assets/_Project";

        private const string KenneyTiles = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/";
        /// <summary>Zindan setinin düz taş zemini ve dört yanı çizgili duvar üstü (tek başına taş blok).</summary>
        public const string FloorSpritePath = "Assets/_Project/Art/ThirdParty/DungeonTileset/Tiles/dt_01_00.png";
        public const string WallSpritePath = "Assets/_Project/Art/Generated/WallTop/wall_top_15.png";
        public const string WarriorFramesFolder = "Assets/_Project/Art/ThirdParty/TinySwords/Warrior/";
        /// <summary>Tiny Swords savaşçısı 192x192 karede (64 px = 1 birim); ayakları kare ortasından 41 piksel aşağıda.
        /// 12 piksel yukarı alınınca ayaklar çarpışma dairesinin altına oturur.</summary>
        public const float WarriorSpriteOffsetY = 12f / 64f;

        public static string WarriorFrame(string anim, int index) => $"{WarriorFramesFolder}warrior_{anim}_{index}.png";

        /// <summary>
        /// Karelerdeki çizimin kare ortasına göre hangi yöne yaslandığı (derece, 0 = sağ): görünen piksellerin
        /// ağırlık merkezinden. Kılıç izini fareye çevirirken çizimin kendi eğimi buradan düzeltilir.
        /// </summary>
        public static float ArtDirection(Sprite[] frames)
        {
            var sum = Vector2.zero;
            foreach (var frame in frames)
            {
                var path = AssetDatabase.GetAssetPath(frame);
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(path));
                var center = new Vector2(texture.width, texture.height) * 0.5f;
                var pixels = texture.GetPixels32();
                for (var i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i].a > 0)
                        sum += new Vector2(i % texture.width + 0.5f, i / texture.width + 0.5f) - center;
                }
                Object.DestroyImmediate(texture);
            }
            return sum.sqrMagnitude < 0.0001f ? 0f : Mathf.Atan2(sum.y, sum.x) * Mathf.Rad2Deg;
        }

        /// <summary>Bir animasyonun tüm kareleri (warrior_anim_0, _1 ... dosya bitene kadar).</summary>
        public static Sprite[] WarriorFrames(string anim)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var i = 0; ; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(WarriorFrame(anim, i));
                if (sprite == null)
                    break;
                frames.Add(sprite);
            }
            return frames.ToArray();
        }

        /// <summary>
        /// Koşarken saldırı kareleri: warrior_runattackN_A_R (A saldırı karesi, R koşu karesi) düz sırayla
        /// [A * koşu sayısı + R]. Aseprite katmanlarından üretildi: gölge/ayaklar koşudan, üst gövde saldırıdan.
        /// </summary>
        public static Sprite[] WarriorRunAttackFrames(int attack)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var a = 0; ; a++)
            {
                var row = WarriorFrames($"runattack{attack}_{a}");
                if (row.Length == 0)
                    break;
                frames.AddRange(row);
            }
            return frames.ToArray();
        }
        public const string SwordSpritePath = KenneyTiles + "tile_0104.png";
        public const string ShieldSpritePath = KenneyTiles + "tile_0102.png";
        public const string SkeletonSpritePath = KenneyTiles + "tile_0121.png";
        public const string GoblinSpritePath = KenneyTiles + "tile_0108.png";

        public const string SkeletonId = "Skeleton";
        public const string GoblinId = "Goblin";

        public const int RoomWidth = 24;
        public const int RoomHeight = 14;
        public const int PixelsPerUnit = 16;
        public const int ReferenceWidth = 320;
        public const int ReferenceHeight = 180;
        public const int PlayerMaxHealth = 100;

        public static readonly Vector3Int[] Pillars =
        {
            new Vector3Int(6, 4, 0), new Vector3Int(6, 9, 0),
            new Vector3Int(17, 4, 0), new Vector3Int(17, 9, 0),
        };

        public static readonly (string id, Vector3Int cell)[] EnemySpawns =
        {
            (SkeletonId, new Vector3Int(3, 3, 0)), (SkeletonId, new Vector3Int(20, 10, 0)),
            (GoblinId, new Vector3Int(20, 3, 0)), (GoblinId, new Vector3Int(3, 10, 0)),
        };

        public static string TilesFolder(string root) => root + "/Art/Tiles";
        public static string PrefabPath(string root) => root + "/Prefabs/Player.prefab";
        public static string EnemyPrefabPath(string root, string id) => $"{root}/Prefabs/Enemies/{id}.prefab";
        public static string EnemyDefinitionPath(string root, string id) => $"{root}/Data/Enemies/{id}.asset";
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

            EnsureFolder(TilesFolder(root));
            EnsureFolder(root + "/Prefabs/Enemies");
            EnsureFolder(root + "/Data/Enemies");
            EnsureFolder(root + "/Scenes");

            var floorTile = GetOrCreateTile(TilesFolder(root) + "/Floor.asset", LoadSprite(FloorSpritePath), Tile.ColliderType.None);
            var wallTile = GetOrCreateTile(TilesFolder(root) + "/Wall.asset", LoadSprite(WallSpritePath), Tile.ColliderType.Grid);
            var playerPrefab = CreatePlayerPrefab(PrefabPath(root));

            var created = CreateEnemyPrefabs(root);
            var enemyPrefabs = new[] { (SkeletonId, created[0]), (GoblinId, created[1]) };

            BuildRoom(floorTile, wallTile);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = CellCenter(new Vector3Int(RoomWidth / 2, RoomHeight / 2, 0));

            foreach (var (id, cell) in EnemySpawns)
            {
                var prefab = enemyPrefabs.First(e => e.Item1 == id).Item2;
                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                enemy.transform.position = CellCenter(cell);
            }

            BuildCamera(player.transform);
            LightingBuilder.BuildAmbient();
            LightingBuilder.AddTorch(player);
            LightingBuilder.BuildPostProcessing(MainCamera(), root);
            BuildUi(player.GetComponent<Health>());

            return scene;
        }

        /// <summary>
        /// İskelet ve Goblin tanımlarını (yoksa) ve prefab'larını oluşturur. Sıra = SpawnPlan'daki Variant.
        /// </summary>
        internal static GameObject[] CreateEnemyPrefabs(string root)
        {
            EnsureFolder(root + "/Prefabs/Enemies");
            EnsureFolder(root + "/Data/Enemies");

            var skeleton = GetOrCreateEnemyDefinition(EnemyDefinitionPath(root, SkeletonId), SkeletonId, d =>
            {
                d.displayName = "İskelet";
                d.sprite = LoadSprite(SkeletonSpritePath);
                d.maxHealth = 30;
                d.moveSpeed = 1.8f;
                d.attackDamage = 15;
                d.attackWindup = 0.5f;
                d.attackRecovery = 0.5f;
                d.attackCooldown = 1.2f;
            });
            var goblin = GetOrCreateEnemyDefinition(EnemyDefinitionPath(root, GoblinId), GoblinId, d =>
            {
                d.displayName = "Goblin Yağmacı";
                d.sprite = LoadSprite(GoblinSpritePath);
                d.maxHealth = 15;
                d.moveSpeed = 3.2f;
                d.attackDamage = 8;
                d.attackWindup = 0.3f;
                d.attackRecovery = 0.3f;
                d.attackCooldown = 0.8f;
                d.attackKnockback = 3f;
            });

            return new[]
            {
                CreateEnemyPrefab(EnemyPrefabPath(root, SkeletonId), skeleton),
                CreateEnemyPrefab(EnemyPrefabPath(root, GoblinId), goblin),
            };
        }

        public static Vector3 CellCenter(Vector3Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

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

            AddWallCollider(walls);
        }

        /// <summary>Duvar katmanına tek parça (birleştirilmiş) çarpışma ekler.</summary>
        internal static void AddWallCollider(Tilemap walls)
        {
            var wallBody = walls.gameObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
            var tilemapCollider = walls.gameObject.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            walls.gameObject.AddComponent<CompositeCollider2D>();
            LightingBuilder.AddWallShadows(walls.gameObject);
        }

        internal static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
            return go.GetComponent<Tilemap>();
        }

        private static GameObject CreateCharacterRoot(string name, float colliderRadius)
        {
            var root = new GameObject(name);

            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = colliderRadius;
            collider.offset = new Vector2(0f, -0.15f);

            root.AddComponent<Stagger>();
            return root;
        }

        private static SpriteRenderer AddSpriteChild(GameObject parent, string name, Sprite sprite, int sortingOrder)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        internal static GameObject CreatePlayerPrefab(string path)
        {
            var player = CreateCharacterRoot("Player", 0.3f);
            player.tag = "Player";

            // Sıra önemli: HitFlash ve DeathHandler ilk SpriteRenderer'ı (karakter) kullanır.
            // Kılıç ve kalkan savaşçının kendi çiziminde; ayrı kılıç/kalkan görseli yok.
            var body = AddSpriteChild(player, "Sprite", WarriorFrames("idle")[0], 5);
            body.transform.localPosition = new Vector3(0f, WarriorSpriteOffsetY, 0f);
            // Kılıç izi ayrı katmanda: fareye doğru döndürülür. Işıktan etkilenmez (parlak "ışık" izi, bloom'la parlar).
            var slash = AddSpriteChild(player, "Slash", null, 6);
            slash.transform.localPosition = body.transform.localPosition;
            slash.sharedMaterial = LightingBuilder.UnlitMaterial();

            player.AddComponent<Health>().Configure(PlayerMaxHealth, Faction.Player, 0.6f);
            var movement = player.AddComponent<PlayerMovement>();
            var combat = player.AddComponent<PlayerCombat>();
            var dodge = player.AddComponent<PlayerDodge>();
            var input = player.AddComponent<PlayerInputReader>();
            player.AddComponent<HitFlash>();
            player.AddComponent<PlayerUpgrades>();
            player.AddComponent<DeathHandler>().Configure(-1f, input, combat, movement, dodge);
            var animator = player.AddComponent<SpriteFrameAnimator>();
            animator.Configure(body, WarriorFrames("idle"), WarriorFrames("run"));
            animator.SetOverlay(slash);
            player.AddComponent<PlayerAnimationDriver>().Configure(WarriorFrames("attack1"), WarriorFrames("attack2"),
                WarriorFrames("guard"), WarriorFrames("slash1"), WarriorFrames("slash2"),
                ArtDirection(WarriorFrames("slash1")), ArtDirection(WarriorFrames("slash2")));
            player.GetComponent<PlayerAnimationDriver>().SetRunningAttacks(WarriorRunAttackFrames(1), WarriorRunAttackFrames(2));

            return SavePrefab(player, path);
        }

        private static GameObject CreateEnemyPrefab(string path, EnemyDefinition definition)
        {
            var enemy = CreateCharacterRoot(definition.id, definition.colliderRadius);
            AddSpriteChild(enemy, "Sprite", definition.sprite, 4);

            enemy.AddComponent<Health>().Configure(definition.maxHealth, Faction.Enemy, 0.15f);
            var controller = enemy.AddComponent<EnemyController>();
            controller.SetDefinition(definition);
            enemy.AddComponent<HitFlash>();
            enemy.AddComponent<DeathHandler>().Configure(0.4f, controller);

            return SavePrefab(enemy, path);
        }

        internal static GameObject SavePrefab(GameObject instance, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        internal static Camera MainCamera() => GameObject.FindWithTag("MainCamera").GetComponent<Camera>();

        internal static CinemachineCamera BuildCamera(Transform target)
        {
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(target.position.x, target.position.y, -10f);

            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = ReferenceHeight / 2f / PixelsPerUnit;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = LightingBuilder.VoidColor;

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
            return follow;
        }

        /// <param name="withGameOver">Dungeon sahnesi kendi run sonu ekranını kurar; orada false.</param>
        internal static GameObject BuildUi(Health playerHealth, bool withGameOver = true)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth * 2, ReferenceHeight * 2);

            var pixelFont = HudBuilder.PixelFont();
            HudBuilder.BuildHealthBar(canvasGo, playerHealth, pixelFont);
            HudBuilder.BuildSkillBar(canvasGo, playerHealth.GetComponent<PlayerCombat>(), playerHealth.GetComponent<PlayerDodge>(), pixelFont);

            if (!withGameOver)
                return canvasGo;

            var panel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            Stretch(panel.GetComponent<RectTransform>());

            var message = CreateText(panel.transform, "Message", font, 28, TextAnchor.MiddleCenter);
            message.text = "Öldün\n<size=16>R ile yeniden başla</size>";
            Stretch(message.rectTransform);

            canvasGo.AddComponent<GameOverScreen>().Bind(playerHealth, panel);
            return canvasGo;
        }

        internal static Text CreateText(Transform parent, string name, Font font, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.supportRichText = true;
            return text;
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new FileNotFoundException($"Sprite bulunamadı veya Sprite olarak import edilmemiş: {path}");
            return sprite;
        }

        internal static Tile GetOrCreateTile(string path, Sprite sprite, Tile.ColliderType colliderType)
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

        /// <summary>
        /// Varsa mevcut tanımı kullanır (Inspector'da yapılan ayarlar korunur), yoksa varsayılanlarla oluşturur.
        /// </summary>
        private static EnemyDefinition GetOrCreateEnemyDefinition(string path, string id, Action<EnemyDefinition> setDefaults)
        {
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (definition != null)
                return definition;

            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            definition.id = id;
            setDefaults(definition);
            definition.Validate();
            AssetDatabase.CreateAsset(definition, path);
            AssetDatabase.SaveAssetIfDirty(definition);
            return definition;
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        internal static void AddToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == scenePath))
                return;

            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
