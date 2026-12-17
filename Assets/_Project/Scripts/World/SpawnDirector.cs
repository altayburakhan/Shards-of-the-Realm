using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// SpawnPlanner'ın planını sahnede gerçek nesnelere çevirir: düşmanlar, sandıklar, tuzaklar, yerdeki parşömenler.
    /// Ölen düşmanlar şansa bağlı olarak parşömen ve silah/kalkan düşürür (elitler daha sık); ganimet ölüm yerinden
    /// yakındaki bir noktaya savrulur (DropToss). Düşmanlar ve açılan sandıklar altın paraları saçar (GoldDrops).
    /// Her yeni bölümde eski bölümün nesnelerini temizler. Elit düşmanlar elementlerinin efektini alır (EnemyElite).
    /// Gizli odaların kapısına kırılabilir duvar koyar; odadaki nesneler (sandık) duvar kırılana kadar gizli kalır,
    /// kırılınca oda haritada açılır (MapTilePainter.Reveal).
    /// </summary>
    public class SpawnDirector : MonoBehaviour
    {
        [Tooltip("Düşman türleri; plandaki Variant bu listenin sırasıdır (0 = İskelet, 1 = Goblin).")]
        [SerializeField] private GameObject[] enemyPrefabs = new GameObject[0];
        [SerializeField] private GameObject chestPrefab;
        [Tooltip("Mimik sandık (MimicChest): 4. bölümden itibaren normal sandıkların bir kısmı.")]
        [SerializeField] private GameObject mimicChestPrefab;
        [SerializeField] private GameObject trapPrefab;
        [Tooltip("Yerdeki / düşmandan düşen parşömen.")]
        [SerializeField] private GameObject scrollPickupPrefab;
        [Tooltip("Özellik küresi (UpgradeOrbPickup): elitten %1, boss'tan her zaman düşer.")]
        [SerializeField] private GameObject upgradeOrbPrefab;
        [Tooltip("Gizli oda kapısını kapatan kırılabilir duvar.")]
        [SerializeField] private GameObject secretWallPrefab;
        [Tooltip("Duvar dibine konan kırılabilir fıçı/küp/testi çeşitleri (BreakableProp); hücreye göre biri seçilir.")]
        [SerializeField] private GameObject[] breakablePrefabs = new GameObject[0];
        [Tooltip("Saklı Zenginlik'in görünmez, kılıçla açılan sandığı (HiddenChest).")]
        [SerializeField] private GameObject hiddenChestPrefab;
        [SerializeField] private MapTilePainter painter;
        [Tooltip("Düşmanlara oyuncuya giden yolu gösterir (boşsa dümdüz yürürler).")]
        [SerializeField] private PlayerFlowField navigation;
        [Tooltip("Yerde bulunabilecek ve düşmanlardan düşebilecek parşömenler.")]
        [SerializeField] private List<ScrollDefinition> lootTable = new List<ScrollDefinition>();
        [Tooltip("Yerdeki silah/kalkan (E ile alınır).")]
        [SerializeField] private GameObject equipmentPickupPrefab;
        [Tooltip("Düşmanlardan ve bosstan düşebilecek silah ve kalkanlar.")]
        [SerializeField] private List<EquipmentDefinition> equipmentPool = new List<EquipmentDefinition>();

        [Tooltip("Yere düşen para (GoldPickup).")]
        [SerializeField] private GameObject goldPickupPrefab;
        [Tooltip("Ölüm meleği (DeathAngel): bazı bölümlerde riskteki altını güvenceye alır.")]
        [SerializeField] private GameObject deathAngelPrefab;
        [Tooltip("Kan sunağı (BloodAltar): bazı bölümlerde, can karşılığı yükseltme seçimi.")]
        [SerializeField] private GameObject altarPrefab;
        [Tooltip("Meydan okuma taşı (ChallengeShrine): dalga dalga düşman, sonunda garanti parça.")]
        [SerializeField] private GameObject challengePrefab;
        [Tooltip("Can iksiri (PotionPickup): düşmanlardan, sandıklardan ve boss'tan düşer.")]
        [SerializeField] private GameObject potionPrefab;
        [Tooltip("Lanetli sandık (CursedChest): bazı bölümlerde, lanet karşılığı yüksek tierli silah.")]
        [SerializeField] private GameObject cursedChestPrefab;
        [Tooltip("Kayıp Yadigâr (Keşif Parşömeni): RelicPickup.")]
        [SerializeField] private GameObject relicPrefab;
        [Tooltip("Kayıp Harabeler'in ışınlanma kapısı: RuinPortal.")]
        [SerializeField] private GameObject portalPrefab;
        [Tooltip("Kehanet Taşı (Gizem Parşömeni): OracleStone.")]
        [SerializeField] private GameObject oraclePrefab;

        [Header("Elit düşman")]
        [Tooltip("Her elementin efekt kareleri (PixelLab): elitin arkasında ve önünde döngüyle oynar.")]
        [SerializeField] private List<EnemyElite.AuraFrames> eliteAuras = new List<EnemyElite.AuraFrames>();

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<Object> runtimeAssets = new List<Object>();
        private MapData currentMap;
        private ulong currentMapSeed;
        private int chestGoldDrops;

        public static readonly ulong TossStream = SeedHash.FromString("toss");
        /// <summary>Parşömen ölüm yerine daha yakın düşer; aynı düşmandan çıkan silahla üst üste binmesin.</summary>
        public const float ScrollTossDistance = 0.45f;
        public const float EquipmentTossDistance = 0.75f;

        /// <summary>Bu bölümde bir sandık açıldı (oyuncu değdi).</summary>
        public event System.Action<Chest> ChestOpened;
        /// <summary>Oyuncu yerden bir parşömen aldı.</summary>
        public event System.Action<ScrollDefinition> ScrollCollected;
        /// <summary>Özellik küresi alındı (DungeonRun yükseltme seçimini açar).</summary>
        public event System.Action UpgradeOrbCollected;

        public SpawnPlan LastPlan { get; private set; }
        /// <summary>Bu bölümde hâlâ yaşayan düşmanlar.</summary>
        public KillTracker Enemies { get; } = new KillTracker();
        public IReadOnlyList<ScrollDefinition> LootTable => lootTable;

        public void SetLootTable(IEnumerable<ScrollDefinition> scrolls)
        {
            lootTable = new List<ScrollDefinition>(scrolls);
        }
        public IReadOnlyList<GameObject> Spawned => spawned;
        public IReadOnlyList<EnemyElite.AuraFrames> EliteAuras => eliteAuras;

        public void SetEliteAuras(IEnumerable<EnemyElite.AuraFrames> auras) => eliteAuras = new List<EnemyElite.AuraFrames>(auras);
        public int EnemyPrefabCount => enemyPrefabs.Length;

        /// <summary>Şu anki düşman türleri (koşu başında sahnedeki: ilk bölgenin).</summary>
        public GameObject[] EnemyPrefabs => enemyPrefabs;
        public bool HasChestAndTrapPrefabs => chestPrefab != null && trapPrefab != null;
        public bool HasSecretWallPrefab => secretWallPrefab != null;
        public bool HasHiddenChestPrefab => hiddenChestPrefab != null;
        public bool HasScrollPickupPrefab => scrollPickupPrefab != null;
        public bool HasEquipmentPickupPrefab => equipmentPickupPrefab != null;
        public IReadOnlyList<EquipmentDefinition> EquipmentPool => equipmentPool;

        private List<EquipmentDefinition> classPool;
        private string classPoolFor;

        /// <summary>Oyuncunun sınıfı (sahnede sınıf yoksa savaşçı).</summary>
        public static string PlayerClass()
        {
            var loadout = FindAnyObjectByType<Gameplay.Player.PlayerClassLoadout>();
            return loadout != null ? loadout.ClassId : Core.PlayerClasses.Warrior;
        }

        /// <summary>
        /// Oyuncunun sınıfına düşebilen parçalar (SHA-38, SHA-112): büyücüye asa/odak ve büyücü giysileri, savaşçıya kılıç/kalkan ve savaşçı giysileri.
        /// Savaşçının havuzu eskisiyle aynı kalır (asa/odak zaten yoktu), düşmelerin rastgele akışı değişmez.
        /// </summary>
        private List<EquipmentDefinition> ClassPool
        {
            get
            {
                var playerClass = PlayerClass();
                if (classPool != null && classPoolFor == playerClass && classPool.Count <= equipmentPool.Count)
                    return classPool;
                classPoolFor = playerClass;
                classPool = equipmentPool.FindAll(item => item != null && item.FitsClass(playerClass));
                return classPool;
            }
        }

        public void SetEquipmentDrops(GameObject pickupPrefab, IEnumerable<EquipmentDefinition> pool)
        {
            equipmentPickupPrefab = pickupPrefab;
            equipmentPool = new List<EquipmentDefinition>(pool);
            classPool = null;
        }

        public void SetScrollPickupPrefab(GameObject prefab) => scrollPickupPrefab = prefab;
        public void SetMimicChestPrefab(GameObject prefab) => mimicChestPrefab = prefab;
        public bool HasMimicChestPrefab => mimicChestPrefab != null;
        public void SetUpgradeOrbPrefab(GameObject prefab) => upgradeOrbPrefab = prefab;
        public bool HasUpgradeOrbPrefab => upgradeOrbPrefab != null;

        public void SetGoldPickupPrefab(GameObject prefab) => goldPickupPrefab = prefab;

        public void SetDeathAngelPrefab(GameObject prefab) => deathAngelPrefab = prefab;
        public void SetAltarPrefab(GameObject prefab) => altarPrefab = prefab;
        public void SetChallengePrefab(GameObject prefab) => challengePrefab = prefab;
        public void SetPotionPrefab(GameObject prefab) => potionPrefab = prefab;
        public bool HasPotionPrefab => potionPrefab != null;

        /// <summary>Can iksirini yakına savurur.</summary>
        public PotionPickup DropPotion(Vector3 position, ulong tossSeed)
        {
            if (potionPrefab == null)
                return null;
            var instance = TossOut(potionPrefab, position, SeedHash.Combine(tossSeed, LootRoller.PotionStream), ScrollTossDistance);
            return instance != null ? instance.GetComponent<PotionPickup>() : null;
        }
        public bool HasChallengePrefab => challengePrefab != null;

        /// <summary>Bölümlerdeki düşman sayısının genel çarpanı (bölüm büyümesi, parşömen ve lanetin üstüne).</summary>
        public const float EnemyCountMultiplier = 1.3f;

        /// <summary>Meydan okuma dalgaları taşın bu uzaklığında çıkar.</summary>
        public const float ChallengeSpawnRadius = 2.5f;

        /// <summary>Bu bölüme meydan okuma taşını koyar (meleğin kuralıyla, avoid hücreleri dışında); yer ya da prefab yoksa null.</summary>
        public ChallengeShrine SpawnChallenge(MapData map, ulong mapSeed, IEnumerable<Vector2Int> avoid, bool cursed = false)
        {
            if (challengePrefab == null || map == null)
                return null;
            var cell = PickFeatureCell(map, mapSeed, ChallengeShrine.ShrineStream, avoid);
            if (cell == null)
                return null;
            var instance = Create(challengePrefab, cell.Value);
            if (!instance.TryGetComponent(out ChallengeShrine shrine))
                return null;
            var seed = SeedHash.Combine(mapSeed, ChallengeShrine.ShrineStream);
            if (cursed)
                shrine.MakeCursed();
            shrine.SpawnWave = (count, wave) => SpawnWaveAround(shrine.transform.position, count, SeedHash.Combine(seed, (ulong)wave));
            shrine.Completed += done =>
            {
                var at = done.transform.position + Vector3.down * 0.6f;
                // Meydan okuma: garanti parça; Lanetli Arena: büyük ödül, daha çok altın.
                var tier = EquipmentTierOdds.RollReward(RoomNumber, seed,
                    done.Cursed ? RewardGrade.Great : RewardGrade.Guaranteed, TierLuck);
                DropEquipment(EquipmentDrops.RollBoss(ClassPool, seed), at, SeedHash.Combine(seed, TossStream), tier);
                DropGold(done.Cursed ? ChallengeShrine.CursedRewardGold : ChallengeShrine.RewardGold, at,
                    SeedHash.Combine(seed, GoldDrops.GoldStream), GoldSource.Chest);
            };
            return shrine;
        }

        /// <summary>
        /// center'ın çevresinde count düşman (bölümün tür ağırlıklarıyla, bölümün can artışıyla) çıkarır; hepsi oyuncuyu
        /// hemen kovalar. Yer doluysa merkeze yakın. Bölümün düşman sayısına katılmaz.
        /// </summary>
        public List<GameObject> SpawnWaveAround(Vector3 center, int count, ulong seed)
        {
            var result = new List<GameObject>();
            if (enemyPrefabs.Length == 0)
                return result;
            var random = new SeededRandom(seed);
            var weights = EnemyWeights(RoomNumber);
            for (var i = 0; i < count; i++)
            {
                var prefab = enemyPrefabs[EnemyRoster.PickWeighted(weights, random.NextFloat())];
                var angle = (i / (float)count + random.NextFloat() * 0.2f) * Mathf.PI * 2f;
                var at = WaveSpot(center, angle);
                var enemy = Instantiate(prefab, at, Quaternion.identity, transform);
                enemy.SetActive(true);
                spawned.Add(enemy);
                if (enemy.TryGetComponent(out EnemyController controller))
                {
                    controller.Navigation = navigation;
                    if (controller.Definition != null)
                        controller.ScaleHealth(HealthMultiplierFor(controller));
                    controller.Empower(DamageMultiplierFor(controller), EnemySpeedMultiplier);
                    controller.Hunt();
                }
                result.Add(enemy);
            }
            return result;
        }
        /// <summary>
        /// Dalga düşmanının yeri: taşın ChallengeSpawnRadius uzağı; orası duvarsa (harita hücresi yürünemez ya da çarpıştırıcı
        /// var) önce başka açılar, sonra daha yakın halkalar denenir, olmazsa taşın dibi. Duvarın içinde çıkmaz.
        /// </summary>
        /// <summary>Denenecek açılar (45° adım): önce istenen, sonra iki yana sırayla açılarak.</summary>
        private static readonly int[] WaveAngleOffsets = { 0, 1, -1, 2, -2, 3, -3, 4 };

        public Vector3 WaveSpot(Vector3 center, float angle)
        {
            foreach (var radius in new[] { ChallengeSpawnRadius, 1.8f, 1.2f })
            {
                foreach (var offset in WaveAngleOffsets)
                {
                    var a = angle + offset * Mathf.PI / 4f;
                    var at = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
                    if (IsOpenSpot(at))
                        return at;
                }
            }
            return center + Vector3.down * 0.8f;
        }

        /// <summary>Düşman buraya konabilir mi: haritada yürünebilir hücre ve çarpıştırıcı yok.</summary>
        private bool IsOpenSpot(Vector3 at)
        {
            if (currentMap != null && painter != null && !currentMap.IsWalkable(painter.WorldToCell(at)))
                return false;
            var hit = Physics2D.OverlapCircle(at, 0.3f);
            return hit == null || hit.isTrigger;
        }

        public bool HasAltarPrefab => altarPrefab != null;

        public void SetRelicPrefab(GameObject prefab) => relicPrefab = prefab;
        public bool HasRelicPrefab => relicPrefab != null;

        /// <summary>Bölüme Kayıp Yadigârları koyar (RelicHunt.PickCells; güçleri seed'e göre). Yer kalmazsa daha az.</summary>
        public List<RelicPickup> SpawnRelics(int count = RelicHunt.RelicCount)
        {
            var relics = new List<RelicPickup>();
            if (relicPrefab == null || currentMap == null)
                return relics;
            // Sandık, kapı gibi bölümde zaten duran bir şeyin üstüne düşmesin.
            var cells = RelicHunt.PickCells(currentMap, currentMapSeed, count, OccupiedCells());
            for (var i = 0; i < cells.Count; i++)
            {
                var instance = Create(relicPrefab, cells[i]);
                if (instance == null || !instance.TryGetComponent(out RelicPickup relic))
                    continue;
                relic.Setup(RelicHunt.RollBonus(currentMapSeed, i));
                relics.Add(relic);
            }
            return relics;
        }

        /// <summary>Kasa açılınca çıkışın yanına konan sandık sayısı (ve bir iksir).</summary>
        public const int VaultChestCount = 2;

        /// <summary>
        /// Yadigâr Kasası: çıkışın çevresindeki yürünebilir hücrelere VaultChestCount sandık ve bir iksir. Konan sandıklar.
        /// İksir de çıkışın üstüne değil kendi hücresine konur: çıkışa basmak bölümü bitirdiği için oradaki iksir alınamıyordu
        /// (SHA-10).
        /// </summary>
        public List<Chest> SpawnVault()
        {
            var chests = new List<Chest>();
            if (chestPrefab == null || currentMap == null)
                return chests;
            var cells = VaultCells(currentMap, VaultChestCount);
            for (var i = 0; i < cells.Count; i++)
            {
                var instance = Create(chestPrefab, cells[i]);
                if (instance != null && instance.TryGetComponent(out Chest chest))
                {
                    chest.Opened += OnChestOpened;
                    chests.Add(chest);
                }
            }
            var potionCell = PotionCell(currentMap, cells);
            DropPotion(painter.CellCenter(potionCell), SeedHash.Combine(currentMapSeed, RelicHunt.RelicStream));
            return chests;
        }

        /// <summary>İksirin yeri: çıkışa en yakın, ama üstünde ya da bitişiğinde olmayan, sandıklardan boş yürünebilir hücre.</summary>
        public static Vector2Int PotionCell(MapData map, List<Vector2Int> taken)
        {
            var exit = map.Exit;
            for (var radius = 2; radius <= 8; radius++)
            {
                for (var dy = -radius; dy <= radius; dy++)
                for (var dx = -radius; dx <= radius; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius)
                        continue;
                    var cell = new Vector2Int(exit.x + dx, exit.y + dy);
                    if (map.IsWalkable(cell) && (taken == null || !taken.Contains(cell)))
                        return cell;
                }
            }
            return exit;
        }

        /// <summary>Kasanın yerleri: çıkıştan en az 2 hücre uzakta, alt komşusu da yürünebilir, birbirine bitişik olmayan hücreler.</summary>
        public static List<Vector2Int> VaultCells(MapData map, int count)
        {
            var exit = map.Exit;
            var cells = new List<Vector2Int>();
            for (var radius = 2; radius <= 5 && cells.Count < count; radius++)
            {
                for (var dy = -radius; dy <= radius && cells.Count < count; dy++)
                for (var dx = -radius; dx <= radius && cells.Count < count; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius)
                        continue;
                    var cell = new Vector2Int(exit.x + dx, exit.y + dy);
                    if (map.IsWalkable(cell) && !cells.Contains(cell) &&
                        map.IsWalkable(cell + Vector2Int.down) && !cells.Exists(c => (c - cell).sqrMagnitude < 4))
                        cells.Add(cell);
                }
            }
            return cells;
        }

        public void SetPortalPrefab(GameObject prefab) => portalPrefab = prefab;
        public bool HasPortalPrefab => portalPrefab != null;
        public const int RuinPortalPairs = 2;
        public static readonly ulong RuinStream = SeedHash.FromString("ruins");

        /// <summary>
        /// Kayıp Harabeler: RuinPortalPairs kapı çifti, birbirinden ve başlangıçtan uzak yerlere (RelicHunt yerleşimiyle);
        /// her çift bir uzak ucu bir yakın uca bağlar. En uzak ucun yanına bir sandık konur (harabenin hazinesi).
        /// Yadigârlarla çakışmasın diye ayrı akış. Konan kapılar.
        /// </summary>
        public List<RuinPortal> SpawnRuinPortals()
        {
            var portals = new List<RuinPortal>();
            if (portalPrefab == null || currentMap == null)
                return portals;
            var cells = RelicHunt.PickCells(currentMap, SeedHash.Combine(currentMapSeed, RuinStream), RuinPortalPairs * 2,
                OccupiedCells());
            var pairs = cells.Count / 2;
            for (var i = 0; i < pairs; i++)
            {
                // Uzaklara göre sıralı: i. uzak uç, sondan i. (yakın) uçla eşleşir.
                var far = Create(portalPrefab, cells[i]);
                var near = Create(portalPrefab, cells[cells.Count - 1 - i]);
                if (far == null || near == null || !far.TryGetComponent(out RuinPortal a) || !near.TryGetComponent(out RuinPortal b))
                    continue;
                RuinPortal.Link(a, b);
                portals.Add(a);
                portals.Add(b);
            }
            if (pairs > 0 && chestPrefab != null)
            {
                var treasure = GuardianCell(cells[0]);
                if (treasure.HasValue)
                {
                    var instance = Create(chestPrefab, treasure.Value);
                    if (instance != null && instance.TryGetComponent(out Chest chest))
                        chest.Opened += OnChestOpened;
                }
            }
            return portals;
        }

        public void SetOraclePrefab(GameObject prefab) => oraclePrefab = prefab;
        public bool HasOraclePrefab => oraclePrefab != null;

        /// <summary>Gizem Sandığı açıldı: ekranda yazacak sonuç.</summary>
        public event System.Action<string> MysteryRevealed;

        /// <summary>Bölümde sandık yoksa konan Gizem Sandığı sayısı.</summary>
        public const int MinMysteryChests = 2;

        /// <summary>
        /// Bölümün normal sandıklarını Gizem Sandığı yapar (gizli oda ve görünmez sandık hariç): sonuç seed'e göre; mimik
        /// çıkacaksa sandık yerinde mimik sandığa döner. Hiç sandık yoksa MinMysteryChests tane konur. Kaç tane oldu?
        /// </summary>
        public int MakeMysteryChests()
        {
            if (currentMap == null)
                return 0;
            var chests = new List<Chest>();
            foreach (var go in spawned)
            {
                if (go != null && go.activeInHierarchy && go.TryGetComponent(out Chest chest) && !chest.IsOpened &&
                    go.GetComponent<HiddenChest>() == null && go.GetComponent<MimicChest>() == null)
                    chests.Add(chest);
            }
            for (var i = chests.Count; i < MinMysteryChests && chestPrefab != null; i++)
            {
                var cell = PickFeatureCell(currentMap, currentMapSeed,
                    SeedHash.Combine(MysteryChest.MysteryStream, (ulong)i), chests.ConvertAll(c => CellOf(c.transform.position)));
                if (cell == null)
                    break;
                var instance = Create(chestPrefab, cell.Value);
                if (instance != null && instance.TryGetComponent(out Chest extra))
                    chests.Add(extra);
            }
            for (var i = 0; i < chests.Count; i++)
                MakeMystery(chests[i], MysteryChest.Roll(currentMapSeed, i), i);
            return chests.Count;
        }

        private void MakeMystery(Chest chest, MysteryOutcome outcome, int index)
        {
            var go = chest.gameObject;
            chest.Opened -= OnChestOpened;
            if (outcome == MysteryOutcome.Mimic && mimicChestPrefab != null)
            {
                // Aynı yerde mimik: görünüşü yine Gizem Sandığı.
                var cell = CellOf(go.transform.position);
                spawned.Remove(go);
                DestroySpawned(go);
                go = Create(mimicChestPrefab, cell);
                if (go.TryGetComponent(out MimicChest mimic))
                    mimic.Navigation = navigation;
                if (go.TryGetComponent(out Chest mimicChest))
                    mimicChest.Opened += OnChestOpened;
                go.AddComponent<MysteryChest>().Setup(outcome);
                return;
            }
            if (outcome == MysteryOutcome.Mimic)
                outcome = MysteryOutcome.Treasure;
            var mystery = go.AddComponent<MysteryChest>();
            mystery.Setup(outcome);
            var seed = SeedHash.Combine(currentMapSeed, MysteryChest.MysteryStream, (ulong)index, 1UL);
            chest.Opened += opened => OnMysteryOpened(mystery, opened.transform.position, seed);
        }

        private void OnMysteryOpened(MysteryChest mystery, Vector3 at, ulong seed)
        {
            mystery.Reveal();
            var toss = SeedHash.Combine(seed, TossStream);
            switch (mystery.Outcome)
            {
                case MysteryOutcome.Treasure:
                    var tier = EquipmentTierOdds.RollReward(RoomNumber, seed, RewardGrade.Great, TierLuck);
                    DropEquipment(EquipmentDrops.RollBoss(ClassPool, seed), at, toss, tier);
                    break;
                case MysteryOutcome.GoldRain:
                    DropGold(MysteryChest.GoldRainGold, at, toss, GoldSource.Chest);
                    break;
                case MysteryOutcome.Orb:
                    DropUpgradeOrb(at, seed);
                    break;
                case MysteryOutcome.Curse:
                    var curse = FindFirstObjectByType<Gameplay.Upgrades.PlayerCurse>();
                    if (curse != null)
                        curse.Apply(new SeededRandom(seed).Pick(Gameplay.Upgrades.PlayerCurse.Pool));
                    DropEquipment(EquipmentDrops.RollBoss(ClassPool, seed), at, toss,
                        EquipmentTierOdds.RollReward(RoomNumber, seed, RewardGrade.Great, TierLuck));
                    break;
            }
            MysteryRevealed?.Invoke(MysteryChest.Describe(mystery.Outcome));
        }

        /// <summary>Kehanet Taşı'nı koyar (meleğin kuralıyla); yer ya da prefab yoksa null.</summary>
        public OracleStone SpawnOracle()
        {
            if (oraclePrefab == null || currentMap == null)
                return null;
            var cell = PickFeatureCell(currentMap, currentMapSeed, OracleStone.OracleStream, null);
            if (cell == null)
                return null;
            var instance = Create(oraclePrefab, cell.Value);
            return instance != null ? instance.GetComponent<OracleStone>() : null;
        }

        /// <summary>Bölümde yaşayan düşmanları güçlendirir (kural sonradan gelince, ör. Kehanet: Kan Ayı).</summary>
        public void EmpowerAlive(float damageMultiplier, float speedMultiplier)
        {
            foreach (var go in spawned)
            {
                if (go != null && go.activeInHierarchy && go.TryGetComponent(out EnemyController enemy) &&
                    !(go.TryGetComponent(out Health health) && health.IsDead))
                    enemy.Empower(damageMultiplier, speedMultiplier);
            }
        }

        private bool guardChests;

        public const string ShadowHunterEnemyId = "Skeleton";
        public const int ShadowRepelGold = 20;
        public static readonly ulong ShadowStream = SeedHash.FromString("shadow-hunter");

        /// <summary>
        /// Tehlikeli Labirent: Gölge Avcı'yı başlangıca en uzak yürünebilir hücreye koyar ve kovalamaya başlatır (iskeletin
        /// karanlık, iri hâli; oyuncudan biraz yavaş). Püskürtülünce altın düşer (ilk seferde ayrıca özellik küresi), sonra
        /// oyuncudan uzak bir yerde yeniden belirir. Bölüm sayısına katılmaz. Prefab yoksa null.
        /// </summary>
        public ShadowHunter SpawnShadowHunter()
        {
            if (currentMap == null)
                return null;
            GameObject prefab = null;
            foreach (var candidate in enemyPrefabs)
            {
                if (candidate != null && candidate.TryGetComponent(out EnemyController c) && c.Definition != null &&
                    c.Definition.id == ShadowHunterEnemyId)
                    prefab = candidate;
            }
            var cell = FarthestCell(currentMap.Start);
            if (prefab == null || cell == null)
                return null;
            var instance = Create(prefab, cell.Value);
            if (!instance.TryGetComponent(out EnemyController controller))
                return null;
            controller.Navigation = navigation;
            if (controller.Definition != null)
            {
                controller.ScaleHealth(HealthMultiplierFor(controller));
                var speed = EnemyElite.PlayerBaseSpeed * ShadowHunter.SpeedOfPlayer / Mathf.Max(0.1f, controller.Definition.moveSpeed);
                controller.Empower(DamageMultiplierFor(controller), speed);
            }
            var hunter = instance.AddComponent<ShadowHunter>();
            hunter.Dress();
            hunter.Reappear = () =>
            {
                var target = GameObject.FindWithTag(ExitPortal.PlayerTag);
                var player = target != null ? CellOf(target.transform.position) : currentMap.Start;
                var far = FarthestCell(player);
                return far.HasValue ? painter.CellCenter(far.Value) : hunter.transform.position;
            };
            var seed = SeedHash.Combine(currentMapSeed, ShadowStream);
            hunter.Repelled += (_, times, at) =>
            {
                DropGold(ShadowRepelGold, at, SeedHash.Combine(seed, (ulong)times), GoldSource.Elite);
                if (times == 1)
                    DropUpgradeOrb(at, SeedHash.Combine(seed, 99UL));
            };
            controller.Hunt();
            return hunter;
        }

        /// <summary>Bölümde duran nesnelerin (düşmanlar hariç) hücreleri: yeni konanlar üstlerine düşmesin.</summary>
        private List<Vector2Int> OccupiedCells()
        {
            var cells = new List<Vector2Int>();
            foreach (var go in spawned)
            {
                if (go != null && go.GetComponent<EnemyController>() == null)
                    cells.Add(CellOf(go.transform.position));
            }
            return cells;
        }

        /// <summary>from'dan yürüyerek en uzak hücre (yoksa null).</summary>
        private Vector2Int? FarthestCell(Vector2Int from)
        {
            var distance = SpawnPlanner.WalkDistances(currentMap, from);
            var best = -1;
            Vector2Int? result = null;
            for (var y = 0; y < currentMap.Height; y++)
            for (var x = 0; x < currentMap.Width; x++)
            {
                var d = distance[y * currentMap.Width + x];
                if (d > best && SecretIndexAt(currentMap, new Vector2Int(x, y)) < 0)
                {
                    best = d;
                    result = new Vector2Int(x, y);
                }
            }
            return result;
        }
        public static readonly ulong GuardianStream = SeedHash.FromString("guardian");
        /// <summary>Muhafızlı sandıkların kilit rengi (koyu) ve ışığı (kızıl).</summary>
        public static readonly Color LockedChestTint = new Color(0.55f, 0.5f, 0.55f);
        public static readonly Color GuardianGlow = new Color(1f, 0.3f, 0.25f);
        /// <summary>Muhafız düştü, sandığın kilidi açıldı.</summary>
        public event System.Action<Chest> ChestUnlocked;

        /// <summary>
        /// Korunan Hazine: her normal sandığın yanına elit bir muhafız (bölümün düşmanlarından, rastgele element); sandık
        /// muhafız ölene kadar kilitli ve kızıl ışıklı. Açılınca normal ödüle ek bir tier yüksek parça. Kaç muhafız kondu?
        /// </summary>
        public int GuardChests()
        {
            if (currentMap == null || enemyPrefabs.Length == 0)
                return 0;
            var chests = new List<Chest>();
            foreach (var go in spawned)
            {
                if (go != null && go.activeInHierarchy && go.TryGetComponent(out Chest chest) && !chest.IsOpened &&
                    go.GetComponent<HiddenChest>() == null && go.GetComponent<MimicChest>() == null)
                    chests.Add(chest);
            }
            var weights = EnemyWeights(RoomNumber);
            for (var i = 0; i < chests.Count; i++)
            {
                var chest = chests[i];
                var seed = SeedHash.Combine(currentMapSeed, GuardianStream, (ulong)i);
                var random = new SeededRandom(seed);
                var cell = GuardianCell(CellOf(chest.transform.position));
                if (cell == null)
                    continue;
                var prefab = enemyPrefabs[EnemyRoster.PickWeighted(weights, random.NextFloat())];
                var guardian = Create(prefab, cell.Value);
                if (guardian == null || !guardian.TryGetComponent(out EnemyController controller))
                    continue;
                controller.Navigation = navigation;
                if (controller.Definition != null)
                    controller.ScaleHealth(HealthMultiplierFor(controller));
                controller.Empower(DamageMultiplierFor(controller), EnemySpeedMultiplier);
                MakeElite(guardian, (EliteElement)(1 + random.Range(0, SpawnPlanner.EliteElementCount)));
                Lock(chest, guardian.GetComponent<Health>(), seed);
            }
            return chests.Count;
        }

        private Vector2Int? GuardianCell(Vector2Int chestCell)
        {
            foreach (var offset in new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up,
                         new Vector2Int(-1, -1), new Vector2Int(1, -1) })
            {
                var cell = chestCell + offset;
                if (currentMap.IsWalkable(cell))
                    return cell;
            }
            return null;
        }

        private void Lock(Chest chest, Health guardian, ulong seed)
        {
            chest.Locked = true;
            var body = chest.GetComponentInChildren<SpriteRenderer>();
            if (body != null)
                body.color = LockedChestTint;
            var glow = new GameObject("GuardGlow").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            glow.transform.SetParent(chest.transform, false);
            glow.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            glow.color = GuardianGlow;
            glow.intensity = 0.9f;
            glow.pointLightOuterRadius = 1.6f;
            chest.Opened += opened => DropEquipment(EquipmentDrops.RollBoss(ClassPool, seed), opened.transform.position,
                SeedHash.Combine(seed, TossStream),
                EquipmentTierOdds.RollReward(RoomNumber, seed, RewardGrade.Great, TierLuck));
            if (guardian == null)
            {
                chest.Locked = false;
                return;
            }
            guardian.Died += () =>
            {
                if (chest == null)
                    return;
                chest.Locked = false;
                if (body != null)
                    body.color = Color.white;
                if (glow != null)
                    glow.enabled = false;
                Core.Audio.SfxPlayer.Play(Core.Audio.SfxId.SecretReveal, chest.transform.position);
                ChestUnlocked?.Invoke(chest);
            };
        }

        public void SetCursedChestPrefab(GameObject prefab) => cursedChestPrefab = prefab;
        public bool HasCursedChestPrefab => cursedChestPrefab != null;

        /// <summary>Lanet (Kalabalık) düşman yoğunluğu çarpanı; DungeonRun her bölümde ayarlar.</summary>
        public float CurseDensityMultiplier { get; set; } = 1f;

        /// <summary>Bu bölüme lanetli sandığı koyar (meleğin kuralıyla, avoid hücreleri dışında); yer ya da prefab yoksa null.</summary>
        public CursedChest SpawnCursedChest(MapData map, ulong mapSeed, IEnumerable<Vector2Int> avoid)
        {
            if (cursedChestPrefab == null || map == null)
                return null;
            var cell = PickFeatureCell(map, mapSeed, CursedChest.CursedStream, avoid);
            if (cell == null)
                return null;
            var instance = Create(cursedChestPrefab, cell.Value);
            if (!instance.TryGetComponent(out CursedChest chest))
                return null;
            var seed = SeedHash.Combine(mapSeed, CursedChest.CursedStream);
            chest.Setup(seed, RoomNumber);
            chest.DropReward = (weapon, tier, at) => DropEquipment(weapon, at + Vector3.down * 0.6f, SeedHash.Combine(seed, TossStream), tier);
            return chest;
        }

        /// <summary>Kan sunağı kullanıldı (DungeonRun yükseltme seçimini açar).</summary>
        public event System.Action AltarUsed;

        /// <summary>Bu bölüme kan sunağını koyar (meleğin kuralıyla, onun hücresi dışında); yer ya da prefab yoksa null.</summary>
        public BloodAltar SpawnAltar(MapData map, ulong mapSeed, IEnumerable<Vector2Int> avoid)
        {
            if (altarPrefab == null || map == null)
                return null;
            var cell = PickFeatureCell(map, mapSeed, BloodAltar.AltarStream, avoid);
            if (cell == null)
                return null;
            var instance = Create(altarPrefab, cell.Value);
            if (!instance.TryGetComponent(out BloodAltar altar))
                return null;
            altar.Used += _ => AltarUsed?.Invoke();
            return altar;
        }

        /// <summary>
        /// Özel nesnelerin (melek, sunak, meydan okuma taşı, Kehanet Taşı, gizem ve lanetli sandık) birbirinden en az bu kadar
        /// hücre uzak durması: üst üste ya da yan yana çıkmasınlar (SHA-11).
        /// </summary>
        public const int FeatureSpacing = 2;
        private readonly List<Vector2Int> featureCells = new List<Vector2Int>();

        /// <summary>Bu bölümde yerleşmiş özel nesnelerin hücreleri.</summary>
        public IReadOnlyList<Vector2Int> FeatureCells => featureCells;

        /// <summary>
        /// Özel nesneye yer seçer: önce diğer özel nesnelerden FeatureSpacing uzakta; öyle yer yoksa yalnız onların hücresi
        /// dışında. Seçilen hücre ayrılır.
        /// </summary>
        public Vector2Int? PickFeatureCell(MapData map, ulong mapSeed, ulong stream, IEnumerable<Vector2Int> avoid)
        {
            var exact = new List<Vector2Int>(featureCells);
            if (avoid != null)
                exact.AddRange(avoid);
            var spaced = new List<Vector2Int>();
            foreach (var cell in exact)
            {
                for (var dy = -FeatureSpacing; dy <= FeatureSpacing; dy++)
                for (var dx = -FeatureSpacing; dx <= FeatureSpacing; dx++)
                    spaced.Add(new Vector2Int(cell.x + dx, cell.y + dy));
            }
            var picked = AngelPlacement.PickCell(map, LastPlan, mapSeed, stream, spaced) ??
                         AngelPlacement.PickCell(map, LastPlan, mapSeed, stream, exact);
            if (picked.HasValue)
                featureCells.Add(picked.Value);
            return picked;
        }

        /// <summary>Dünyadaki noktanın hücresi.</summary>
        public Vector2Int CellOf(Vector3 position) => painter.WorldToCell(position);

        public bool HasDeathAngelPrefab => deathAngelPrefab != null;

        /// <summary>Bu bölüme ölüm meleğini koyar (AngelPlacement); yer yoksa ya da prefab yoksa null.</summary>
        public DeathAngel SpawnAngel(MapData map, ulong mapSeed)
        {
            if (deathAngelPrefab == null || map == null)
                return null;
            var cell = PickFeatureCell(map, mapSeed, AngelPlacement.AngelStream, null);
            if (cell == null)
                return null;
            var instance = Create(deathAngelPrefab, cell.Value);
            if (!instance.TryGetComponent(out DeathAngel angel))
                return null;
            angel.SetSeed(SeedHash.Combine(mapSeed, AngelPlacement.AngelStream));
            return angel;
        }

        public bool HasGoldPickupPrefab => goldPickupPrefab != null;

        /// <summary>Paralar ölüm / açılma yerinin çevresine bu uzaklıklarda savrulur.</summary>
        public static readonly Vector2 GoldTossDistance = new Vector2(0.3f, 0.9f);

        /// <summary>Altını paralara bölüp origin'in çevresine savurur (GoldDrops.Coins).</summary>
        public void DropGold(int amount, Vector3 origin, ulong seed, GoldSource source)
        {
            if (goldPickupPrefab == null || amount <= 0)
                return;
            var coins = GoldDrops.Coins(amount);
            for (var i = 0; i < coins.Count; i++)
            {
                var coinSeed = SeedHash.Combine(seed, GoldDrops.GoldStream, (ulong)i);
                var distance = Mathf.Lerp(GoldTossDistance.x, GoldTossDistance.y, (i % 4) / 3f);
                var instance = TossOut(goldPickupPrefab, origin, coinSeed, distance);
                if (instance.TryGetComponent(out GoldPickup coin))
                    coin.SetValue(coins[i], source);
            }
        }

        public void SetSecretWallPrefab(GameObject prefab) => secretWallPrefab = prefab;

        public void SetBreakablePrefabs(GameObject[] prefabs) => breakablePrefabs = prefabs ?? new GameObject[0];

        public int BreakablePrefabCount => breakablePrefabs != null ? breakablePrefabs.Length : 0;

        /// <summary>İleride Kamp'tan gelecek iyi tier şansı (her düşmeye eklenen luck); şimdilik 0.</summary>
        public float TierLuck { get; set; }

        public void SetHiddenChestPrefab(GameObject prefab) => hiddenChestPrefab = prefab;

        public PlayerFlowField Navigation
        {
            get => navigation;
            set => navigation = value;
        }

        public void Configure(MapTilePainter mapPainter, GameObject[] enemies, GameObject chest, GameObject trap)
        {
            painter = mapPainter;
            enemyPrefabs = enemies ?? new GameObject[0];
            chestPrefab = chest;
            trapPrefab = trap;
        }

        /// <summary>Bölgenin düşman türleri (DungeonRun.ApplyRegion, koşu başında).</summary>
        public void SetEnemyPrefabs(GameObject[] enemies)
        {
            enemyPrefabs = enemies ?? new GameObject[0];
            guestStart = -1;
            guestIds.Clear();
        }

        /// <summary>
        /// Bölgenin kendi türlerine ek konuk türler (SHA-284: tapınakta ilk bölgenin düşmanları). Konuklar kendi ilk
        /// bölümlerinden itibaren açılır, düşmanların share kadarı onlardan gelir; canları ve hasarları bölgeye göre
        /// health / damage ile çarpılır.
        /// </summary>
        public void SetEnemyPrefabs(GameObject[] enemies, GameObject[] guests, float share, float health, float damage)
        {
            SetEnemyPrefabs(enemies);
            if (guests == null || guests.Length == 0 || share <= 0f)
                return;
            var all = new List<GameObject>(enemyPrefabs);
            guestStart = all.Count;
            foreach (var guest in guests)
            {
                if (guest == null || all.Contains(guest))
                    continue;
                all.Add(guest);
                if (guest.TryGetComponent(out EnemyController controller) && controller.Definition != null)
                    guestIds.Add(controller.Definition.id);
            }
            enemyPrefabs = all.ToArray();
            GuestShare = Mathf.Clamp01(share);
            guestHealthMultiplier = Mathf.Max(0.1f, health);
            guestDamageMultiplier = Mathf.Max(0.1f, damage);
        }

        private int guestStart = -1;
        private readonly HashSet<string> guestIds = new HashSet<string>();
        private float guestHealthMultiplier = 1f;
        private float guestDamageMultiplier = 1f;

        /// <summary>Konuk türlerin düşmanlar içindeki payı (açık konuk varsa).</summary>
        public float GuestShare { get; private set; }

        private bool IsGuest(EnemyController controller) =>
            guestIds.Count > 0 && controller != null && controller.Definition != null && guestIds.Contains(controller.Definition.id);

        /// <summary>Bölgenin kendi türleri ve konuklar ayrı ayrı sıralanır; konuklar toplamın GuestShare kadarını alır.</summary>
        private float[] RegionWeights(int[] firstRooms, int roomNumber)
        {
            if (guestStart < 0 || guestStart >= firstRooms.Length)
                return EnemyRoster.Weights(firstRooms, roomNumber);
            var own = EnemyRoster.Weights(new System.ArraySegment<int>(firstRooms, 0, guestStart), roomNumber);
            var guestRooms = new System.ArraySegment<int>(firstRooms, guestStart, firstRooms.Length - guestStart);
            var guests = EnemyRoster.Weights(guestRooms, roomNumber);
            var anyGuest = false;
            for (var i = 0; i < guests.Length; i++)
            {
                if (guestRooms.Array[guestRooms.Offset + i] > roomNumber)
                    guests[i] = 0f;
                anyGuest |= guests[i] > 0f;
            }
            var share = anyGuest ? GuestShare : 0f;
            var ownTotal = 0f;
            foreach (var w in own)
                ownTotal += w;
            var guestTotal = 0f;
            foreach (var w in guests)
                guestTotal += w;
            var result = new float[firstRooms.Length];
            for (var i = 0; i < own.Length; i++)
                result[i] = ownTotal > 0f ? own[i] / ownTotal * (1f - share) : 0f;
            for (var i = 0; i < guests.Length; i++)
                result[guestStart + i] = guestTotal > 0f ? guests[i] / guestTotal * share : 0f;
            return result;
        }

        /// <summary>Bölgenin altın çarpanı (RegionInfo.GoldMultiplier; DungeonRun koşu başında ayarlar).</summary>
        public float RegionGoldMultiplier { get; set; } = 1f;

        /// <summary>
        /// Kurulan bölüm (1'den sayılır). Düşman yoğunluğu bölümle artar ve türler bölüme göre açılır (EnemyRoster);
        /// DungeonRun her bölümden önce ayarlar.
        /// </summary>
        public int RoomNumber { get; set; } = 1;

        /// <summary>Düşman türlerinin bu bölümdeki çıkma ağırlıkları (enemyPrefabs sırasıyla).</summary>
        public float[] EnemyWeights(int roomNumber)
        {
            var firstRooms = new int[enemyPrefabs.Length];
            for (var i = 0; i < enemyPrefabs.Length; i++)
            {
                var controller = enemyPrefabs[i] != null ? enemyPrefabs[i].GetComponent<EnemyController>() : null;
                firstRooms[i] = controller != null && controller.Definition != null ? controller.Definition.firstRoom : 1;
            }
            var weights = RegionWeights(firstRooms, roomNumber);
            return RequiredEnemyTags == EnemyTags.None ? weights : OnlyTagged(weights, roomNumber);
        }

        /// <summary>
        /// Bölüm kuralı (Kemik Ordusu): yalnızca RequiredEnemyTags'i taşıyan türler. Henüz açılmamış olanlar da gelir
        /// (ilk bölümü en erken olan en sık); hiçbiri yoksa ağırlıklar değişmez.
        /// </summary>
        private float[] OnlyTagged(float[] weights, int roomNumber)
        {
            var result = new float[weights.Length];
            var any = false;
            for (var i = 0; i < enemyPrefabs.Length; i++)
            {
                var controller = enemyPrefabs[i] != null ? enemyPrefabs[i].GetComponent<EnemyController>() : null;
                var definition = controller != null ? controller.Definition : null;
                if (definition == null || (definition.tags & RequiredEnemyTags) != RequiredEnemyTags)
                    continue;
                result[i] = weights[i] > 0f ? weights[i] : 1f / (1f + Mathf.Max(0, definition.firstRoom - roomNumber));
                any = true;
            }
            return any ? result : weights;
        }

        /// <summary>Bölüm kuralları (RoomRuleDirector her bölümde ayarlar): düşmanların altın, hasar ve hız çarpanı.</summary>
        public float EnemyGoldMultiplier { get; set; } = 1f;
        /// <summary>Hazine parşömeni: sandıkların en az bu oranı mimik (0: normal kural; DungeonRun ayarlar).</summary>
        public float TreasureMimicChance { get; set; }
        public float EnemyDamageMultiplier { get; set; } = 1f;

        /// <summary>Düşmanın bu bölümdeki hasar çarpanı: bölümle artış (EnemyRoster) × bölüm kuralı (Kan Ayı).</summary>
        public float DamageMultiplierFor(EnemyController controller) =>
            EnemyDamageMultiplier * (IsGuest(controller) ? guestDamageMultiplier : 1f) * (controller != null && controller.Definition != null
                ? EnemyRoster.DamageMultiplier(controller.Definition.firstRoom, RoomNumber)
                : 1f);
        public float EnemySpeedMultiplier { get; set; } = 1f;
        /// <summary>Bölüm kuralı ve parşömen (Kan Ayı, Savaş): düşmanların can çarpanı.</summary>
        public float EnemyHealthMultiplier { get; set; } = 1f;

        /// <summary>Düşmanın bu bölümdeki can çarpanı: bölümle artış (EnemyRoster) × bölüm kuralı (Kan Ayı, Savaş).</summary>
        public float HealthMultiplierFor(EnemyController controller) =>
            EnemyHealthMultiplier * (IsGuest(controller) ? guestHealthMultiplier : 1f) * (controller != null && controller.Definition != null
                ? EnemyRoster.HealthMultiplier(controller.Definition.firstRoom, RoomNumber)
                : 1f);
        /// <summary>Bölüm kuralı (Dev Avı): her düşmanın en az bu olasılıkla elit olması.</summary>
        public float MinEliteChance { get; set; }
        /// <summary>Bölüm kuralı (Kemik Ordusu): yalnızca bu etiketleri taşıyan türler çıkar (None = hepsi).</summary>
        public EnemyTags RequiredEnemyTags { get; set; }

        /// <summary>Bölüm kuralının ödülü: garanti bir parça (bölümle büyüyen ödül tieriyle), oyuncunun yanına.</summary>
        public EquipmentPickup DropRuleReward(Vector3 position, ulong seed, RewardGrade grade) =>
            DropEquipment(EquipmentDrops.RollBoss(ClassPool, seed), position, SeedHash.Combine(seed, TossStream),
                EquipmentTierOdds.RollReward(RoomNumber, seed, grade, TierLuck));

        /// <summary>Eski nesneleri temizler, planı çıkarır ve nesneleri yerleştirir.</summary>
        public SpawnPlan Spawn(MapData map, ulong mapSeed, GenerationSettings settings, IReadOnlyList<ScrollSynergy> activeSynergies)
        {
            Clear();
            currentMap = map;
            currentMapSeed = mapSeed;
            chestGoldDrops = 0;
            var roomSettings = settings?.Clone() ?? new GenerationSettings();
            roomSettings.enemyDensity *= EnemyRoster.DensityMultiplier(RoomNumber) * Mathf.Max(0f, CurseDensityMultiplier) *
                                         EnemyCountMultiplier * Core.MobileTuning.EnemyCount;
            LastPlan = SpawnPlanner.Plan(map, mapSeed, roomSettings, activeSynergies, Mathf.Max(1, enemyPrefabs.Length),
                EnemyWeights(RoomNumber), MinEliteChance);
            var loot = LootRoller.RollScrolls(LastPlan.Count(SpawnKind.Scroll), lootTable, mapSeed);
            var hunting = SpawnPlanner.HasFeature(activeSynergies, SynergyFeature.HuntingEnemies);
            var scrollIndex = 0;
            var enemyCount = 0;
            var chestIndex = 0;
            var guarded = SpawnPlanner.HasFeature(activeSynergies, SynergyFeature.GuardedChests);
            guardChests = guarded;

            foreach (var point in LastPlan.Points)
            {
                var prefab = PrefabFor(point);
                // Normal sandıkların bir kısmı mimik (gizli oda sandıkları ve görünmez sandık hariç).
                if (point.Kind == SpawnKind.Chest && !point.Hidden && mimicChestPrefab != null &&
                    SecretIndexAt(map, point.Cell) < 0 && LootRoller.RollMimic(mapSeed, chestIndex++, RoomNumber, guarded, TreasureMimicChance))
                    prefab = mimicChestPrefab;
                var instance = Create(prefab, point.Cell);
                if (instance != null && instance.TryGetComponent(out MimicChest mimicChest))
                    mimicChest.Navigation = navigation;
                // Gizli odadaki nesne, oda açılana kadar görünmez.
                var secret = SecretIndexAt(map, point.Cell);
                if (instance != null && secret >= 0)
                {
                    instance.SetActive(false);
                    HiddenIn(secret).Add(instance);
                }
                if (instance != null && point.Kind == SpawnKind.Chest && instance.TryGetComponent(out Chest chest))
                    chest.Opened += OnChestOpened;
                if (point.Kind == SpawnKind.Scroll)
                    SetupPickup(instance, loot[scrollIndex++]);

                if (instance == null || point.Kind != SpawnKind.Enemy)
                    continue;

                if (instance.TryGetComponent(out Health health))
                {
                    mapEnemies.Add(health);
                    var drop = LootRoller.RollDrop(lootTable, mapSeed, enemyCount, point.Elite);
                    var gear = EquipmentDrops.Roll(ClassPool, mapSeed, enemyCount, point.Elite);
                    var tossSeed = SeedHash.Combine(mapSeed, TossStream, (ulong)enemyCount);
                    var gold = GoldDrops.ForEnemy(point.Elite, tossSeed);
                    var orb = LootRoller.RollUpgradeOrb(mapSeed, enemyCount, point.Elite);
                    var potion = LootRoller.RollPotion(mapSeed, enemyCount,
                        point.Elite ? LootRoller.ElitePotionChance : LootRoller.PotionChance);
                    var body = instance.transform;
                    health.Died += () =>
                    {
                        Enemies.Kill();
                        if (body == null)
                            return;
                        if (drop != null)
                            DropScroll(drop, body.position, tossSeed);
                        if (orb)
                            DropUpgradeOrb(body.position, tossSeed);
                        if (potion)
                            DropPotion(body.position, tossSeed);
                        if (gear != null)
                            DropEquipment(gear, body.position, tossSeed,
                                EquipmentTierOdds.Roll(RoomNumber, tossSeed, TierLuck));
                        var bonus = Gameplay.Equipment.EquipmentEffects.BonusGoldFor?.Invoke(health) ?? 0;
                        // Telefonda yarı alanlı haritada düşman da yarı: altın 2 kat (SHA-239).
                        DropGold(Mathf.RoundToInt((gold + bonus) * EnemyGoldMultiplier * RegionGoldMultiplier *
                            Core.MobileTuning.EnemyLootMultiplier),
                            body.position, tossSeed,
                            point.Elite ? GoldSource.Elite : GoldSource.Enemy);
                    };
                    enemyCount++;
                }

                if (instance.TryGetComponent(out EnemyController controller))
                {
                    if (navigation != null)
                        controller.Navigation = navigation;
                    // Bölümle can ve hasar artışı (kendi ilk bölümünden itibaren, EnemyRoster); elit değerleri bunun üstüne.
                    if (controller.Definition != null)
                        controller.ScaleHealth(HealthMultiplierFor(controller));
                    // Bölüm kuralı (Kan Ayı): hızlı ve sert.
                    controller.Empower(DamageMultiplierFor(controller), EnemySpeedMultiplier);
                }
                if (point.Elite)
                    MakeElite(instance, point.Element);
                if (hunting && instance.TryGetComponent(out EnemyController hunter))
                    hunter.Hunt();
            }

            SpawnSecretWalls(map);
            SpawnBreakables(map);
            Enemies.Reset(enemyCount);
            // Muhafızlar bölümün düşman sayısına katılmaz: sandığı isteyen onlarla dövüşür.
            if (guardChests)
                GuardChests();
            // Tehlikeli Labirent: öldürülemeyen Gölge Avcı (bölüm sayısına katılmaz).
            if (hunting)
                SpawnShadowHunter();
            if (SpawnPlanner.HasFeature(activeSynergies, SynergyFeature.RuinPortals))
                SpawnRuinPortals();
            return LastPlan;
        }

        /// <summary>Başka yerde yaratılan nesneyi bölümün nesnelerine katar (bölüm temizlenince o da kalkar).</summary>
        /// <summary>Yerde duran, bölümle birlikte silinmesi gereken eşya mı (ekipman, iksir, parşömen, altın, küre, yadigâr, malzeme).</summary>
        public static bool IsLoosePickup(GameObject go) =>
            go != null && (go.GetComponent<EquipmentPickup>() != null || go.GetComponent<PotionPickup>() != null ||
                           go.GetComponent<ScrollPickup>() != null || go.GetComponent<GoldPickup>() != null ||
                           go.GetComponent<UpgradeOrbPickup>() != null || go.GetComponent<RelicPickup>() != null ||
                           go.GetComponent<MaterialPickup>() != null);

        public void Adopt(GameObject instance)
        {
            if (instance == null || spawned.Contains(instance))
                return;
            instance.transform.SetParent(transform, true);
            spawned.Add(instance);
        }

        /// <summary>Haritanın planındaki düşmanlar (dalga, bekçi ve boss değil; SHA-239 telefon ganimet çarpanı için).</summary>
        private readonly HashSet<Health> mapEnemies = new HashSet<Health>();

        /// <summary>Bu düşman haritanın planından mı geldi (dalga, bekçi, boss değil).</summary>
        public bool IsMapEnemy(Health health) => health != null && mapEnemies.Contains(health);

        public void Clear()
        {
            mapEnemies.Clear();
            foreach (var go in spawned)
            {
                if (go != null)
                    DestroySpawned(go);
            }
            spawned.Clear();
            hiddenObjects.Clear();
            featureCells.Clear();
            // Listeye girmeden altına konmuş yerdeki eşyalar da gitsin: yoksa yeni haritada aynı yerde, duvar içinde
            // kalırlar (SHA-9).
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (IsLoosePickup(child))
                    DestroySpawned(child);
            }

            foreach (var asset in runtimeAssets)
            {
                if (asset != null)
                    DestroySpawned(asset);
            }
            runtimeAssets.Clear();
            Enemies.Reset(0);
        }

        private void OnChestOpened(Chest chest)
        {
            var hidden = chest.GetComponent<HiddenChest>() != null;
            DropGold(GoldDrops.ForChest(hidden), chest.transform.position,
                SeedHash.Combine(currentMapSeed, GoldDrops.GoldStream, (ulong)++chestGoldDrops), GoldSource.Chest);
            // Sandıktan iksir (sandık sırası düşmanlarınkiyle karışmasın diye ayrı anahtar).
            if (LootRoller.RollPotion(currentMapSeed, 10000 + chestGoldDrops, LootRoller.ChestPotionChance))
                DropPotion(chest.transform.position, SeedHash.Combine(currentMapSeed, (ulong)chestGoldDrops));
            ChestOpened?.Invoke(chest);
        }

        private void SetupPickup(GameObject instance, ScrollDefinition scroll)
        {
            if (instance == null || !instance.TryGetComponent(out ScrollPickup pickup))
                return;
            if (scroll == null)
            {
                // Havuz boşsa yerde boş parşömen durmasın.
                instance.SetActive(false);
                return;
            }
            pickup.Show(scroll);
            pickup.Collected += OnPickupCollected;
        }

        private void DropScroll(ScrollDefinition scroll, Vector3 position, ulong tossSeed)
        {
            if (scrollPickupPrefab == null)
                return;
            var instance = TossOut(scrollPickupPrefab, position, tossSeed, ScrollTossDistance);
            SetupPickup(instance, scroll);
        }

        /// <summary>Boss'un parşömenleri (LootRoller.BossScrollCount adet) ölüm yerinin çevresine savrulur.</summary>
        public void DropBossScrolls(MapData map, ulong seed, Vector3 position)
        {
            currentMap = map;
            var scrolls = LootRoller.RollBossScrolls(lootTable, seed);
            for (var i = 0; i < scrolls.Count; i++)
            {
                if (scrolls[i] != null)
                    DropScroll(scrolls[i], position, SeedHash.Combine(seed, LootRoller.BossScrollStream, (ulong)i));
            }
        }

        /// <summary>Özellik küresini ölüm yerinden yakına savurur; alınınca UpgradeOrbCollected.</summary>
        public UpgradeOrbPickup DropUpgradeOrb(Vector3 position, ulong tossSeed)
        {
            if (upgradeOrbPrefab == null)
                return null;
            var instance = TossOut(upgradeOrbPrefab, position, SeedHash.Combine(tossSeed, LootRoller.UpgradeOrbStream),
                ScrollTossDistance);
            if (!instance.TryGetComponent(out UpgradeOrbPickup orb))
                return null;
            orb.Collected += _ => UpgradeOrbCollected?.Invoke();
            return orb;
        }

        /// <summary>Silah/kalkanı ölüm yerinden yakındaki yürünebilir bir noktaya savurur; eşya seviyesi bu bölüm.</summary>
        public EquipmentPickup DropEquipment(EquipmentDefinition item, Vector3 position, ulong tossSeed,
            EquipmentTier tier = EquipmentTier.White)
        {
            if (equipmentPickupPrefab == null || item == null)
                return null;
            var instance = TossOut(equipmentPickupPrefab, position, tossSeed, EquipmentTossDistance);
            if (!instance.TryGetComponent(out EquipmentPickup pickup))
                return null;
            pickup.SetItem(item, tier, Mathf.Max(1, RoomNumber));
            return pickup;
        }

        /// <summary>
        /// Boss EquipmentDrops.BossDropCount parça düşürür (boss arenası haritasında); ilki döner. Tier büyük ödül gibi
        /// atılır (en az yeşil, bölümle iyileşir; SHA-68).
        /// </summary>
        public EquipmentPickup DropBossEquipment(MapData map, ulong seed, Vector3 position)
        {
            currentMap = map;
            EquipmentPickup first = null;
            for (var i = 0; i < EquipmentDrops.BossDropCount; i++)
            {
                var itemSeed = i == 0 ? seed : SeedHash.Combine(seed, (ulong)i);
                var pickup = DropEquipment(EquipmentDrops.RollBoss(ClassPool, seed, i), position,
                    SeedHash.Combine(itemSeed, TossStream), EquipmentTierOdds.RollReward(RoomNumber, itemSeed, RewardGrade.Great, TierLuck));
                if (first == null)
                    first = pickup;
            }
            return first;
        }

        /// <summary>Boss'un iksirleri (LootRoller.BossPotionCount adet) ölüm yerinin çevresine savrulur.</summary>
        public void DropBossPotions(Vector3 position, ulong seed)
        {
            for (var i = 0; i < LootRoller.BossPotionCount; i++)
                DropPotion(position, i == 0 ? seed : SeedHash.Combine(seed, (ulong)i));
        }

        private GameObject TossOut(GameObject prefab, Vector3 origin, ulong tossSeed, float distance)
        {
            origin.z = 0f;
            var instance = Instantiate(prefab, origin, Quaternion.identity, transform);
            instance.SetActive(true);
            spawned.Add(instance);
            var target = DropToss.Landing(origin, tossSeed, distance, IsWalkable);
            if (!instance.TryGetComponent(out DropToss toss))
                toss = instance.AddComponent<DropToss>();
            toss.Begin(origin, target);
            return instance;
        }

        public bool IsWalkable(Vector3 position) =>
            currentMap == null || painter == null || currentMap.IsWalkable(painter.WorldToCell(position));

        private void OnPickupCollected(ScrollPickup pickup) => ScrollCollected?.Invoke(pickup.Scroll);

        /// <summary>Gizli odalarda, oda açılana kadar kapalı tutulan nesneler (gizli oda sırasıyla).</summary>
        private readonly Dictionary<int, List<GameObject>> hiddenObjects = new Dictionary<int, List<GameObject>>();

        /// <summary>index'inci gizli odada kapalı bekleyen nesneler.</summary>
        public IReadOnlyList<GameObject> HiddenObjects(int index) =>
            hiddenObjects.TryGetValue(index, out var list) ? list : (IReadOnlyList<GameObject>)new GameObject[0];

        private List<GameObject> HiddenIn(int index)
        {
            if (!hiddenObjects.TryGetValue(index, out var list))
                hiddenObjects[index] = list = new List<GameObject>();
            return list;
        }

        private static int SecretIndexAt(MapData map, Vector2Int cell)
        {
            for (var i = 0; i < map.SecretRooms.Count; i++)
            {
                if (map.SecretRooms[i].Contains(cell))
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Duvar dibindeki süs yerlerine (DungeonTiling.PropSpotAt) kırılabilir eşya koyar; gizli odadakiler oda açılana
        /// kadar gizli. Kırılınca altın düşer (sandık altını sayılır), bazen parşömen ya da iksir (LootRoller).
        /// </summary>
        private void SpawnBreakables(MapData map)
        {
            if (breakablePrefabs == null || breakablePrefabs.Length == 0)
                return;
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (DungeonTiling.PropSpotAt(map, cell) != PropSpot.AgainstWall)
                        continue;
                    var instance = Create(DungeonTiling.Pick(breakablePrefabs, cell, BreakablePickSalt), cell);
                    if (instance == null)
                        continue;
                    var secret = SecretIndexAt(map, cell);
                    if (secret >= 0)
                    {
                        instance.SetActive(false);
                        HiddenIn(secret).Add(instance);
                    }
                    if (!instance.TryGetComponent(out BreakableProp prop))
                        continue;
                    var seed = SeedHash.Combine(currentMapSeed, (ulong)x, (ulong)y);
                    var scroll = LootRoller.RollBreakableScroll(lootTable, seed);
                    var potion = LootRoller.RollBreakablePotion(seed);
                    prop.Broken += broken =>
                    {
                        var at = broken.transform.position;
                        DropGold(BreakableProp.Gold, at, seed, GoldSource.Chest);
                        if (scroll != null)
                            DropScroll(scroll, at, SeedHash.Combine(seed, LootRoller.BreakableStream));
                        if (potion)
                            DropPotion(at, seed);
                    };
                }
            }
        }

        private const int BreakablePickSalt = 31;

        private void SpawnSecretWalls(MapData map)
        {
            // Duvar yoksa oda hiç açılamaz: içindekiler de gizli kalır, harita zaten kaya gibi çizilmiştir.
            if (secretWallPrefab == null)
                return;

            for (var i = 0; i < map.SecretDoors.Count; i++)
            {
                var wall = Create(secretWallPrefab, map.SecretDoors[i]);
                if (wall == null || !wall.TryGetComponent(out SecretWall secretWall))
                    continue;
                var index = i;
                secretWall.Revealed += _ => RevealSecret(index);
            }
        }

        /// <summary>Gizli odayı açar: harita gerçek haliyle çizilir, içindeki nesneler görünür olur.</summary>
        public void RevealSecret(int index)
        {
            if (painter != null)
                painter.Reveal(index);
            if (!hiddenObjects.TryGetValue(index, out var list))
                return;
            foreach (var go in list)
            {
                if (go != null)
                    go.SetActive(true);
            }
            hiddenObjects.Remove(index);
        }

        private GameObject PrefabFor(SpawnPoint point)
        {
            switch (point.Kind)
            {
                case SpawnKind.Enemy:
                    return enemyPrefabs.Length > 0 ? enemyPrefabs[point.Variant % enemyPrefabs.Length] : null;
                case SpawnKind.Chest:
                    return point.Hidden ? hiddenChestPrefab : chestPrefab;
                case SpawnKind.Trap:
                    return trapPrefab;
                case SpawnKind.Scroll:
                    return scrollPickupPrefab;
                default:
                    return null;
            }
        }

        private GameObject Create(GameObject prefab, Vector2Int cell)
        {
            if (prefab == null)
                return null;

            var instance = Instantiate(prefab, painter.CellCenter(cell), Quaternion.identity, transform);
            instance.SetActive(true);
            spawned.Add(instance);
            return instance;
        }

        /// <summary>Test için: bölümdeki yaşayan, elit olmayan düşmanları sırayla dört elementin eliti yapar. Kaç tane yapıldı?</summary>
        public int MakeAllElite()
        {
            var made = 0;
            foreach (var go in spawned)
            {
                if (go == null || !go.activeInHierarchy || !go.TryGetComponent(out EnemyController _) ||
                    go.GetComponent<EnemyElite>() != null || (go.TryGetComponent(out Health health) && health.IsDead))
                    continue;
                MakeElite(go, (EliteElement)(1 + made % SpawnPlanner.EliteElementCount));
                made++;
            }
            return made;
        }

        /// <summary>Düşmanı elementli elit yapar: elementinin efekti, biraz büyük boy.</summary>
        private void MakeElite(GameObject enemy, EliteElement element)
        {
            enemy.name += $" (Elit {EnemyElite.NameOf(element)})";
            enemy.AddComponent<EnemyElite>().Configure(element, eliteAuras.Find(a => a != null && a.element == element));
        }

        private static void DestroySpawned(Object obj)
        {
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        private void OnDestroy() => Clear();
    }
}
