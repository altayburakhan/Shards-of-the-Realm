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
    /// yakındaki bir noktaya savrulur (DropToss).
    /// Her yeni bölümde eski bölümün nesnelerini temizler. Elit düşmanlar güçlendirilir.
    /// </summary>
    public class SpawnDirector : MonoBehaviour
    {
        [Tooltip("Düşman türleri; plandaki Variant bu listenin sırasıdır (0 = İskelet, 1 = Goblin).")]
        [SerializeField] private GameObject[] enemyPrefabs = new GameObject[0];
        [SerializeField] private GameObject chestPrefab;
        [SerializeField] private GameObject trapPrefab;
        [Tooltip("Yerdeki / düşmandan düşen parşömen.")]
        [SerializeField] private GameObject scrollPickupPrefab;
        [Tooltip("Gizli oda kapısını kapatan kırılabilir duvar.")]
        [SerializeField] private GameObject secretWallPrefab;
        [Tooltip("Gizli odayı kırılana kadar saklayan karartmanın rengi (kamera arka planıyla aynı).")]
        [SerializeField] private Color fogColor = new Color(0.1f, 0.08f, 0.1f);
        [Tooltip("Işıktan etkilenmeyen malzeme: meşale gizli odanın örtüsünü aydınlatıp odayı ele vermesin.")]
        [SerializeField] private Material fogMaterial;
        [SerializeField] private int fogSortingOrder = 20;
        [SerializeField] private MapTilePainter painter;
        [Tooltip("Düşmanlara oyuncuya giden yolu gösterir (boşsa dümdüz yürürler).")]
        [SerializeField] private PlayerFlowField navigation;
        [Tooltip("Yerde bulunabilecek ve düşmanlardan düşebilecek parşömenler.")]
        [SerializeField] private List<ScrollDefinition> lootTable = new List<ScrollDefinition>();
        [Tooltip("Yerdeki silah/kalkan (E ile alınır).")]
        [SerializeField] private GameObject equipmentPickupPrefab;
        [Tooltip("Düşmanlardan ve bosstan düşebilecek silah ve kalkanlar.")]
        [SerializeField] private List<EquipmentDefinition> equipmentPool = new List<EquipmentDefinition>();

        [Header("Elit düşman")]
        [SerializeField] private float eliteHealthMultiplier = 2f;
        [SerializeField] private float eliteDamageMultiplier = 1.5f;
        [SerializeField] private float eliteScale = 1.2f;
        [SerializeField] private Color eliteTint = new Color(1f, 0.55f, 0.55f);

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<Object> runtimeAssets = new List<Object>();
        private MapData currentMap;

        public static readonly ulong TossStream = SeedHash.FromString("toss");
        /// <summary>Parşömen ölüm yerine daha yakın düşer; aynı düşmandan çıkan silahla üst üste binmesin.</summary>
        public const float ScrollTossDistance = 0.45f;
        public const float EquipmentTossDistance = 0.75f;

        /// <summary>Bu bölümde bir sandık açıldı (oyuncu değdi).</summary>
        public event System.Action<Chest> ChestOpened;
        /// <summary>Oyuncu yerden bir parşömen aldı.</summary>
        public event System.Action<ScrollDefinition> ScrollCollected;

        public SpawnPlan LastPlan { get; private set; }
        /// <summary>Bu bölümde hâlâ yaşayan düşmanlar.</summary>
        public KillTracker Enemies { get; } = new KillTracker();
        public IReadOnlyList<ScrollDefinition> LootTable => lootTable;

        public void SetLootTable(IEnumerable<ScrollDefinition> scrolls)
        {
            lootTable = new List<ScrollDefinition>(scrolls);
        }
        public IReadOnlyList<GameObject> Spawned => spawned;
        public float EliteHealthMultiplier => eliteHealthMultiplier;
        public Color EliteTint => eliteTint;
        public int EnemyPrefabCount => enemyPrefabs.Length;
        public bool HasChestAndTrapPrefabs => chestPrefab != null && trapPrefab != null;
        public bool HasSecretWallPrefab => secretWallPrefab != null;
        public bool HasScrollPickupPrefab => scrollPickupPrefab != null;
        public bool HasEquipmentPickupPrefab => equipmentPickupPrefab != null;
        public IReadOnlyList<EquipmentDefinition> EquipmentPool => equipmentPool;

        public void SetEquipmentDrops(GameObject pickupPrefab, IEnumerable<EquipmentDefinition> pool)
        {
            equipmentPickupPrefab = pickupPrefab;
            equipmentPool = new List<EquipmentDefinition>(pool);
        }

        public void SetScrollPickupPrefab(GameObject prefab) => scrollPickupPrefab = prefab;

        public void SetSecretWallPrefab(GameObject prefab) => secretWallPrefab = prefab;

        public void SetFogMaterial(Material material) => fogMaterial = material;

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

        /// <summary>Eski nesneleri temizler, planı çıkarır ve nesneleri yerleştirir.</summary>
        public SpawnPlan Spawn(MapData map, ulong mapSeed, GenerationSettings settings, IReadOnlyList<ScrollSynergy> activeSynergies)
        {
            Clear();
            currentMap = map;
            LastPlan = SpawnPlanner.Plan(map, mapSeed, settings, activeSynergies, Mathf.Max(1, enemyPrefabs.Length));
            var loot = LootRoller.RollScrolls(LastPlan.Count(SpawnKind.Scroll), lootTable, mapSeed);
            var scrollIndex = 0;
            var enemyCount = 0;

            foreach (var point in LastPlan.Points)
            {
                var instance = Create(PrefabFor(point), point.Cell);
                if (instance != null && point.Kind == SpawnKind.Chest && instance.TryGetComponent(out Chest chest))
                    chest.Opened += OnChestOpened;
                if (point.Kind == SpawnKind.Scroll)
                    SetupPickup(instance, loot[scrollIndex++]);

                if (instance == null || point.Kind != SpawnKind.Enemy)
                    continue;

                if (instance.TryGetComponent(out Health health))
                {
                    var drop = LootRoller.RollDrop(lootTable, mapSeed, enemyCount, point.Elite);
                    var gear = EquipmentDrops.Roll(equipmentPool, mapSeed, enemyCount, point.Elite);
                    var tossSeed = SeedHash.Combine(mapSeed, TossStream, (ulong)enemyCount);
                    var body = instance.transform;
                    health.Died += () =>
                    {
                        Enemies.Kill();
                        if (body == null)
                            return;
                        if (drop != null)
                            DropScroll(drop, body.position, tossSeed);
                        if (gear != null)
                            DropEquipment(gear, body.position, tossSeed);
                    };
                    enemyCount++;
                }

                if (navigation != null && instance.TryGetComponent(out EnemyController controller))
                    controller.Navigation = navigation;
                if (point.Elite)
                    MakeElite(instance);
            }

            SpawnSecretWalls(map);
            Enemies.Reset(enemyCount);
            return LastPlan;
        }

        /// <summary>Başka yerde yaratılan nesneyi bölümün nesnelerine katar (bölüm temizlenince o da kalkar).</summary>
        public void Adopt(GameObject instance)
        {
            if (instance == null || spawned.Contains(instance))
                return;
            instance.transform.SetParent(transform, true);
            spawned.Add(instance);
        }

        public void Clear()
        {
            foreach (var go in spawned)
            {
                if (go != null)
                    DestroySpawned(go);
            }
            spawned.Clear();

            foreach (var asset in runtimeAssets)
            {
                if (asset != null)
                    DestroySpawned(asset);
            }
            runtimeAssets.Clear();
            Enemies.Reset(0);
        }

        private void OnChestOpened(Chest chest) => ChestOpened?.Invoke(chest);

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
            pickup.Scroll = scroll;
            pickup.Tint(ScrollPalette.PickupTint(scroll.id));
            pickup.Collected += OnPickupCollected;
        }

        private void DropScroll(ScrollDefinition scroll, Vector3 position, ulong tossSeed)
        {
            if (scrollPickupPrefab == null)
                return;
            var instance = TossOut(scrollPickupPrefab, position, tossSeed, ScrollTossDistance);
            SetupPickup(instance, scroll);
        }

        /// <summary>Silah/kalkanı ölüm yerinden yakındaki yürünebilir bir noktaya savurur.</summary>
        public EquipmentPickup DropEquipment(EquipmentDefinition item, Vector3 position, ulong tossSeed)
        {
            if (equipmentPickupPrefab == null || item == null)
                return null;
            var instance = TossOut(equipmentPickupPrefab, position, tossSeed, EquipmentTossDistance);
            if (!instance.TryGetComponent(out EquipmentPickup pickup))
                return null;
            pickup.SetItem(item);
            return pickup;
        }

        /// <summary>Boss her zaman bir parça düşürür (boss arenası haritasında).</summary>
        public EquipmentPickup DropBossEquipment(MapData map, ulong seed, Vector3 position)
        {
            currentMap = map;
            return DropEquipment(EquipmentDrops.RollBoss(equipmentPool, seed), position, SeedHash.Combine(seed, TossStream));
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

        private bool IsWalkable(Vector3 position) =>
            currentMap == null || painter == null || currentMap.IsWalkable(painter.WorldToCell(position));

        private void OnPickupCollected(ScrollPickup pickup) => ScrollCollected?.Invoke(pickup.Scroll);

        private void SpawnSecretWalls(MapData map)
        {
            // Duvar yoksa karartma da kurulmaz; yoksa oda sonsuza kadar karanlıkta kalırdı.
            if (secretWallPrefab == null)
                return;

            for (var i = 0; i < map.SecretDoors.Count; i++)
            {
                var fog = CreateFog(map.SecretRooms[i]);
                var wall = Create(secretWallPrefab, map.SecretDoors[i]);
                if (wall != null && wall.TryGetComponent(out SecretWall secretWall))
                    secretWall.SetFog(fog);
            }
        }

        /// <summary>Odayı ve etrafındaki duvar halkasını kaplayan düz renk kare.</summary>
        private GameObject CreateFog(RectInt room)
        {
            var fog = new GameObject("SecretFog");
            fog.transform.SetParent(transform, false);
            var min = painter.CellCenter(new Vector2Int(room.xMin - 1, room.yMin - 1));
            var max = painter.CellCenter(new Vector2Int(room.xMax, room.yMax));
            fog.transform.position = (min + max) * 0.5f;
            fog.transform.localScale = new Vector3(room.width + 2, room.height + 2, 1f);

            var renderer = fog.AddComponent<SpriteRenderer>();
            renderer.sprite = FogSprite();
            renderer.color = fogColor;
            renderer.sortingOrder = fogSortingOrder;
            if (fogMaterial != null)
                renderer.sharedMaterial = fogMaterial;

            spawned.Add(fog);
            return fog;
        }

        private Sprite fogSprite;

        private Sprite FogSprite()
        {
            if (fogSprite == null)
            {
                // 1x1 birimlik beyaz kare; rengi SpriteRenderer verir.
                fogSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                runtimeAssetsKeep.Add(fogSprite);
            }
            return fogSprite;
        }

        private readonly List<Object> runtimeAssetsKeep = new List<Object>();

        private GameObject PrefabFor(SpawnPoint point)
        {
            switch (point.Kind)
            {
                case SpawnKind.Enemy:
                    return enemyPrefabs.Length > 0 ? enemyPrefabs[point.Variant % enemyPrefabs.Length] : null;
                case SpawnKind.Chest:
                    return chestPrefab;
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

        private void MakeElite(GameObject enemy)
        {
            enemy.name += " (Elit)";
            enemy.transform.localScale *= eliteScale;

            if (enemy.TryGetComponent(out EnemyController controller) && controller.Definition != null)
            {
                // Ortak tanımı bozmamak için bu düşmana özel bir kopya.
                var elite = Instantiate(controller.Definition);
                elite.maxHealth = Mathf.RoundToInt(elite.maxHealth * eliteHealthMultiplier);
                elite.attackDamage = Mathf.RoundToInt(elite.attackDamage * eliteDamageMultiplier);
                runtimeAssets.Add(elite);
                controller.SetDefinition(elite);
            }

            if (enemy.TryGetComponent(out HitFlash flash))
                flash.SetBaseColor(eliteTint);
            else
            {
                var sprite = enemy.GetComponentInChildren<SpriteRenderer>();
                if (sprite != null)
                    sprite.color = eliteTint;
            }
        }

        private static void DestroySpawned(Object obj)
        {
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        private void OnDestroy()
        {
            Clear();
            foreach (var asset in runtimeAssetsKeep)
            {
                if (asset != null)
                    DestroySpawned(asset);
            }
        }
    }
}
