using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sandbox'ta her özelliği denemek için hile paneli (yalnızca editörde ve geliştirme build'inde). F1 açar/kapatır.
    /// Yükseltmeler (tıklayınca sonraki tier, "Son" ile son tier), ekipman takma (seçilen eşya tieriyle), düşman/tuzak
    /// ve kırılabilir eşya koyma, düşmanları öldürme, can doldurma, ölümsüzlük ve yükseltmeleri sıfırlama. Fare panelin
    /// üstündeyken oyuncu saldırmaz. Yeni eşya, düşman ve nesneler buraya da eklenir (denenebilsin).
    /// </summary>
    public class SandboxCheatPanel : MonoBehaviour
    {
        [SerializeField] private PlayerUpgrades player;
        [SerializeField] private UpgradeDefinition[] upgrades = new UpgradeDefinition[0];
        [SerializeField] private EquipmentDefinition[] equipment = new EquipmentDefinition[0];
        [SerializeField] private GameObject[] enemyPrefabs = new GameObject[0];
        [SerializeField] private GameObject trapPrefab;
        [Tooltip("Kırılabilir fıçı/küp/testi (BreakableProp).")]
        [SerializeField] private GameObject[] propPrefabs = new GameObject[0];
        [SerializeField] private EquipmentTier selectedTier = EquipmentTier.White;
        [Tooltip("Ekipman düğmelerinin takacağı eşya seviyesi (ItemLevel).")]
        [SerializeField] private int selectedLevel = ItemLevel.Max;
        [Tooltip("Düşman ve tuzağın oyuncunun nişan yönünde konacağı uzaklık (birim).")]
        [SerializeField] private float spawnDistance = 2f;
        [SerializeField] private bool open;

        /// <summary>Panelin genişliği (540 yükseklikli referans ölçüde); dar ekranda ekranın bu oranından geniş olmaz.</summary>
        private const float Width = 380f;
        private const float MaxScreenShare = 0.45f;
        /// <summary>GUILayout düğmelerinin arasındaki boşluk (varsayılan kaplamada kenar boşluğu 4).</summary>
        private const float Gap = 4f;
        /// <summary>Bir satırdaki düğme sayısı: panel taşmasın (bosslarla 6 düşman tek satıra sığmıyordu).</summary>
        public const int EnemyColumns = 3;
        /// <summary>Kılıç ve kalkan düğmeleri (her birinden 30'dan fazla var) üç sütunda.</summary>
        public const int EquipmentColumns = 3;
        private const float ReferenceHeight = 540f;
        private readonly List<GameObject> spawned = new List<GameObject>();
        private Vector2 scroll;
        private Rect panelRect;
        private PlayerInputReader input;
        /// <summary>Kaydırma alanının içindeki kullanılabilir genişlik: hiçbir satır bundan geniş olmaz (yana taşıp kesilmesin).</summary>
        private float contentWidth;

        public bool IsOpen => open;
        public bool GodMode { get; set; }
        public IReadOnlyList<GameObject> Spawned => spawned;
        public IReadOnlyList<EquipmentDefinition> Equipment => equipment;
        public IReadOnlyList<GameObject> PropPrefabs => propPrefabs;

        /// <summary>Ekipman düğmelerinin takacağı tier.</summary>
        public EquipmentTier SelectedTier
        {
            get => selectedTier;
            set => selectedTier = value;
        }

        /// <summary>
        /// Ekipman düğmelerinin takacağı eşya seviyesi. Değişince Sandbox o bölümdeymiş gibi davranır
        /// (EquipmentEffects.RoomNumber): eşya özelliklerinin bölümle büyüyen hasarı (EffectDamageScale) burada denenir.
        /// </summary>
        public int SelectedLevel
        {
            get => selectedLevel;
            set
            {
                selectedLevel = Mathf.Clamp(value, 1, ItemLevel.Full);
                EquipmentEffects.RoomNumber = selectedLevel;
            }
        }

        public void SetProps(GameObject[] props) => propPrefabs = props ?? new GameObject[0];

        private GameObject scrollPickupPrefab;
        private ScrollDefinition[] scrollTypes = new ScrollDefinition[0];

        public IReadOnlyList<ScrollDefinition> ScrollTypes => scrollTypes;

        /// <summary>Dünya bölümünde her parşömen türünü yere bırakan düğmeler (yerdeki görünüşü denemek için).</summary>
        public void SetScrolls(GameObject pickupPrefab, ScrollDefinition[] scrolls)
        {
            scrollPickupPrefab = pickupPrefab;
            scrollTypes = scrolls ?? new ScrollDefinition[0];
        }

        /// <summary>Parşömeni nişan yönüne yere bırakır (türünün simgesi ve renginde).</summary>
        public ScrollPickup DropScroll(ScrollDefinition scroll)
        {
            var instance = Spawn(scrollPickupPrefab);
            if (instance == null || !instance.TryGetComponent(out ScrollPickup pickup))
                return null;
            pickup.Show(scroll);
            return pickup;
        }

        public static bool IsEnabled => RunDebugKeys.IsEnabled;

        public void Configure(PlayerUpgrades playerUpgrades, UpgradeDefinition[] upgradeList, EquipmentDefinition[] items,
            GameObject[] enemies, GameObject trap)
        {
            player = playerUpgrades;
            upgrades = upgradeList ?? new UpgradeDefinition[0];
            equipment = items ?? new EquipmentDefinition[0];
            enemyPrefabs = enemies ?? new GameObject[0];
            trapPrefab = trap;
        }

        public void Toggle() => open = !open;

        /// <summary>Yükseltmenin sonraki tier'ını (ya da bir kez daha) verir; sınırdaysa false.</summary>
        public bool TakeNext(UpgradeDefinition upgrade) => player != null && player.Apply(upgrade);

        /// <summary>Yükseltmeyi son tier'ına (ya da en fazla alınma sayısına) kadar verir.</summary>
        public void TakeAll(UpgradeDefinition upgrade)
        {
            while (TakeNext(upgrade))
            {
            }
        }

        public void ClearUpgrades()
        {
            if (player == null)
                return;
            player.ClearAll();
            var icons = FindAnyObjectByType<UpgradeIcons>();
            if (icons != null)
                icons.Refresh();
        }

        /// <summary>Parçayı seçili tierle takar.</summary>
        public void Equip(EquipmentDefinition item)
        {
            if (player != null && player.TryGetComponent(out PlayerEquipment playerEquipment))
                playerEquipment.Equip(item, selectedTier, selectedLevel);
        }

        /// <summary>Kemere bir can iksiri ekler (doluysa eklemez); telefonda iksir taşınmadığından hemen içilir.</summary>
        public bool GivePotion() =>
            player != null && player.TryGetComponent(out PotionBelt belt) &&
            (PotionBelt.DrinksOnPickup ? belt.DrinkNow() > 0 : belt.TryAdd());

        public void Heal()
        {
            if (player != null && player.TryGetComponent(out Health health))
                health.Heal(health.Max);
        }

        /// <summary>Düşmanı ya da tuzağı oyuncunun nişan yönünde, biraz önüne koyar.</summary>
        public GameObject Spawn(GameObject prefab)
        {
            if (prefab == null || player == null)
                return null;
            var instance = Instantiate(prefab, SpawnPosition(), Quaternion.identity);
            spawned.Add(instance);
            return instance;
        }

        public Vector3 SpawnPosition()
        {
            var aim = player.TryGetComponent(out PlayerCombat combat) ? combat.Aim : Vector2.down;
            if (aim.sqrMagnitude < 0.0001f)
                aim = Vector2.down;
            return player.transform.position + (Vector3)(aim.normalized * spawnDistance);
        }

        /// <summary>Sahnedeki bütün düşmanları öldürür, panelin koyduğu tuzakları kaldırır.</summary>
        public void ClearWorld()
        {
            foreach (var health in FindObjectsByType<Health>(FindObjectsSortMode.None))
            {
                if (health.Faction == Faction.Enemy && !health.IsDead)
                    health.Kill();
            }
            foreach (var item in spawned)
            {
                if (item == null || item.GetComponent<Health>() != null)
                    continue;
                if (Application.isPlaying)
                    Destroy(item);
                else
                    DestroyImmediate(item);
            }
            spawned.RemoveAll(item => item == null);
        }

        private void Update()
        {
            if (!IsEnabled)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                Toggle();
            if (GodMode)
                Heal();

            // Panele tıklarken oyuncu saldırmasın/blok yapmasın.
            if (input == null && player != null)
                input = player.GetComponent<PlayerInputReader>();
            if (input != null && !GameMenu.IsAnyOpen)
                input.enabled = !(open && MouseOverPanel());
        }

        private bool MouseOverPanel()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return false;
            var scale = Screen.height / ReferenceHeight;
            var position = mouse.position.ReadValue();
            var guiPoint = new Vector2(position.x / scale, (Screen.height - position.y) / scale);
            return panelRect.Contains(guiPoint);
        }

        /// <summary>Oyun arayüzünün kök paneli (HudBuilder.HudPanelName): alt kenarda, panelin üstüne çizilir.</summary>
        private const string HudPanelName = "HudPanel";
        private const float HudScanSeconds = 0.5f;
        private RectTransform hudPanel;
        private float hudTopPixels;
        private float hudScannedAt = -1f;
        private readonly Vector3[] corners = new Vector3[4];

        /// <summary>
        /// HUD'un (can küresi, menü kanadı) panelin altına düşen kısmının ekranın altından yüksekliği (piksel). Tuval
        /// panelin üstüne çizildiği için panel bunun üstünde biter; HUD ölçeği değişirse yeniden ölçülür.
        /// </summary>
        private float HudTopUnder(float leftPixels)
        {
            if (Time.unscaledTime - hudScannedAt < HudScanSeconds)
                return hudTopPixels;
            hudScannedAt = Time.unscaledTime;
            if (hudPanel == null)
            {
                var found = GameObject.Find(HudPanelName);
                hudPanel = found != null ? found.transform as RectTransform : null;
            }
            hudTopPixels = 0f;
            if (hudPanel == null || !hudPanel.gameObject.activeInHierarchy)
                return hudTopPixels;
            foreach (var graphic in hudPanel.GetComponentsInChildren<UnityEngine.UI.Graphic>())
            {
                if (!graphic.enabled || graphic.color.a <= 0f)
                    continue;
                graphic.rectTransform.GetWorldCorners(corners);
                if (corners[2].x > leftPixels)
                    hudTopPixels = Mathf.Max(hudTopPixels, corners[1].y);
            }
            return hudTopPixels;
        }

        private void OnGUI()
        {
            if (!IsEnabled)
                return;
            if (ShowMarks)
                DrawMarks();
            var scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var screenHeight = ReferenceHeight;

            if (!open)
            {
                GUI.Label(new Rect(8f, screenHeight - 22f, 400f, 20f), Loc.Get("sandbox.open_hint"));
                return;
            }

            var screenWidth = Screen.width / scale;
            var width = Mathf.Min(Width, screenWidth * MaxScreenShare);
            var left = screenWidth - width - 8f;
            var hudTop = HudTopUnder(left * scale) / scale;
            panelRect = new Rect(left, 8f, width, Mathf.Max(120f, screenHeight - 16f - hudTop));
            var bar = GUI.skin.verticalScrollbar;
            contentWidth = width - GUI.skin.box.padding.horizontal - bar.fixedWidth - bar.margin.horizontal - Gap;
            GUILayout.BeginArea(panelRect, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll, false, true, GUIStyle.none, bar);
            GUILayout.BeginVertical(GUILayout.Width(contentWidth));
            DrawPlayer();
            DrawUpgrades();
            DrawEquipment();
            DrawWorld();
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawPlayer()
        {
            GUILayout.Label(Loc.Get("sandbox.player"), Rich());
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.Get("sandbox.heal"), Cell(2)))
                Heal();
            GodMode = GUILayout.Toggle(GodMode, Loc.Get("sandbox.god_mode"), Cell(2));
            GUILayout.EndHorizontal();
            if (GUILayout.Button(Loc.Get("sandbox.clear_upgrades"), Cell(1)))
                ClearUpgrades();
            if (GUILayout.Button(Loc.Get("sandbox.give_potion"), Cell(1)))
                GivePotion();
            if (GUILayout.Button(Loc.Get("sandbox.reset_encounters"), Cell(1)))
                FindFirstObjectByType<EncounterScreen>()?.ResetSeen();
            if (GUILayout.Button(Loc.Get("sandbox.reset_hints"), Cell(1)))
                ClassHints.ResetSeen();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.Get("sandbox.fill_bestiary"), Cell(2)))
                BestiaryScreen.MarkAllSeen();
            if (GUILayout.Button(Loc.Get("menu.bestiary"), Cell(2)))
                BestiaryScreen.Open();
            GUILayout.EndHorizontal();
            DrawMage();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.Get("sandbox.give_shard"), Cell(2)))
                FindFirstObjectByType<ShardTabletScreen>()?.GrantNext();
            if (GUILayout.Button(Loc.Get("sandbox.reset_shards"), Cell(2)))
                ShardTabletScreen.ResetShards();
            GUILayout.EndHorizontal();
        }

        // ---- Büyücü (SHA-43) ----

        /// <summary>"İzleri göster": düşmanların başında element izi ve kalan süresi yazıyla (Test Araçları da açar).</summary>
        public static bool ShowMarks { get; set; }

        private readonly List<ElementMarks> shownMarks = new List<ElementMarks>();
        private float marksScannedAt = -1f;

        /// <summary>Sınıf değiştirme, Yankı'yı doldurma ve izleri gösterme.</summary>
        private void DrawMage()
        {
            var mage = Core.PlayerClasses.IsMage(Core.PlayerClasses.Selected);
            var current = Loc.Get(mage ? "class.mage.name" : "class.warrior.name");
            var other = Loc.Get(mage ? "class.warrior.name" : "class.mage.name");
            if (GUILayout.Button(Loc.Format("sandbox.switch_class", current, other), Cell(1)))
                SwitchClass();
            var echo = FindFirstObjectByType<MageEcho>();
            if (echo != null && echo.isActiveAndEnabled)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Loc.Get("sandbox.fill_echo"), Cell(2)))
                    FillEcho();
                ShowMarks = GUILayout.Toggle(ShowMarks, Loc.Get("sandbox.show_marks"), Cell(2));
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>Öbür sınıfa geçer: seçili sınıfı değiştirir ve sahneyi yeniden yükler (sınıf Awake'te kurulur).</summary>
        public static void SwitchClass()
        {
            var next = Core.PlayerClasses.IsMage(Core.PlayerClasses.Selected) ? Core.PlayerClasses.Warrior : Core.PlayerClasses.Mage;
            Core.PlayerClasses.Selected = next;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.name);
        }

        /// <summary>Büyücünün Yankı barını doldurur.</summary>
        public static void FillEcho()
        {
            var echo = FindFirstObjectByType<MageEcho>();
            if (echo != null)
                echo.Add(MageEcho.Max);
        }

        /// <summary>Düşmanların başında izin adı ve kalan süresi (ekran koordinatında, ölçeksiz).</summary>
        private void DrawMarks()
        {
            var camera = Camera.main;
            if (camera == null)
                return;
            if (Time.unscaledTime - marksScannedAt > 0.25f)
            {
                marksScannedAt = Time.unscaledTime;
                shownMarks.Clear();
                shownMarks.AddRange(FindObjectsByType<ElementMarks>(FindObjectsSortMode.None));
            }
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 13 };
            foreach (var marks in shownMarks)
            {
                if (marks == null || !marks.Mark.HasValue)
                    continue;
                var screen = camera.WorldToScreenPoint(marks.transform.position + Vector3.up * 1.1f);
                if (screen.z < 0f)
                    continue;
                var element = marks.Mark.Value;
                var left = marks.Remaining;
                var time = float.IsPositiveInfinity(left) ? "∞" : left.ToString("0.0");
                var color = ColorUtility.ToHtmlStringRGB(MageCasting.ElementColor(element));
                var text = $"<color=#{color}>{Loc.Get("element." + element.ToString().ToLowerInvariant())} {time}</color>";
                GUI.Label(new Rect(screen.x - 70f, Screen.height - screen.y - 10f, 140f, 20f), text, style);
            }
        }

        private void DrawUpgrades()
        {
            GUILayout.Space(6f);
            GUILayout.Label(Loc.Get("sandbox.upgrades"), Rich());
            string section = null;
            // Telefonda büyücünün Element Yolu kartları da (SHA-151).
            foreach (var upgrade in ElementPaths.WithPaths(upgrades))
            {
                if (upgrade == null)
                    continue;
                var group = string.IsNullOrEmpty(upgrade.subclass) ? Loc.Get("upgrade_category.general") : upgrade.subclass;
                if (group != section)
                {
                    section = group;
                    GUILayout.Label("— " + group, Rich());
                }
                var level = player != null ? player.LevelOf(upgrade) : 0;
                GUILayout.BeginHorizontal();
                GUI.enabled = player != null && player.CanTake(upgrade);
                if (GUILayout.Button($"{upgrade.Name}  {level}/{upgrade.MaxLevel}", GUILayout.Width(contentWidth - 44f - Gap * 3f)))
                    TakeNext(upgrade);
                if (GUILayout.Button(Loc.Get("sandbox.last_tier"), GUILayout.Width(44f)))
                    TakeAll(upgrade);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        private void DrawEquipment()
        {
            GUILayout.Space(6f);
            var playerEquipment = player != null ? player.GetComponent<PlayerEquipment>() : null;
            var bonus = playerEquipment != null ? playerEquipment.ChestChanceBonus : 0f;
            GUILayout.Label(Loc.Format("sandbox.equipment", Mathf.RoundToInt(bonus * 100f)), Rich());
            GUILayout.Label("— " + Loc.Get("sandbox.tier_to_equip"), Rich());
            GUILayout.BeginHorizontal();
            for (var t = 0; t < EquipmentTiers.Count; t++)
            {
                var tier = (EquipmentTier)t;
                var name = EquipmentTiers.NameOf(tier);
                var label = EquipmentTiers.Colored(tier == selectedTier ? "[" + name + "]" : name, tier);
                if (GUILayout.Button(label, RichButton(), Cell(EquipmentTiers.Count)))
                    selectedTier = tier;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-", GUILayout.Width(28f)))
                SelectedLevel = selectedLevel - 1;
            GUILayout.Label(Loc.Format("equipment.item_level", Loc.Number(selectedLevel)) + "  " +
                Loc.PercentText(ItemLevel.Scale(selectedLevel)), GUILayout.Width(contentWidth - 56f - Gap * 4f));
            if (GUILayout.Button("+", GUILayout.Width(28f)))
                SelectedLevel = selectedLevel + 1;
            GUILayout.EndHorizontal();
            foreach (var slot in new[] { EquipmentSlot.Weapon, EquipmentSlot.Shield, EquipmentSlot.Armor, EquipmentSlot.Boots, EquipmentSlot.Gloves })
            {
                GUILayout.Label("— " + Loc.Get(SlotKey(slot)), Rich());
                var items = new List<EquipmentDefinition>();
                foreach (var item in equipment)
                {
                    if (item != null && item.slot == slot)
                        items.Add(item);
                }
                ButtonGrid(items.Count, EquipmentColumns, i =>
                {
                    var item = items[i];
                    var worn = playerEquipment != null &&
                               playerEquipment.ItemIn(item.slot) == item;
                    // Takılı olan köşeli parantezli, kendi tierinin renginde.
                    var label = worn
                        ? EquipmentTiers.Colored("[" + Short(item) + "]", playerEquipment.TierOf(item.slot))
                        : Short(item);
                    if (GUILayout.Button(label, RichButton(), Cell(EquipmentColumns)))
                        Equip(item);
                });
                if (slot == EquipmentSlot.Armor && playerEquipment != null && playerEquipment.Armor != null &&
                    GUILayout.Button(Loc.Get("sandbox.remove_armor"), Cell(1)))
                    playerEquipment.UnequipArmor();
            }
        }

        private static string SlotKey(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => "slot.weapon",
            EquipmentSlot.Shield => "slot.shield",
            EquipmentSlot.Boots => "slot.boots",
            EquipmentSlot.Gloves => "slot.gloves",
            _ => "slot.armor",
        };

        private void DrawWorld()
        {
            GUILayout.Space(6f);
            GUILayout.Label(Loc.Get("sandbox.world"), Rich());
            var prefabs = new List<GameObject>();
            foreach (var prefab in enemyPrefabs)
            {
                if (prefab != null)
                    prefabs.Add(prefab);
            }
            ButtonGrid(prefabs.Count, EnemyColumns, i =>
            {
                if (GUILayout.Button(prefabs[i].name, Cell(EnemyColumns)))
                    Spawn(prefabs[i]);
            });
            var props = new List<GameObject>();
            foreach (var prefab in propPrefabs)
            {
                if (prefab != null)
                    props.Add(prefab);
            }
            if (props.Count > 0)
                GUILayout.Label("— " + Loc.Get("sandbox.breakables"), Rich());
            ButtonGrid(props.Count, EnemyColumns, i =>
            {
                if (GUILayout.Button(props[i].name.Replace("Breakable_", ""), Cell(EnemyColumns)))
                    Spawn(props[i]);
            });
            if (scrollPickupPrefab != null && scrollTypes.Length > 0)
            {
                GUILayout.Label("— " + Loc.Get("gamemenu.scroll"), Rich());
                ButtonGrid(scrollTypes.Length, EnemyColumns, i =>
                {
                    if (scrollTypes[i] != null && GUILayout.Button(scrollTypes[i].Name, Cell(EnemyColumns)))
                        DropScroll(scrollTypes[i]);
                });
            }
            GUILayout.BeginHorizontal();
            GUI.enabled = trapPrefab != null;
            if (GUILayout.Button(Loc.Get("sandbox.place_trap"), Cell(2)))
                Spawn(trapPrefab);
            GUI.enabled = true;
            if (GUILayout.Button(Loc.Get("sandbox.clear_world"), Cell(2)))
                ClearWorld();
            GUILayout.EndHorizontal();
        }

        /// <summary>Düğmeleri satır başına columns tane olacak şekilde dizer (son satır boş hücrelerle doldurulur).</summary>
        private void ButtonGrid(int count, int columns, System.Action<int> drawButton)
        {
            for (var start = 0; start < count; start += columns)
            {
                GUILayout.BeginHorizontal();
                for (var i = start; i < start + columns; i++)
                {
                    if (i < count)
                        drawButton(i);
                    else
                        GUILayout.Label(GUIContent.none, Cell(columns));
                }
                GUILayout.EndHorizontal();
            }
        }

        // "Meteorit Kılıç" -> "Meteorit": düğmeler bir satıra sığsın.
        private static string Short(EquipmentDefinition item)
        {
            var name = item.Name ?? item.id;
            var space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }

        /// <summary>Satırda columns hücreden birinin genişliği: hücreler ve aralarındaki boşluklar contentWidth'e sığar.</summary>
        private GUILayoutOption Cell(int columns) =>
            GUILayout.Width(Mathf.Max(8f, (contentWidth - Gap * (columns + 1)) / columns));

        private static GUIStyle Rich() => new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

        private static GUIStyle RichButton() => new GUIStyle(GUI.skin.button) { richText = true };

        private void OnDisable()
        {
            if (input != null)
                input.enabled = true;
        }
    }
}
