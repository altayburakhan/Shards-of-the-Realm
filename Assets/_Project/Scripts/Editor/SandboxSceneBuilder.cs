using System;
using System.IO;
using System.Linq;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Appearance;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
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

        /// <summary>
        /// Sandbox'ta da ganimet levhası (crafting malzemeleri düşünce "+ Kemik Tozu"; SHA-95). Yoksa ekler: kurulu sahneye
        /// sahneyi baştan kurmadan da çağrılabilir.
        /// </summary>
        public static LootToast EnsureLootToast(GameObject canvas)
        {
            var existing = canvas.GetComponent<LootToast>();
            if (existing != null)
                return existing;
            return HudBuilder.BuildLootToast(canvas, null, HudBuilder.PixelFont(), LoadSprite(DungeonSceneBuilder.ScrollSpritePath));
        }

        private const string KenneyTiles = "Assets/_Project/Art/ThirdParty/KenneyTinyDungeon/Tiles/";
        /// <summary>Zindan setinin düz taş zemini ve dört yanı çizgili duvar üstü (tek başına taş blok).</summary>
        public const string FloorSpritePath = "Assets/_Project/Art/ThirdParty/DungeonTileset/Tiles/dt_01_00.png";
        public const string WallSpritePath = "Assets/_Project/Art/Generated/WallTop/wall_top_15.png";
        /// <summary>
        /// Parçalı karakterin çıplak gövdesi (PixelLab, 52 px = 1 birim): kel kafa, boş eller, 8 yön x 4 kare
        /// (bekleme, koşu, saldırı kolu, kalkan kolu). Saç, silah ve kalkan ayrı parça olarak takılır.
        /// Ayaklar kare ortasından ~28 piksel aşağıda, çarpışma dairesinin altına denk gelir: kaydırma gerekmez.
        /// </summary>
        public const string BodyFramesFolder = "Assets/_Project/Art/Characters/Body/";
        public const float CharacterSpriteOffsetY = 0f;
        /// <summary>Sağlam Kalkan son tier'ında etrafta dönen altın kalkan (PixelLab).</summary>
        public const string GuardShieldSpritePath = "Assets/_Project/Art/Characters/Effects/guard_shield.png";

        /// <summary>Kare dosyası: body_{animasyon}_{yön}_{sıra}.png (yön: Facing8.Names).</summary>
        public static string BodyFrame(string anim, int direction, int index) =>
            $"{BodyFramesFolder}body_{anim}_{Facing8.Names[direction]}_{index}.png";

        /// <summary>
        /// Koşarken saldırı kareleri: body_runattack_{yön}_{saldırı}_{koşu}.png; yön sırasıyla, her yönde
        /// [saldırı * koşu sayısı + koşu]. Kemer üstü saldırıdan, bacaklar koşudan birleştirildi.
        /// </summary>
        public static Sprite[] BodyRunAttackFrames() => BodyMovingFrames("runattack");

        /// <summary>Koşarken kalkan kareleri: body_runblock_{yön}_{kalkan}_{koşu}.png (sıra koşarken saldırıyla aynı).</summary>
        public static Sprite[] BodyRunBlockFrames() => BodyMovingFrames("runblock");

        private static Sprite[] BodyMovingFrames(string name)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var direction = 0; direction < Facing8.Count; direction++)
            {
                for (var a = 0; ; a++)
                {
                    var row = new System.Collections.Generic.List<Sprite>();
                    for (var r = 0; ; r++)
                    {
                        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                            $"{BodyFramesFolder}body_{name}_{Facing8.Names[direction]}_{a}_{r}.png");
                        if (sprite == null)
                            break;
                        row.Add(sprite);
                    }
                    if (row.Count == 0)
                        break;
                    frames.AddRange(row);
                }
            }
            return frames.ToArray();
        }

        /// <summary>Bir animasyonun 8 yönlük kareleri, Facing8 sırasıyla art arda (yön başına dosya bitene kadar).</summary>
        public static Sprite[] BodyFrames(string anim)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var direction = 0; direction < Facing8.Count; direction++)
            {
                for (var i = 0; ; i++)
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BodyFrame(anim, direction, i));
                    if (sprite == null)
                        break;
                    frames.Add(sprite);
                }
            }
            return frames.ToArray();
        }
        public const string SwordSpritePath = KenneyTiles + "tile_0104.png";
        public const string ShieldSpritePath = KenneyTiles + "tile_0102.png";
        public const string SkeletonId = "Skeleton";
        public const string GoblinId = "Goblin";
        public const string GoblinArcherId = "GoblinArcher";
        public const string BatId = "Bat";
        public const string SkeletonArcherId = "SkeletonArcher";
        public const string GiantSkeletonId = "GiantSkeleton";
        /// <summary>Kalkanlı asker: önden gelen vuruşları kalkanla karşılar (EnemyShield).</summary>
        public const string ShieldSoldierId = "ShieldSoldier";

        /// <summary>Nekromant: uzak durur, iskelet diriltir (EnemyNecromancer).</summary>
        public const string NecromancerId = "Necromancer";

        /// <summary>Balçık: 8 yönlü zıplama ve saldırı kareleri (PixelLab); ölünce iki küçük balçığa bölünür (EnemySlime).</summary>
        public const string SlimeId = "Slime";
        public const string SlimeSmallId = "SlimeSmall";
        public const float SlimeSmallScale = 0.6f;
        /// <summary>Yönlü karesi olmayan, tek çizimli türler (8 yönlü animasyon beklenmez).</summary>

        /// <summary>Mimik: rastgele çıkan türlerden değil, mimik sandıktan canlanır (MimicChest).</summary>
        public const string MimicId = "Mimic";

        /// <summary>
        /// Mimik düşmanı: sandık çizimi (kapalı / açık kapak, MimicJaw), yönlü karesi yok. Dayanıklı ve ısırığı sert;
        /// rastgele düşman listesinde yok (firstRoom 99), yalnızca mimik sandıktan canlanır.
        /// </summary>
        public static GameObject CreateMimicPrefab(string root)
        {
            EnsureFolder(root + "/Prefabs/Enemies");
            EnsureFolder(root + "/Data/Enemies");
            var closed = LoadSprite(DungeonSceneBuilder.ChestSpritePath);
            var definition = GetOrCreateEnemyDefinition(EnemyDefinitionPath(root, MimicId), MimicId, d =>
            {
                d.displayName = "Mimik";
                d.firstRoom = 99;
                d.maxHealth = 55;
                d.colliderRadius = 0.35f;
                d.moveSpeed = 2.8f;
                d.aggroRange = 10f;
                d.attackRange = 0.9f;
                d.attackDamage = 18;
                d.attackWindup = 0.45f;
                d.attackRecovery = 0.4f;
                d.attackCooldown = 1f;
                d.attackKnockback = 6f;
            });
            definition.sprite = closed;
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssetIfDirty(definition);

            var enemy = CreateCharacterRoot(MimicId, definition.colliderRadius);
            var body = AddSpriteChild(enemy, "Sprite", closed, 4);
            enemy.AddComponent<Health>().Configure(definition.maxHealth, Faction.Enemy, 0.15f);
            var controller = enemy.AddComponent<EnemyController>();
            controller.SetDefinition(definition);
            enemy.AddComponent<MimicJaw>().Configure(body, closed, LoadSprite(DungeonSceneBuilder.MimicOpenSpritePath));
            enemy.AddComponent<HitFlash>();
            enemy.AddComponent<DeathHandler>().Configure(0.4f, controller);
            return SavePrefab(enemy, EnemyPrefabPath(root, MimicId));
        }

        /// <summary>Bombacı goblin: kendi çizimi (goblinin PixelLab "Bomber" durumu, elinde bomba); yaklaşınca fitili yanar
        /// ve patlar (EnemyBomb).</summary>
        public const string GoblinBomberId = "GoblinBomber";

        /// <summary>Ölümsüz düşmanlar (Kutsal takımı): iskeletler.</summary>
        public static readonly string[] UndeadIds = { SkeletonId, SkeletonArcherId, GiantSkeletonId };

        /// <summary>Düşmanların türleri (Dusman_Listesi.txt "Tür"); her kurulumda yenilenir.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, EnemyTags> EnemyTagsOf =
            new System.Collections.Generic.Dictionary<string, EnemyTags>
            {
                [GoblinId] = EnemyTags.Living | EnemyTags.Goblin,
                [SkeletonId] = EnemyTags.Undead,
                [GoblinArcherId] = EnemyTags.Living | EnemyTags.Goblin | EnemyTags.Ranged,
                [BatId] = EnemyTags.Living | EnemyTags.Animal | EnemyTags.Flying,
                [SkeletonArcherId] = EnemyTags.Undead | EnemyTags.Ranged,
                [GiantSkeletonId] = EnemyTags.Undead,
                [GoblinBomberId] = EnemyTags.Living | EnemyTags.Goblin,
                [ShieldSoldierId] = EnemyTags.Living,
                [NecromancerId] = EnemyTags.Living | EnemyTags.Ranged,
                [SlimeId] = EnemyTags.Living,
            };

        /// <summary>
        /// Düşman kareleri (PixelLab, 52 px = 1 birim, 88x88 tuval, oyuncu gibi ayaklar kare ortasının ~29 px altında):
        /// {klasör}/{önek}_{animasyon}_{yön}_{sıra}.png; idle yön başına 1 kare, run ve attack 4 kare. Doğu yönleri batının
        /// aynası (Tools/enemy_art/export_enemy.py).
        /// </summary>
        public const string EnemyFramesFolder = "Assets/_Project/Art/Characters/Enemies/";
        public const string ArrowSpritePath = EnemyFramesFolder + "arrow.png";
        /// <summary>Düşman koşu karelerinin hızı (kare/sn); kendi yürüme hızında tam bu hızla oynar.</summary>
        public const float EnemyRunFps = 8f;

        /// <summary>Düşman türleri, SpawnPlan'daki Variant sırasıyla: (id, kare klasörü, dosya öneki).</summary>
        public static readonly (string id, string folder, string prefix)[] EnemyTypes =
        {
            (SkeletonId, "Skeleton", "skeleton"),
            (GoblinId, "Goblin", "goblin"),
            (GoblinArcherId, "GoblinArcher", "goblin_archer"),
            (BatId, "Bat", "bat"),
            (SkeletonArcherId, "SkeletonArcher", "skeleton_archer"),
            (GiantSkeletonId, "GiantSkeleton", "giant_skeleton"),
            (GoblinBomberId, "GoblinBomber", "goblin_bomber"),
            (ShieldSoldierId, "ShieldSoldier", "shield_soldier"),
            (NecromancerId, "Necromancer", "necromancer"),
            (SlimeId, "Slime", "slime"),
        };

        /// <summary>Bir düşman animasyonunun 8 yönlük kareleri, Facing8 sırasıyla (yön başına dosya bitene kadar).</summary>
        public static Sprite[] EnemyFrames(string folder, string prefix, string anim)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var direction = 0; direction < Facing8.Count; direction++)
            {
                for (var i = 0; ; i++)
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                        $"{EnemyFramesFolder}{folder}/{prefix}_{anim}_{Facing8.Names[direction]}_{i}.png");
                    if (sprite == null)
                        break;
                    frames.Add(sprite);
                }
            }
            return frames.ToArray();
        }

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
            // Düşmanlar önce: oyuncunun yoldaş iskeletleri düşman iskeletinden türetilir.
            var created = CreateEnemyPrefabs(root);
            var playerPrefab = CreatePlayerPrefab(PrefabPath(root));
            var enemyPrefabs = EnemyTypes.Select((type, i) => (type.id, created[i])).ToArray();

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
            // Oyun imleci: altın ok (nişan için ucu net).
            CursorBuilder.AddGameCursor();
            AudioBuilder.AddPlayer();
            AudioBuilder.AddDungeonMusic(null, player.GetComponent<Health>());
            LightingBuilder.BuildAmbient();
            LightingBuilder.AddTorch(player);
            LightingBuilder.BuildPostProcessing(MainCamera(), root);
            var ui = BuildUi(player.GetComponent<Health>());
            DungeonSceneBuilder.BuildDamageNumbers(root);
            DungeonSceneBuilder.BuildGameMenu(ui, player, GameObject.Find("Floor").GetComponent<Tilemap>(),
                GameObject.Find("Walls").GetComponent<Tilemap>(), null, DungeonSceneBuilder.GameMenuBarOffset,
                pickupPrefab: AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.EquipmentPickupPrefabPath(root)));
            // HUD simgelerinin açıklaması fareyle açılır: fare olayları için (yeni Input System uyumlu).
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            BuildCheatPanel(root, player, created);

            return scene;
        }

        /// <summary>
        /// Hile paneli (F1): bütün yükseltmeler (genel önce, sonra alt sınıflar), bütün kılıç ve kalkanlar,
        /// düşmanlar (bosslar varsa onlar da) ve tuzak. Tuzak ve bosslar Dungeon sahnesi kurulurken oluşur; yoksa panelde çıkmaz.
        /// </summary>
        public static SandboxCheatPanel BuildCheatPanel(string root, GameObject player, GameObject[] enemies)
        {
            CrystalShardsBuilder.Apply();
            MageUpgradesBuilder.Apply();
            var upgrades = AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { DungeonSceneBuilder.UpgradeFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(u => u != null)
                .OrderBy(u => string.IsNullOrEmpty(u.subclass) ? "" : u.subclass)
                .ThenBy(u => u.displayName)
                .ToArray();
            // Başlangıç takımı ve düşebilen bütün parçalar (yeni eşya eklenince kendiliğinden burada da görünür).
            var (startWeapon, startShield) = EquipmentBuilder.StartingSet();
            var equipment = new[] { startWeapon, startShield, EquipmentBuilder.StartingStaff(), EquipmentBuilder.StartingFocus() }
                .Concat(EquipmentBuilder.LootSets())
                .Concat(EquipmentBuilder.MageGear())
                .Concat(EquipmentBuilder.Armors())
                .Concat(EquipmentBuilder.Wears())
                .Where(e => e != null)
                .ToArray();
            var bosses = new[] { DungeonSceneBuilder.CursedKnightPrefabPath(root), DungeonSceneBuilder.MinotaurPrefabPath(root), DungeonSceneBuilder.BossPrefabPath(root),
                    TempleBossesBuilder.PrefabPath(root, TempleBossesBuilder.StoneWardenId),
                    TempleBossesBuilder.PrefabPath(root, TempleBossesBuilder.SerpentMotherId),
                    TempleBossesBuilder.PrefabPath(root, TempleBossesBuilder.RootKingId) }
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(b => b != null);
            // Bölge düşmanları da (Yosunlu Tapınak, SHA-274): kuruluysa.
            var regionEnemies = TempleEnemiesBuilder.Types
                .Select(t => AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath(root, t.id)))
                .Where(p => p != null);
            var enemyPrefabs = enemies.Concat(regionEnemies).Concat(bosses).ToArray();
            var trap = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.TrapPrefabPath(root));

            var panel = new GameObject("CheatPanel").AddComponent<SandboxCheatPanel>();
            panel.Configure(player.GetComponent<PlayerUpgrades>(), upgrades, equipment, enemyPrefabs, trap);
            // Kırılabilir eşyalar ve mimik sandık (dokununca canlanır).
            panel.SetProps(new[] { "barrel_a", "barrel_b", "pot", "jug" }
                .Select(name => AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.BreakablePrefabPath(root, name)))
                .Append(DungeonSceneBuilder.CreateMimicChestPrefab(root))
                .Append(DungeonSceneBuilder.CreateCursedChestPrefab(root))
                .Where(p => p != null)
                .ToArray());
            panel.SetScrolls(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ScrollPickupPrefabPath(root)),
                DungeonSceneBuilder.LoadAllScrolls().ToArray());
            return panel;
        }

        /// <summary>
        /// Düşman tanımlarını (yoksa varsayılanlarla; varsa Inspector ayarları korunur) ve prefab'larını oluşturur.
        /// Sıra = EnemyTypes = SpawnPlan'daki Variant: İskelet, Goblin, Okçu Goblin, Yarasa.
        /// </summary>
        public const string EnemyBalancePath = "Assets/_Project/Resources/" + Core.EnemyBalance.ResourcePath + ".asset";

        /// <summary>
        /// Düşmanların ortak dengesi (elitler, bölümle can artışı): Resources'ta yoksa varsayılanlarla kurulur, varsa
        /// dokunulmaz (Unity'den düzenlenir).
        /// </summary>
        public static Core.EnemyBalance EnsureEnemyBalance()
        {
            var balance = AssetDatabase.LoadAssetAtPath<Core.EnemyBalance>(EnemyBalancePath);
            if (balance != null)
                return balance;
            EnsureFolder("Assets/_Project/Resources");
            balance = ScriptableObject.CreateInstance<Core.EnemyBalance>();
            AssetDatabase.CreateAsset(balance, EnemyBalancePath);
            AssetDatabase.SaveAssetIfDirty(balance);
            Core.EnemyBalance.Override(null);
            return balance;
        }

        internal static GameObject[] CreateEnemyPrefabs(string root)
        {
            EnsureEnemyBalance();
            EnsureFolder(root + "/Prefabs/Enemies");
            EnsureFolder(root + "/Data/Enemies");

            var arrow = CreateArrowPrefab(ArrowPrefabPath(root));
            var defaults = new System.Collections.Generic.Dictionary<string, Action<EnemyDefinition>>
            {
                [SkeletonId] = d =>
                {
                    d.displayName = "İskelet";
                    d.firstRoom = 2;
                    d.maxHealth = 55;
                    d.moveSpeed = 1.8f;
                    d.attackDamage = 15;
                    d.attackWindup = 0.4f;
                    d.attackRecovery = 0.2f;
                    d.attackCooldown = 1f;
                    d.attackRange = 1f;
                },
                [GoblinId] = d =>
                {
                    d.displayName = "Goblin Yağmacı";
                    d.firstRoom = 1;
                    d.maxHealth = 35;
                    d.moveSpeed = 3.2f;
                    d.attackDamage = 8;
                    d.attackWindup = 0.2f;
                    d.attackRecovery = 0.3f;
                    d.attackCooldown = 0.6f;
                    d.attackKnockback = 3f;
                    d.attackRange = 1f;
                },
                // Bombacı goblin: hızlı ve kırılgan; 1 birime gelince 0.9 sn fitil, sonra 1.6 birimlik patlama.
                [GoblinBomberId] = d =>
                {
                    d.displayName = "Bombacı Goblin";
                    d.firstRoom = 5;
                    d.maxHealth = 12;
                    d.moveSpeed = 3.6f;
                    d.aggroRange = 7f;
                    d.attackRange = 1f;
                    d.attackDamage = 25;
                    d.attackWindup = 0.9f;
                    d.attackRecovery = 0.3f;
                    d.attackCooldown = 1f;
                    d.attackKnockback = 8f;
                    d.hurtSound = Core.Audio.SfxId.GoblinHurt;
                    d.deathSound = Core.Audio.SfxId.GoblinDeath;
                },
                // Balçık: yavaş zıplar, ısırığı hafif asit zehri bırakır; ölünce iki küçük balçığa bölünür.
                [SlimeId] = d =>
                {
                    d.displayName = "Balçık";
                    d.firstRoom = 3;
                    d.maxHealth = 45;
                    d.colliderRadius = 0.32f;
                    d.moveSpeed = 2f;
                    d.aggroRange = 6f;
                    d.attackRange = 0.8f;
                    d.attackDamage = 10;
                    d.attackWindup = 0.45f;
                    d.attackRecovery = 0.4f;
                    d.attackCooldown = 1.1f;
                    d.attackKnockback = 3f;
                    d.poisonSeconds = 2f;
                    d.poisonDamage = 1;
                    d.poisonTickSeconds = 0.5f;
                },
                // Nekromant: kırılgan, 6 birimden oyuncuyu görünce 1 sn büyü ve 2 iskelet diriltir (7 sn'de bir), uzak durur.
                [NecromancerId] = d =>
                {
                    d.displayName = "Nekromant";
                    d.firstRoom = 10;
                    d.maxHealth = 30;
                    d.moveSpeed = 2.2f;
                    d.aggroRange = 9f;
                    d.attackRange = 6f;
                    d.attackDamage = 0;
                    d.attackWindup = 1f;
                    d.attackRecovery = 0.6f;
                    d.attackCooldown = 7f;
                    d.attackKnockback = 0f;
                    d.ranged = true;
                },
                // Kalkanlı asker: yavaş ve dayanıklı; mızrakla dürter, sonra kalkanı kısa bir an açık kalır.
                [ShieldSoldierId] = d =>
                {
                    d.displayName = "Kalkanlı Asker";
                    d.firstRoom = 7;
                    d.maxHealth = 40;
                    d.moveSpeed = 1.6f;
                    d.aggroRange = 7f;
                    d.attackRange = 1.3f;
                    d.attackDamage = 14;
                    d.attackWindup = 0.55f;
                    d.attackRecovery = 0.8f;
                    d.attackCooldown = 1.4f;
                    d.attackKnockback = 5f;
                },
                [GoblinArcherId] = d =>
                {
                    d.displayName = "Okçu Goblin";
                    d.firstRoom = 9;
                    d.maxHealth = 25;
                    d.moveSpeed = 2f;
                    d.aggroRange = 8f;
                    d.attackRange = 8f;
                    d.attackDamage = 8;
                    d.attackWindup = 0.6f;
                    d.attackRecovery = 0.4f;
                    d.attackCooldown = 1.6f;
                    d.attackKnockback = 2f;
                    d.ranged = true;
                    d.projectileSpeed = 8f;
                },
                [BatId] = d =>
                {
                    d.displayName = "Yarasa";
                    d.firstRoom = 12;
                    d.maxHealth = 10;
                    d.colliderRadius = 0.22f;
                    d.moveSpeed = 4f;
                    d.aggroRange = 7f;
                    d.attackRange = 1f;
                    d.attackDamage = 6;
                    d.attackWindup = 0.25f;
                    d.attackRecovery = 0.35f;
                    d.attackCooldown = 0.9f;
                    d.attackKnockback = 2f;
                    d.flying = true;
                    d.poisonSeconds = 3f;
                    d.poisonDamage = 2;
                    d.poisonTickSeconds = 0.5f;
                },
                // İskeletin okçu hali (Kemik Kılıcı'nın okçu yoldaşı da bu).
                [SkeletonArcherId] = d =>
                {
                    d.displayName = "Okçu İskelet";
                    d.firstRoom = 14;
                    d.maxHealth = 40;
                    d.moveSpeed = 1.5f;
                    d.aggroRange = 8f;
                    d.attackRange = 5f;
                    d.attackDamage = 12;
                    d.attackWindup = 0.6f;
                    d.attackRecovery = 0.4f;
                    d.attackCooldown = 1.6f;
                    d.attackKnockback = 2f;
                    d.ranged = true;
                    d.projectileSpeed = 10f;
                },
                // Dev iskelet: 17. bölümden (16 bölümlük run'da henüz çıkmaz); Kemik Kılıcı'nın yoldaşı ve Sandbox'ta.
                [GiantSkeletonId] = d =>
                {
                    d.displayName = "Dev İskelet";
                    d.firstRoom = 17;
                    d.maxHealth = 160;
                    d.colliderRadius = 0.5f;
                    d.moveSpeed = 1.5f;
                    d.aggroRange = 8f;
                    d.attackRange = 1.4f;
                    d.attackDamage = 30;
                    d.attackWindup = 0.6f;
                    d.attackRecovery = 0.6f;
                    d.attackCooldown = 2f;
                    d.attackKnockback = 3f;
                },
            };

            var prefabs = new GameObject[EnemyTypes.Length];
            for (var i = 0; i < EnemyTypes.Length; i++)
            {
                var (id, folder, prefix) = EnemyTypes[i];
                // Sayısal ayarlar, tür etiketleri ve renk yalnızca asset ilk kurulurken yazılır: sonra Unity'den düzenlenir.
                var definition = GetOrCreateEnemyDefinition(EnemyDefinitionPath(root, id), id, d =>
                {
                    defaults[id](d);
                    d.tags = EnemyTagsOf[id];
                    d.tint = Color.white;
                });
                definition.undead = UndeadIds.Contains(id);
                // Görsel ve ok her kurulumda yenilenir (sayısal ayarlar Inspector'da kalır).
                var idle = EnemyFrames(folder, prefix, "idle");
                definition.sprite = idle.Length > 0 ? Facing8.Slice(idle, Facing8.South)[0] : null;
                if (definition.ranged)
                    definition.projectile = arrow;
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssetIfDirty(definition);
                prefabs[i] = CreateEnemyPrefab(EnemyPrefabPath(root, id), definition, idle,
                    EnemyFrames(folder, prefix, "run"), EnemyFrames(folder, prefix, "attack"));
                if (id == GoblinBomberId)
                    AddBomb(prefabs[i]);
                else if (id == ShieldSoldierId)
                    AddComponentToPrefab<EnemyShield>(prefabs[i]);
                else if (id == SlimeId)
                    AddSlime(prefabs[i], CreateSlimeSmallPrefab(root), 1f);
                else if (id == NecromancerId)
                    AddNecromancer(prefabs[i], prefabs[Array.FindIndex(EnemyTypes, t => t.id == SkeletonId)]);
            }
            return prefabs;
        }

        /// <summary>Küçük balçık: büyüğün bölünmesinden çıkar (rastgele çıkmaz); hızlı, kırılgan, bölünmez, 0.6 boyunda.</summary>
        private static GameObject CreateSlimeSmallPrefab(string root)
        {
            var definition = GetOrCreateEnemyDefinition(EnemyDefinitionPath(root, SlimeSmallId), SlimeSmallId, d =>
            {
                d.displayName = "Küçük Balçık";
                d.firstRoom = 99;
                d.maxHealth = 8;
                d.colliderRadius = 0.2f;
                d.moveSpeed = 3f;
                d.aggroRange = 8f;
                d.attackRange = 0.6f;
                d.attackDamage = 5;
                d.attackWindup = 0.35f;
                d.attackRecovery = 0.3f;
                d.attackCooldown = 0.9f;
                d.attackKnockback = 2f;
            });
            definition.tags = EnemyTags.Living;
            // Büyük balçığın kareleri, küçük boyda.
            var idle = EnemyFrames("Slime", "slime", "idle");
            definition.sprite = Facing8.Slice(idle, Facing8.South)[0];
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssetIfDirty(definition);
            var prefab = CreateEnemyPrefab(EnemyPrefabPath(root, SlimeSmallId), definition, idle,
                EnemyFrames("Slime", "slime", "run"), EnemyFrames("Slime", "slime", "attack"));
            AddSlime(prefab, null, SlimeSmallScale);
            return prefab;
        }

        /// <summary>Balçığın zıplaması ve bölünmesi (split boşsa bölünmez); gövde bodyScale boyunda.</summary>
        private static void AddSlime(GameObject prefab, GameObject split, float bodyScale)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var body = root.GetComponentInChildren<SpriteRenderer>();
            body.transform.localScale = Vector3.one * bodyScale;
            if (!root.TryGetComponent(out EnemySlime slime))
                slime = root.AddComponent<EnemySlime>();
            slime.Configure(split, body);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Nekromantın dirilttiği: iskelet prefab'ı; diriliş efekti Kemik takımının iskelet çağırması.</summary>
        private static void AddNecromancer(GameObject prefab, GameObject skeleton)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            if (!root.TryGetComponent(out EnemyNecromancer necromancer))
                necromancer = root.AddComponent<EnemyNecromancer>();
            necromancer.Configure(skeleton, EffectFrames("SkeletonSummon", "summon"), LightingBuilder.UnlitMaterial());
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void AddComponentToPrefab<T>(GameObject prefab) where T : Component
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<T>() == null)
                root.AddComponent<T>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Bombacının patlaması: Anka takımının alev patlaması kareleri, ışıktan etkilenmeyen malzeme.</summary>
        private static void AddBomb(GameObject prefab)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            if (!root.TryGetComponent(out EnemyBomb bomb))
                bomb = root.AddComponent<EnemyBomb>();
            bomb.Configure(EffectFrames("PhoenixBlast", "phoenixblast"), LightingBuilder.UnlitMaterial());
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        public static string ArrowPrefabPath(string root) => $"{root}/Prefabs/Enemies/Arrow.prefab";

        /// <summary>
        /// Kemik Kılıcı'nın yoldaşları: iskelet, okçu iskelet ve dev iskeletin düşman prefab'ları (can ve hasar çağrılırken
        /// oyuncunun hasarından). Düşman prefab'ları henüz yoksa yoldaş olmaz.
        /// </summary>
        private static void ConfigureCompanions(EquipmentEffects effects, string root)
        {
            GameObject Load(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath(root, id));
            effects.SetBoneCompanions(Load(SkeletonId), Load(SkeletonArcherId), Load(GiantSkeletonId),
                EffectFrames("SkeletonSummon", "summon"));
        }

        /// <summary>Okçu goblinin oku: tetikleyici küçük daire, kinematik gövde, uçuş yönüne dönen görsel.</summary>
        internal static GameObject CreateArrowPrefab(string path)
        {
            var arrow = new GameObject("Arrow");
            var body = arrow.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = arrow.AddComponent<CircleCollider2D>();
            collider.radius = 0.08f;
            collider.isTrigger = true;
            AddSpriteChild(arrow, "Sprite", LoadSprite(ArrowSpritePath), 6);
            arrow.AddComponent<Projectile>();
            return SavePrefab(arrow, path);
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

        internal static SpriteRenderer AddSpriteChild(GameObject parent, string name, Sprite sprite, int sortingOrder)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>
        /// Silah ve kalkan katmanları: her karede gövdenin soketine (el konumu, açı, önde/arkada) oturtulur.
        /// Oyuncu tahta kılıç ve tahta kalkanla başlar; PlayerEquipment ile başka parçalar takılabilir.
        /// </summary>
        private static EquipmentRig AddEquipment(GameObject player, SpriteRenderer body)
        {
            var (startWeapon, startShield) = EquipmentBuilder.StartingSet();
            EquipmentBuilder.LootSets();
            EquipmentBuilder.WarriorArmor();
            EquipmentBuilder.MageRobe();

            var weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(player.transform, false);
            var weapon = AddSpriteChild(weaponPivot.gameObject, "Weapon", startWeapon.weaponSprite, body.sortingOrder + 1);

            var shieldPivot = new GameObject("ShieldPivot").transform;
            shieldPivot.SetParent(player.transform, false);
            var shield = AddSpriteChild(shieldPivot.gameObject, "Shield", startShield.shieldViews[0], body.sortingOrder + 1);

            var rig = player.AddComponent<EquipmentRig>();
            rig.Configure(body, CharacterSocketsBuilder.GetOrCreate(), weaponPivot, weapon,
                EquipmentDefinition.GripOffset(startWeapon.weaponSprite, startWeapon.gripPixel),
                shieldPivot, shield, startShield.shieldViews);
            rig.Apply();
            // Inspector'dan kılıç/kalkan ince ayarı (asset'te durur, oyuncu yeniden kurulunca silinmez).
            player.AddComponent<EquipmentTuning>().Configure(EquipmentTuningEditor.GetOrCreateAsset());
            var playerEquipment = player.AddComponent<PlayerEquipment>();
            // Yerden alınan parçalar çantaya girer; menüde sürükle-bırakla takılır.
            player.AddComponent<EquipmentBag>();
            // Can iksirleri (Q).
            player.AddComponent<PotionBelt>();
            // Lanetli sandığın laneti (CursedChest).
            player.AddComponent<PlayerCurse>();
            playerEquipment.Configure(startWeapon, startShield);
            playerEquipment.SetTierGlowMaterial(LightingBuilder.SilhouetteMaterial());
            // Tier efekti TierAura malzemesini Resources'tan yükler.
            LightingBuilder.TierAuraMaterial();
            LightingBuilder.TierEffects();
            // Eşyaların tier ve takım etkileri (ör. Demir takımın hasar azaltması).
            var effects = player.AddComponent<EquipmentEffects>();
            effects.SetIceWaveFrames(EffectFrames("IceWave", "icewave"));
            effects.SetVineFrames(EffectFrames("VineLash", "vinelash"), EffectFrames("RootVines", "rootvines"));
            effects.SetMagmaFrames(EffectFrames("MagmaSpray", "magmaspray"), EffectFrames("FireAura", "fireaura_behind"),
                EffectFrames("FireAura", "fireaura_front"));
            effects.SetVoidFrames(EffectFrames("VoidRift", "voidrift"), EffectFrames("VoidStep", "voidstep"));
            effects.SetElfFrames(EffectFrames("ElfDash", "elfdash"));
            effects.SetStormFrames(EffectFrames("Lightning", "chain"), EffectFrames("Lightning", "strike"),
                EffectFrames("Lightning", "surge"));
            effects.SetBloodFrames(EffectFrames("BloodWave", "bloodwave"));
            effects.SetStarFrames(EffectFrames("Star", "burst"), EffectFrames("Star", "fall"));
            effects.SetBrassFrames(EffectFrames("SoundWave", "soundwave"));
            effects.SetSeaFrames(EffectFrames("WaterJet", "waterjet"), EffectFrames("WaterRegen", "waterregen"));
            effects.SetEmberFrames(EffectFrames("EmberBurst", "emberburst"));
            effects.SetGhostFrames(EffectFrames("GhostPuff", "ghostpuff"));
            effects.SetThornFrames(EffectFrames("ThornSpikes", "thornspikes"));
            effects.SetArcaneFrames(EffectFrames("ArcaneWave", "arcanewave"), EffectFrames("ArcaneEcho", "arcaneecho"));
            effects.SetAmethystFrames(EffectFrames("PowerOrb", "powerorb"));
            effects.SetPhoenixFrames(EffectFrames("PhoenixBolt", "phoenixbolt"), EffectFrames("PhoenixBlast", "phoenixblast"),
                EffectFrames("PhoenixRebirth", "phoenixrebirth"), EffectFrames("AshReflect", "ashreflect"));
            effects.SetKnightFrames(EffectFrames("KnightCharge", "knightcharge"));
            effects.SetDwarvenFrames(EffectFrames("DwarfSlam", "dwarfslam"), EffectFrames("ShieldSlam", "shieldslam"));
            return rig;
        }

        /// <summary>
        /// Karakter yaratmada seçilen görünüm: gövde ten/göz rengine boyanır, saç gövdenin bir üstündeki katmanda her karenin
        /// saç yerine (HairAnchors) oturur.
        /// </summary>
        private static void AddLook(GameObject player, SpriteRenderer body)
        {
            HairAnchorsBuilder.EnsureReadable(CharacterCreationSceneBuilder.BodyFolder);
            HairAnchorsBuilder.EnsureReadable(CharacterCreationSceneBuilder.HairFolder);
            var hair = AddSpriteChild(player, "Hair", null, body.sortingOrder + 1);
            CharacterCreationSceneBuilder.LoadHair(out var styles, out var sprites);
            var look = player.AddComponent<CharacterLook>();
            look.Configure(body, hair, HairAnchorsBuilder.GetOrCreate(), styles, sprites,
                CharacterCreationScreen.BodyPixels * 0.5f, PixelArtTextureImporter.CharacterPixelsPerUnit);
            // Inspector'dan ince ayar (asset'te durur, oyuncu yeniden kurulunca silinmez).
            look.SetTuning(CharacterLookEditor.GetOrCreateTuning());
        }

        /// <summary>Kılıç savurma izi: saldırı merkezinde (oyuncunun kökü), ışıktan etkilenmeyen malzemeyle parlak çizilir.</summary>
        private static void AddSwingTrail(GameObject player)
        {
            var trailGo = new GameObject("SwingTrail");
            trailGo.transform.SetParent(player.transform, false);
            var renderer = trailGo.AddComponent<SpriteRenderer>();
            var unlit = LightingBuilder.UnlitMaterial();
            if (unlit != null)
                renderer.sharedMaterial = unlit;
            player.AddComponent<SwingTrail>().Configure(renderer, PixelArtTextureImporter.CharacterPixelsPerUnit);
        }

        /// <summary>
        /// Oyuncu prefab'ını sıfırdan kurar; Unity'den düzenlenmiş sayısal ayarları (saldırı beklemesi, açı, itme...) eski
        /// prefab'dan alıp korur (PrefabTuning).
        /// </summary>
        internal static GameObject CreatePlayerPrefab(string path)
        {
            var tuning = PrefabTuning.Capture(path);
            var player = CreateCharacterRoot("Player", 0.3f);
            player.tag = "Player";

            // Sıra önemli: HitFlash ve DeathHandler ilk SpriteRenderer'ı (karakter) kullanır.
            // Gövde kel; saç, silah ve kalkan ayrı katmanlardır (CharacterLook, EquipmentRig).
            var idle = BodyFrames("idle");
            var body = AddSpriteChild(player, "Sprite", Facing8.Slice(idle, Facing8.South)[0], 5);
            body.transform.localPosition = new Vector3(0f, CharacterSpriteOffsetY, 0f);

            player.AddComponent<Health>().Configure(PlayerMaxHealth, Faction.Player, 0.6f);
            var movement = player.AddComponent<PlayerMovement>();
            var combat = player.AddComponent<PlayerCombat>();
            var dodge = player.AddComponent<PlayerDodge>();
            player.AddComponent<ShieldBash>();
            player.AddComponent<PlayerGrit>();
            player.AddComponent<PlayerInteractor>();
            var input = player.AddComponent<PlayerInputReader>();
            player.AddComponent<HitFlash>();
            player.AddComponent<PlayerUpgrades>();
            // Seçili sınıfa göre kurulum (büyücüde kılıç/kalkan kapanır); diğer bileşenlerden önce çalışır.
            var loadout = player.AddComponent<PlayerClassLoadout>();
            loadout.SetMageWeapon(EquipmentBuilder.StartingStaff());
            loadout.SetMageFocus(EquipmentBuilder.StartingFocus());
            // Büyücünün atışları (savaşçıda kapalı; PlayerClassLoadout açar). Ok ışıktan etkilenmez.
            player.AddComponent<MageCasting>().SetGlowMaterial(LightingBuilder.UnlitMaterial());
            player.AddComponent<DeathHandler>().Configure(-1f, input, combat, movement, dodge);
            var animator = player.AddComponent<SpriteFrameAnimator>();
            animator.Configure(body, idle, BodyFrames("run"));
            var driver = player.AddComponent<PlayerAnimationDriver>();
            driver.Configure(BodyFrames("attack"), BodyFrames("block"));
            driver.SetRunningAttack(BodyRunAttackFrames());
            driver.SetRunningBlock(BodyRunBlockFrames());
            driver.SetBash(BodyFrames("bash"));
            driver.SetRoll(BodyFrames("roll"));
            var rig = AddEquipment(player, body);
            ConfigureCompanions(player.GetComponent<EquipmentEffects>(), path.Substring(0, path.IndexOf("/Prefabs/", StringComparison.Ordinal)));
            AddLook(player, body);
            AddSwingTrail(player);
            // Son tier efektleri (kırmızı iz, elde parlama, aura, rüzgâr): yükseltme alınınca açılır.
            var handLight = LightingBuilder.AddGlow(rig.Weapon.transform.parent, "MasteryHandLight", LightingBuilder.HandLightColor,
                LightingBuilder.HandLightRadius, LightingBuilder.HandLightIntensity, Vector2.zero);
            player.AddComponent<MasteryVisuals>().Configure(LightingBuilder.UnlitMaterial(), LightingBuilder.SilhouetteMaterial(),
                body, rig.Weapon, handLight.gameObject, PixelArtTextureImporter.CharacterPixelsPerUnit);
            // Büyü Kalkanı: blok tutulurken çevresinde mor balon (her yönden korunur).
            player.AddComponent<ArcaneBubble>().Configure(body, LightingBuilder.UnlitMaterial());
            player.AddComponent<SentinelMasteryVisuals>().Configure(LightingBuilder.UnlitMaterial(), LightingBuilder.SilhouetteMaterial(),
                LoadSprite(GuardShieldSpritePath), body, rig.Shield, PixelArtTextureImporter.CharacterPixelsPerUnit);
            // Meteorit Kalkan duvarı: R ile önüne dikilir, R ile (ya da yanına gelip E ile) geri alınır.
            var root = path.Substring(0, path.IndexOf("/Prefabs/", StringComparison.Ordinal));
            player.AddComponent<ShieldWallPlacer>().Configure(
                DungeonSceneBuilder.CreateShieldWallPrefab(root, DungeonSceneBuilder.ShieldWallPrefabPath(root)),
                DungeonSceneBuilder.CreateEquipmentPickupPrefab(root, DungeonSceneBuilder.EquipmentPickupPrefabPath(root)));

            PrefabTuning.Apply(tuning, player);
            return SavePrefab(player, path);
        }

        internal static GameObject CreateEnemyPrefab(string path, EnemyDefinition definition, Sprite[] idle, Sprite[] run, Sprite[] attack)
        {
            var enemy = CreateCharacterRoot(definition.id, definition.colliderRadius);
            var body = AddSpriteChild(enemy, "Sprite", definition.sprite, 4);

            enemy.AddComponent<Health>().Configure(definition.maxHealth, Faction.Enemy, 0.15f);
            var controller = enemy.AddComponent<EnemyController>();
            controller.SetDefinition(definition);
            if (run.Length > 0)
            {
                // Yönlü kareler: bekleme/koşu animatörde, saldırı klibi sürücüde.
                var animator = enemy.AddComponent<SpriteFrameAnimator>();
                animator.Configure(body, idle, run);
                animator.SetRunSpeed(EnemyRunFps, definition.moveSpeed);
                enemy.AddComponent<EnemyAnimationDriver>().Configure(attack);
            }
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
            // Ağır vuruşlarda kamera sarsıntısı (CinemachineImpulseSource) bu kamerayı sarsar.
            var shake = followGo.AddComponent<CinemachineImpulseListener>();
            shake.ChannelMask = 1;
            shake.Gain = 1f;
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

            HudBuilder.BuildHud(canvasGo, playerHealth, HudBuilder.PixelFont());
            EnsureLootToast(canvasGo);

            if (!withGameOver)
                return canvasGo;

            var panel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            Stretch(panel.GetComponent<RectTransform>());

            var message = CreateText(panel.transform, "Message", font, 28, TextAnchor.MiddleCenter);
            LocalizedText.Set(message, "sandbox.game_over");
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
            PixelTextEffect.Apply(text);
            return text;
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public const string EffectsFolder = "Assets/_Project/Art/Characters/Effects/";

        /// <summary>Eşya yeteneklerinin kare efektleri (Effects/&lt;klasör&gt;/&lt;önek&gt;_0..; yoksa boş).</summary>
        public static Sprite[] EffectFrames(string folder, string prefix)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var i = 0; ; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{EffectsFolder}{folder}/{prefix}_{i}.png");
                if (sprite == null)
                    return frames.ToArray();
                frames.Add(sprite);
            }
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
        internal static EnemyDefinition GetOrCreateEnemyDefinition(string path, string id, Action<EnemyDefinition> setDefaults)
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
