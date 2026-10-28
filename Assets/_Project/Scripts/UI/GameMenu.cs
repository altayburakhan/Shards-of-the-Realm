using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekstra menü: sağ altta alt HUD gibi bir şerit ve üstünde simgeli dört düğme (çanta Envanter, harita Harita, ağaç
    /// Yetenekler, çark Ayarlar; fare üstüne gelince adı yazar). Düğme ya da M (Harita) oyunu durdurup menüyü o sekmede
    /// açar. Envanter: takılı kılıç, kalkan ve zırh (özellikleriyle) ve parşömenler. Harita: bölümün keşfedilen
    /// kısmı (MapExploration), oyuncu ve bulunduysa çıkış. Yetenekler: bu run'da alınan yükseltmeler, kademeleri ve
    /// sonraki kademe. Ayarlar: ses ayarları (AudioPrefs). Esc ya da "Kapat" kapatır. Oyun başka sebeple durmuşsa ya da
    /// oyuncu ölmüşse açılmaz.
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        public enum Tab
        {
            Inventory,
            Map,
            Skills,
            Settings,
        }

        public const int SortingOrder = 88;
        public const string ButtonLabel = "Menü";
        /// <summary>Şeritteki düğmelerin adı (fare üstüne gelince) ve kısayolu.</summary>
        public static readonly string[] BarTips = { "Envanter", "Harita (M)", "Yetenekler", "Ayarlar" };
        private const float BarSlotSize = 36f;
        private const float BarIconSize = 28f;
        private const float BarSpacing = 6f;
        /// <summary>Şerit alt HUD ile aynı ölçekte çizilir.</summary>
        public const float BarScale = 2f / 3f;
        private static readonly string[] TabLabels = { "Envanter", "Harita", "Yetenekler", "Ayarlar" };
        private const float WindowWidth = 480f;
        private const float WindowHeight = 300f;
        private const float TabWidth = 92f;
        private const float TabHeight = 20f;
        private const float ContentTop = 62f;
        private const float ContentInset = 26f;
        /// <summary>Alt kenarda Kapat düğmesine yer.</summary>
        private const float ContentBottom = 40f;
        private static readonly Color TitleColor = new Color(1f, 0.85f, 0.4f);
        private static readonly Color BodyColor = new Color(0.9f, 0.86f, 0.78f);
        private static readonly Color DimText = new Color(0.62f, 0.58f, 0.52f);
        private static readonly Color ActiveTab = new Color(1f, 0.85f, 0.4f);

        public static readonly Color FloorColor = new Color(0.47f, 0.4f, 0.32f, 1f);
        public static readonly Color WallColor = new Color(0.2f, 0.15f, 0.11f, 1f);
        public static readonly Color PitColor = new Color(0.04f, 0.04f, 0.07f, 1f);
        public static readonly Color PlayerColor = new Color(1f, 0.9f, 0.3f, 1f);
        public static readonly Color ExitColor = new Color(0.45f, 0.85f, 1f, 1f);

        /// <summary>Herhangi bir oyun menüsü açık mı ya da bu karede mi kapandı (Esc menüsü aynı basışla açılmasın)?</summary>
        public static bool BlocksPause => IsAnyOpen || Time.frameCount == lastClosedFrame;

        /// <summary>Bir oyun menüsü açık mı (oyuncu girişi kapalı kalmalı)? Yok edilmiş menüler sayılmaz.</summary>
        public static bool IsAnyOpen
        {
            get
            {
                OpenMenus.RemoveAll(menu => menu == null || !menu.IsOpen);
                return OpenMenus.Count > 0;
            }
        }

        private static readonly List<GameMenu> OpenMenus = new List<GameMenu>();
        private static int lastClosedFrame = -1;

        [SerializeField] private Health playerHealth;
        [SerializeField] private Behaviour playerInput;
        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private MapExploration exploration;
        [SerializeField] private DungeonRun run;
        [SerializeField] private ExitPortal exit;
        [SerializeField] private Font font;
        [SerializeField] private Sprite windowSprite;
        [SerializeField] private Sprite buttonFrame;
        [SerializeField] private Sprite barSprite;
        [SerializeField] private Sprite[] barIcons = new Sprite[0];
        [SerializeField] private Vector2 barOffset = new Vector2(-8f, 8f);

        private GameObject panel;
        private readonly List<Button> barButtons = new List<Button>();
        private Text barTip;
        private readonly List<Button> tabButtons = new List<Button>();
        private readonly List<GameObject> pages = new List<GameObject>();
        private readonly Text[] slotLabels = new Text[3];
        private readonly Image[] slotIcons = new Image[3];
        private readonly Image[] slotBackgrounds = new Image[3];
        private readonly string[] slotDetails = new string[3];
        private Text detailText;
        private ScrollRect detailScroll;
        private int selectedSlot;
        private Text scrollText;
        private Text skillsText;
        private Text skillsTextRight;
        private RawImage mapImage;
        private Texture2D mapTexture;
        private Image playerMarker;
        private Image exitMarker;
        private Text mapEmpty;
        private int drawnVersion = -1;
        private Slider masterSlider;
        private Slider effectsSlider;
        private Slider enemiesSlider;
        private bool inputWasEnabled;

        public bool IsOpen => panel != null && panel.activeSelf;
        public Tab CurrentTab { get; private set; }
        /// <summary>Şeritteki düğmeler (sekme sırasıyla).</summary>
        public IReadOnlyList<Button> BarButtons => barButtons;
        public Texture2D MapTexture => mapTexture;
        public string InventoryText(int slot) => slotDetails[slot] ?? string.Empty;
        public int SelectedSlot => selectedSlot;
        public string SkillsText => skillsText != null ? skillsText.text + "\n" + skillsTextRight.text : string.Empty;

        public void Bind(Health health, Behaviour input, PlayerEquipment playerEquipment, PlayerUpgrades playerUpgrades,
            MapExploration mapExploration, Font labelFont, Sprite window, Sprite frame, Sprite bar, Sprite[] icons,
            Vector2 offset, DungeonRun dungeonRun = null, ExitPortal exitPortal = null)
        {
            playerHealth = health;
            playerInput = input;
            equipment = playerEquipment;
            upgrades = playerUpgrades;
            exploration = mapExploration;
            font = labelFont;
            windowSprite = window;
            buttonFrame = frame;
            barSprite = bar;
            barIcons = icons ?? new Sprite[0];
            barOffset = offset;
            run = dungeonRun;
            exit = exitPortal;
            EnsureBuilt();
            panel.SetActive(false);
        }

        /// <summary>Oyunu durdurup menüyü verilen sekmede açar (oyun başka sebeple durmuşsa ya da oyuncu ölmüşse açılmaz).</summary>
        public bool Open(Tab tab = Tab.Inventory)
        {
            EnsureBuilt();
            if (IsOpen)
            {
                ShowTab(tab);
                return true;
            }
            if ((Application.isPlaying && Time.timeScale == 0f) || (playerHealth != null && playerHealth.IsDead))
                return false;
            panel.SetActive(true);
            if (!OpenMenus.Contains(this))
                OpenMenus.Add(this);
            ShowTab(tab);
            if (Application.isPlaying)
                Time.timeScale = 0f;
            if (playerInput != null)
            {
                inputWasEnabled = playerInput.enabled;
                playerInput.enabled = false;
            }
            SfxPlayer.Play(SfxId.UiClick);
            return true;
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            panel.SetActive(false);
            OpenMenus.Remove(this);
            lastClosedFrame = Time.frameCount;
            if (Application.isPlaying)
                Time.timeScale = 1f;
            if (playerInput != null)
                playerInput.enabled = inputWasEnabled;
        }

        public void Toggle(Tab tab)
        {
            if (IsOpen && CurrentTab == tab)
                Close();
            else
                Open(tab);
        }

        public void ShowTab(Tab tab)
        {
            CurrentTab = tab;
            for (var i = 0; i < pages.Count; i++)
            {
                pages[i].SetActive(i == (int)tab);
                var label = tabButtons[i].GetComponentInChildren<Text>();
                if (label != null)
                    label.color = i == (int)tab ? ActiveTab : MenuWidgets.ButtonText;
            }
            switch (tab)
            {
                case Tab.Inventory:
                    RefreshInventory();
                    break;
                case Tab.Map:
                    RefreshMap(true);
                    break;
                case Tab.Skills:
                    RefreshSkills();
                    break;
                case Tab.Settings:
                    RefreshSettings();
                    break;
            }
        }

        // ---- Envanter ----

        public void RefreshInventory()
        {
            var slots = new[] { EquipmentSlot.Weapon, EquipmentSlot.Shield, EquipmentSlot.Armor };
            var names = new[] { "Kılıç", "Kalkan", "Zırh" };
            for (var i = 0; i < slots.Length; i++)
            {
                var item = equipment != null ? equipment.ItemIn(slots[i]) : null;
                if (equipment != null && slots[i] == EquipmentSlot.Shield && equipment.ShieldRemoved)
                    item = null;
                slotIcons[i].sprite = item != null ? EquipmentPickup.IconOf(item) : null;
                slotIcons[i].enabled = slotIcons[i].sprite != null;
                if (item == null)
                {
                    slotLabels[i].text = $"<color=#{ColorUtility.ToHtmlStringRGB(DimText)}>{names[i]} yok</color>";
                    slotDetails[i] = slotLabels[i].text;
                    continue;
                }
                var tier = item.TierFor(equipment.TierOf(slots[i]));
                var color = ColorUtility.ToHtmlStringRGB(EquipmentTiers.ColorOf(tier));
                slotLabels[i].text = $"<color=#{color}>{item.displayName}</color>\n" +
                                     $"<color=#{ColorUtility.ToHtmlStringRGB(DimText)}>{names[i]}</color>";
                slotDetails[i] = EquipmentPanel.Describe(item, tier);
            }
            SelectSlot(selectedSlot);
            var scrolls = new StringBuilder("<color=#" + ColorUtility.ToHtmlStringRGB(TitleColor) + ">Parşömenler</color>\n");
            if (run == null || run.Inventory.Count == 0)
                scrolls.Append($"<color=#{ColorUtility.ToHtmlStringRGB(DimText)}>Parşömen yok</color>");
            else
            {
                var seen = new HashSet<string>();
                var parts = new List<string>();
                foreach (var scroll in run.Inventory.Items)
                {
                    if (scroll == null || !seen.Add(scroll.id))
                        continue;
                    var count = run.Inventory.CountOf(scroll.id);
                    parts.Add(count > 1 ? $"{scroll.displayName} x{count}" : scroll.displayName);
                }
                scrolls.Append(string.Join(", ", parts));
            }
            scrollText.text = scrolls.ToString();
        }

        /// <summary>Envanterde bir yuvayı seçer: sağda o parçanın bütün özellikleri yazar.</summary>
        public void SelectSlot(int slot)
        {
            selectedSlot = Mathf.Clamp(slot, 0, slotDetails.Length - 1);
            for (var i = 0; i < slotLabels.Length; i++)
            {
                var frame = slotBackgrounds[i];
                if (frame != null)
                    frame.color = i == selectedSlot ? new Color(0.35f, 0.25f, 0.12f, 0.9f) : new Color(0.06f, 0.04f, 0.09f, 0.82f);
            }
            detailText.text = slotDetails[selectedSlot] ?? string.Empty;
            if (detailScroll != null)
                detailScroll.verticalNormalizedPosition = 1f;
        }

        // ---- Harita ----

        /// <summary>Keşif değiştiyse harita görselini yeniden çizer; oyuncu ve çıkış işaretlerini yerleştirir.</summary>
        public void RefreshMap(bool force = false)
        {
            if (exploration == null || exploration.Bounds.size.x <= 0)
            {
                mapEmpty.enabled = true;
                mapImage.enabled = playerMarker.enabled = exitMarker.enabled = false;
                return;
            }
            mapEmpty.enabled = false;
            mapImage.enabled = true;
            var bounds = exploration.Bounds;
            if (force || drawnVersion != exploration.Version || mapTexture == null ||
                mapTexture.width != bounds.size.x || mapTexture.height != bounds.size.y)
                DrawMap(bounds);
            FitMap(bounds);
            PlaceMarker(playerMarker, exploration.Player != null ? exploration.CellOf(exploration.Player.position) : (Vector2Int?)null,
                bounds);
            Vector2Int? exitCell = null;
            if (exit != null && exit.gameObject.activeInHierarchy)
            {
                var cell = exploration.CellOf(exit.transform.position);
                if (exploration.IsExplored(cell))
                    exitCell = cell;
            }
            PlaceMarker(exitMarker, exitCell, bounds);
        }

        private void DrawMap(BoundsInt bounds)
        {
            drawnVersion = exploration.Version;
            if (mapTexture == null || mapTexture.width != bounds.size.x || mapTexture.height != bounds.size.y)
            {
                if (mapTexture != null)
                    Destroy(mapTexture);
                mapTexture = new Texture2D(bounds.size.x, bounds.size.y, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
                mapImage.texture = mapTexture;
            }
            var pixels = new Color32[bounds.size.x * bounds.size.y];
            for (var y = 0; y < bounds.size.y; y++)
            for (var x = 0; x < bounds.size.x; x++)
            {
                var type = exploration.VisibleTypeOf(new Vector2Int(bounds.xMin + x, bounds.yMin + y));
                pixels[y * bounds.size.x + x] = type switch
                {
                    MapExploration.MapCell.Floor => FloorColor,
                    MapExploration.MapCell.Wall => WallColor,
                    MapExploration.MapCell.Pit => PitColor,
                    _ => new Color32(0, 0, 0, 0),
                };
            }
            mapTexture.SetPixels32(pixels);
            mapTexture.Apply();
        }

        /// <summary>Harita alanına en-boy oranını koruyarak sığdırır.</summary>
        private void FitMap(BoundsInt bounds)
        {
            var area = ((RectTransform)mapImage.transform.parent).rect.size;
            if (area.x <= 0f || area.y <= 0f)
                area = new Vector2(WindowWidth - 2f * ContentInset, WindowHeight - ContentTop - ContentBottom);
            var scale = Mathf.Min(area.x / bounds.size.x, area.y / bounds.size.y);
            mapImage.rectTransform.sizeDelta = new Vector2(bounds.size.x, bounds.size.y) * scale;
        }

        private void PlaceMarker(Image marker, Vector2Int? cell, BoundsInt bounds)
        {
            marker.enabled = cell.HasValue;
            if (!cell.HasValue)
                return;
            var size = mapImage.rectTransform.sizeDelta;
            var u = (cell.Value.x - bounds.xMin + 0.5f) / bounds.size.x;
            var v = (cell.Value.y - bounds.yMin + 0.5f) / bounds.size.y;
            marker.rectTransform.anchoredPosition = new Vector2((u - 0.5f) * size.x, (v - 0.5f) * size.y);
        }

        // ---- Yetenekler ----

        public void RefreshSkills()
        {
            var owned = new List<UpgradeDefinition>();
            if (upgrades != null)
            {
                var seen = new HashSet<UpgradeDefinition>();
                foreach (var upgrade in upgrades.Owned)
                    if (upgrade != null && seen.Add(upgrade))
                        owned.Add(upgrade);
            }
            if (owned.Count == 0)
            {
                skillsText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(DimText)}>Bu run'da henüz yükseltme almadın.</color>";
                skillsTextRight.text = string.Empty;
                return;
            }
            var left = new StringBuilder();
            var right = new StringBuilder();
            for (var i = 0; i < owned.Count; i++)
                (i % 2 == 0 ? left : right).Append(DescribeUpgrade(owned[i])).Append("\n\n");
            skillsText.text = left.ToString().TrimEnd();
            skillsTextRight.text = right.ToString().TrimEnd();
        }

        private string DescribeUpgrade(UpgradeDefinition upgrade)
        {
            var level = upgrades.LevelOf(upgrade);
            var max = upgrade.MaxLevel;
            var title = $"<color=#{ColorUtility.ToHtmlStringRGB(TitleColor)}>{upgrade.displayName}</color>  {level}/{max}";
            var now = upgrade.DescriptionAt(level);
            var text = string.IsNullOrEmpty(now) ? title : title + "\n" + now;
            if (level < max)
            {
                var next = upgrade.DescriptionAt(level + 1);
                if (!string.IsNullOrEmpty(next))
                    text += $"\n<color=#{ColorUtility.ToHtmlStringRGB(DimText)}>Sonraki: {next}</color>";
            }
            return text;
        }

        // ---- Ayarlar ----

        public void RefreshSettings()
        {
            masterSlider.SetValueWithoutNotify(AudioPrefs.Master);
            effectsSlider.SetValueWithoutNotify(AudioPrefs.Effects);
            enemiesSlider.SetValueWithoutNotify(AudioPrefs.Enemies);
            MenuWidgets.ShowPercent(masterSlider);
            MenuWidgets.ShowPercent(effectsSlider);
            MenuWidgets.ShowPercent(enemiesSlider);
        }

        // ---- Kurulum ----

        private void Awake()
        {
            EnsureBuilt();
            panel.SetActive(false);
        }

        private void OnDisable()
        {
            if (IsOpen)
                Close();
        }

        private void OnDestroy() => OpenMenus.Remove(this);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.mKey.wasPressedThisFrame)
                    Toggle(Tab.Map);
                else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
                    Close();
            }
            if (IsOpen && CurrentTab == Tab.Map)
                RefreshMap();
        }

        private void EnsureBuilt()
        {
            if (panel != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();

            var canvas = GetComponent<Canvas>();
            if (canvas == null)
                canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)transform;

            BuildBar(root);

            var dim = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dim);
            panel = dim.gameObject;
            HudFactory.Fill(dim, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            var window = HudFactory.Rect(dim, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
            if (windowSprite != null)
                HudFactory.Sliced(window, "Frame", windowSprite, pixelScale: RunEndScreen.WindowPixelScale);
            else
                HudFactory.Frame(window);
            var title = HudFactory.Label(window, "Title", font, 8, TextAnchor.MiddleCenter, TitleColor);
            title.text = ButtonLabel;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(76f, 18f));

            var close = MenuWidgets.FramedButton(window, "Close", "Kapat", font, 8, buttonFrame, null, 1f, new Vector2(1f, 0f),
                new Vector2(-ContentInset, 18f), new Vector2(52f, 18f));
            ((RectTransform)close.transform).pivot = new Vector2(1f, 0f);
            close.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
            close.onClick.AddListener(Close);

            var tabsWidth = TabLabels.Length * TabWidth + (TabLabels.Length - 1) * 6f;
            for (var i = 0; i < TabLabels.Length; i++)
            {
                var tab = (Tab)i;
                var button = MenuWidgets.FramedButton(window, "Tab" + tab, TabLabels[i], font, 8, buttonFrame, null, 1f,
                    new Vector2(0.5f, 1f), new Vector2(-tabsWidth / 2f + TabWidth / 2f + i * (TabWidth + 6f), -36f),
                    new Vector2(TabWidth, TabHeight));
                button.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
                button.onClick.AddListener(() => ShowTab(tab));
                tabButtons.Add(button);
                var page = HudFactory.Rect(window, "Page" + tab, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                page.anchorMin = Vector2.zero;
                page.anchorMax = Vector2.one;
                page.offsetMin = new Vector2(ContentInset, ContentBottom);
                page.offsetMax = new Vector2(-ContentInset, -ContentTop);
                pages.Add(page.gameObject);
            }

            BuildInventory((RectTransform)pages[(int)Tab.Inventory].transform);
            BuildMap((RectTransform)pages[(int)Tab.Map].transform);
            BuildSkills((RectTransform)pages[(int)Tab.Skills].transform);
            BuildSettings((RectTransform)pages[(int)Tab.Settings].transform);
            panel.SetActive(false);
        }

        /// <summary>Sağ altta alt HUD gibi şerit: simgeli dört düğme, üstüne gelince adı şeridin üstünde yazar.</summary>
        private void BuildBar(RectTransform root)
        {
            var bar = HudFactory.Rect(root, "MenuBar", new Vector2(1f, 0f), barOffset, Vector2.zero);
            bar.pivot = new Vector2(1f, 0f);
            bar.localScale = Vector3.one * BarScale;
            if (barSprite != null)
            {
                var background = HudFactory.Sliced(bar, "Background", barSprite, tiled: true);
                UiFactory.Stretch(background.rectTransform);
                background.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            else
                HudFactory.Fill(bar, "Background", new Color(0.08f, 0.06f, 0.05f, 0.9f)).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 16, 12, 12);
            row.spacing = BarSpacing;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fitter = bar.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (var i = 0; i < TabLabels.Length; i++)
            {
                var tab = (Tab)i;
                var slot = HudFactory.Rect(bar, "Button" + tab, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * BarSlotSize);
                var size = slot.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.preferredHeight = BarSlotSize;
                var background = HudFactory.Fill(slot, "Background", new Color(0.06f, 0.04f, 0.09f, 0.82f), 2f);
                background.raycastTarget = true;
                if (buttonFrame != null)
                    HudFactory.Sliced(slot, "Frame", buttonFrame);
                var icon = HudFactory.Icon(slot, "Icon", i < barIcons.Length ? barIcons[i] : null, Vector2.one * BarIconSize);
                icon.preserveAspect = true;
                if (icon.sprite == null)
                {
                    var fallback = HudFactory.Label(slot, "Label", font, 8, TextAnchor.MiddleCenter, MenuWidgets.ButtonText);
                    fallback.text = TabLabels[i].Substring(0, 1);
                    UiFactory.Stretch(fallback.rectTransform);
                }
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                var colors = button.colors;
                colors.highlightedColor = new Color(1.6f, 1.4f, 1.1f, 1f);
                colors.pressedColor = new Color(0.8f, 0.75f, 0.9f, 1f);
                button.colors = colors;
                button.onClick.AddListener(() => Toggle(tab));
                var hover = slot.gameObject.AddComponent<HoverRelay>();
                var index = i;
                hover.Entered = () => ShowBarTip(index);
                hover.Exited = () => ShowBarTip(-1);
                barButtons.Add(button);
            }

            barTip = HudFactory.Label(bar, "Tip", font, 8, TextAnchor.LowerRight, MenuWidgets.ButtonText);
            barTip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            barTip.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = barTip.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.03f, 0.02f);
            outline.effectDistance = new Vector2(1f, -1f);
            Place(barTip.rectTransform, new Vector2(1f, 1f), new Vector2(-6f, 2f), new Vector2(120f, 12f));
            barTip.rectTransform.pivot = new Vector2(1f, 0f);
            barTip.transform.localScale = Vector3.one / BarScale;
            barTip.text = string.Empty;
        }

        /// <summary>Şeridin üstündeki ad yazısı (index &lt; 0 gizler).</summary>
        private void ShowBarTip(int index) => barTip.text = index >= 0 && index < BarTips.Length ? BarTips[index] : string.Empty;

        private const float SlotListWidth = 132f;
        private const float SlotHeight = 32f;

        private void BuildInventory(RectTransform page)
        {
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                var row = HudFactory.Rect(page, "Slot" + i, new Vector2(0f, 1f), new Vector2(0f, -i * (SlotHeight + 6f)),
                    new Vector2(SlotListWidth, SlotHeight));
                row.pivot = new Vector2(0f, 1f);
                var background = HudFactory.Fill(row, "Background", new Color(0.06f, 0.04f, 0.09f, 0.82f), 2f);
                background.raycastTarget = true;
                slotBackgrounds[i] = background;
                if (buttonFrame != null)
                    HudFactory.Sliced(row, "Frame", buttonFrame);
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => SelectSlot(index));
                slotIcons[i] = HudFactory.Icon(row, "Icon", null, new Vector2(18f, 18f));
                Place(slotIcons[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(18f, 18f));
                slotIcons[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                var label = HudFactory.Label(row, "Label", font, 8, TextAnchor.MiddleLeft, BodyColor);
                label.supportRichText = true;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiFactory.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(28f, 0f);
                slotLabels[i] = label;
            }

            scrollText = HudFactory.Label(page, "Scrolls", font, 8, TextAnchor.UpperLeft, BodyColor);
            scrollText.supportRichText = true;
            scrollText.horizontalOverflow = HorizontalWrapMode.Wrap;
            scrollText.verticalOverflow = VerticalWrapMode.Truncate;
            Place(scrollText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -3f * (SlotHeight + 6f) - 4f),
                new Vector2(SlotListWidth, 70f));
            scrollText.rectTransform.pivot = new Vector2(0f, 1f);

            // Sağda seçili parçanın açıklaması (uzunsa fare tekerleğiyle kaydırılır).
            var view = HudFactory.Rect(page, "Details", new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            view.anchorMin = new Vector2(0f, 0f);
            view.anchorMax = new Vector2(1f, 1f);
            view.offsetMin = new Vector2(SlotListWidth + 12f, 0f);
            view.offsetMax = Vector2.zero;
            HudFactory.Fill(view, "Background", new Color(0.03f, 0.02f, 0.04f, 0.6f)).raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            var content = HudFactory.Rect(view, "Content", new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(6f, 0f);
            content.offsetMax = new Vector2(-6f, 0f);
            detailText = HudFactory.Label(content, "Text", font, 8, TextAnchor.UpperLeft, BodyColor);
            detailText.supportRichText = true;
            detailText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailText.verticalOverflow = VerticalWrapMode.Overflow;
            detailText.lineSpacing = 1.15f;
            UiFactory.Stretch(detailText.rectTransform);
            detailText.rectTransform.offsetMin = new Vector2(0f, -4f);
            detailText.rectTransform.offsetMax = new Vector2(0f, -4f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 4, 6);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            detailScroll = view.gameObject.AddComponent<ScrollRect>();
            detailScroll.content = content;
            detailScroll.viewport = view;
            detailScroll.horizontal = false;
            detailScroll.movementType = ScrollRect.MovementType.Clamped;
            detailScroll.scrollSensitivity = 12f;
        }

        private void BuildMap(RectTransform page)
        {
            HudFactory.Fill(page, "Background", new Color(0.03f, 0.02f, 0.04f, 0.9f));
            var image = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(page, false);
            mapImage = image.GetComponent<RawImage>();
            mapImage.raycastTarget = false;
            var rect = mapImage.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            exitMarker = HudFactory.Fill(rect, "Exit", ExitColor);
            Place(exitMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            playerMarker = HudFactory.Fill(rect, "Player", PlayerColor);
            Place(playerMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f));
            mapEmpty = HudFactory.Label(page, "Empty", font, 8, TextAnchor.MiddleCenter, DimText);
            mapEmpty.text = "Harita yok";
            UiFactory.Stretch(mapEmpty.rectTransform);
            var legend = HudFactory.Label(page, "Legend", font, 8, TextAnchor.LowerRight, DimText);
            legend.supportRichText = true;
            legend.text = $"<color=#{ColorUtility.ToHtmlStringRGB(PlayerColor)}>■</color> Sen   " +
                          $"<color=#{ColorUtility.ToHtmlStringRGB(ExitColor)}>■</color> Çıkış   M: kapat";
            UiFactory.Stretch(legend.rectTransform);
            legend.rectTransform.offsetMin = new Vector2(4f, 2f);
            legend.rectTransform.offsetMax = new Vector2(-4f, -2f);
        }

        private void BuildSkills(RectTransform page)
        {
            var half = (WindowWidth - 2f * ContentInset - 12f) / 2f;
            skillsText = SkillColumn(page, "Left", 0f, half);
            skillsTextRight = SkillColumn(page, "Right", half + 12f, half);
        }

        private Text SkillColumn(RectTransform page, string name, float x, float width)
        {
            var text = HudFactory.Label(page, name, font, 8, TextAnchor.UpperLeft, BodyColor);
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(width, WindowHeight - ContentTop - ContentBottom));
            text.rectTransform.pivot = new Vector2(0f, 1f);
            return text;
        }

        private void BuildSettings(RectTransform page)
        {
            masterSlider = MenuWidgets.VolumeSlider(page, "Master", "Ana Ses", font, -20f);
            effectsSlider = MenuWidgets.VolumeSlider(page, "Effects", "Efekt Sesi", font, -52f);
            enemiesSlider = MenuWidgets.VolumeSlider(page, "Enemies", "Düşman Sesi", font, -84f);
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
        }

        private static void Listen(Slider slider, System.Action<float> save)
        {
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(v =>
            {
                save(v);
                MenuWidgets.ShowPercent(slider);
            });
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
