using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using TMPro;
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
        /// <summary>Zindan setinden aşağı inen merdiven.</summary>
        public const string ExitSpritePath = "Assets/_Project/Art/ThirdParty/DungeonTileset/Tiles/dt_09_01.png";
        public const ulong DefaultSeed = 12345;
        public const string ScrollFolder = "Assets/_Project/Data/Scrolls";
        public const string SynergyFolder = "Assets/_Project/Data/Synergies";
        public static readonly string[] StartingScrollIds = { "war", "treasure", "mystery", "exploration" };

        /// <summary>
        /// Kural getiren başlangıç parşömenleri: kuralı ve açıklamanın başı koddan yazılır (harita etkileri asset'te kalır).
        /// Keşif: geniş, dallanan harita + Kayıp Yadigârlar.
        /// </summary>
        public static readonly Dictionary<string, (RoomRule rule, string lead)> StartingScrollRules =
            new Dictionary<string, (RoomRule, string)>
            {
                ["exploration"] = (RoomRule.Relics, "Geniş, dallanan bir bölge."),
                ["mystery"] = (RoomRule.Mystery, "Gizli geçit ve tuzak artar."),
            };

        public static string ScenePath(string root) => root + "/Scenes/Dungeon.unity";
        public static string ExitPrefabPath(string root) => root + "/Prefabs/ExitPortal.prefab";
        public static string ChestPrefabPath(string root) => root + "/Prefabs/Chest.prefab";
        public static string MimicChestPrefabPath(string root) => root + "/Prefabs/MimicChest.prefab";
        public static string AltarPrefabPath(string root) => root + "/Prefabs/BloodAltar.prefab";
        public static string PotionPrefabPath(string root) => root + "/Prefabs/PotionPickup.prefab";
        /// <summary>Kan sunağı (PixelLab, 48 px; zindan karosu ölçeğinde 1.5 birim).</summary>
        public const string AltarSpritePath = "Assets/_Project/Art/Biomes/Dungeon/blood_altar.png";
        public static readonly Color AltarGlowColor = new Color(1f, 0.25f, 0.2f);
        public static string ChallengePrefabPath(string root) => root + "/Prefabs/ChallengeShrine.prefab";
        /// <summary>Meydan okuma taşı (PixelLab, 48 px).</summary>
        public const string ChallengeSpritePath = "Assets/_Project/Art/Biomes/Dungeon/challenge_shrine.png";
        public static readonly Color ChallengeGlowColor = new Color(0.4f, 0.65f, 1f);
        public static string CursedChestPrefabPath(string root) => root + "/Prefabs/CursedChest.prefab";
        /// <summary>Lanetli sandık: kendi çizimi (zincirli, mor runlu; CursedChestSpritePath), mor ışık.</summary>
        public static readonly Color CursedGlowColor = new Color(0.62f, 0.3f, 1f);
        public static string TrapPrefabPath(string root) => root + "/Prefabs/Trap.prefab";
        public static string SecretWallPrefabPath(string root) => root + "/Prefabs/SecretWall.prefab";
        public static string HiddenChestPrefabPath(string root) => root + "/Prefabs/HiddenChest.prefab";
        /// <summary>8. bölümün sonundaki ara boss Deli Asker.</summary>
        public static string BossPrefabPath(string root) => root + "/Prefabs/Enemies/MadSoldier.prefab";
        public const string MadSoldierName = BossController.DisplayName;
        public const int MadSoldierMaxHealth = 850;
        /// <summary>Deli Asker kareleri: 128 px karakter, Enemies/MadSoldier/madsoldier_*.</summary>
        public const string MadSoldierFolder = "MadSoldier";
        public const string MadSoldierPrefix = "madsoldier";
        /// <summary>16. bölümün sonundaki son boss.</summary>
        public static string CursedKnightPrefabPath(string root) => root + "/Prefabs/Enemies/CursedKnight.prefab";
        public const string CursedKnightName = "Lanetli Şövalye";
        public const int CursedKnightMaxHealth = 2000;
        /// <summary>Lanetli Şövalye kareleri: 128 px karakter, 180 px tuval, Enemies/CursedKnight/cursedknight_*.</summary>
        public const string CursedKnightFolder = "CursedKnight";
        public const string CursedKnightPrefix = "cursedknight";
        /// <summary>Fırlatılan kalkanın resmi (PixelLab).</summary>
        public const string CursedKnightShieldSpritePath = "Assets/_Project/Art/Characters/Enemies/CursedKnight/Effects/thrown_shield.png";

        public static string MinotaurPrefabPath(string root) => root + "/Prefabs/Enemies/Minotaur.prefab";
        public const string MinotaurName = "Dev Minotor";
        public const int MinotaurMaxHealth = 1200;
        /// <summary>Minotor kareleri: 128 px karakter (oyuncunun iki katı), 180x180 tuval, Enemies/Minotaur/minotaur_*.</summary>
        public const string MinotaurFolder = "Minotaur";
        public const string MinotaurPrefix = "minotaur";
        public static string ScrollPickupPrefabPath(string root) => root + "/Prefabs/ScrollPickup.prefab";
        public static string UpgradeOrbPrefabPath(string root) => root + "/Prefabs/UpgradeOrb.prefab";
        public static string GoldPickupPrefabPath(string root) => root + "/Prefabs/GoldPickup.prefab";
        public static string DeathAngelPrefabPath(string root) => root + "/Prefabs/DeathAngel.prefab";
        /// <summary>Ölüm meleğinin bekleme kareleri (PixelLab, güneye bakar): death_angel_idle_&lt;i&gt;.png.</summary>
        public const string DeathAngelFolder = "Assets/_Project/Art/Characters/DeathAngel/";
        public static readonly Color DeathAngelGlowColor = new Color(0.55f, 0.75f, 1f);
        public const string CoinFramesFolder = "Assets/_Project/Art/Characters/Pickups/";
        public const int CoinFrameCount = 4;
        public const string CoinSoundPath = "Assets/_Project/Audio/coin_pickup.wav";
        public static readonly Color CoinGlowColor = new Color(1f, 0.85f, 0.4f);
        public static string EquipmentPickupPrefabPath(string root) => root + "/Prefabs/EquipmentPickup.prefab";
        public static string ShieldWallPrefabPath(string root) => root + "/Prefabs/ShieldWall.prefab";
        /// <summary>Kenney setinde parşömen olmadığı için aynı tarzda çizilmiş 16x16 görsel.</summary>
        public const string ScrollSpritePath = "Assets/_Project/Art/Generated/scroll_pickup.png";
        // Sandıklar (PixelLab, 32x32, önden bakan açık ahşap ve pirinç; açık ve mimik hâller kapalı sandıktan düzenlenerek
        // üretildi, lanetli hâller aynı sandığın yerelde mora boyanmışıdır: biçimleri ve yerleri aynı).
        public const string ChestSpritePath = "Assets/_Project/Art/Biomes/Dungeon/chest_closed.png";
        public const string ChestOpenSpritePath = "Assets/_Project/Art/Biomes/Dungeon/chest_open.png";
        /// <summary>Mimiğin ağzı açık hâli (dişler, dil, gözler); kapalısı normal sandığın aynısı.</summary>
        public const string MimicOpenSpritePath = "Assets/_Project/Art/Biomes/Dungeon/mimic_open.png";
        public const string CursedChestSpritePath = "Assets/_Project/Art/Biomes/Dungeon/cursed_chest_closed.png";
        public const string CursedChestOpenSpritePath = "Assets/_Project/Art/Biomes/Dungeon/cursed_chest_open.png";
        /// <summary>Zindan setinin dikenleri: beklerken yerde küçük uçlar, tetiklenince tam boy.</summary>
        /// <summary>Kurulu diken: taş plaka ve deliklerden görünen uçlar (SHA-50: koyu zeminde kaybolmasın; eskisi dt_15_02).</summary>
        public const string TrapSpritePath = "Assets/_Project/Art/World/Traps/trap_armed.png";
        public const string TrapFiredSpritePath = "Assets/_Project/Art/ThirdParty/DungeonTileset/Tiles/dt_12_02.png";
        /// <summary>Çukur (32x32 biyom karosu, Tools/world_art/dungeon_pit.py): zemin paletinden, kırık taş kenarlı.</summary>
        public const string PitSpritePath = DungeonTilesBuilder.ArtFolder + "pit.png";
        /// <summary>Gizli geçit duvarındaki çatlak ipucu (Tools/world_art/secret_crack.py).</summary>
        public const string SecretCrackSpritePath = "Assets/_Project/Art/Generated/secret_crack.png";
        /// <summary>Çatlak, duvar (1) ve süs (2) katmanlarının üstünde çizilir.</summary>
        public const int SecretCrackSortingOrder = 3;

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
            if (tileSet == null)
                throw new FileNotFoundException($"Tile seti bulunamadı: {TileSetPath}");
            DungeonTilesBuilder.Apply(tileSet);
            if (!tileSet.IsComplete)
                throw new FileNotFoundException($"Tile seti eksik: {TileSetPath}");

            SandboxSceneBuilder.EnsureFolder(root + "/Prefabs");
            SandboxSceneBuilder.EnsureFolder(root + "/Scenes");
            // Düşmanlar önce: oyuncunun yoldaş iskeletleri düşman iskeletinden türetilir.
            var enemyPrefabs = SandboxSceneBuilder.CreateEnemyPrefabs(root);
            var playerPrefab = SandboxSceneBuilder.CreatePlayerPrefab(SandboxSceneBuilder.PrefabPath(root));
            var exitPrefab = CreateExitPrefab(ExitPrefabPath(root));
            var chestPrefab = CreateChestPrefab(ChestPrefabPath(root));
            var mimicChestPrefab = CreateMimicChestPrefab(root);
            var altarPrefab = CreateAltarPrefab(AltarPrefabPath(root), root);
            var challengePrefab = CreateChallengePrefab(ChallengePrefabPath(root), root);
            var potionPrefab = CreatePotionPrefab(PotionPrefabPath(root));
            var hiddenChestPrefab = CreateHiddenChestPrefab(HiddenChestPrefabPath(root));
            var trapPrefab = CreateTrapPrefab(TrapPrefabPath(root));
            var secretWallPrefab = CreateSecretWallPrefab(SecretWallPrefabPath(root));
            var breakablePrefabs = CreateBreakablePrefabs(root);
            var bossPrefab = CreateBossPrefab(BossPrefabPath(root));
            var minotaurPrefab = CreateMinotaurPrefab(MinotaurPrefabPath(root));
            var knightPrefab = CreateCursedKnightPrefab(CursedKnightPrefabPath(root));
            var scrollPrefab = CreateScrollPickupPrefab(ScrollPickupPrefabPath(root));
            var upgradeOrbPrefab = CreateUpgradeOrbPrefab(UpgradeOrbPrefabPath(root));
            var goldPrefab = CreateGoldPickupPrefab(GoldPickupPrefabPath(root));
            var angelPrefab = CreateDeathAngelPrefab(DeathAngelPrefabPath(root), root);
            var equipmentPrefab = CreateEquipmentPickupPrefab(root, EquipmentPickupPrefabPath(root));

            var grid = new GameObject("Grid", typeof(Grid));
            var floor = SandboxSceneBuilder.CreateTilemap(grid.transform, "Floor", 0);
            var walls = SandboxSceneBuilder.CreateTilemap(grid.transform, "Walls", 1);
            // Duvar karolarındaki kaya pikselleri tek bir kesintisiz kaya dokusundan boyanır (RockFill shader'ı).
            var rockMaterial = DungeonTilesBuilder.RockMaterial();
            walls.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().sharedMaterial = rockMaterial;
            SandboxSceneBuilder.AddWallCollider(walls);
            var painter = grid.AddComponent<MapTilePainter>();
            painter.Configure(floor, walls, tileSet);
            painter.SetPitTilemap(BuildPits(grid.transform, tileSet));
            // Süsler duvarın üstüne biraz taşar (fıçının kapağı), o yüzden duvardan sonra çizilir.
            painter.SetDecorTilemap(SandboxSceneBuilder.CreateTilemap(grid.transform, "Decor", 2));
            var trim = SandboxSceneBuilder.CreateTilemap(grid.transform, "CornerTrim", 1);
            trim.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().sharedMaterial = rockMaterial;
            painter.SetTrimTilemap(trim);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            var exit = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab, scene);

            var followCamera = SandboxSceneBuilder.BuildCamera(player.transform);
            var ambient = LightingBuilder.BuildAmbient();
            LightingBuilder.AddTorch(player);
            LightingBuilder.BuildPostProcessing(SandboxSceneBuilder.MainCamera(), root);
            var canvas = SandboxSceneBuilder.BuildUi(player.GetComponent<Health>(), withGameOver: false);

            var levelGo = new GameObject("DungeonLevel");
            var level = levelGo.AddComponent<DungeonLevel>();
            level.Configure(painter, player.transform, exit.GetComponent<ExitPortal>(), followCamera, buildAtStart: false);

            var run = levelGo.AddComponent<DungeonRun>();
            run.Configure(level, DungeonRun.DefaultRoomCount, 0.6f, true, player.GetComponent<PlayerInputReader>());
            run.PlaytestRequest = MapPreviewPlaytest.GetOrCreateRequest();
            // Run envanter boş başlar: parşömenler zindanda bulunur (Kamp'taki Hazırlıklı gelişimi ek verir).
            run.SetStartingScrolls(System.Array.Empty<ScrollDefinition>());
            run.SetSynergies(LoadSynergies());
            run.SetUpgradePool(LoadUpgrades());
            run.PlayerUpgrades = player.GetComponent<PlayerUpgrades>();
            // Bölge 12 bölüm (SHA-266): 4. bölümden sonra Deli Asker, 8. bölümden sonra Dev Minotor, 12. bölümden sonra son boss Lanetli Şövalye.
            run.HasBossRoom = true;
            run.BossPrefab = knightPrefab;
            run.SetMidBosses(new[]
            {
                new DungeonRun.MidBoss { afterRoom = DungeonRun.DefaultMidBossRooms[0], prefab = bossPrefab },
                new DungeonRun.MidBoss { afterRoom = DungeonRun.DefaultMidBossRooms[1], prefab = minotaurPrefab },
            });
            // Sonraki bölgelerin kendi harita seti, düşmanları ve bossları (SHA-272); koşu başında seçili bölgeninki.
            run.SetRegionContents(RegionContentBuilder.BuildAll());
            // Parşömenlerin bölüm kuralları (Karanlık, Kan Ayı...): ışık ve düşman ayarları.
            var roomRules = levelGo.AddComponent<RoomRuleDirector>();

            var spawnedRoot = new GameObject("Spawned");
            spawnedRoot.transform.SetParent(levelGo.transform, false);
            var director = spawnedRoot.AddComponent<SpawnDirector>();
            director.Configure(painter, enemyPrefabs, chestPrefab, trapPrefab);
            director.SetLootTable(LoadAllScrolls());
            director.SetSecretWallPrefab(secretWallPrefab);
            director.SetBreakablePrefabs(breakablePrefabs);
            director.SetHiddenChestPrefab(hiddenChestPrefab);
            director.SetScrollPickupPrefab(scrollPrefab);
            director.SetMimicChestPrefab(mimicChestPrefab);
            director.SetAltarPrefab(altarPrefab);
            director.SetChallengePrefab(challengePrefab);
            director.SetPotionPrefab(potionPrefab);
            director.SetCursedChestPrefab(CreateCursedChestPrefab(root));
            director.SetRelicPrefab(CreateRelicPrefab(RelicPrefabPath(root)));
            director.SetOraclePrefab(CreateOraclePrefab(OraclePrefabPath(root), root));
            director.SetPortalPrefab(CreateRuinPortalPrefab(RuinPortalPrefabPath(root)));
            director.SetUpgradeOrbPrefab(upgradeOrbPrefab);
            director.SetGoldPickupPrefab(goldPrefab);
            director.SetDeathAngelPrefab(angelPrefab);
            director.SetEquipmentDrops(equipmentPrefab, EquipmentBuilder.Drops());
            EnemyDamageTableBuilder.Build();
            director.SetEliteAuras(EliteAuras());
            LightingBuilder.AddWallTorches(level, root);
            run.SpawnDirector = director;
            roomRules.Configure(director, ambient, player.transform);

            var flowField = levelGo.AddComponent<PlayerFlowField>();
            flowField.Configure(level, player.transform);
            director.Navigation = flowField;

            BuildRunUi(canvas, run, player);
            // Menü şeridi sağ altta; M haritayı açar.
            BuildGameMenu(canvas, player, floor, walls, painter.PitTilemap, GameMenuBarOffset, painter, level, run,
                exit.GetComponent<ExitPortal>(), equipmentPrefab);
            // Kalıcı gelişimler (Kamp) run başında oyuncuya ve kasaya uygulanır.
            run.gameObject.AddComponent<MetaProgression>().Bind(run, player.GetComponent<PlayerUpgrades>(),
                run.GetComponent<RunGoldKeeper>(), MetaUpgradeBuilder.GetOrCreateCatalog(root),
                MetaUpgradeBuilder.GetOrCreateMageCatalog(root));
            BuildLootToast(canvas, run);
            var pixelFont = HudBuilder.PixelFont();
            // Parşömenler HUD'da gösterilmez (ileride ayrı bir düğmeyle açılacak).
            HudBuilder.BuildUpgradeIcons(canvas, player.GetComponent<PlayerUpgrades>(), pixelFont);
            BuildDamageNumbers(root);

            // Bütün düşman değerleri tek yerde: Data/DusmanAyarlari.asset.
            EnemyCatalogEditor.GetOrCreate();
            // Kamp gelişimleri, parşömenler, sinerjiler, özellikler: Data/GelisimAyarlari.asset.
            ProgressionCatalogEditor.GetOrCreate();

            // Editörde önizleme: run seed'inin ilk bölümü. Oyunda DungeonRun kendi seed'iyle yeniden kurar.
            level.Build(new RunProgress(seed, DungeonRun.DefaultRoomCount).CurrentMapSeed);

            return scene;
        }

        /// <summary>Envanterde eşya simgesinin ahşap çerçevesi.</summary>
        public const string ItemFrameSpritePath = "Assets/_Project/Art/UI/equipment_slot.png";
        /// <summary>Envanterdeki insan silueti (PixelLab, 96x128).</summary>
        public const string PaperDollSpritePath = "Assets/_Project/Art/UI/Inventory/paperdoll_silhouette.png";

        /// <summary>Ekstra menü şeridinin yeri (sağ alt köşeden).</summary>
        public static readonly Vector2 GameMenuBarOffset = new Vector2(-6f, 2f);

        /// <summary>
        /// Keşif takibi (M haritası) ve ekstra menü (sağ altta simgeli şerit: envanter, harita, yetenekler, ayarlar); zindan ve
        /// Sandbox.
        /// </summary>
        internal static GameMenu BuildGameMenu(GameObject canvas, GameObject player, UnityEngine.Tilemaps.Tilemap floor,
            UnityEngine.Tilemaps.Tilemap walls, UnityEngine.Tilemaps.Tilemap pits, Vector2 barOffset,
            MapTilePainter painter = null, DungeonLevel level = null, DungeonRun run = null, ExitPortal exit = null,
            GameObject pickupPrefab = null)
        {
            var exploration = new GameObject("MapExploration").AddComponent<MapExploration>();
            exploration.Bind(floor, walls, pits, player.transform, painter, level);
            var menuGo = new GameObject("GameMenu", typeof(RectTransform));
            menuGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)menuGo.transform);
            var menu = menuGo.AddComponent<GameMenu>();
            menu.Bind(player.GetComponent<Health>(), player.GetComponent<PlayerInputReader>(),
                player.GetComponent<ShardsOfTheRealm.Gameplay.Equipment.PlayerEquipment>(), player.GetComponent<PlayerUpgrades>(),
                exploration, HudBuilder.PixelFont(), HudBuilder.HudSprite(RunEndWindowPath, RunEndWindowBorder),
                HudBuilder.SlotSprite(), HudBuilder.HudSprite(HudBuilder.MenuWingSpritePath), HudBuilder.MenuIcons(), barOffset, run, exit,
                HudBuilder.HudSprite(ItemFrameSpritePath), HudBuilder.HudSprite(PaperDollSpritePath), pickupPrefab,
                HudBuilder.HudSprite(HudBuilder.SmallSocketSpritePath));
            return menu;
        }

        /// <summary>Canlıların üstünde çıkan hasar ve can yazıları (zindan ve Sandbox).</summary>
        internal static DamageNumbers BuildDamageNumbers(string root)
        {
            var damageNumbers = new GameObject("DamageNumbers").AddComponent<DamageNumbers>();
            damageNumbers.Bind(DamageFontBuilder.GetOrCreate(root));
            damageNumbers.SetIcons(HudBuilder.HudSprite(BurnIconPath), HudBuilder.HudSprite(PoisonIconPath),
                HudBuilder.HudSprite(RegenIconPath), HudBuilder.HudSprite(RotIconPath));
            return damageNumbers;
        }

        /// <summary>Yanma ve zehir hasar yazılarının, su elitinin can yazısının yanındaki simgeler (7x9 piksel).</summary>
        public const string BurnIconPath = HudBuilder.HudArtFolder + "icon_burn.png";
        /// <summary>Çürüme hasar yazısının simgesi (zeytin rengi kafatası).</summary>
        public const string RotIconPath = HudBuilder.HudArtFolder + "icon_rot.png";
        public const string PoisonIconPath = HudBuilder.HudArtFolder + "icon_poison.png";
        public const string RegenIconPath = HudBuilder.HudArtFolder + "icon_regen.png";

        public const string GoldIconPath = HudBuilder.HudArtFolder + "icon_gold.png";

        public const string RunEndFolder = "Assets/_Project/Art/UI/RunEnd/";
        public const string RunEndWindowPath = RunEndFolder + "run_end_window.png";
        /// <summary>
        /// Pencerenin 9 dilim kenarı (sol, alt, sağ, üst; piksel): ahşap çerçeve, üstte pirinç plaka. Görsel PixelLab'ın
        /// 384x288 penceresinden tahta parçaları tekrarlanarak 495x468'e (ekranda 330x312, 2/3 ölçek) genişletildi.
        /// </summary>
        public static readonly Vector4 RunEndWindowBorder = new Vector4(51f, 48f, 51f, 53f);

        private static Sprite LoadIcon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{RunEndFolder}gold_{name}.png");

        /// <summary>Döküm satırlarının simgeleri (GoldBreakdown.Rows sırasıyla: düşman, elit, sandık, bölüm, boss).</summary>
        private static Sprite[] RunEndIcons() =>
            new[] { LoadIcon("enemy"), LoadIcon("elite"), LoadIcon("chest"), LoadIcon("room"), LoadIcon("boss") };

        /// <summary>Run'ın altını kasaya bağlayan bileşen ve bölüm levhasındaki altın sayacı.</summary>
        private static void BuildGold(GameObject canvas, DungeonRun run, GameObject player)
        {
            var keeper = run.gameObject.AddComponent<RunGoldKeeper>();
            keeper.Bind(run, player.GetComponent<Health>());
            var label = HudBuilder.BuildGoldPlaque(canvas, HudBuilder.PixelFont(), HudBuilder.HudSprite(GoldIconPath));
            canvas.AddComponent<GoldCounter>().Bind(keeper, label);
        }

        public const string ExitArrowSpritePath = HudBuilder.HudArtFolder + "hud_exit_arrow.png";
        private const float ExitArrowSize = 32f;

        /// <summary>Çıkış açılıp ekran dışında kalınca kenarda çıkışı gösteren ok (parşömen ve yükseltme pencerelerinin altında).</summary>
        private static void BuildExitIndicator(GameObject canvas, DungeonRun run)
        {
            var arrow = HudFactory.Icon(canvas.transform, "ExitArrow", HudBuilder.HudSprite(ExitArrowSpritePath),
                Vector2.one * ExitArrowSize).rectTransform;
            canvas.AddComponent<ExitIndicator>().Bind(run, arrow);
        }

        /// <summary>Bölüm kuralları yazısı (üst ortada) ve Altın Ateşi sayacı.</summary>
        private static void BuildRoomRulesBanner(GameObject canvas, RoomRuleDirector rules)
        {
            var font = HudBuilder.PixelFont();
            var root = HudFactory.Rect(canvas.transform, "RoomRules", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(360f, 60f));
            root.pivot = new Vector2(0.5f, 1f);
            // Parşömen kuralları küçük yazıyla (ekranın üstünü kaplamasın).
            var title = HudFactory.Label(root, "Title", font, HudBuilder.SmallHudFontSize, TextAnchor.UpperCenter, Color.white);
            title.supportRichText = true;
            title.lineSpacing = 1.3f;
            var titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -11f);
            titleRect.sizeDelta = new Vector2(360f, 46f);
            var timer = HudFactory.Label(root, "Timer", font, HudBuilder.SmallHudFontSize, TextAnchor.UpperCenter, HudFactory.KeyText);
            timer.supportRichText = true;
            var timerRect = timer.rectTransform;
            timerRect.anchorMin = timerRect.anchorMax = timerRect.pivot = new Vector2(0.5f, 1f);
            timerRect.anchoredPosition = Vector2.zero;
            timerRect.sizeDelta = new Vector2(200f, 12f);
            root.gameObject.AddComponent<RoomRulesBanner>().Bind(rules, title, timer);
        }

        private static void BuildRunUi(GameObject canvas, DungeonRun run, GameObject player)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var roomLabel = HudBuilder.BuildRoomPlaque(canvas, HudBuilder.PixelFont());
            roomLabel.text = RunHud.FormatRoom(0);
            canvas.AddComponent<RunHud>().Bind(run, roomLabel);
            BuildGold(canvas, run, player);
            BuildExitIndicator(canvas, run);
            BuildRoomRulesBanner(canvas, run.GetComponent<RoomRuleDirector>());

            var screenGo = new GameObject("ScrollCombineScreen", typeof(RectTransform));
            screenGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)screenGo.transform);
            // Ahşap çerçeveli parşömen pencere (PixelLab), kartlar ve düğmeler HUD'un altın kenarlı kutusu.
            var scrollScreen = screenGo.AddComponent<ScrollCombineScreen>();
            scrollScreen.SetArt(HudBuilder.HudSprite(ScrollWindowSpritePath, ScrollCombineScreen.WindowBorder),
                HudBuilder.SlotSprite(), HudBuilder.SlotSprite());
            scrollScreen.Bind(run, HudBuilder.PixelFont(), LoadAllScrolls());

            var upgradeGo = new GameObject("UpgradeChoiceScreen", typeof(RectTransform));
            upgradeGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)upgradeGo.transform);
            // Her seçenek ince ahşap çerçeveli parşömen kart (PixelLab); simge HUD'un altın kenarlı kutusunda.
            var upgradeScreen = upgradeGo.AddComponent<UpgradeChoiceScreen>();
            upgradeScreen.SetArt(HudBuilder.HudSprite(UpgradeCardSpritePath, UpgradeChoiceScreen.CardBorder), HudBuilder.SlotSprite());
            // Sınıf yükseltmelerinde kartın sağ üstünde alt dalın arması (PixelLab).
            var subclassIds = new List<string>();
            var subclassIcons = new List<Sprite>();
            foreach (var info in SubclassCatalog.All)
            {
                var emblem = AssetDatabase.LoadAssetAtPath<Sprite>(SubclassIconPath(info.Id));
                if (emblem == null)
                    continue;
                subclassIds.Add(info.Id);
                subclassIcons.Add(emblem);
            }
            upgradeScreen.SetSubclassIcons(subclassIds.ToArray(), subclassIcons.ToArray());
            upgradeScreen.Bind(run, HudBuilder.PixelFont());

            var bossBarGo = new GameObject("BossHealthBar", typeof(RectTransform));
            bossBarGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)bossBarGo.transform);
            bossBarGo.AddComponent<BossHealthBar>().Bind(run, font);
            canvas.AddComponent<RunDebugKeys>().Bind(run);

            // Fare ile butonlara tıklanabilmesi için (yeni Input System uyumlu).
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // Oyun imleci: altın ok (nişan için ucu net).
            CursorBuilder.AddGameCursor();
            AudioBuilder.AddPlayer();
            AudioBuilder.AddDungeonMusic(run, player.GetComponent<Health>());

            // Kararma en üstte çizilsin diye en son eklenir.
            var fade = new GameObject("ScreenFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fade.transform.SetParent(canvas.transform, false);
            fade.GetComponent<Image>().color = Color.black;
            fade.GetComponent<Image>().raycastTarget = false;
            SandboxSceneBuilder.Stretch(fade.GetComponent<RectTransform>());
            var fader = fade.AddComponent<ScreenFader>();
            fader.Bind(run);
            fader.FadeInOnStart = MainMenuScreen.SceneFadeSeconds;

            // Esc menüsü (Oyuna Dön, Ayarlar, Ana Menüye Dön); HUD'un üstünde, run sonu ekranının altında.
            var pauseGo = new GameObject("PauseMenu", typeof(RectTransform));
            pauseGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)pauseGo.transform);
            pauseGo.AddComponent<PauseMenu>().Bind(player.GetComponent<Health>(),
                player.GetComponent<PlayerInputReader>(), HudBuilder.PixelFont(),
                HudBuilder.HudSprite(RunEndWindowPath, RunEndWindowBorder), HudBuilder.SlotSprite(),
                run.GetComponent<RunGoldKeeper>(), MainMenuSceneBuilder.ScenePath(SandboxSceneBuilder.DefaultRoot));

            // Zafer / ölüm ekranı: kendi alt Canvas'ı ile kararmanın da üstünde çizilir.
            var endGo = new GameObject("RunEndScreen", typeof(RectTransform));
            endGo.transform.SetParent(canvas.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)endGo.transform);
            var endScreen = endGo.AddComponent<RunEndScreen>();
            // PixelLab: koyu ahşap, pirinç köşeli pencere ve döküm satırlarının simgeleri.
            endScreen.SetArt(HudBuilder.HudSprite(RunEndWindowPath, RunEndWindowBorder), RunEndIcons(),
                LoadIcon("lost"), LoadIcon("total"), HudBuilder.SlotSprite(), AssetDatabase.LoadAssetAtPath<AudioClip>(CoinSoundPath));
            endScreen.Bind(run, player.GetComponent<Health>(), player.GetComponent<PlayerCombat>(), HudBuilder.PixelFont(),
                MainMenuSceneBuilder.ScenePath(SandboxSceneBuilder.DefaultRoot));
            endScreen.SetCampScene(CampSceneBuilder.ScenePath(SandboxSceneBuilder.DefaultRoot));
        }

        /// <summary>Parşömen birleştirme penceresinin çizimi (PixelLab: ahşap çerçeve, pirinç köşeler, parşömen zemin).</summary>
        public const string ScrollWindowSpritePath = "Assets/_Project/Art/UI/ScrollScreen/scroll_window.png";

        /// <summary>Parşömen simgeleri (PixelLab, 32 px): Art/UI/Scrolls/scroll_&lt;id&gt;.png.</summary>
        public static string ScrollIconPath(string id) => $"Assets/_Project/Art/UI/Scrolls/scroll_{id}.png";

        /// <summary>Başlangıçta her türden birer parşömen (Data/Scrolls altında bulunanlar); simgesi boşsa bağlanır.</summary>
        /// <summary>Bölüm kuralı getiren parşömenler (RoomRule): başlangıçta verilmez, yerden ve düşmanlardan çıkar.</summary>
        public static readonly (string id, string name, RoomRule rule, GenerationModifier[] modifiers)[] RuleScrolls =
        {
            // Karanlıkta görülmeyen çukura düşülmesin (SHA-14): bu bölümde çukur oyulmaz.
            ("darkness", "Karanlık Parşömeni", RoomRule.Darkness,
                new[] { GenerationModifier.Multiply(GenerationParameter.PitChance, 0f) }),
            ("giant_hunt", "Dev Avı Parşömeni", RoomRule.GiantHunt,
                new[] { GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 0.55f) }),
            ("bone_legion", "Kemik Ordusu Parşömeni", RoomRule.BoneLegion,
                new[] { GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 1.7f) }),
            ("blood_moon", "Kan Ayı Parşömeni", RoomRule.BloodMoon, new GenerationModifier[0]),
            // Süre sınırı adil olsun: harita biraz küçük.
            ("gold_rush", "Altın Ateşi Parşömeni", RoomRule.GoldRush, new[]
            {
                GenerationModifier.Multiply(GenerationParameter.Width, 0.85f),
                GenerationModifier.Multiply(GenerationParameter.Height, 0.85f),
            }),
        };

        /// <summary>
        /// Kural parşömenlerinin asset'leri (yoksa kurulur; adı, açıklaması ve kuralı koddan yenilenir). Harita etkileri
        /// yalnızca ilk kurulumda yazılır: Gelişim Ayarları'ndan yapılan ayar korunur.
        /// </summary>
        public static List<ScrollDefinition> LoadRuleScrolls()
        {
            var scrolls = new List<ScrollDefinition>();
            foreach (var (id, name, rule, modifiers) in RuleScrolls)
            {
                var path = $"{ScrollFolder}/{id}.asset";
                var scroll = AssetDatabase.LoadAssetAtPath<ScrollDefinition>(path);
                if (scroll == null)
                {
                    scroll = ScrollDefinition.Create(id, name);
                    scroll.modifiers = new List<GenerationModifier>(modifiers);
                    AssetDatabase.CreateAsset(scroll, path);
                }
                scroll.displayName = name;
                scroll.description = RoomRules.DescriptionOf(rule);
                scroll.rules = new List<RoomRule> { rule };
                if (scroll.icon == null)
                    scroll.icon = AssetDatabase.LoadAssetAtPath<Sprite>(ScrollIconPath(id));
                EditorUtility.SetDirty(scroll);
                AssetDatabase.SaveAssetIfDirty(scroll);
                scrolls.Add(scroll);
            }
            return scrolls;
        }

        /// <summary>Bütün parşömen türleri: başlangıçtakiler ve kural parşömenleri (ganimet, birleştirme ekranı, Sandbox).</summary>
        public static List<ScrollDefinition> LoadAllScrolls()
        {
            var scrolls = LoadStartingScrolls();
            scrolls.AddRange(LoadRuleScrolls());
            return scrolls;
        }

        public static List<ScrollDefinition> LoadStartingScrolls()
        {
            var scrolls = new List<ScrollDefinition>();
            foreach (var id in StartingScrollIds)
            {
                var scroll = AssetDatabase.LoadAssetAtPath<ScrollDefinition>($"{ScrollFolder}/{id}.asset");
                if (scroll == null)
                    continue;
                // Simge yalnızca boşsa bağlanır: elle seçilen (ör. Art/UI/Candidates'tan) simge korunur.
                var icon = scroll.icon == null ? AssetDatabase.LoadAssetAtPath<Sprite>(ScrollIconPath(id)) : null;
                if (icon != null)
                    scroll.icon = icon;
                if (StartingScrollRules.TryGetValue(id, out var ruled))
                {
                    scroll.rules = new List<RoomRule> { ruled.rule };
                    scroll.description = ruled.lead + " " + RoomRules.DescriptionOf(ruled.rule);
                }
                if (icon != null || ruled.rule != RoomRule.None)
                {
                    EditorUtility.SetDirty(scroll);
                    AssetDatabase.SaveAssetIfDirty(scroll);
                }
                scrolls.Add(scroll);
            }
            return scrolls;
        }

        public const string UpgradeFolder = "Assets/_Project/Data/Upgrades";

        /// <summary>Sandık ödül kartının çizimi (PixelLab: ince ahşap çerçeve, pirinç köşeler, parşömen zemin).</summary>
        public const string UpgradeCardSpritePath = "Assets/_Project/Art/UI/UpgradeScreen/upgrade_card.png";

        /// <summary>Alt dal armaları (PixelLab, 32 px): Art/UI/Subclasses/subclass_&lt;id küçük harf&gt;.png.</summary>
        public static string SubclassIconPath(string id) => $"Assets/_Project/Art/UI/Subclasses/subclass_{id.ToLowerInvariant()}.png";

        /// <summary>Yükseltme simgeleri (PixelLab, 32 px): Art/UI/Upgrades/upgrade_&lt;id&gt;.png.</summary>
        public static string UpgradeIconPath(string id) => $"Assets/_Project/Art/UI/Upgrades/upgrade_{id}.png";

        /// <summary>Data/Upgrades altındaki tüm yükseltmeler, id sırasıyla; simgesi boşsa bağlanır.</summary>
        public static List<UpgradeDefinition> LoadUpgrades()
        {
            WarriorUpgradesBuilder.Apply();
            // Güç ve Seri Kılıç'ın büyücü karşılıkları (Büyü Gücü, Hızlı Söz).
            MageUpgradesBuilder.Apply();
            // Tablet ödülü (Fiziksel Direnç) ve boss parça sıraları.
            CrystalShardsBuilder.Apply();
            var upgrades = new List<UpgradeDefinition>();
            foreach (var guid in AssetDatabase.FindAssets("t:UpgradeDefinition", new[] { UpgradeFolder }))
            {
                var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                // Simge yalnızca boşsa bağlanır: elle seçilen (ör. Art/UI/Candidates'tan) simge korunur.
                var icon = upgrade.icon == null ? AssetDatabase.LoadAssetAtPath<Sprite>(UpgradeIconPath(upgrade.id)) : null;
                if (icon != null)
                {
                    upgrade.icon = icon;
                    EditorUtility.SetDirty(upgrade);
                    AssetDatabase.SaveAssetIfDirty(upgrade);
                }
                upgrades.Add(upgrade);
            }
            upgrades.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return upgrades;
        }

        /// <summary>Sinerji açıklamaları (id -> açıklama; {0}... RuleValues.ArgsFor): kurulumda asset'e yazılır (yedek).</summary>
        public static readonly Dictionary<string, string> SynergyDescriptions = new Dictionary<string, string>
        {
            ["guarded_treasure"] = "Her sandığı elit bir muhafız bekler; muhafız ölene kadar sandık kilitli. " +
                                   "Açınca ayrıca bir tier yüksek parça.",
            ["dangerous_mystery"] = "Elit düşmanlar biraz artar ve bir Lanetli Arena: içine girince kızıl halka kapanır, " +
                                    "{0} dalga gelir (biri bitmeden öteki gelmez). Bitirirsen lanetsiz, lanetli sandık tierinde bir silah ve {1} altın.",
            ["dangerous_labyrinth"] = "Büyük, dallanan bir bölge; bütün düşmanlar yerini bilir. Öldürülemeyen bir Gölge Avcı " +
                                      "seni kovalar: {0} vuruşta püskürür, altın düşürür ve bir süre sonra döner.",
            ["lost_ruins"] = "Haritada birbirine bağlı ışınlanma kapıları: uzak uçları yakına bağlar. En uzak kapının yanında " +
                             "harabenin sandığı bekler.",
            ["hidden_riches"] = "Yadigârlar harita parçasına döner (her biri {0} altın). Hepsi saklı sandığın yerini " +
                                "haritada gösterir; sandık kılıçla açılır.",
        };

        /// <summary>Kodla kurulan sinerjiler (asset yoksa yaratılır): id, ad, gerekli parşömenler, özellik.</summary>
        public static readonly (string id, string name, string[] required, SynergyFeature feature)[] CodeSynergies =
        {
            ("lost_ruins", "Kayıp Harabeler", new[] { "exploration", "mystery" }, SynergyFeature.RuinPortals),
        };

        /// <summary>Data/Synergies altındaki tüm sinerjiler, id sırasıyla (açıklamalar SynergyDescriptions'tan).</summary>
        public static List<ScrollSynergy> LoadSynergies()
        {
            SandboxSceneBuilder.EnsureFolder(SynergyFolder);
            foreach (var (id, name, required, feature) in CodeSynergies)
            {
                var path = $"{SynergyFolder}/{id}.asset";
                if (AssetDatabase.LoadAssetAtPath<ScrollSynergy>(path) == null)
                    AssetDatabase.CreateAsset(ScrollSynergy.Create(id, name, required, feature), path);
            }
            var synergies = new List<ScrollSynergy>();
            foreach (var guid in AssetDatabase.FindAssets("t:ScrollSynergy", new[] { SynergyFolder }))
            {
                var synergy = AssetDatabase.LoadAssetAtPath<ScrollSynergy>(AssetDatabase.GUIDToAssetPath(guid));
                if (synergy != null && SynergyDescriptions.TryGetValue(synergy.id, out var description) &&
                    synergy.description != description)
                {
                    synergy.description = description;
                    EditorUtility.SetDirty(synergy);
                    AssetDatabase.SaveAssetIfDirty(synergy);
                }
                synergies.Add(synergy);
            }
            synergies.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return synergies;
        }

        /// <summary>
        /// Deli Asker (ara boss): yönlü koşu ve kılıç saldırısı kareleri. Normal vuruşu yok; her seferinde rastgele
        /// seçtiği üç saldırıyla savaşır: koni savurma, çevresine yere vuruş, duvara çarpana kadar hücum.
        /// </summary>
        private static GameObject CreateBossPrefab(string path)
        {
            var tuning = new BossTuning
            {
                slashReach = 2.5f,
                slamReach = 4f,
                slashTelegraph = 1f,
                slamTelegraph = 1f,
                chargeTelegraph = 1f,
                // Duvara çarpana kadar koşar; bu yalnızca güvenlik sınırı.
                chargeMaxSeconds = 4f,
                // Uzaktaki oyuncuya hücumla değil yürüyerek yetişir: kaçış hücumu yok, hücum yalnızca 7 birim içinde.
                maxChaseSeconds = 0f,
                chargeReach = 7f,
                // Öfkesizken sersemlemez: her saldırıdan (hücum dahil) sonra 1.3 sn duraksar.
                recoverSeconds = 1.3f,
                stunOnWall = false,
                // Öfke: uyarı ve toparlanma 0.8 sn; yalnızca hücumdan sonra 3 sn sersemler.
                enragedSeconds = 0.8f,
                enragedChargeStunSeconds = 3f,
                randomOrder = true,
            };
            var boss = CreateDirectionalBoss("MadSoldier", MadSoldierFolder, MadSoldierPrefix, MadSoldierName,
                MadSoldierMaxHealth, 50f, new Vector2(0f, -0.6f), tuning);
            boss.GetComponent<BossController>().ConfigureCombat(2.5f, 30, 40, 40);
            // Öfke: kılıç konisi 20 derece geniş ve menzili 2.6; hücum 1.4 kat geniş vurur.
            boss.GetComponent<BossController>().ConfigureEnraged(20f, 2.6f, 1.4f);
            // Kendi insan sesi (HaelDB, "Male Grunt/Yelling sounds", CC0): canavar kükremesi yok.
            boss.GetComponent<BossController>().ConfigureSounds(new BossController.BossSounds
            {
                telegraph = Core.Audio.SfxId.MadSoldierGrunt,
                strikeVoice = Core.Audio.SfxId.MadSoldierShout,
                charge = Core.Audio.SfxId.MadSoldierBattleCry,
                wallHitVoice = Core.Audio.SfxId.MadSoldierStagger,
                enrage = Core.Audio.SfxId.MadSoldierRage,
                deathRoar = Core.Audio.SfxId.None,
                hurt = Core.Audio.SfxId.MadSoldierHurt,
                death = Core.Audio.SfxId.MadSoldierDeath,
            });
            // 8 karelik savurma: 0-3 kılıcı kaldırır (uyarı boyunca 3. karede bekler), 4. karede iner.
            var animations = boss.GetComponent<BossAnimationDriver>();
            animations.Configure(SandboxSceneBuilder.EnemyFrames(MadSoldierFolder, MadSoldierPrefix, "attack"), 3, 4);
            // Yere vuruş: 0-2 kılıcı başının üstüne kaldırır (uyarı boyunca 2. karede bekler), 3. karede yere çakar.
            animations.ConfigureSlam(SandboxSceneBuilder.EnemyFrames(MadSoldierFolder, MadSoldierPrefix, "slam"), 2, 3);
            // Hücum: kılıç mızrak gibi önde koşu döngüsü (5 kare); uyarıda ilk karesinde bekler.
            animations.ConfigureCharge(SandboxSceneBuilder.EnemyFrames(MadSoldierFolder, MadSoldierPrefix, "charge"));
            // Sersemleme: sallanıp sendeler, kılıcın ucu yerde sürünür (döngü).
            animations.ConfigureStun(SandboxSceneBuilder.EnemyFrames(MadSoldierFolder, MadSoldierPrefix, "stun"));
            // PixelLab efektleri: yere vuruşun şok dalgası menzil kadar genişler; sersemken başında yıldızlar döner.
            var effects = boss.GetComponent<BossEffects>();
            effects.ConfigureSlam(MadSoldierEffectFrames("slam_behind"), MadSoldierEffectFrames("slam_front"),
                tuning.slamReach * 2f * PixelArtTextureImporter.CharacterPixelsPerUnit / SlamEffectRingPixels);
            effects.ConfigureStun(MadSoldierEffectFrames("stunstars_behind"), MadSoldierEffectFrames("stunstars_front"));
            // Öfke: kızıl nabız, büyüme, parıltı, ışık ve buhar (oyuncu öfkeyi görsün).
            boss.AddComponent<BossRage>().Configure(boss.transform.Find("Sprite").GetComponent<SpriteRenderer>(),
                LightingBuilder.UnlitMaterial(), new Vector2(0f, -0.6f));
            BindBossDefinition(boss, "MadSoldier");
            return SandboxSceneBuilder.SavePrefab(boss, path);
        }

        /// <summary>Yere vuruş efektinde şok dalgasının en geniş hali (piksel).</summary>
        public const float SlamEffectRingPixels = 241f;

        /// <summary>Deli Asker'in PixelLab efekt kareleri: Enemies/MadSoldier/Effects/&lt;ad&gt;_&lt;i&gt;.png.</summary>
        public static Sprite[] MadSoldierEffectFrames(string name) => EffectFrames(MadSoldierFolder, name);

        public const string EliteEffectsFolder = "Elite";
        public const float EliteAuraFps = 12f;

        /// <summary>Elit düşmanların element efektleri (PixelLab): Enemies/Elite/Effects/&lt;element&gt;_behind|front_&lt;i&gt;.png.</summary>
        public static List<EnemyElite.AuraFrames> EliteAuras()
        {
            var auras = new List<EnemyElite.AuraFrames>();
            foreach (var element in new[] { EliteElement.Fire, EliteElement.Water, EliteElement.Air, EliteElement.Earth })
            {
                var name = element.ToString().ToLowerInvariant();
                auras.Add(new EnemyElite.AuraFrames
                {
                    element = element,
                    behind = EffectFrames(EliteEffectsFolder, name + "_behind"),
                    front = EffectFrames(EliteEffectsFolder, name + "_front"),
                    fps = EliteAuraFps,
                });
            }
            return auras;
        }

        /// <summary>Bir boss'un PixelLab efekt kareleri: Enemies/&lt;klasör&gt;/Effects/&lt;ad&gt;_&lt;i&gt;.png.</summary>
        public static Sprite[] EffectFrames(string folder, string name)
        {
            var frames = new List<Sprite>();
            for (var i = 0; ; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                    $"{SandboxSceneBuilder.EnemyFramesFolder}{folder}/Effects/{name}_{i}.png");
                if (sprite == null)
                    break;
                frames.Add(sprite);
            }
            return frames.ToArray();
        }

        /// <summary>
        /// Dev Minotor (son boss): oyuncunun iki katı boyunda, yönlü koşu ve balta saldırısı kareleri. Menzildeyse baltayı
        /// çabucak kaldırıp 0.7 sn sonra indirir (1.5 sn'de bir); arada rastgele özel saldırı: dönerek kovalama, oyuncuyu
        /// kenara iten hücum, sütun boyunca ilerleyen 4 dalga yer sarsıntısı (her dalgada yeniden yere vurur). Her özel saldırıdan sonra 2 sn duraksar; dönmeden sonra
        /// ve hücumdan sonra 2 sn sersemler (başında yıldızlar). Ağır, geri tepmeden etkilenmez.
        /// </summary>
        internal static GameObject CreateMinotaurPrefab(string path)
        {
            var tuning = new BossTuning
            {
                // Normal vuruş: yerde koni uyarı alanı dolar, balta hızla kalkar, 0.7 sn sonra iner
                // (tepki süresi); ardından 0.8 sn ara: 1.5 sn'de bir.
                slashIsBasic = true,
                slashReach = 2.5f,
                slashTelegraph = 0.7f,
                basicRecoverSeconds = 0.6f,
                specials = new[] { BossAttack.Spin, BossAttack.Charge, BossAttack.Stomp },
                randomOrder = true,
                specialCooldown = MinotaurSpecialCooldown,
                recoverSeconds = 2f,
                spinTelegraph = 1.5f,
                spinSeconds = 4f,
                spinTickSeconds = 0.5f,
                spinRadius = 2.5f,
                // Dönme bitince başı döner: duraksama yerine 2 sn sersemler.
                spinStunSeconds = 2f,
                chargeTelegraph = 0.5f,
                // Duvara çarpana kadar koşar; bu yalnızca güvenlik sınırı. Hücum bitince duraksama yerine 2 sn sersemler.
                chargeMaxSeconds = 4f,
                stunOnWall = false,
                chargeStunSeconds = 2f,
                maxChaseSeconds = 0f,
                stompTelegraph = 1.5f,
                stompWaves = 4,
                stompWaveSeconds = 0.6f,
                stompLength = 8f,
                stompWidth = 2.8f,
                // Her dalga boss'tan uzağa ilerleyerek vurur (dalga dalga).
                stompWaveSpeed = MinotaurStompWaveSpeed,
                // Öfkesi yok.
                enragedTimeScale = 1f,
            };
            // Ayaklar kare ortasının ~58 px (1.1 birim) altında: çarpışma dairesi bacakların üstünde.
            var boss = CreateDirectionalBoss("Minotaur", MinotaurFolder, MinotaurPrefix, MinotaurName,
                MinotaurMaxHealth, 60f, new Vector2(0f, -0.6f), tuning);
            var controller = boss.GetComponent<BossController>();
            controller.ConfigureCombat(3f, 40, 0, 60);
            controller.ConfigureAbilities(20, 15, 2f, 1f, true);
            var animations = boss.GetComponent<BossAnimationDriver>();
            // 8 karelik balta vuruşu: 0-3 baltayı başının üstüne kaldırır (hazırlık boyunca 3. karede bekler), 4. karede iner.
            // Kareler kendi sürelerinde akar: balta yavaşlayarak tepeye çıkar, iniş karesi bir an ekranda kalır
            // (vuruş hissi), toparlanış yavaşlayarak biter.
            animations.Configure(SandboxSceneBuilder.EnemyFrames(MinotaurFolder, MinotaurPrefix, "attack"), 3, 4,
                MinotaurAttackFps);
            animations.ConfigureAttackTiming(MinotaurAttackFrameSeconds);
            // Ayakla yere vuruş: 0-3 toynağını kaldırır (uyarı boyunca 3. karede bekler), 4. karede yere iner.
            animations.ConfigureSlam(SandboxSceneBuilder.EnemyFrames(MinotaurFolder, MinotaurPrefix, "stomp"), 3, 4);
            // Hücum: boynuzlar önde boğa koşusu (7 kare); uyarıda ilk karesinde bekler.
            animations.ConfigureCharge(SandboxSceneBuilder.EnemyFrames(MinotaurFolder, MinotaurPrefix, "charge"));
            // Dönme: baltayla kendi etrafında döner (yönsüz, tek klip).
            animations.ConfigureSpin(SandboxSceneBuilder.EnemyFrames(MinotaurFolder, MinotaurPrefix, "spin"));
            // Sersemleme (dönmeden sonra): başı dönmüş, yalpalayıp sendeler, balta aşağıda sarkar (döngü).
            animations.ConfigureStun(SandboxSceneBuilder.EnemyFrames(MinotaurFolder, MinotaurPrefix, "stun"));
            // PixelLab efekti: sarsıntının her dalgasında sütun boyunca art arda yer patlamaları (çatlak, toz, taş).
            var effects = boss.GetComponent<BossEffects>();
            effects.ConfigureStomp(EffectFrames(MinotaurFolder, "stomp_wave"),
                tuning.stompWidth * PixelArtTextureImporter.CharacterPixelsPerUnit / StompBurstPixels);
            // PixelLab efekti: dönerken etrafında kasırga (yerde toz sarmalı, önünden ve arkasından geçen rüzgâr izleri).
            effects.ConfigureSpin(EffectFrames(MinotaurFolder, "spin_behind"), EffectFrames(MinotaurFolder, "spin_front"));
            // Balta ve sarsıntıda her dalgada ayak yere inince kamera hafifçe sarsılır.
            effects.ConfigureShake(MinotaurAxeShake, MinotaurStompShake);
            // Dönmeden sonra sersemken başında Deli Asker'in yıldızları döner (kafa ikisinde de karede aynı yükseklikte).
            effects.ConfigureStun(MadSoldierEffectFrames("stunstars_behind"), MadSoldierEffectFrames("stunstars_front"));
            BindBossDefinition(boss, "Minotaur");
            return SandboxSceneBuilder.SavePrefab(boss, path);
        }

        /// <summary>
        /// Lanetli Şövalye (son boss, Dusman_Listesi.txt): kalkanlı; menzildeyse yankılı kılıç (aynı koniye hayalet yankısı),
        /// arada 4 sn'de bir rastgele özel saldırı: Hayalet Yansımalar (oyuncunun çevresinden geçen hayaletler), Lanetli
        /// Kılıç Yağmuru (oyuncuyu izleyen işaretler, süreli lanet), Ruh Zinciri (oyuncuyu kendine bağlar). Öfkede kalkanını
        /// fırlatır, kalkansız ve daha hızlı savaşır.
        /// </summary>
        internal static GameObject CreateCursedKnightPrefab(string path)
        {
            // Tema: lanet, ruhlar, yankı. Normal vuruş tek savurma + hayalet yankısı; özel saldırılar sırayla değil
            // rastgele: Hayalet Yansımalar, Lanetli Kılıç Yağmuru, Ruh Zinciri. Öfkede kalkanını fırlatır.
            var tuning = new BossTuning
            {
                slashIsBasic = true,
                slashReach = 2.2f,
                slashTelegraph = 0.6f,
                basicComboHits = 1,
                enragedComboHits = 1,
                basicRecoverSeconds = 1.2f,
                specials = new[] { BossAttack.PhantomStrike, BossAttack.BladeRain, BossAttack.SoulChain },
                randomOrder = true,
                specialCooldown = 4f,
                recoverSeconds = 1f,
                phantomTelegraph = 1.2f,
                bladeRainTelegraph = 0.6f,
                chainTelegraph = 0.8f,
                chainReach = 8f,
                throwTelegraph = 0.8f,
                throwShieldOnEnrage = true,
                stunOnWall = false,
                maxChaseSeconds = 0f,
                // Öfkede uyarılar kısalmaz; daha hızlı, daha çok yankı, hayalet ve kılıç.
                enragedTimeScale = 1f,
            };
            var boss = CreateDirectionalBoss("CursedKnight", CursedKnightFolder, CursedKnightPrefix, CursedKnightName,
                CursedKnightMaxHealth, 60f, new Vector2(0f, -0.6f), tuning);
            var controller = boss.GetComponent<BossController>();
            controller.ConfigureCombat(2.8f, 25, 0, 0);
            controller.ConfigureKnight(CursedKnightValues(), AssetDatabase.LoadAssetAtPath<Sprite>(CursedKnightShieldSpritePath));
            // Zırh ve miğfer içinden boğuk ses; ağır, metalik kılıç.
            controller.ConfigureSounds(new BossController.BossSounds
            {
                telegraph = Core.Audio.SfxId.BossTelegraph,
                swing = Core.Audio.SfxId.KnightSwing,
                charge = Core.Audio.SfxId.None,
                enrage = Core.Audio.SfxId.KnightRage,
                deathRoar = Core.Audio.SfxId.None,
                hurt = Core.Audio.SfxId.KnightHurt,
                death = Core.Audio.SfxId.KnightDeath,
            });
            controller.ConfigureKnightVfx(CursedKnightVfx());
            boss.AddComponent<BossShield>();
            var animations = boss.GetComponent<BossAnimationDriver>();
            // 8 karelik kılıç savurması: 0-3 kılıcı kaldırır (uyarı boyunca 3. karede bekler), 4. karede iner.
            animations.Configure(SandboxSceneBuilder.EnemyFrames(CursedKnightFolder, CursedKnightPrefix, "attack"), 3, 4);
            // Atılma duruşu: hayalet yansımaların görseli (BossAnimationDriver.PoseFacing).
            animations.ConfigureCharge(SandboxSceneBuilder.EnemyFrames(CursedKnightFolder, CursedKnightPrefix, "lunge"));
            // Hayaletleri ve kılıç yağmurunu büyüyle çağırır; zinciri fırlatır; kalkanı fırlatır.
            var cast = SandboxSceneBuilder.EnemyFrames(CursedKnightFolder, CursedKnightPrefix, "cast");
            animations.ConfigureClip(BossAttack.PhantomStrike, cast, 3, 4);
            animations.ConfigureClip(BossAttack.BladeRain, cast, 3, 4);
            animations.ConfigureClip(BossAttack.SoulChain, SandboxSceneBuilder.EnemyFrames(CursedKnightFolder, CursedKnightPrefix, "throw"), 4, 6);
            animations.ConfigureClip(BossAttack.ShieldThrow, SandboxSceneBuilder.EnemyFrames(CursedKnightFolder, CursedKnightPrefix, "throw"), 4, 6);
            // Öfke: kızıl nabız, büyüme, parıltı, ışık ve buhar.
            boss.AddComponent<BossRage>().Configure(boss.transform.Find("Sprite").GetComponent<SpriteRenderer>(),
                LightingBuilder.UnlitMaterial(), new Vector2(0f, -0.6f));
            BindBossDefinition(boss, "CursedKnight");
            return SandboxSceneBuilder.SavePrefab(boss, path);
        }

        /// <summary>
        /// Lanetli Şövalye'nin PixelLab efektleri (vfx_workbench; Enemies/CursedKnight/Effects): kılıç yankısı, hayalet
        /// izi ve dumanı, kılıç mührü ve saplanması, zincir ucu, lanet kafatasları; düşen hayalet kılıç ve zincir halkası.
        /// </summary>
        public static KnightVfx CursedKnightVfx() => new KnightVfx
        {
            echoSlash = EffectFrames(CursedKnightFolder, "echo_slash"),
            phantomDash = EffectFrames(CursedKnightFolder, "phantom_dash"),
            phantomPoof = EffectFrames(CursedKnightFolder, "phantom_poof"),
            bladeSigil = EffectFrames(CursedKnightFolder, "blade_sigil"),
            bladeImpact = EffectFrames(CursedKnightFolder, "blade_impact"),
            chainHead = EffectFrames(CursedKnightFolder, "chain_head"),
            hexSkulls = EffectFrames(CursedKnightFolder, "hex_skulls"),
            ghostBlade = AssetDatabase.LoadAssetAtPath<Sprite>(
                $"{SandboxSceneBuilder.EnemyFramesFolder}{CursedKnightFolder}/Effects/ghost_blade.png"),
            chainLink = AssetDatabase.LoadAssetAtPath<Sprite>(
                $"{SandboxSceneBuilder.EnemyFramesFolder}{CursedKnightFolder}/Effects/chain_link.png"),
            material = LightingBuilder.UnlitMaterial(),
            silhouette = LightingBuilder.SilhouetteMaterial(),
        };

        /// <summary>Lanetli Şövalye'nin değerleri (ilk kurulumda asset'e yazılır; sonra Düşman Ayarları'ndan düzenlenir).</summary>
        public static KnightTuning CursedKnightValues() => new KnightTuning
        {
            frontShield = true,
            shieldPassThrough = 0.2f,
            shieldArc = 140f,
            enragedSpeedMultiplier = 1.25f,
            echoCount = 1,
            enragedEchoCount = 2,
            echoDelay = 0.7f,
            echoDamage = 20,
            phantomCount = 2,
            enragedPhantomCount = 3,
            phantomDistance = 2.6f,
            phantomDamage = 25,
            phantomDashSeconds = 0.25f,
            bladeCount = 6,
            enragedBladeCount = 9,
            bladeInterval = 0.35f,
            bladeFallDelay = 0.8f,
            bladeRadius = 0.8f,
            bladeDamage = 20,
            hexSeconds = 5f,
            hexBonus = 0.2f,
            chainSpeed = 11f,
            chainLength = 3f,
            chainSeconds = 3.5f,
            chainYankDamage = 5,
            throwDamage = 30,
            throwDistance = 7f,
            throwSpeed = 12f,
        };

        public const string BossDefinitionFolder = "Assets/_Project/Data/Bosses";
        public static string BossDefinitionPath(string id) => $"{BossDefinitionFolder}/{id}.asset";

        /// <summary>
        /// Boss'un Unity'den düzenlenen değerleri (Data/Bosses/&lt;id&gt;.asset): yoksa koddaki varsayılanlarla kurulur, varsa
        /// dokunulmaz; prefab'ın BossController'ı bu asset'i okur.
        /// </summary>
        internal static void BindBossDefinition(GameObject boss, string id)
        {
            var controller = boss.GetComponent<BossController>();
            var path = BossDefinitionPath(id);
            var definition = AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
            if (definition == null)
            {
                SandboxSceneBuilder.EnsureFolder(BossDefinitionFolder);
                definition = ScriptableObject.CreateInstance<BossDefinition>();
                controller.FillDefinition(definition);
                AssetDatabase.CreateAsset(definition, path);
                AssetDatabase.SaveAssetIfDirty(definition);
            }
            controller.SetDefinition(definition);
            EncounterTexts.FillMissing();
        }

        /// <summary>Sarsıntı patlamasının genişliği (piksel): sütunun genişliğine ölçeklenir.</summary>
        public const float StompBurstPixels = 85f;

        /// <summary>Minotor'un balta vuruşunun hızı (kare/sn; kare süreleri verilmeyen klipler için).</summary>
        public const float MinotaurAttackFps = 18f;

        /// <summary>
        /// Balta vuruşunun kare süreleri (sn): 0-3 kalkış (tepeye yaklaştıkça yavaşlar), 4 iniş (bir an kalır),
        /// 5-7 toparlanış (yavaşlayarak). İnişe kadar 0.27 sn: 0.7 sn uyarının kalanında balta tepede bekler.
        /// </summary>
        public static readonly float[] MinotaurAttackFrameSeconds = { 0.05f, 0.06f, 0.07f, 0.09f, 0.14f, 0.07f, 0.08f, 0.1f };

        /// <summary>Balta yere inince kamera sarsıntısının gücü (birim).</summary>
        public const float MinotaurAxeShake = 0.12f;

        /// <summary>Sarsıntının her dalgasında kamera sarsıntısının gücü (birim).</summary>
        public const float MinotaurStompShake = 0.08f;

        /// <summary>Sarsıntı dalgasının sütun boyunca ilerleme hızı (birim/sn): 8 birimlik sütunu ~0.67 sn'de geçer.</summary>
        public const float MinotaurStompWaveSpeed = 12f;

        /// <summary>Minotor'un özel saldırıları arası (duraksamadan sonra; arada normal vuruş).</summary>
        public const float MinotaurSpecialCooldown = 3f;

        /// <summary>Yönlü kareli boss gövdesi (kaydetmez): ağır, geri tepmeden etkilenmez, koşu ve saldırı kareleri.</summary>
        internal static GameObject CreateDirectionalBoss(string objectName, string folder, string prefix,
            string bossName, int maxHealth, float mass, Vector2 feetOffset, BossTuning tuning)
        {
            var idle = SandboxSceneBuilder.EnemyFrames(folder, prefix, "idle");
            var run = SandboxSceneBuilder.EnemyFrames(folder, prefix, "run");
            var attack = SandboxSceneBuilder.EnemyFrames(folder, prefix, "attack");

            var boss = new GameObject(objectName);
            var body = boss.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = boss.AddComponent<CircleCollider2D>();
            collider.radius = 0.6f;
            collider.offset = feetOffset;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(boss.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = idle.Length > 0 ? Facing8.Slice(idle, Facing8.South)[0] : null;
            renderer.sortingOrder = 4;

            boss.AddComponent<Health>().Configure(maxHealth, Faction.Enemy, 0.1f);
            var controller = boss.AddComponent<BossController>();
            controller.Configure(bossName, maxHealth);
            if (tuning != null)
                controller.SetTuning(tuning);
            var animator = boss.AddComponent<SpriteFrameAnimator>();
            animator.Configure(renderer, idle, run);
            animator.SetRunSpeed(SandboxSceneBuilder.EnemyRunFps, 1.6f);
            boss.AddComponent<BossAnimationDriver>().Configure(attack);
            // Yere vuruş şok dalgası ve taşları, hücum toz izi ve duvara çarpma.
            boss.AddComponent<BossEffects>().Configure(LightingBuilder.UnlitMaterial(), 52f, feetOffset);
            boss.AddComponent<HitFlash>();
            boss.AddComponent<DeathHandler>().Configure(1f, controller);
            return boss;
        }

        private static GameObject CreateChestPrefab(string path) => SandboxSceneBuilder.SavePrefab(BuildChest("Chest"), path);

        /// <summary>Mimik sandık: normal sandığın aynısı; açılmak istenince mimik düşmanı canlanır (MimicChest).</summary>
        public static GameObject CreateMimicChestPrefab(string root)
        {
            var chest = BuildChest("MimicChest");
            chest.AddComponent<MimicChest>().Configure(SandboxSceneBuilder.CreateMimicPrefab(root));
            return SandboxSceneBuilder.SavePrefab(chest, MimicChestPrefabPath(root));
        }

        private static GameObject BuildChest(string name)
        {
            var chest = new GameObject(name);
            var collider = chest.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.8f, 0.8f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(chest.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(ChestSpritePath);
            renderer.sortingOrder = 3;

            chest.AddComponent<Chest>().Configure(renderer, SandboxSceneBuilder.LoadSprite(ChestOpenSpritePath));
            LightingBuilder.AddGlow(chest.transform, "Glow", LightingBuilder.ChestGlowColor, 1.6f, 0.6f, Vector2.zero);
            return chest;
        }

        /// <summary>
        /// Saklı Zenginlik'in görünmez sandığı: sandıkla aynı görsel ama gizli ve ışıksız, yerini soluk bir parıltı
        /// belli eder; tek kılıç vuruşuyla açılır.
        /// </summary>
        private static GameObject CreateHiddenChestPrefab(string path)
        {
            var chest = new GameObject("HiddenChest");
            var collider = chest.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.8f, 0.8f);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(chest.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(ChestSpritePath);
            renderer.sortingOrder = 3;

            chest.AddComponent<Chest>().Configure(renderer, SandboxSceneBuilder.LoadSprite(ChestOpenSpritePath));
            chest.AddComponent<Health>().Configure(1, Faction.Enemy, 0f);
            var sparkle = HiddenChest.CreateSparkle(chest.transform, LightingBuilder.UnlitMaterial(), renderer.sortingOrder + 1);
            chest.AddComponent<HiddenChest>().Configure(renderer, sparkle);
            return SandboxSceneBuilder.SavePrefab(chest, path);
        }

        /// <summary>Normal duvar gibi görünen, tek kılıç vuruşuyla kırılan duvar (gizli oda kapısı).</summary>
        public static string BreakablePrefabPath(string root, string name) => $"{root}/Prefabs/Breakable_{name}.prefab";

        /// <summary>Kırılabilir eşyalar: çizim, kırılınca saçılan parçaların rengi ve sesi (fıçı ve kasa tahta, küp ve
        /// testi çömlek; renkler çizimlerin ana tonu).</summary>
        private static readonly (string name, Color debris, Core.Audio.SfxId sound)[] Breakables =
        {
            ("barrel_a", new Color(0.55f, 0.36f, 0.22f), Core.Audio.SfxId.Breakable),
            ("barrel_b", new Color(0.6f, 0.4f, 0.26f), Core.Audio.SfxId.Breakable),
            ("pot", new Color(0.72f, 0.4f, 0.16f), Core.Audio.SfxId.PotBreak),
            ("jug", new Color(0.72f, 0.62f, 0.48f), Core.Audio.SfxId.PotBreak),
        };

        private const string LitSpriteMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

        private static GameObject[] CreateBreakablePrefabs(string root) =>
            CreateBreakablePrefabs(root, Breakables, DungeonTilesBuilder.BreakablePropPath);

        /// <summary>Biyomun kırılabilir eşyaları (tapınak: RegionContentBuilder, SHA-273).</summary>
        internal static GameObject[] CreateBreakablePrefabs(string root,
            (string name, Color debris, Core.Audio.SfxId sound)[] breakables, System.Func<string, string> spritePath)
        {
            var litMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitSpriteMaterialPath);
            var prefabs = new GameObject[breakables.Length];
            for (var i = 0; i < breakables.Length; i++)
            {
                var (name, debrisColor, sound) = breakables[i];
                var prop = new GameObject("Breakable_" + name);
                var collider = prop.AddComponent<BoxCollider2D>();
                collider.isTrigger = true;
                collider.size = new Vector2(0.8f, 0.9f);
                prop.AddComponent<Health>().Configure(1, Faction.Enemy, 0f);

                var spriteGo = new GameObject("Sprite");
                spriteGo.transform.SetParent(prop.transform, false);
                var renderer = spriteGo.AddComponent<SpriteRenderer>();
                renderer.sprite = SandboxSceneBuilder.LoadSprite(spritePath(name));
                // Eskiden süs katmanındaki karoydu: aynı katta çizilir.
                renderer.sortingOrder = 2;

                var debris = BreakableProp.CreateDebris(prop.transform, litMaterial, debrisColor, 3);
                prop.AddComponent<BreakableProp>().Configure(renderer, debris, sound);
                prefabs[i] = SandboxSceneBuilder.SavePrefab(prop, BreakablePrefabPath(root, name));
            }
            return prefabs;
        }

        private static GameObject CreateSecretWallPrefab(string path)
        {
            var wall = new GameObject("SecretWall");
            wall.AddComponent<BoxCollider2D>().size = Vector2.one;
            wall.AddComponent<Health>().Configure(1, Faction.Enemy, 0f);
            wall.AddComponent<SecretWall>();
            // Görünüşü ve gölgesi haritadaki duvar karosundan gelir (kapı kaya gibi çizilir); burada yalnızca ipucu var.
            var crack = new GameObject("Crack");
            crack.transform.SetParent(wall.transform, false);
            var renderer = crack.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(SecretCrackSpritePath);
            renderer.sortingOrder = SecretCrackSortingOrder;

            return SandboxSceneBuilder.SavePrefab(wall, path);
        }

        /// <summary>
        /// Ölüm meleği: bekleme animasyonu, soluk mavi ışık, yanına gelince "[E] Konuş", konuşunca başının üstünde söz.
        /// </summary>
        /// <summary>
        /// Kan sunağı: katı (üstünden geçilmez), yanına gelince "[E] Kan sun" yazar; kırmızı soluk ışık. Kullanınca kan
        /// kurur (gri), ışığı söner.
        /// </summary>
        private static GameObject CreateAltarPrefab(string path, string root)
        {
            var altar = BuildShrine("BloodAltar", AltarSpritePath, BloodAltar.PromptText, AltarGlowColor, root,
                out var body, out var prompt, out var glow);
            altar.AddComponent<BloodAltar>().Configure(body, prompt, glow);
            return SandboxSceneBuilder.SavePrefab(altar, path);
        }

        /// <summary>Yerdeki can iksiri: HUD simgesi yerde yarım karo boyunda, kırmızı soluk ışıkla.</summary>
        private static GameObject CreatePotionPrefab(string path)
        {
            var potion = new GameObject("PotionPickup");
            var collider = potion.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.35f;
            var visual = new GameObject("Sprite");
            visual.transform.SetParent(potion.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = HudBuilder.HudSprite(HudBuilder.PotionIconPath);
            renderer.sortingOrder = 2;
            if (renderer.sprite != null)
                visual.transform.localScale = Vector3.one * (0.6f / Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y));
            potion.AddComponent<PotionPickup>().Configure(visual.transform);
            LightingBuilder.AddGlow(potion.transform, "Glow", AltarGlowColor, 1.1f, 0.6f, Vector2.zero);
            return SandboxSceneBuilder.SavePrefab(potion, path);
        }

        /// <summary>
        /// Lanetli sandık: sunak gibi katı, mora boyalı sandık; yanına gelince laneti yazar. Silah havuzu ganimet
        /// takımlarının silahları; Sandbox'ta da kullanılır (yerdeki parça prefab'ı yoksa kurulur).
        /// </summary>
        public static GameObject CreateCursedChestPrefab(string root)
        {
            var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(EquipmentPickupPrefabPath(root));
            if (pickup == null)
                pickup = CreateEquipmentPickupPrefab(root, EquipmentPickupPrefabPath(root));
            var chest = BuildShrine("CursedChest", CursedChestSpritePath, string.Empty, CursedGlowColor, root,
                out var body, out var prompt, out var glow);
            prompt.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            // Asalar da (büyücüye; CursedChest oyuncunun sınıfına göre seçer).
            var weapons = EquipmentBuilder.LootSets().Concat(EquipmentBuilder.MageGear())
                .Where(e => e != null && e.slot == Gameplay.Equipment.EquipmentSlot.Weapon).ToArray();
            chest.AddComponent<CursedChest>().Configure(body, SandboxSceneBuilder.LoadSprite(CursedChestOpenSpritePath), prompt, glow,
                weapons, pickup);
            return SandboxSceneBuilder.SavePrefab(chest, CursedChestPrefabPath(root));
        }

        /// <summary>Meydan okuma taşı: sunak gibi katı, "[E] Meydan oku"; sürerken üstünde dalga yazar, mavi ışık.</summary>
        private static GameObject CreateChallengePrefab(string path, string root)
        {
            var shrine = BuildShrine("ChallengeShrine", ChallengeSpritePath, ChallengeShrine.PromptText, ChallengeGlowColor, root,
                out var body, out var prompt, out var glow);
            shrine.AddComponent<ChallengeShrine>().Configure(body, prompt, glow);
            return SandboxSceneBuilder.SavePrefab(shrine, path);
        }

        /// <summary>Oda kenarındaki etkileşimli taş nesne: etkileşim tetikleyicisi, katı çekirdek, görsel, yazı, ışık.</summary>
        private static GameObject BuildShrine(string name, string spritePath, string promptText, Color glowColor, string root,
            out SpriteRenderer body, out TMPro.TextMeshPro prompt, out UnityEngine.Rendering.Universal.Light2D glow)
        {
            var shrine = new GameObject(name);
            var trigger = shrine.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.7f;
            var solid = new GameObject("Solid");
            solid.transform.SetParent(shrine.transform, false);
            solid.AddComponent<CircleCollider2D>().radius = 0.35f;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(shrine.transform, false);
            body = visual.AddComponent<SpriteRenderer>();
            body.sprite = SandboxSceneBuilder.LoadSprite(spritePath);
            body.sortingOrder = 3;

            prompt = WorldText(shrine.transform, "Prompt", promptText, root, new Vector3(0f, -0.85f, 0f), 1.6f);
            glow = LightingBuilder.AddGlow(shrine.transform, "Glow", glowColor, 1.8f, 0.7f, new Vector2(0f, 0.2f));
            return shrine;
        }

        private static GameObject CreateDeathAngelPrefab(string path, string root)
        {
            var angel = new GameObject("DeathAngel");
            var collider = angel.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.5f;

            var frames = new List<Sprite>();
            for (var i = 0; ; i++)
            {
                var frame = AssetDatabase.LoadAssetAtPath<Sprite>($"{DeathAngelFolder}death_angel_idle_{i}.png");
                if (frame == null)
                    break;
                frames.Add(frame);
            }
            var visual = new GameObject("Sprite");
            visual.transform.SetParent(angel.transform, false);
            var body = visual.AddComponent<SpriteRenderer>();
            body.sprite = frames.Count > 0 ? frames[0] : null;
            body.sortingOrder = 4;

            var prompt = WorldText(angel.transform, "Prompt", DeathAngel.PromptText, root, new Vector3(0f, -0.6f, 0f), 1.6f);
            var speech = WorldText(angel.transform, "Speech", string.Empty, root, new Vector3(0f, 0.95f, 0f), 1.5f);
            speech.rectTransform.sizeDelta = new Vector2(4.5f, 1f);
            speech.textWrappingMode = TextWrappingModes.Normal;
            speech.color = new Color(0.85f, 0.92f, 1f);

            var glow = LightingBuilder.AddGlow(angel.transform, "Glow", DeathAngelGlowColor, 2.2f, 0.7f, new Vector2(0f, 0.2f));
            angel.AddComponent<DeathAngel>().Configure(body, frames.ToArray(), prompt, speech, glow);
            return SandboxSceneBuilder.SavePrefab(angel, path);
        }

        /// <summary>Dünyada duran küçük piksel yazı (ör. "[E] Konuş").</summary>
        private static TextMeshPro WorldText(Transform parent, string name, string text, string root, Vector3 position, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var label = go.AddComponent<TextMeshPro>();
            label.font = DamageFontBuilder.GetOrCreatePrompt(root);
            label.fontSize = size;
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(4f, 0.5f);
            label.sortingOrder = 50;
            return label;
        }

        /// <summary>Yere düşen para: 4 karede dönen 11 px para, hafif sarı parıltı, toplanınca "tın" sesi.</summary>
        private static GameObject CreateGoldPickupPrefab(string path)
        {
            var coin = new GameObject("GoldPickup");
            var visual = new GameObject("Sprite");
            visual.transform.SetParent(coin.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 2;
            var frames = new Sprite[CoinFrameCount];
            for (var i = 0; i < frames.Length; i++)
                frames[i] = SandboxSceneBuilder.LoadSprite($"{CoinFramesFolder}coin_{i}.png");
            renderer.sprite = frames[0];

            coin.AddComponent<GoldPickup>().Configure(renderer, frames, AssetDatabase.LoadAssetAtPath<AudioClip>(CoinSoundPath));
            LightingBuilder.AddGlow(coin.transform, "Glow", CoinGlowColor, 0.6f, 0.4f, Vector2.zero);
            return SandboxSceneBuilder.SavePrefab(coin, path);
        }

        /// <summary>Özellik küresinin görseli: menüdeki Yetenekler simgesi (yetenek ağacı), yerde bir karo boyunda.</summary>
        public const string UpgradeOrbSpritePath = HudBuilder.HudArtFolder + "menu_skills.png";
        public static readonly Color UpgradeOrbGlowColor = new Color(1f, 0.82f, 0.35f);

        /// <summary>Özellik küresi: elitten %1, boss'tan her zaman düşer; üstünden geçilince yükseltme seçimi açılır.</summary>
        private static GameObject CreateUpgradeOrbPrefab(string path)
        {
            var orb = new GameObject("UpgradeOrb");
            var collider = orb.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.4f;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(orb.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = HudBuilder.HudSprite(UpgradeOrbSpritePath);
            renderer.sortingOrder = 2;
            if (renderer.sprite != null)
                visual.transform.localScale = Vector3.one / Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);

            orb.AddComponent<UpgradeOrbPickup>().Configure(visual.transform);
            LightingBuilder.AddGlow(orb.transform, "Glow", UpgradeOrbGlowColor, 1.6f, 1f, Vector2.zero);
            return SandboxSceneBuilder.SavePrefab(orb, path);
        }

        public static string RelicPrefabPath(string root) => root + "/Prefabs/RelicPickup.prefab";
        public static string OraclePrefabPath(string root) => root + "/Prefabs/OracleStone.prefab";
        public static string RuinPortalPrefabPath(string root) => root + "/Prefabs/RuinPortal.prefab";
        /// <summary>Kayıp Harabeler'in ışınlanma kapısı (PixelLab, 32 px: taş halka, turkuaz girdap).</summary>
        public const string RuinPortalSpritePath = "Assets/_Project/Art/Biomes/Dungeon/ruin_portal.png";

        /// <summary>Işınlanma kapısı: yerde taş halka (oyuncunun altında çizilir), titreyen turkuaz ışık.</summary>
        private static GameObject CreateRuinPortalPrefab(string path)
        {
            var portal = new GameObject("RuinPortal");
            var collider = portal.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.4f;
            var visual = new GameObject("Sprite");
            visual.transform.SetParent(portal.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(RuinPortalSpritePath);
            renderer.sortingOrder = 0;
            portal.AddComponent<RuinPortal>();
            var light = LightingBuilder.AddGlow(portal.transform, "Glow", RuinPortal.PortalColor, 2.2f, 1.1f, Vector2.zero);
            light.gameObject.AddComponent<LightFlicker>().Configure(0.25f, 0.1f, 2f);
            return SandboxSceneBuilder.SavePrefab(portal, path);
        }
        /// <summary>Kehanet Taşı (PixelLab, 48 px; meydan okuma taşının tarzında).</summary>
        public const string OracleSpritePath = "Assets/_Project/Art/Biomes/Dungeon/oracle_stone.png";
        public static readonly Color OracleGlowColor = new Color(0.72f, 0.4f, 1f);

        /// <summary>Kehanet Taşı: sunak gibi katı, "[E] Kehanete dokun", mor ışık.</summary>
        private static GameObject CreateOraclePrefab(string path, string root)
        {
            var stone = BuildShrine("OracleStone", OracleSpritePath, OracleStone.PromptText, OracleGlowColor, root,
                out var body, out var prompt, out var glow);
            stone.AddComponent<OracleStone>().Configure(body, prompt, glow);
            return SandboxSceneBuilder.SavePrefab(stone, path);
        }

        /// <summary>Kayıp Yadigârların görselleri (PixelLab, 20 px), RelicBonus sırasıyla: sandalet, kabza, muska.</summary>
        public static readonly string[] RelicSpritePaths =
        {
            "Assets/_Project/Art/Generated/relic_speed.png",
            "Assets/_Project/Art/Generated/relic_damage.png",
            "Assets/_Project/Art/Generated/relic_health.png",
        };

        public static readonly Color RelicGlowColor = new Color(1f, 0.78f, 0.35f);
        /// <summary>Saklı Zenginlik'te yadigârın yerine harita parçası (PixelLab, 20 px).</summary>
        public const string MapFragmentSpritePath = "Assets/_Project/Art/Generated/map_fragment.png";

        /// <summary>Kayıp Yadigâr: süzülen kadim eşya, sıcak altın parıltı; üstünden geçince alınır.</summary>
        public static GameObject CreateRelicPrefab(string path)
        {
            var relic = new GameObject("RelicPickup");
            var collider = relic.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.45f;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(relic.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            var sprites = System.Array.ConvertAll(RelicSpritePaths, SandboxSceneBuilder.LoadSprite);
            renderer.sprite = sprites[0];
            renderer.sortingOrder = 2;

            relic.AddComponent<RelicPickup>().Configure(renderer, sprites, SandboxSceneBuilder.LoadSprite(MapFragmentSpritePath));
            LightingBuilder.AddGlow(relic.transform, "Glow", RelicGlowColor, 2f, 1.2f, Vector2.zero);
            return SandboxSceneBuilder.SavePrefab(relic, path);
        }

        private static GameObject CreateScrollPickupPrefab(string path)
        {
            var scroll = new GameObject("ScrollPickup");
            var collider = scroll.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.4f;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(scroll.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SandboxSceneBuilder.LoadSprite(ScrollSpritePath);
            renderer.sortingOrder = 2;

            scroll.AddComponent<ScrollPickup>().Configure(visual.transform);
            LightingBuilder.AddGlow(scroll.transform, "Glow", Color.white, 1.3f, 0.8f, Vector2.zero);
            return SandboxSceneBuilder.SavePrefab(scroll, path);
        }

        /// <summary>
        /// Yerdeki silah/kalkan: oyuncu yaklaşınca altında "[E] Al: ..." yazısı çıkar (PlayerInteractor odaklayınca).
        /// Görseli parça takılınca atanır; parıltı dikkat çeksin diye sıcak beyaz.
        /// </summary>
        /// <summary>
        /// Yere dikilen Meteorit Kalkan: katı çarpıştırıcı (düşmanı durdurur), canı var (yıkılabilir), yaklaşınca
        /// altında "[E] Al: ..." yazar. Görseli dikilince kalkanın ön yüzü olur.
        /// </summary>
        /// <summary>Yere dikilen Meteorit Kalkan'ın göktaşı barikatı (PixelLab).</summary>
        public const string MeteoriteWallSpritePath = "Assets/_Project/Art/Generated/meteorite_wall.png";
        /// <summary>Barikat çiziminin ölçeği: bir karodan biraz dar görünsün.</summary>
        public const float MeteoriteWallPixelsPerUnit = 32f;

        /// <summary>Barikat çizimini yükler; ölçeği ve alt-orta pivotu farklıysa ayarlayıp yeniden import eder.</summary>
        public static Sprite MeteoriteWallSprite()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(MeteoriteWallSpritePath);
            if (importer != null && (!Mathf.Approximately(importer.spritePixelsPerUnit, MeteoriteWallPixelsPerUnit)
                || importer.spritePivot != new Vector2(0.5f, 0f)))
            {
                importer.spritePixelsPerUnit = MeteoriteWallPixelsPerUnit;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                importer.SetTextureSettings(settings);
                importer.spritePivot = new Vector2(0.5f, 0f);
                importer.SaveAndReimport();
            }
            return SandboxSceneBuilder.LoadSprite(MeteoriteWallSpritePath);
        }

        internal static GameObject CreateShieldWallPrefab(string root, string path)
        {
            var wallGo = new GameObject("ShieldWall");
            var collider = wallGo.AddComponent<BoxCollider2D>();
            // Barikat taşının tabanı kadar (taş ~0.94 birim; 1 hücrelik koridora sığsın).
            collider.size = ShieldWallPlacer.WallSize;
            collider.offset = new Vector2(0f, -0.05f);
            wallGo.AddComponent<Health>().Configure(ShieldWallHealth, Faction.Player, 0f);

            // Barikat tabanı çarpışma kutusunun altına oturur (pivot alt-orta).
            var visual = new GameObject("Sprite");
            visual.transform.SetParent(wallGo.transform, false);
            visual.transform.localPosition = new Vector3(0f, collider.offset.y - collider.size.y / 2f, 0f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 4;

            var promptGo = new GameObject("Prompt");
            promptGo.transform.SetParent(wallGo.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            var prompt = promptGo.AddComponent<TextMeshPro>();
            prompt.font = DamageFontBuilder.GetOrCreatePrompt(root);
            prompt.fontSize = 1.6f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.rectTransform.sizeDelta = new Vector2(4f, 0.5f);
            prompt.sortingOrder = 50;
            prompt.text = "[E]";

            wallGo.AddComponent<HitFlash>();
            wallGo.AddComponent<ShieldWall>().Configure(renderer, prompt, MeteoriteWallSprite());
            promptGo.SetActive(false);
            return SandboxSceneBuilder.SavePrefab(wallGo, path);
        }

        /// <summary>Yere dikilen kalkanın canı.</summary>
        public const int ShieldWallHealth = 60;

        internal static GameObject CreateEquipmentPickupPrefab(string root, string path)
        {
            var pickupGo = new GameObject("EquipmentPickup");
            var collider = pickupGo.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.3f;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(pickupGo.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 3;

            var promptGo = new GameObject("Prompt");
            promptGo.transform.SetParent(pickupGo.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            var prompt = promptGo.AddComponent<TextMeshPro>();
            prompt.font = DamageFontBuilder.GetOrCreatePrompt(root);
            prompt.fontSize = 1.6f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.rectTransform.sizeDelta = new Vector2(4f, 0.5f);
            prompt.sortingOrder = 50;
            prompt.text = "[E]";

            pickupGo.AddComponent<DropToss>();
            pickupGo.AddComponent<EquipmentPickup>().Configure(renderer, prompt, LightingBuilder.SilhouetteMaterial());
            LightingBuilder.AddGlow(pickupGo.transform, "Glow", new Color(1f, 0.92f, 0.75f), 1.1f, 0.7f, Vector2.zero);
            promptGo.SetActive(false);
            return SandboxSceneBuilder.SavePrefab(pickupGo, path);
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
            renderer.sortingOrder = 1;

            trap.AddComponent<Trap>().SetSprites(renderer, SandboxSceneBuilder.LoadSprite(TrapSpritePath),
                SandboxSceneBuilder.LoadSprite(TrapFiredSpritePath));
            return SandboxSceneBuilder.SavePrefab(trap, path);
        }

        private static void BuildLootToast(GameObject canvas, DungeonRun run) =>
            HudBuilder.BuildLootToast(canvas, run, HudBuilder.PixelFont(), SandboxSceneBuilder.LoadSprite(ScrollSpritePath));

        /// <summary>
        /// Çukur katmanı: zeminin üstünde, tetikleyici çarpışmalı (içinden geçilir; ayak girince düşülür).
        /// Tile setine çukur tile'ı da eklenir.
        /// </summary>
        private static UnityEngine.Tilemaps.Tilemap BuildPits(Transform grid, MapTileSet tileSet)
        {
            tileSet.pit = SandboxSceneBuilder.GetOrCreateTile(SandboxSceneBuilder.TilesFolder(SandboxSceneBuilder.DefaultRoot) + "/Pit.asset",
                SandboxSceneBuilder.LoadSprite(PitSpritePath), UnityEngine.Tilemaps.Tile.ColliderType.Grid);
            EditorUtility.SetDirty(tileSet);
            AssetDatabase.SaveAssetIfDirty(tileSet);

            var pits = SandboxSceneBuilder.CreateTilemap(grid, "Pits", 1);
            pits.gameObject.AddComponent<UnityEngine.Tilemaps.TilemapCollider2D>().isTrigger = true;
            pits.gameObject.AddComponent<PitHazard>();
            return pits;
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
            // Çıkış açılınca (tüm düşmanlar ölünce) yanan mavimsi ışık: uzaktan bulunabilsin.
            LightingBuilder.AddGlow(exit.transform, "Glow", LightingBuilder.ExitGlowColor, 3f, 1.2f, Vector2.zero);

            return SandboxSceneBuilder.SavePrefab(exit, path);
        }
    }
}
