using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekstra menü: sağ altta alt HUD gibi bir şerit ve üstünde simgeli dört düğme (çanta Envanter, harita Harita, ağaç
    /// Yetenekler, çark Ayarlar; fare üstüne gelince adı yazar). Düğme ya da M (Harita) oyunu durdurup menüyü o sekmede
    /// açar. Pencerenin içi iki kat çözünürlükte çizilir (Fine): yazılar HUD'un yarı boyunda, düzenli kalır.
    /// Envanter: solda insan silueti ve üstünde yuvalar (kask, kolye, zırh, kılıç, kalkan, iki yüzük; kask, kolye ve
    /// yüzüğün henüz eşyası yok), sağda çanta (EquipmentBag) ve parşömenler. Parçalar sürükle-bırakla takılır, çıkarılır,
    /// yer değiştirir; pencerenin dışına bırakılan yere atılır. Fare üstüne gelince ayrıntı kutusu (başlık, tier,
    /// Özellikler / Yetenekler / Takım Bonusu). Harita: bölümün keşfedilen kısmı
    /// (MapExploration), oyuncu ve bulunduysa çıkış. Yetenekler: solda kategoriye göre yükseltmeler (simge, ad, kademe
    /// noktaları); seçilenin şu anki ve sonraki kademesi sağda. Ayarlar: ses ayarları (AudioPrefs). Esc ya da sağ
    /// üstteki kırmızı çarpı kapatır. Oyun başka sebeple durmuşsa ya da oyuncu ölmüşse açılmaz.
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
        public static string ButtonLabel => Loc.Get("gamemenu.title");
        /// <summary>Şeritteki düğmelerin adı (fare üstüne gelince) ve kısayolu: tr.txt anahtarları.</summary>
        public static readonly string[] BarTips =
        {
            Loc.Key("gamemenu.bar.inventory"), Loc.Key("gamemenu.bar.map"), Loc.Key("gamemenu.bar.skills"),
            Loc.Key("gamemenu.bar.settings"),
        };
        private const float BarSlotSize = 44f;
        private const float BarIconSize = 32f;
        /// <summary>Menü kanadının ölçüsü ve yuva merkezleri (sol alttan; Tools/ui_art/hud_shard_art.py ile aynı): zikzak dizilir.</summary>
        public static readonly Vector2 BarSize = new Vector2(208f, 84f);
        public static readonly Vector2[] BarSlots =
        {
            new Vector2(36f, 26f), new Vector2(78f, 48f), new Vector2(120f, 26f), new Vector2(162f, 48f),
        };
        /// <summary>Şerit alt HUD ile aynı ölçekte çizilir.</summary>
        public const float BarScale = 2f / 3f;
        private static readonly string[] TabLabels =
        {
            Loc.Key("gamemenu.tab.inventory"), Loc.Key("gamemenu.tab.map"), Loc.Key("gamemenu.tab.skills"),
            Loc.Key("gamemenu.tab.settings"),
        };
        private const float WindowWidth = 560f;
        private const float WindowHeight = 320f;

        /// <summary>Pencerenin içi bu kat çözünürlükte kurulur (aşağıdaki ölçüler bu birimde): yazılar yarı boyda.</summary>
        public const float Fine = 2f;
        private const float TabWidth = 184f;
        private const float TitlePlaqueWidth = 110f;
        private const float TitlePlaqueHeight = 18f;
        private const float TabHeight = 36f;
        private const float TabGap = 12f;
        private const float TabY = -72f;
        private const float ContentTop = 104f;
        private const float ContentInset = 48f;
        /// <summary>Alt kenarda pencere çerçevesine yer.</summary>
        private const float ContentBottom = 44f;
        private const float ListWidth = 300f;
        private const float ListGap = 16f;
        private const float ScrollCell = 44f;
        private const float ScrollCellGap = 8f;
        /// <summary>Envanterin üç sütunu: ekipman, seçili eşyanın ayrıntısı, çanta (kalan genişlik).</summary>
        private const float EquipWidth = 300f;
        private const float DetailWidth = 300f;
        private const float ColumnGap = 12f;
        /// <summary>Yuvarlak yuvaların çapı: ana yuvalar ve en alttaki küçük takı yuvaları (kolye, yüzük).</summary>
        public const float DollSlotSize = 64f;
        public const float AccessorySlotSize = 40f;
        /// <summary>Siluet 96x128 px, pikseli 3 birim (720p'de ekranın 3 pikseli); üst kenarı panelin bu kadar altında.</summary>
        private const float SilhouettePixel = 3f;
        private const float SilhouetteTop = -20f;
        /// <summary>Siluetin ayaklarının altı (piksel satırı): karakter bilgisi bunun altında başlar.</summary>
        private const int SilhouetteFeetPixel = 122;
        // 56 birim = 42 çizim pikseli: hücre çerçevesi keskin kalır.
        private const float CellSize = 56f;
        /// <summary>Çanta hücreleri arasında ince boşluk: her hücre kendi kenarlı kutusu.</summary>
        private const float CellGap = 6f;
        private const float DetailIconBox = 104f;
        // 72 çizim pikseli.
        private const float WatermarkSize = 96f;
        private const float ActionHeight = 34f;
        /// <summary>Simge kutunun bu kadarı; çapraz duran kılıç köşegene sığdığı için daha büyük.</summary>
        private const float IconScale = 0.72f;
        private const float TiltedIconScale = 0.9f;
        /// <summary>İki tıklama bu kadar saniye içinde aynı kutuya olursa çift tıklama sayılır.</summary>
        public const float DoubleClickSeconds = 0.35f;
        /// <summary>Menü açılırken pencerenin belirme süresi.</summary>
        private const float OpenSeconds = 0.14f;
        private const float SkillRowHeight = 38f;
        private const int MaxPips = 10;
        private const int BodySize = 8;
        private const int HeadingSize = 16;

        private static readonly Color TitleColor = new Color(1f, 0.85f, 0.4f);
        private static readonly Color BodyColor = new Color(0.88f, 0.86f, 0.95f);
        private static readonly Color DimText = new Color(0.6f, 0.57f, 0.72f);
        private static readonly Color ActiveTab = new Color(1f, 0.85f, 0.4f);
        private static readonly Color SectionColor = new Color(0.72f, 0.62f, 0.95f);
        private static readonly Color DividerColor = new Color(0.42f, 0.37f, 0.58f, 0.7f);
        private static readonly Color SetActiveColor = new Color(0.55f, 0.9f, 0.45f);
        private static readonly Color CardColor = new Color(0.06f, 0.04f, 0.09f, 0.82f);
        private static readonly Color SelectedCardColor = new Color(0.2f, 0.14f, 0.36f, 0.92f);
        private static readonly Color SelectedFrameTint = new Color(1f, 0.85f, 0.45f);
        private static readonly Color DetailColor = new Color(0.05f, 0.035f, 0.06f, 1f);
        private static readonly Color PanelBorder = new Color(0.54f, 0.5f, 0.68f, 1f);
        private static readonly Color PipEmpty = new Color(0.16f, 0.13f, 0.24f, 1f);

        public static readonly Color FloorColor = new Color(0.47f, 0.4f, 0.32f, 1f);
        public static readonly Color WallColor = new Color(0.2f, 0.15f, 0.11f, 1f);
        public static readonly Color PitColor = new Color(0.04f, 0.04f, 0.07f, 1f);
        public static readonly Color PlayerColor = new Color(1f, 0.9f, 0.3f, 1f);
        public static readonly Color ExitColor = new Color(0.45f, 0.85f, 1f, 1f);
        /// <summary>Kayıp Yadigârların işareti: altın baklava.</summary>
        public static readonly Color RelicColor = new Color(1f, 0.62f, 0.15f, 1f);

        private static readonly Color CloseRed = new Color(0.95f, 0.26f, 0.2f);
        private static readonly Color LockedLabel = new Color(0.34f, 0.31f, 0.44f, 1f);
        private static readonly Color SlotLabel = new Color(0.52f, 0.49f, 0.64f, 1f);
        /// <summary>Siluet: kristal ışığında soluk mor bir gölge gibi.</summary>
        private static readonly Color SilhouetteTint = new Color(0.72f, 0.62f, 1f, 0.42f);

        /// <summary>Yuva adlarının tr.txt anahtarları (EquipmentSlot sırasıyla).</summary>
        private static readonly string[] SlotNames = { Loc.Key("slot.weapon"), Loc.Key("slot.shield"), Loc.Key("slot.armor") };
        private static readonly EquipmentSlot[] Slots = { EquipmentSlot.Weapon, EquipmentSlot.Shield, EquipmentSlot.Armor };

        /// <summary>Karakterin üstündeki yuvalar (kimlikleri de bu sıra).</summary>
        public enum DollSlot
        {
            Head,
            Necklace,
            Armor,
            Weapon,
            Shield,
            RingLeft,
            RingRight,
        }

        private static readonly string[] DollNames =
        {
            Loc.Key("slot.head"), Loc.Key("slot.necklace"), Loc.Key("slot.armor"), Loc.Key("slot.weapon"), Loc.Key("slot.shield"),
            Loc.Key("slot.ring"), Loc.Key("slot.ring"),
        };
        /// <summary>
        /// Yuvaların yeri (x: ortadan birim, y: siluetin piksel satırı; DollSlot sırasıyla): kask başta, zırh göğüste, kılıç
        /// ve kalkan ellerde; kolye ve yüzükler en altta küçük bir üçlü.
        /// </summary>
        private static readonly Vector2[] DollSpots =
        {
            new Vector2(0f, 14f), new Vector2(0f, 102f), new Vector2(0f, 42f), new Vector2(-72f, 70f),
            new Vector2(72f, 70f), new Vector2(-50f, 102f), new Vector2(50f, 102f),
        };

        /// <summary>Küçük takı yuvası mı (kolye, yüzük)?</summary>
        public static bool IsAccessory(DollSlot slot) =>
            slot == DollSlot.Necklace || slot == DollSlot.RingLeft || slot == DollSlot.RingRight;

        public static float DollSizeOf(DollSlot slot) => IsAccessory(slot) ? AccessorySlotSize : DollSlotSize;

        /// <summary>Yuvanın panelin üst ortasından uzaklığı.</summary>
        public static Vector2 DollPosition(DollSlot slot) =>
            new Vector2(DollSpots[(int)slot].x, SilhouetteTop - DollSpots[(int)slot].y * SilhouettePixel);

        /// <summary>Karakter bilgisi satırlarının adları (RefreshStats bu sırayla doldurur).</summary>
        private static readonly string[] StatNames =
        {
            Loc.Key("gamemenu.stat.health"), Loc.Key("gamemenu.stat.damage"), Loc.Key("gamemenu.stat.crit"),
        };
        /// <summary>Çanta hücrelerinin ve parşömenlerin kimlikleri buradan başlar (karakterin yuvaları 0-6).</summary>
        public const int BagIdStart = 100;
        public const int ScrollIdStart = 200;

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
        [SerializeField] private Sprite buttonFrame;
        [SerializeField] private Sprite barSprite;
        [SerializeField] private Sprite barSocket;
        [SerializeField] private Sprite[] barIcons = new Sprite[0];
        [Tooltip("Envanterde ve ayrıntı kartında eşya simgesinin ahşap çerçevesi (boşsa düz kutu).")]
        [SerializeField] private Sprite itemFrame;
        [Tooltip("Ekipman yuvalarının arkasındaki insan silueti (PixelLab).")]
        [SerializeField] private Sprite silhouette;
        [Tooltip("Parça pencerenin dışına bırakılınca yere atılan eşya (EquipmentPickup).")]
        [SerializeField] private GameObject pickupPrefab;
        [SerializeField] private Vector2 barOffset = new Vector2(-8f, 8f);

        /// <summary>Ayrıntı kartı: kaydırılabilir görünüm ve içine satır satır eklenen içerik.</summary>
        private class DetailView
        {
            public RectTransform Content;
            public ScrollRect Scroll;
        }

        private GameObject panel;
        private readonly List<Button> barButtons = new List<Button>();
        private Text barTip;
        private readonly List<Button> tabButtons = new List<Button>();
        private readonly List<Image> tabEdges = new List<Image>();
        private readonly List<GameObject> pages = new List<GameObject>();
        private RectTransform window;
        private RectTransform inner;
        private readonly InventorySlot[] dollSlots = new InventorySlot[7];
        private readonly InventorySlot[] bagSlots = new InventorySlot[EquipmentBag.Size];
        private readonly string[] slotDetails = new string[3];
        private readonly List<ScrollDefinition> shownScrolls = new List<ScrollDefinition>();
        private Text bagCount;
        private RectTransform scrollRow;
        private Text scrollEmpty;
        private DetailView details;
        private GameObject detailsCard;
        private Image detailsFrame;
        private Image detailsRarity;
        private Image detailsIcon;
        private Text detailsName;
        private Text detailsSubtitle;
        private Text detailsEmpty;
        private Image detailsMark;
        private Button actionButton;
        private Button dropButton;
        private readonly Text[] statValues = new Text[3];
        private readonly List<InventorySlot> scrollViews = new List<InventorySlot>();
        private int selectedId = -1;
        private CanvasGroup panelGroup;
        private float openedAt = -1f;
        private int lastClickId = -1;
        private float lastClickTime;
        private Image dragGhost;
        private InventorySlot dragSource;
        private bool dropped;
        private DetailView skillList;
        private DetailView skillDetail;
        private Text skillsEmpty;
        private readonly List<UpgradeDefinition> shownSkills = new List<UpgradeDefinition>();
        private readonly List<Image> skillBackgrounds = new List<Image>();
        private int selectedSkill;
        private string skillsSummary = string.Empty;
        private RawImage mapImage;
        private Texture2D mapTexture;
        private Image playerMarker;
        private Image exitMarker;
        private Text mapEmpty;
        private int drawnVersion = -1;
        private Slider masterSlider;
        private Slider effectsSlider;
        private Slider enemiesSlider;
        private Slider musicSlider;
        private bool inputWasEnabled;

        public bool IsOpen => panel != null && panel.activeSelf;
        public Tab CurrentTab { get; private set; }
        /// <summary>Şeritteki düğmeler (sekme sırasıyla).</summary>
        public IReadOnlyList<Button> BarButtons => barButtons;
        public Texture2D MapTexture => mapTexture;
        public string InventoryText(int slot) => slotDetails[slot] ?? string.Empty;
        /// <summary>Ortadaki ayrıntı panelinin başlığı (seçili kutunun adı; yoksa boş).</summary>
        public string DetailsTitle => detailsCard != null && detailsCard.activeSelf ? detailsName.text : string.Empty;
        /// <summary>Envanterde gösterilen parşömenler (simge sırasıyla, her tür bir kez).</summary>
        public IReadOnlyList<ScrollDefinition> ShownScrolls => shownScrolls;
        /// <summary>Yetenekler sekmesinde listelenen yükseltmeler (liste sırasıyla).</summary>
        public IReadOnlyList<UpgradeDefinition> ShownSkills => shownSkills;
        public int SelectedSkill => selectedSkill;
        /// <summary>Yetenekler sekmesinin metin özeti: alınan yükseltmeler ve kademeleri (yoksa uyarı).</summary>
        public string SkillsText => skillsSummary;

        public void Bind(Health health, Behaviour input, PlayerEquipment playerEquipment, PlayerUpgrades playerUpgrades,
            MapExploration mapExploration, Font labelFont, Sprite window, Sprite frame, Sprite bar, Sprite[] icons,
            Vector2 offset, DungeonRun dungeonRun = null, ExitPortal exitPortal = null, Sprite itemSlotFrame = null,
            Sprite paperDoll = null, GameObject equipmentPickup = null, Sprite barButton = null)
        {
            playerHealth = health;
            playerInput = input;
            equipment = playerEquipment;
            upgrades = playerUpgrades;
            exploration = mapExploration;
            font = labelFont;
            buttonFrame = frame;
            barSprite = bar;
            barSocket = barButton;
            barIcons = icons ?? new Sprite[0];
            itemFrame = itemSlotFrame;
            silhouette = paperDoll;
            pickupPrefab = equipmentPickup;
            barOffset = offset;
            run = dungeonRun;
            exit = exitPortal;
            EnsureBuilt();
            panel.SetActive(false);
        }

        /// <summary>Menü kanadının çizimlerini değiştirir ve menüyü yeniden kurar (sahneyi baştan kurmadan HUD yenilemek için).</summary>
        public void SetBarArt(Sprite bar, Sprite socket, Vector2 offset)
        {
            barSprite = bar;
            barSocket = socket;
            barOffset = offset;
            barButtons.Clear();
            panel = null;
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
            if (Application.isPlaying)
            {
                // Pencere hafifçe büyüyerek belirir (Update).
                openedAt = Time.unscaledTime;
                panelGroup.alpha = 0f;
                window.localScale = Vector3.one * 0.98f;
            }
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
            openedAt = -1f;
            panelGroup.alpha = 1f;
            window.localScale = Vector3.one;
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
                var background = tabButtons[i].targetGraphic;
                if (background != null)
                    background.color = i == (int)tab ? InventoryStyle.ButtonFill : InventoryStyle.PanelFill;
                tabEdges[i].color = i == (int)tab ? InventoryStyle.Gold : InventoryStyle.PanelEdge;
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
            var bag = Bag;
            foreach (DollSlot doll in System.Enum.GetValues(typeof(DollSlot)))
            {
                var view = dollSlots[(int)doll];
                var slot = SlotOf(doll);
                var item = slot.HasValue ? ItemIn(slot.Value) : null;
                ShowItem(view, item, item != null ? equipment.TierOf(slot.Value) : EquipmentTier.White);
                // Henüz eşyası olmayan yuvalar (kask, kolye, yüzük) soluk.
                if (!slot.HasValue)
                {
                    view.EdgeColor = view.Frame.color = InventoryStyle.LockedEdge;
                    if (view.Label != null)
                        view.Label.color = LockedLabel;
                }
            }
            for (var i = 0; i < Slots.Length; i++)
            {
                var item = ItemIn(Slots[i]);
                slotDetails[i] = item != null ? EquipmentPanel.Describe(item, equipment.TierOf(Slots[i]), equipment.LevelOf(Slots[i])) : Loc.Format("gamemenu.slot_empty", Loc.Get(SlotNames[i]));
            }
            for (var i = 0; i < bagSlots.Length; i++)
            {
                var entry = bag != null ? bag[i] : default;
                ShowItem(bagSlots[i], entry.item, entry.tier);
            }
            bagCount.text = $"{(bag != null ? bag.Count : 0)}/{EquipmentBag.Size}";
            RefreshScrolls();
            RefreshStats();
            ShowDetails();
        }

        private EquipmentBag Bag => equipment != null ? equipment.GetComponent<EquipmentBag>() : null;

        private EquipmentDefinition ItemIn(EquipmentSlot slot)
        {
            if (equipment == null)
                return null;
            if (slot == EquipmentSlot.Shield && equipment.ShieldRemoved)
                return null;
            return equipment.ItemIn(slot);
        }

        /// <summary>Karakter üstündeki kutunun takıldığı yuva; kask, kolye ve yüzüğün henüz eşyası yok (null).</summary>
        public static EquipmentSlot? SlotOf(DollSlot doll)
        {
            switch (doll)
            {
                case DollSlot.Armor: return EquipmentSlot.Armor;
                case DollSlot.Weapon: return EquipmentSlot.Weapon;
                case DollSlot.Shield: return EquipmentSlot.Shield;
                default: return null;
            }
        }

        /// <summary>Yuvanın karakterdeki kutusu.</summary>
        public static DollSlot DollOf(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Shield: return DollSlot.Shield;
                case EquipmentSlot.Armor: return DollSlot.Armor;
                default: return DollSlot.Weapon;
            }
        }

        public static int BagId(int cell) => BagIdStart + cell;

        private static bool IsDoll(int id) => id >= 0 && id < DollNames.Length;

        private static bool IsBag(int id) => id >= BagIdStart && id < BagIdStart + EquipmentBag.Size;

        private static bool IsScroll(int id) => id >= ScrollIdStart;

        private static void ShowItem(InventorySlot view, EquipmentDefinition item, EquipmentTier tier)
        {
            view.Icon.sprite = item != null ? EquipmentPickup.IconOf(item) : null;
            view.Icon.enabled = view.Icon.sprite != null;
            view.Icon.color = Color.white;
            FitIcon(view.Icon, item, view.Rect.sizeDelta.x);
            tier = item != null ? item.TierFor(tier) : tier;
            Color? rarity = item != null ? InventoryStyle.RarityOf(item.hasTiers, EquipmentTiers.ColorOf(tier)) : (Color?)null;
            view.Rarity.enabled = rarity.HasValue;
            if (rarity.HasValue)
                view.Rarity.color = new Color(rarity.Value.r, rarity.Value.g, rarity.Value.b, InventoryStyle.RarityAlpha);
            view.EdgeColor = InventoryStyle.EdgeFor(rarity);
            view.Highlighted = false;
            view.Frame.color = view.CurrentEdge(0f);
            if (view.Label != null)
            {
                view.Label.enabled = item == null;
                view.Label.color = SlotLabel;
            }
            if (view.Glyph != null)
                view.Glyph.enabled = item == null;
        }

        /// <summary>Simgenin boyu ve açısı: kılıç çapraz durur ve kutunun köşegenine sığdığı için biraz daha büyük.</summary>
        private static void FitIcon(Image icon, EquipmentDefinition item, float box)
        {
            InventoryStyle.Tilt(icon, item);
            icon.rectTransform.sizeDelta = Vector2.one * box * (InventoryStyle.IsTilted(item) ? TiltedIconScale : IconScale);
        }

        /// <summary>count parşömen kutusunun rowWidth'e sığan boyu (en çok ScrollCell).</summary>
        public static float ScrollCellFor(int count, float rowWidth) =>
            count <= 0 ? ScrollCell : Mathf.Min(ScrollCell, Mathf.Floor((rowWidth - ScrollCellGap * (count - 1)) / count));

        /// <summary>Parşömen simgeleri: her tür bir kez, birden fazlaysa köşede "x2" (tıklayınca ayrıntısı).</summary>
        private void RefreshScrolls()
        {
            shownScrolls.Clear();
            if (run != null)
            {
                foreach (var scroll in run.Inventory.Items)
                {
                    if (scroll != null && !shownScrolls.Exists(s => s.id == scroll.id))
                        shownScrolls.Add(scroll);
                }
            }
            Clear(scrollRow);
            scrollViews.Clear();
            scrollEmpty.enabled = shownScrolls.Count == 0;
            // Çok tür varsa kutular satıra sığacak kadar küçülür.
            var cell = ScrollCellFor(shownScrolls.Count, scrollRow.rect.width);
            for (var i = 0; i < shownScrolls.Count; i++)
            {
                var scroll = shownScrolls[i];
                var view = CreateSlot(scrollRow, "Scroll" + i, ScrollIdStart + i, new Vector2(0f, 1f),
                    new Vector2(i * (cell + ScrollCellGap), 0f), cell, null);
                view.Icon.sprite = scroll.icon;
                view.Icon.enabled = scroll.icon != null;
                view.Icon.rectTransform.sizeDelta = Vector2.one * cell * IconScale;
                view.Selected = view.Id == selectedId;
                view.Frame.color = view.CurrentEdge(0f);
                scrollViews.Add(view);
                var count = run.Inventory.CountOf(scroll.id);
                if (count > 1)
                {
                    var badge = HudFactory.Label(view.Rect, "Count", font, BodySize, TextAnchor.LowerRight, TitleColor);
                    badge.text = "x" + count;
                    UiFactory.Stretch(badge.rectTransform);
                    badge.rectTransform.offsetMin = new Vector2(2f, 4f);
                    badge.rectTransform.offsetMax = new Vector2(-5f, -2f);
                }
            }
        }

        /// <summary>Karakter bilgisi: can, hasar ve kritik ihtimali (oyuncunun şu anki değerleri).</summary>
        private void RefreshStats()
        {
            var health = playerHealth != null ? playerHealth : equipment != null ? equipment.GetComponent<Health>() : null;
            var combat = equipment != null ? equipment.GetComponent<PlayerCombat>() : null;
            statValues[0].text = health != null ? $"{health.Current}/{health.Max}" : "-";
            statValues[1].text = combat != null ? Loc.Number(combat.AttackDamage) : "-";
            statValues[2].text = combat != null ? Loc.PercentText(combat.CritChance) : "-";
        }

        /// <summary>
        /// Kutudan kutuya taşır: çantadan karakterdeki uygun yuvaya (takar, eskisi o hücreye), karakterden çantaya
        /// (çıkarır ya da aynı yuvanın parçasıyla yer değiştirir), çantada yer değiştirme. Olduysa true; seçim parçayla
        /// birlikte yeni kutusuna geçer.
        /// </summary>
        public bool MoveItem(int from, int to)
        {
            var bag = Bag;
            if (bag == null || from == to)
                return false;
            var moved = false;
            if (IsBag(from) && IsBag(to))
                moved = bag.Swap(from - BagIdStart, to - BagIdStart);
            else if (IsBag(from) && IsDoll(to))
                moved = Accepts(to, bag[from - BagIdStart].item) && bag.EquipFrom(from - BagIdStart);
            else if (IsDoll(from) && IsBag(to))
            {
                var slot = SlotOf((DollSlot)from);
                moved = slot.HasValue && ItemIn(slot.Value) != null && bag.UnequipTo(slot.Value, to - BagIdStart);
            }
            if (moved)
            {
                SfxPlayer.Play(SfxId.UiClick);
                if (selectedId == from)
                    selectedId = to;
            }
            RefreshInventory();
            if (moved)
                SlotView(to)?.Pulse();
            else
                SlotView(from)?.Deny();
            return moved;
        }

        /// <summary>
        /// Çift tıklama ve Tak/Çıkar düğmesi: çantadaki parçayı karakterdeki yuvasına takar (eskisi o hücreye geçer);
        /// takılı parçayı çantanın ilk boş hücresine çıkarır (kılıç çıkarılamaz, çanta doluysa olmaz). Olduysa true.
        /// </summary>
        public bool QuickMove(int id)
        {
            var bag = Bag;
            if (bag == null)
                return false;
            if (IsBag(id))
            {
                var item = bag[id - BagIdStart].item;
                return item != null && MoveItem(id, (int)DollOf(item.slot));
            }
            if (IsDoll(id) && CanDrag(id))
            {
                for (var i = 0; i < EquipmentBag.Size; i++)
                {
                    if (bag[i].IsEmpty)
                        return MoveItem(id, BagId(i));
                }
            }
            SlotView(id)?.Deny();
            return false;
        }

        /// <summary>Kutudaki parçayı oyuncunun ayağının dibine bırakır (kılıç elden atılamaz). Olduysa true.</summary>
        public bool DropToGround(int from)
        {
            var bag = Bag;
            if (bag == null)
                return false;
            EquipmentBag.Entry entry;
            EquipmentSlot? equipped = null;
            if (IsBag(from))
                entry = bag[from - BagIdStart];
            else if (IsDoll(from) && SlotOf((DollSlot)from) is EquipmentSlot slot && EquipmentBag.CanUnequip(slot) &&
                     ItemIn(slot) != null)
            {
                entry = new EquipmentBag.Entry(ItemIn(slot), equipment.TierOf(slot), equipment.LevelOf(slot));
                equipped = slot;
            }
            else
                return false;
            if (entry.IsEmpty || !SpawnPickup(entry))
                return false;
            if (equipped.HasValue)
                EquipmentBag.Unequip(equipment, equipped.Value);
            else
                bag.Take(from - BagIdStart);
            SfxPlayer.Play(SfxId.UiClick);
            if (selectedId == from)
                selectedId = -1;
            RefreshInventory();
            return true;
        }

        /// <summary>Karakterdeki kutu bu parçayı alır mı (aynı yuvanın parçası)?</summary>
        private static bool Accepts(int dollId, EquipmentDefinition item)
        {
            var slot = IsDoll(dollId) ? SlotOf((DollSlot)dollId) : null;
            return item != null && slot.HasValue && item.slot == slot.Value;
        }

        private bool SpawnPickup(EquipmentBag.Entry entry)
        {
            if (pickupPrefab == null || equipment == null)
                return false;
            var position = equipment.transform.position;
            position.z = 0f;
            // Bölüm değişince temizlensin diye düşmanların düşürdükleriyle aynı yerde.
            var parent = run != null && run.SpawnDirector != null ? run.SpawnDirector.transform : null;
            var instance = Instantiate(pickupPrefab, position, Quaternion.identity, parent);
            if (!instance.TryGetComponent(out EquipmentPickup pickup))
            {
                DestroyImmediate(instance);
                return false;
            }
            pickup.SetItem(entry.item, entry.tier, entry.level);
            // Hemen geri alınmasın: yerinde küçük bir zıplama.
            pickup.Toss().Begin(position, position, EquipmentPickup.SwapHopSeconds, EquipmentPickup.SwapHopHeight);
            return true;
        }

        private bool CanDrag(int id)
        {
            if (IsBag(id))
                return Bag != null && !Bag[id - BagIdStart].IsEmpty;
            if (IsDoll(id))
                return Bag != null && SlotOf((DollSlot)id) is EquipmentSlot slot && ItemIn(slot) != null;
            return false;
        }

        private EquipmentDefinition ItemAt(int id)
        {
            if (IsBag(id))
                return Bag != null ? Bag[id - BagIdStart].item : null;
            if (IsDoll(id) && SlotOf((DollSlot)id) is EquipmentSlot slot)
                return ItemIn(slot);
            return null;
        }

        private InventorySlot SlotView(int id)
        {
            if (IsDoll(id))
                return dollSlots[id];
            if (IsBag(id))
                return bagSlots[id - BagIdStart];
            var index = id - ScrollIdStart;
            return index >= 0 && index < scrollViews.Count ? scrollViews[index] : null;
        }

        /// <summary>Seçili kutu (-1: yok): ayrıntısı ortadaki panelde, düğmeler ona işler.</summary>
        public int SelectedSlot => selectedId;

        /// <summary>Kutuyu seçer: kenarı altın olur, ayrıntısı ortada görünür.</summary>
        public void Select(int id)
        {
            selectedId = id;
            ShowDetails();
        }

        internal void OnSlotEnter(InventorySlot view) => view.Hovered = true;

        internal void OnSlotExit(InventorySlot view) => view.Hovered = false;

        /// <summary>Tıklama seçer; aynı kutuya DoubleClickSeconds içinde ikinci tıklama QuickMove.</summary>
        internal void OnSlotClick(InventorySlot view)
        {
            var now = Time.unscaledTime;
            if (view.Id == lastClickId && now - lastClickTime <= DoubleClickSeconds)
            {
                lastClickId = -1;
                QuickMove(view.Id);
                return;
            }
            lastClickId = view.Id;
            lastClickTime = now;
            Select(view.Id);
        }

        internal void OnSlotBeginDrag(InventorySlot view, PointerEventData eventData)
        {
            if (!CanDrag(view.Id))
            {
                eventData.pointerDrag = null;
                return;
            }
            dragSource = view;
            dropped = false;
            var item = ItemAt(view.Id);
            dragGhost.sprite = view.Icon.sprite;
            FitIcon(dragGhost, item, CellSize);
            dragGhost.enabled = true;
            dragGhost.transform.SetAsLastSibling();
            view.Icon.color = new Color(1f, 1f, 1f, 0.3f);
            // Parçayı alabilecek yuvaların kenarı yanıp söner; karakterden sürüklenirken boş çanta hücreleri.
            foreach (var doll in dollSlots)
                doll.Highlighted = Accepts(doll.Id, item);
            if (IsDoll(view.Id) && SlotOf((DollSlot)view.Id) is EquipmentSlot from && EquipmentBag.CanUnequip(from))
            {
                foreach (var cell in bagSlots)
                    cell.Highlighted = !CanDrag(cell.Id);
            }
            OnSlotDrag(eventData);
        }

        internal void OnSlotDrag(PointerEventData eventData)
        {
            if (dragSource == null)
                return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(inner, eventData.position, eventData.pressEventCamera,
                    out var local))
                dragGhost.rectTransform.anchoredPosition = local;
        }

        internal void OnSlotDrop(InventorySlot target)
        {
            if (dragSource == null)
                return;
            dropped = true;
            var from = dragSource.Id;
            EndDrag();
            MoveItem(from, target.Id);
        }

        internal void OnSlotEndDrag(PointerEventData eventData)
        {
            if (dragSource == null)
                return;
            var from = dragSource.Id;
            var outside = !dropped &&
                          !RectTransformUtility.RectangleContainsScreenPoint(window, eventData.position, eventData.pressEventCamera);
            EndDrag();
            if (outside)
                DropToGround(from);
            else
                RefreshInventory();
        }

        private void EndDrag()
        {
            dragSource = null;
            dragGhost.enabled = false;
            foreach (var view in dollSlots)
                view.Highlighted = false;
            foreach (var view in bagSlots)
                view.Highlighted = false;
        }

        // ---- Ayrıntı paneli ----

        /// <summary>
        /// Ortadaki panel: seçili kutunun büyük simgesi, adı (tier renginde), türü ve tier'i, özellikleri; parçaysa
        /// altta Tak/Çıkar ve Yere at düğmeleri. Seçim yoksa ya da kutu boşsa kısa bir yönlendirme.
        /// </summary>
        private void ShowDetails()
        {
            foreach (var view in dollSlots)
                MarkSelected(view);
            foreach (var view in bagSlots)
                MarkSelected(view);
            foreach (var view in scrollViews)
                MarkSelected(view);

            Clear(details.Content);
            var item = ItemAt(selectedId);
            var hasSomething = item != null || IsScroll(selectedId) && selectedId - ScrollIdStart < shownScrolls.Count ||
                               IsDoll(selectedId);
            detailsEmpty.enabled = detailsMark.enabled = !hasSomething;
            detailsCard.SetActive(hasSomething);
            actionButton.gameObject.SetActive(item != null);
            dropButton.gameObject.SetActive(item != null);
            if (!hasSomething)
                return;

            if (item != null)
            {
                var worn = IsDoll(selectedId);
                var slot = item.slot;
                var entry = worn ? new EquipmentBag.Entry(item, equipment.TierOf(slot), equipment.LevelOf(slot)) : Bag[selectedId - BagIdStart];
                var tier = item.TierFor(entry.tier);
                var rarity = InventoryStyle.RarityOf(item.hasTiers, EquipmentTiers.ColorOf(tier));
                ShowCard(EquipmentPickup.IconOf(item), item, rarity, item.Name, EquipmentTiers.ColorOf(tier),
                    Colored(Loc.Get(SlotNames[(int)slot]), DimText) + "  " + EquipmentPanel.TierLabel(item, tier, entry.level));
                DescribeItem(details.Content, item, tier, worn, entry.level);
                if (!worn)
                {
                    // Karşılaştırma için o yuvada takılı olan.
                    var current = ItemIn(slot);
                    if (current != null)
                    {
                        var currentTier = current.TierFor(equipment.TierOf(slot));
                        Paragraph(details.Content, Colored(Loc.Get("gamemenu.worn") + " ", DimText) +
                                                   Colored(current.Name, EquipmentTiers.ColorOf(currentTier)), DimText);
                    }
                }
                else if (!EquipmentBag.CanUnequip(slot))
                    Paragraph(details.Content, Colored(Loc.Get("gamemenu.weapon_locked"), DimText), DimText);
                var locked = worn && !EquipmentBag.CanUnequip(slot);
                SetButton(actionButton, worn ? "gamemenu.unequip" : "gamemenu.equip", !locked);
                SetButton(dropButton, "gamemenu.drop", !locked);
            }
            else if (IsScroll(selectedId))
            {
                var scroll = shownScrolls[selectedId - ScrollIdStart];
                var count = run != null ? run.Inventory.CountOf(scroll.id) : 1;
                ShowCard(scroll.icon, null, null, scroll.Name, TitleColor,
                    Colored(Loc.Get("gamemenu.scroll"), DimText) + (count > 1 ? Colored("  x" + count, TitleColor) : string.Empty));
                if (!string.IsNullOrEmpty(scroll.Description))
                {
                    Section(details.Content, Loc.Get("gamemenu.section.effect"), SectionColor);
                    Paragraph(details.Content, scroll.Description, BodyColor);
                }
            }
            else
            {
                // Boş yuva.
                var name = Loc.Get(DollNames[selectedId]);
                ShowCard(null, null, null, name, SectionColor, string.Empty);
                Paragraph(details.Content, SlotOf((DollSlot)selectedId).HasValue
                    ? Loc.Format("gamemenu.slot_drag", name.ToLower(Loc.Culture))
                    : Loc.Get("gamemenu.slot_soon"), DimText);
            }
            Rebuild(details);
        }

        private void MarkSelected(InventorySlot view)
        {
            view.Selected = view.Id == selectedId;
            view.Frame.color = view.CurrentEdge(0f);
        }

        /// <summary>Panelin başı: büyük simge kutusu (soluk tier rengi), ad ve alt yazı.</summary>
        private void ShowCard(Sprite icon, EquipmentDefinition item, Color? rarity, string title, Color titleColor, string subtitle)
        {
            detailsIcon.sprite = icon;
            detailsIcon.enabled = icon != null;
            if (item != null)
                FitIcon(detailsIcon, item, DetailIconBox);
            else
            {
                InventoryStyle.Tilt(detailsIcon, null);
                detailsIcon.rectTransform.sizeDelta = Vector2.one * DetailIconBox * IconScale;
            }
            detailsRarity.enabled = rarity.HasValue;
            if (rarity.HasValue)
                detailsRarity.color = new Color(rarity.Value.r, rarity.Value.g, rarity.Value.b, InventoryStyle.RarityAlpha);
            detailsFrame.color = InventoryStyle.EdgeFor(rarity);
            detailsName.text = title;
            detailsName.color = titleColor;
            detailsSubtitle.text = subtitle;
        }

        private static void SetButton(Button button, string labelKey, bool interactable)
        {
            button.interactable = interactable;
            var label = button.GetComponentInChildren<Text>();
            label.text = Loc.Get(labelKey);
            label.color = interactable ? TitleColor : LockedLabel;
        }

        /// <summary>Tak/Çıkar düğmesi: seçili parçayı takar ya da çantaya çıkarır.</summary>
        public bool UseSelected() => QuickMove(selectedId);

        /// <summary>Yere at düğmesi: seçili parçayı oyuncunun dibine bırakır.</summary>
        public bool DropSelected() => DropToGround(selectedId);

        private void DescribeItem(RectTransform content, EquipmentDefinition item, EquipmentTier tier, bool worn,
            int level = ItemLevel.Max)
        {
            var sections = EquipmentPanel.Sections(item, tier, level);
            if (sections.Stats.Count == 0 && sections.Abilities.Count == 0 && sections.SetBonus.Count == 0)
            {
                Paragraph(content, Loc.Get("gamemenu.no_extras"), DimText);
                return;
            }
            if (sections.Stats.Count > 0)
            {
                Section(content, Loc.Get("gamemenu.section.stats"), SectionColor);
                foreach (var line in sections.Stats)
                    Bullet(content, line, BodyColor, EquipmentTiers.ColorOf(tier));
            }
            if (sections.Abilities.Count > 0)
            {
                Section(content, Loc.Get("gamemenu.section.abilities"), SectionColor);
                foreach (var line in sections.Abilities)
                {
                    if (EquipmentPanel.IsKeyLine(line))
                        KeyLine(content, line.Substring(0, 1), Capitalize(line.Substring(2).Trim()));
                    else
                        Bullet(content, line, BodyColor, TitleColor);
                }
            }
            if (sections.SetBonus.Count > 0)
            {
                // Takım bonusu takılı kılıç ve kalkan aynı takımdansa işler.
                var active = worn && equipment.HasFullSet && item.slot != EquipmentSlot.Armor;
                var color = active ? SetActiveColor : DimText;
                Section(content, Loc.Get("gamemenu.section.set_bonus"), color);
                Paragraph(content, Loc.Get(active ? "gamemenu.set_active" : "gamemenu.set_inactive"), DimText);
                foreach (var line in sections.SetBonus)
                    Bullet(content, Capitalize(line), active ? BodyColor : DimText, color);
            }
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
            PlaceRelicMarkers(bounds);
        }

        private readonly List<Image> relicMarkers = new List<Image>();

        /// <summary>
        /// Alınmamış Kayıp Yadigârlar haritada altın baklava (harita zaten açık olduğu için hepsi görünür); hazine haritası
        /// tamamlandıysa saklı sandık da.
        /// </summary>
        private void PlaceRelicMarkers(BoundsInt bounds)
        {
            var targets = new List<Vector3>();
            foreach (var relic in FindObjectsByType<RelicPickup>(FindObjectsInactive.Exclude))
            {
                if (!relic.IsCollected)
                    targets.Add(relic.transform.position);
            }
            foreach (var hidden in FindObjectsByType<HiddenChest>(FindObjectsInactive.Include))
            {
                if (hidden.IsMarked && !hidden.IsRevealed)
                    targets.Add(hidden.transform.position);
            }
            // Gizli Bilgi (Kamp): kırılmamış gizli duvarlar.
            if (MetaPerks.SecretSenseActive)
            {
                foreach (var wall in FindObjectsByType<SecretWall>(FindObjectsInactive.Exclude))
                {
                    if (!wall.IsRevealed)
                        targets.Add(wall.transform.position);
                }
            }
            for (var i = 0; i < Mathf.Max(targets.Count, relicMarkers.Count); i++)
            {
                if (i >= relicMarkers.Count)
                {
                    var marker = HudFactory.Fill(mapImage.rectTransform, "Relic", RelicColor);
                    Place(marker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f));
                    marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    // Oyuncu işareti üstte kalsın.
                    marker.transform.SetSiblingIndex(0);
                    relicMarkers.Add(marker);
                }
                var cell = i < targets.Count ? exploration.CellOf(targets[i]) : (Vector2Int?)null;
                PlaceMarker(relicMarkers[i], cell, bounds);
            }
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
                area = new Vector2(WindowWidth * Fine - 2f * ContentInset, WindowHeight * Fine - ContentTop - ContentBottom);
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
            shownSkills.Clear();
            skillBackgrounds.Clear();
            Clear(skillList.Content);
            if (upgrades != null)
            {
                // Kategoriye göre (genel, silah, sınıf), her biri alınış sırasıyla.
                foreach (UpgradeCategory category in System.Enum.GetValues(typeof(UpgradeCategory)))
                {
                    foreach (var upgrade in upgrades.Owned)
                    {
                        if (upgrade != null && upgrade.category == category && !shownSkills.Contains(upgrade))
                            shownSkills.Add(upgrade);
                    }
                }
            }

            var hasSkills = shownSkills.Count > 0;
            skillsEmpty.enabled = !hasSkills;
            skillList.Scroll.gameObject.SetActive(hasSkills);
            skillDetail.Scroll.gameObject.SetActive(hasSkills);
            if (!hasSkills)
            {
                skillsSummary = skillsEmpty.text;
                return;
            }

            var summary = new StringBuilder();
            UpgradeCategory? lastCategory = null;
            for (var i = 0; i < shownSkills.Count; i++)
            {
                var upgrade = shownSkills[i];
                if (lastCategory != upgrade.category)
                {
                    lastCategory = upgrade.category;
                    Section(skillList.Content, CategoryName(upgrade.category), UpgradeIcons.ColorFor(upgrade.category));
                }
                SkillRow(skillList.Content, upgrade, i);
                summary.Append(upgrade.Name).Append(' ').Append(upgrades.LevelOf(upgrade)).Append('/')
                    .Append(upgrade.MaxLevel).Append('\n');
            }
            skillsSummary = summary.ToString().TrimEnd();
            Rebuild(skillList);
            SelectSkill(selectedSkill);
        }

        /// <summary>Yetenekler sekmesinde bir yükseltmeyi seçer: şu anki ve sonraki kademesi sağdaki kartta.</summary>
        public void SelectSkill(int index)
        {
            if (shownSkills.Count == 0)
                return;
            selectedSkill = Mathf.Clamp(index, 0, shownSkills.Count - 1);
            for (var i = 0; i < skillBackgrounds.Count; i++)
                Highlight(skillBackgrounds[i], i == selectedSkill);

            var upgrade = shownSkills[selectedSkill];
            var level = upgrades.LevelOf(upgrade);
            var max = upgrade.MaxLevel;
            var content = skillDetail.Content;
            Clear(content);
            var categoryColor = UpgradeIcons.ColorFor(upgrade.category);
            var subtitle = Colored(CategoryName(upgrade.category), categoryColor) + "  " +
                           Colored(max > MaxPips ? Loc.Format("gamemenu.taken_times", level) : Loc.Format("gamemenu.tier", level, max), DimText);
            Header(content, upgrade.icon, upgrade.Name, TitleColor, subtitle);
            if (max <= MaxPips)
                Pips(content, level, max, 14f, 8f);
            Divider(content);

            var now = upgrade.DescriptionAt(level);
            if (!string.IsNullOrEmpty(now))
            {
                Section(content, Loc.Get("gamemenu.section.now"), SectionColor);
                foreach (var line in Lines(now))
                    Bullet(content, line, BodyColor, categoryColor);
            }
            if (level < max)
            {
                var next = upgrade.DescriptionAt(level + 1);
                if (!string.IsNullOrEmpty(next))
                {
                    Section(content, Loc.Get("gamemenu.section.next"), DimText);
                    foreach (var line in Lines(next))
                        Bullet(content, line, DimText, PipEmpty);
                }
            }
            else
                Paragraph(content, Loc.Get("gamemenu.max_tier"), TitleColor);
            Rebuild(skillDetail);
        }

        private void SkillRow(RectTransform list, UpgradeDefinition upgrade, int index)
        {
            var row = HudFactory.Rect(list, "Skill" + index, new Vector2(0f, 1f), Vector2.zero, new Vector2(ListWidth, SkillRowHeight));
            Fixed(row, SkillRowHeight);
            skillBackgrounds.Add(Card(row, () => SelectSkill(index)));
            var box = HudFactory.Rect(row, "IconBox", new Vector2(0f, 0.5f), new Vector2(4f, 0f), Vector2.one * 30f);
            HudFactory.Fill(box, "Background", new Color(0f, 0f, 0f, 0.5f), 2f);
            HudFactory.Icon(box, "Icon", upgrade.icon, Vector2.one * 24f).enabled = upgrade.icon != null;

            var name = HudFactory.Label(row, "Name", font, BodySize, TextAnchor.UpperLeft, BodyColor);
            name.text = upgrade.Name;
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(42f, -8f), new Vector2(200f, 10f));

            var level = upgrades.LevelOf(upgrade);
            var max = upgrade.MaxLevel;
            var levelText = HudFactory.Label(row, "Level", font, BodySize, TextAnchor.UpperRight,
                level >= max ? TitleColor : DimText);
            levelText.text = $"{level}/{max}";
            Place(levelText.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -8f), new Vector2(60f, 10f));

            if (max <= MaxPips)
            {
                var pips = HudFactory.Rect(row, "Pips", new Vector2(0f, 1f), new Vector2(42f, -23f), new Vector2(200f, 6f));
                for (var i = 0; i < max; i++)
                {
                    var pip = HudFactory.Fill(pips, "Pip" + i, i < level ? UpgradeIcons.ColorFor(upgrade.category) : PipEmpty);
                    Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(i * 13f, 0f), new Vector2(10f, 6f));
                }
            }
        }

        public static string CategoryName(UpgradeCategory category)
        {
            switch (category)
            {
                case UpgradeCategory.Weapon: return Loc.Get("upgrade_category.weapon");
                case UpgradeCategory.Class: return Loc.Get("upgrade_category.class");
                default: return Loc.Get("upgrade_category.general");
            }
        }

        // ---- Ayarlar ----

        public void RefreshSettings()
        {
            masterSlider.SetValueWithoutNotify(AudioPrefs.Master);
            effectsSlider.SetValueWithoutNotify(AudioPrefs.Effects);
            enemiesSlider.SetValueWithoutNotify(AudioPrefs.Enemies);
            musicSlider.SetValueWithoutNotify(AudioPrefs.Music);
            MenuWidgets.ShowPercent(masterSlider);
            MenuWidgets.ShowPercent(effectsSlider);
            MenuWidgets.ShowPercent(enemiesSlider);
            MenuWidgets.ShowPercent(musicSlider);
        }

        // ---- Kurulum ----

        private void Awake()
        {
            EnsureBuilt();
            // Sahneye kurulmuş yazılar seçili dilde: bölüm çizgileri ve harita açıklaması yeniden ölçülür.
            FitSectionLines();
            foreach (var text in GetComponentsInChildren<Text>(true))
            {
                if (text.name == "Legend")
                    text.text = MapLegend();
            }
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
                var pressed = PressedTab(keyboard);
                if (pressed.HasValue)
                    Toggle(pressed.Value);
                else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
                    Close();
            }
            if (IsOpen && CurrentTab == Tab.Map)
                RefreshMap();
            Animate();
        }

        /// <summary>Açılış ve ayrıntı kutusunun belirmesi (oyun durmuşken de: Time.unscaledTime).</summary>
        private void Animate()
        {
            var now = Time.unscaledTime;
            if (openedAt >= 0f && panel != null)
            {
                var t = Mathf.Clamp01((now - openedAt) / OpenSeconds);
                var ease = 1f - (1f - t) * (1f - t);
                panelGroup.alpha = ease;
                window.localScale = Vector3.one * Mathf.Lerp(0.98f, 1f, ease);
                if (t >= 1f)
                    openedAt = -1f;
            }
        }

        /// <summary>
        /// Sekmelerin kısayol tuşları (Tab sırasıyla; null: kısayol yok): I envanter, M harita, T yetenek ağacı. Açıkken
        /// aynı tuş kapatır, başka sekmenin tuşu o sekmeye geçer. Şeritteki ipuçları (gamemenu.bar.*) bu tuşları yazar.
        /// </summary>
        public static readonly Key?[] TabKeys = { Key.I, Key.M, Key.T, null };

        /// <summary>Tuşun açtığı sekme (yoksa null).</summary>
        public static Tab? TabFor(Key key)
        {
            for (var i = 0; i < TabKeys.Length; i++)
            {
                if (TabKeys[i] == key)
                    return (Tab)i;
            }
            return null;
        }

        private static Tab? PressedTab(Keyboard keyboard)
        {
            for (var i = 0; i < TabKeys.Length; i++)
            {
                if (TabKeys[i].HasValue && keyboard[TabKeys[i].Value].wasPressedThisFrame)
                    return (Tab)i;
            }
            return null;
        }

        private void EnsureBuilt()
        {
            if (panel != null)
                return;
            // Kurulan parçaların alanları sahneye kaydedilmez: sahnede kalmış eski kurulum (ör. açık kalmış pencere)
            // yeniden kurulmadan önce silinir.
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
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
            panelGroup = panel.AddComponent<CanvasGroup>();
            HudFactory.Fill(dim, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            window = HudFactory.Rect(dim, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
            InventoryStyle.Window(window);
            var plaque = InventoryStyle.TitlePlaque(window, new Vector2(TitlePlaqueWidth, TitlePlaqueHeight));
            var title = HudFactory.Label(plaque, "Title", font, 8, TextAnchor.MiddleCenter, TitleColor);
            LocalizedText.Set(title, "gamemenu.title");
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 1f);

            // Pencerenin içi iki kat çözünürlükte: aynı yer, yarı boyda yazı.
            inner = HudFactory.Rect(window, "Fine", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(WindowWidth, WindowHeight) * Fine);
            inner.localScale = Vector3.one / Fine;

            BuildCloseButton();

            var tabsWidth = TabLabels.Length * TabWidth + (TabLabels.Length - 1) * TabGap;
            for (var i = 0; i < TabLabels.Length; i++)
            {
                var tab = (Tab)i;
                var button = MenuWidgets.FramedButton(inner, "Tab" + tab, Loc.Get(TabLabels[i]), font, BodySize, null, null, Fine,
                    new Vector2(0.5f, 1f), new Vector2(-tabsWidth / 2f + TabWidth / 2f + i * (TabWidth + TabGap), TabY),
                    new Vector2(TabWidth, TabHeight));
                // Sekme: kabartmalı yüz (seçiliyken kırmızı-kahve, kenarı altın).
                Reface(button);
                tabEdges.Add(button.transform.Find("Edge").GetComponent<Image>());
                var label = button.GetComponentInChildren<Text>();
                LocalizedText.Set(label, TabLabels[i]);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (i < barIcons.Length && barIcons[i] != null)
                {
                    // Sekmede şeritteki simgesi ve yanında adı.
                    var icon = HudFactory.Icon(button.transform, "Icon", barIcons[i], Vector2.one * 24f);
                    Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), Vector2.one * 24f);
                    label.alignment = TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new Vector2(50f, 6f);
                }
                button.onClick.AddListener(() => ShowTab(tab));
                tabButtons.Add(button);
                var page = HudFactory.Rect(inner, "Page" + tab, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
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
            BuildInventoryOverlay();
            panel.SetActive(false);
        }

        /// <summary>
        /// Hazır düğmenin (MenuWidgets.FramedButton) düz zeminini kabartmalı yüzle (InventoryStyle.ButtonFace) değiştirir;
        /// yazı ve simge üstte kalır, düğmenin renk değiştirdiği zemin yeni yüz olur.
        /// </summary>
        private static void Reface(Button button)
        {
            var rect = (RectTransform)button.transform;
            var old = button.targetGraphic;
            var before = rect.childCount;
            var background = InventoryStyle.ButtonFace(rect, InventoryStyle.PanelFill, InventoryStyle.PanelEdge);
            for (var i = before; i < rect.childCount; i++)
                rect.GetChild(i).SetSiblingIndex(i - before);
            button.targetGraphic = background;
            if (old != null)
            {
                old.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }
        }

        /// <summary>Sağ üstte, sekmelerin hizasında kırmızı çarpı: menüyü kapatır.</summary>
        private void BuildCloseButton()
        {
            var rect = HudFactory.Rect(inner, "Close", new Vector2(1f, 1f), new Vector2(-ContentInset, TabY), Vector2.one * TabHeight);
            var background = InventoryStyle.ButtonFace(rect, new Color(0.3f, 0.06f, 0.15f, 1f), new Color(0.62f, 0.16f, 0.26f, 1f));
            // Çarpı: çapraz iki kırmızı çubuk.
            foreach (var angle in new[] { 45f, -45f })
            {
                var bar = HudFactory.Fill(rect, "Cross", CloseRed);
                Place(bar.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TabHeight * 0.62f, 4f));
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(2.2f, 1.4f, 1.4f, 1f);
            colors.pressedColor = new Color(0.7f, 0.6f, 0.6f, 1f);
            button.colors = colors;
            button.onClick.AddListener(Close);
        }

        /// <summary>Sağ altta alt HUD'la aynı dilde küçük kanat: zikzak dizili dört yuvarlak düğme, üstüne gelince adı üstünde yazar.</summary>
        private void BuildBar(RectTransform root)
        {
            var bar = HudFactory.Rect(root, "MenuBar", new Vector2(1f, 0f), barOffset, BarSize);
            bar.pivot = new Vector2(1f, 0f);
            bar.localScale = Vector3.one * BarScale;
            var wing = HudFactory.Fill(bar, "Background", barSprite != null ? Color.white : new Color(0.08f, 0.06f, 0.05f, 0.9f));
            wing.sprite = barSprite;

            for (var i = 0; i < TabLabels.Length; i++)
            {
                var tab = (Tab)i;
                var slot = HudFactory.Rect(bar, "Button" + tab, Vector2.zero, Vector2.zero, Vector2.one * BarSlotSize);
                slot.pivot = new Vector2(0.5f, 0.5f);
                slot.anchoredPosition = BarSlots[i];
                var background = HudFactory.Fill(slot, "Background", barSocket != null ? Color.white : CardColor);
                background.sprite = barSocket;
                background.raycastTarget = true;
                var icon = HudFactory.Icon(slot, "Icon", i < barIcons.Length ? barIcons[i] : null, Vector2.one * BarIconSize);
                icon.preserveAspect = true;
                if (icon.sprite == null)
                {
                    var fallback = HudFactory.Label(slot, "Label", font, 8, TextAnchor.MiddleCenter, MenuWidgets.ButtonText);
                    fallback.text = Loc.Get(TabLabels[i]).Substring(0, 1);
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
        private void ShowBarTip(int index) => barTip.text = index >= 0 && index < BarTips.Length ? Loc.Get(BarTips[index]) : string.Empty;

        /// <summary>
        /// Envanter: üç düz panel. Solda ekipman (artı biçiminde yuvalar) ve altında karakter bilgisi; ortada seçili
        /// kutunun ayrıntısı ve Tak/Çıkar, Yere at düğmeleri; sağda çanta, parşömenler ve kısa kullanım notu.
        /// </summary>
        private void BuildInventory(RectTransform page)
        {
            var pageHeight = WindowHeight * Fine - ContentTop - ContentBottom;
            var bagWidth = WindowWidth * Fine - 2f * ContentInset - EquipWidth - DetailWidth - 2f * ColumnGap;

            // Ekipman: yuvarlak yuvalar siluetin üstünde, en altta küçük takı üçlüsü.
            var equip = Column(page, "Equipment", 0f, EquipWidth, pageHeight, "gamemenu.section.equipment");
            // Arkada soluk insan silueti: yuvalar onun başına, göğsüne ve ellerine oturur; takılar ayakların üstünde.
            var figure = HudFactory.Icon(equip, "Silhouette", silhouette, new Vector2(96f, 128f) * SilhouettePixel);
            figure.enabled = silhouette != null;
            figure.color = SilhouetteTint;
            Place(figure.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, SilhouetteTop), new Vector2(96f, 128f) * SilhouettePixel);
            for (var i = 0; i < DollNames.Length; i++)
            {
                var doll = (DollSlot)i;
                var accessory = IsAccessory(doll);
                dollSlots[i] = CreateSlot(equip, doll.ToString(), i, new Vector2(0.5f, 1f), DollPosition(doll), DollSizeOf(doll),
                    accessory ? null : DollNames[i], true,
                    accessory ? InventoryStyle.Art(doll == DollSlot.Necklace ? "inv_glyph_necklace" : "inv_glyph_ring") : null);
                dollSlots[i].Rect.pivot = new Vector2(0.5f, 0.5f);
            }
            var statsTop = SilhouetteTop - SilhouetteFeetPixel * SilhouettePixel;
            ColumnTitle(equip, "gamemenu.section.character", statsTop);
            for (var i = 0; i < StatNames.Length; i++)
            {
                var y = statsTop - 30f - i * 23f;
                var line = HudFactory.Fill(equip, "StatLine" + i, InventoryStyle.PanelEdge);
                line.rectTransform.anchorMin = new Vector2(0f, 1f);
                line.rectTransform.anchorMax = new Vector2(1f, 1f);
                line.rectTransform.offsetMin = new Vector2(16f, y - 22f);
                line.rectTransform.offsetMax = new Vector2(-16f, y - 20f);
                var name = HudFactory.Label(equip, "Stat" + i, font, BodySize, TextAnchor.MiddleLeft, DimText);
                LocalizedText.Set(name, StatNames[i]);
                Stretch(name.rectTransform, 18f, y, 18f);
                name.rectTransform.offsetMax = new Vector2(-18f, y);
                statValues[i] = HudFactory.Label(equip, "Value" + i, font, BodySize, TextAnchor.MiddleRight, BodyColor);
                Stretch(statValues[i].rectTransform, 18f, y, 18f);
                statValues[i].rectTransform.offsetMax = new Vector2(-18f, y);
            }

            BuildDetails(Column(page, "Details", EquipWidth + ColumnGap, DetailWidth, pageHeight, null), pageHeight);

            // Çanta: başlıkta doluluk, 6x4 hücre; altında parşömenler ve kullanım notu.
            var bagArea = Column(page, "Bag", EquipWidth + DetailWidth + 2f * ColumnGap, bagWidth, pageHeight, "gamemenu.section.bag");
            bagCount = HudFactory.Label(bagArea, "Count", font, BodySize, TextAnchor.MiddleRight, TitleColor);
            Place(bagCount.rectTransform, new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(80f, 16f));
            var gridWidth = EquipmentBag.Columns * (CellSize + CellGap) - CellGap;
            var left = (bagWidth - gridWidth) / 2f;
            for (var i = 0; i < EquipmentBag.Size; i++)
            {
                var column = i % EquipmentBag.Columns;
                var row = i / EquipmentBag.Columns;
                bagSlots[i] = CreateSlot(bagArea, "Cell" + i, BagId(i), new Vector2(0f, 1f),
                    new Vector2(left + column * (CellSize + CellGap), -40f - row * (CellSize + CellGap)), CellSize, null);
            }

            var scrollsTop = -40f - EquipmentBag.Rows * (CellSize + CellGap) - 6f;
            ColumnTitle(bagArea, "gamemenu.section.scrolls", scrollsTop);
            scrollRow = HudFactory.Rect(bagArea, "Scrolls", new Vector2(0f, 1f), new Vector2(left, scrollsTop - 30f),
                new Vector2(gridWidth, ScrollCell));
            scrollEmpty = HudFactory.Label(bagArea, "NoScrolls", font, BodySize, TextAnchor.UpperLeft, DimText);
            LocalizedText.Set(scrollEmpty, "gamemenu.no_scrolls");
            Place(scrollEmpty.rectTransform, new Vector2(0f, 1f), new Vector2(left, scrollsTop - 32f), new Vector2(gridWidth, 10f));

            var hint = HudFactory.Label(bagArea, "Hint", font, BodySize, TextAnchor.LowerLeft, DimText);
            hint.lineSpacing = 1.4f;
            LocalizedText.Set(hint, "gamemenu.bag_hint");
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(left, 12f), new Vector2(gridWidth, 30f));
        }

        /// <summary>Envanterin bir sütunu: düz panel ve (titleKey varsa) sol üstte başlığı.</summary>
        private RectTransform Column(RectTransform page, string name, float left, float width, float height, string titleKey)
        {
            var rect = HudFactory.Rect(page, name, new Vector2(0f, 1f), new Vector2(left, 0f), new Vector2(width, height));
            InventoryStyle.Panel(rect).raycastTarget = true;
            if (titleKey != null)
            {
                InventoryStyle.Header(rect, 26f);
                ColumnTitle(rect, titleKey, -2f);
            }
            return rect;
        }

        /// <summary>Sütun içinde başlık (y: üstten).</summary>
        private void ColumnTitle(RectTransform column, string key, float y)
        {
            var title = HudFactory.Label(column, "Title", font, BodySize, TextAnchor.MiddleLeft, SectionColor);
            LocalizedText.Set(title, key);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(16f, y - 10f), new Vector2(200f, 16f));
        }

        /// <summary>Ortadaki ayrıntı paneli: büyük simge, ad, alt yazı, kaydırılabilir özellikler ve iki düğme.</summary>
        private void BuildDetails(RectTransform column, float height)
        {
            detailsEmpty = HudFactory.Label(column, "Empty", font, BodySize, TextAnchor.MiddleCenter, DimText);
            LocalizedText.Set(detailsEmpty, "gamemenu.select_item");
            detailsEmpty.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailsEmpty.lineSpacing = 1.5f;
            UiFactory.Stretch(detailsEmpty.rectTransform);
            detailsEmpty.rectTransform.offsetMin = new Vector2(30f, 0f);
            detailsEmpty.rectTransform.offsetMax = new Vector2(-30f, 0f);
            // Yazının üstünde soluk parça filigranı: seçim yapılınca yazıyla birlikte gizlenir.
            detailsMark = HudFactory.Icon(detailsEmpty.transform, "Watermark", InventoryStyle.Art("inv_watermark"), Vector2.one * WatermarkSize);
            detailsMark.color = new Color(SectionColor.r, SectionColor.g, SectionColor.b, 0.22f);
            detailsMark.rectTransform.anchoredPosition = new Vector2(0f, WatermarkSize / 2f + 24f);

            var card = HudFactory.Rect(column, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(card);
            detailsCard = card.gameObject;
            var box = HudFactory.Rect(card, "IconBox", new Vector2(0.5f, 1f), new Vector2(0f, -18f), Vector2.one * DetailIconBox);
            box.pivot = new Vector2(0.5f, 1f);
            InventoryStyle.SlotBackground(box, false, DetailIconBox);
            detailsRarity = InventoryStyle.SlotRarity(box, false, DetailIconBox, Color.clear);
            detailsFrame = InventoryStyle.SlotFrame(box, false, DetailIconBox);
            detailsIcon = HudFactory.Icon(box, "Icon", null, Vector2.one * DetailIconBox * IconScale);
            var textTop = -18f - DetailIconBox - 10f;
            detailsName = HudFactory.Label(card, "Name", font, HeadingSize, TextAnchor.UpperCenter, TitleColor);
            detailsName.horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(detailsName.rectTransform, 12f, textTop, 22f);
            detailsName.rectTransform.offsetMax = new Vector2(-12f, textTop);
            detailsSubtitle = HudFactory.Label(card, "Subtitle", font, BodySize, TextAnchor.UpperCenter, DimText);
            detailsSubtitle.supportRichText = true;
            Stretch(detailsSubtitle.rectTransform, 12f, textTop - 26f, 10f);
            detailsSubtitle.rectTransform.offsetMax = new Vector2(-12f, textTop - 26f);
            var line = HudFactory.Fill(card, "Line", InventoryStyle.PanelEdge);
            Stretch(line.rectTransform, 16f, textTop - 44f, 2f);
            line.rectTransform.offsetMax = new Vector2(-16f, textTop - 44f);

            var buttonsHeight = 2f * ActionHeight + 8f + 14f;
            var body = HudFactory.Rect(card, "Body", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(body);
            body.offsetMin = new Vector2(4f, buttonsHeight);
            body.offsetMax = new Vector2(-4f, textTop - 48f);
            details = BuildDetail(body, "Stats", 0f, 0f, false);
            var layout = details.Content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 4, 8);

            actionButton = ActionButton(card, "Action", 14f + ActionHeight + 8f, UseSelectedClick);
            dropButton = ActionButton(card, "Drop", 14f, DropSelectedClick);
        }

        private void UseSelectedClick() => UseSelected();

        private void DropSelectedClick() => DropSelected();

        /// <summary>Panelin altında tam genişlikte düz düğme (y: alttan).</summary>
        private Button ActionButton(RectTransform parent, string name, float y, UnityEngine.Events.UnityAction onClick)
        {
            var rect = HudFactory.Rect(parent, name, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(16f, y);
            rect.offsetMax = new Vector2(-16f, y + ActionHeight);
            var background = InventoryStyle.ButtonFace(rect, InventoryStyle.ButtonFill, InventoryStyle.ButtonEdge);
            var label = HudFactory.Label(rect, "Label", font, BodySize, TextAnchor.MiddleCenter, TitleColor);
            UiFactory.Stretch(label.rectTransform);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.4f, 1.3f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f, 1f);
            colors.disabledColor = new Color(0.55f, 0.5f, 0.48f, 1f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>
        /// Envanter kutusu: ince kenar (dolu kutuda soluk tier rengine çalar; üstüne gelince açılır, seçiliyken altın),
        /// koyu zemin, alttan yükselen soluk tier rengi, simge ve takınca yanan katman; label (tr.txt anahtarı) varsa
        /// boş yuvanın ortasında adı.
        /// </summary>
        private InventorySlot CreateSlot(RectTransform parent, string name, int id, Vector2 anchor, Vector2 position, float size,
            string label, bool round = false, Sprite glyph = null)
        {
            var rect = HudFactory.Rect(parent, name, anchor, position, Vector2.one * size);
            var view = rect.gameObject.AddComponent<InventorySlot>();
            view.Owner = this;
            view.Id = id;
            view.Background = InventoryStyle.SlotBackground(rect, round, size);
            view.Background.raycastTarget = true;
            view.Rarity = InventoryStyle.SlotRarity(rect, round, size, Color.white);
            view.Rarity.enabled = false;
            view.Frame = InventoryStyle.SlotFrame(rect, round, size);
            view.Frame.raycastTarget = true;
            if (label != null)
            {
                view.Label = HudFactory.Label(rect, "Label", font, BodySize, TextAnchor.MiddleCenter, SlotLabel);
                LocalizedText.Set(view.Label, label);
                view.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiFactory.Stretch(view.Label.rectTransform);
            }
            if (glyph != null)
            {
                view.Glyph = HudFactory.Icon(rect, "Glyph", glyph, Vector2.one * glyph.rect.width * InventoryStyle.ArtPixel);
                view.Glyph.color = LockedLabel;
            }
            view.Icon = HudFactory.Icon(rect, "Icon", null, Vector2.one * size * IconScale);
            view.Icon.enabled = false;
            view.Flash = InventoryStyle.SlotFlash(rect, round, size);
            view.Flash.enabled = false;
            return view;
        }

        /// <summary>Sürüklenen parçanın hayaleti (her şeyin üstünde).</summary>
        private void BuildInventoryOverlay()
        {
            dragGhost = HudFactory.Icon(inner, "DragGhost", null, Vector2.one * CellSize * IconScale);
            dragGhost.rectTransform.anchorMin = dragGhost.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dragGhost.enabled = false;
        }

        private void BuildMap(RectTransform page)
        {
            InventoryStyle.Panel(page);
            var image = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(page, false);
            mapImage = image.GetComponent<RawImage>();
            mapImage.raycastTarget = false;
            var rect = mapImage.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            exitMarker = HudFactory.Fill(rect, "Exit", ExitColor);
            Place(exitMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            playerMarker = HudFactory.Fill(rect, "Player", PlayerColor);
            Place(playerMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            mapEmpty = HudFactory.Label(page, "Empty", font, BodySize, TextAnchor.MiddleCenter, DimText);
            LocalizedText.Set(mapEmpty, "gamemenu.no_map");
            UiFactory.Stretch(mapEmpty.rectTransform);
            var legend = HudFactory.Label(page, "Legend", font, BodySize, TextAnchor.LowerRight, DimText);
            legend.supportRichText = true;
            legend.text = MapLegend();
            UiFactory.Stretch(legend.rectTransform);
            legend.rectTransform.offsetMin = new Vector2(8f, 6f);
            legend.rectTransform.offsetMax = new Vector2(-8f, -6f);
        }

        private void BuildSkills(RectTransform page)
        {
            skillList = BuildDetail(page, "List", 0f, ListWidth, false);
            skillList.Content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 4);
            skillDetail = BuildDetail(page, "Details", ListWidth + ListGap, 0f, true);
            skillsEmpty = HudFactory.Label(page, "Empty", font, BodySize, TextAnchor.MiddleCenter, DimText);
            LocalizedText.Set(skillsEmpty, "gamemenu.no_skills");
            UiFactory.Stretch(skillsEmpty.rectTransform);
        }

        private void BuildSettings(RectTransform page)
        {
            masterSlider = VolumeRow(page, "Master", "settings.master", -40f);
            effectsSlider = VolumeRow(page, "Effects", "settings.effects", -104f);
            enemiesSlider = VolumeRow(page, "Enemies", "settings.enemies", -168f);
            musicSlider = VolumeRow(page, "Music", "settings.music", -232f);
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
            Listen(musicSlider, v => AudioPrefs.Music = v);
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

        // ---- Parçalar ----

        /// <summary>
        /// Kaydırılabilir alan (fare tekerleği): left'ten başlar, width 0 ise sayfanın sağına kadar uzanır. framed: koyu zemin
        /// ve çerçeve. İçerik yukarıdan aşağı dizilir.
        /// </summary>
        private DetailView BuildDetail(RectTransform page, string name, float left, float width, bool framed)
        {
            var view = HudFactory.Rect(page, name, Vector2.zero, Vector2.zero, Vector2.zero);
            view.anchorMin = Vector2.zero;
            view.anchorMax = width > 0f ? new Vector2(0f, 1f) : Vector2.one;
            view.pivot = new Vector2(0f, 1f);
            view.offsetMin = new Vector2(left, 0f);
            view.offsetMax = width > 0f ? new Vector2(left + width, 0f) : Vector2.zero;
            // Büyük kartta dilimli çerçevenin gölgesi uzayıp leke gibi durur: düz kenar çizgisi.
            if (framed)
                HudFactory.Fill(view, "Border", PanelBorder);
            var background = HudFactory.Fill(view, "Background", framed ? DetailColor : Color.clear, framed ? 2f : 0f);
            background.raycastTarget = true;

            var viewport = HudFactory.Rect(view, "Viewport", Vector2.zero, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            var inset = framed ? 6f : 0f;
            viewport.offsetMin = new Vector2(inset, inset);
            viewport.offsetMax = new Vector2(-inset, -inset);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = HudFactory.Rect(viewport, "Content", new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = framed ? new RectOffset(14, 14, 12, 14) : new RectOffset(0, 0, 0, 0);
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            return new DetailView { Content = content, Scroll = scroll };
        }

        /// <summary>Tıklanabilir kart zemini ve çerçevesi; zemini döner (seçiliyken renklenir).</summary>
        private Image Card(RectTransform rect, UnityEngine.Events.UnityAction onClick)
        {
            var background = HudFactory.Fill(rect, "Background", CardColor, 4f);
            background.raycastTarget = true;
            if (buttonFrame != null)
                HudFactory.Sliced(rect, "Frame", buttonFrame, false, Fine);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.5f, 1.35f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.9f, 1f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            return background;
        }

        /// <summary>Seçili kart: sıcak zemin ve altın çerçeve.</summary>
        private static void Highlight(Image background, bool selected)
        {
            if (background == null)
                return;
            background.color = selected ? SelectedCardColor : CardColor;
            var frame = background.transform.parent.Find("Frame");
            if (frame != null && frame.TryGetComponent(out Image image))
                image.color = selected ? SelectedFrameTint : Color.white;
        }

        /// <summary>Ahşap çerçeveli (itemFrame) simge kutusu, sol ortaya yaslı; içindeki simgeyi döner.</summary>
        private Image IconBox(RectTransform parent, Sprite sprite, float size, float iconSize, Vector2 position)
        {
            var box = HudFactory.Rect(parent, "IconBox", new Vector2(0f, 0.5f), position, Vector2.one * size);
            if (itemFrame != null)
            {
                var frame = HudFactory.Icon(box, "Frame", itemFrame, Vector2.one * size);
                UiFactory.Stretch(frame.rectTransform);
            }
            else
                HudFactory.Fill(box, "Background", new Color(0f, 0f, 0f, 0.5f), 2f);
            var icon = HudFactory.Icon(box, "Icon", sprite, Vector2.one * iconSize);
            icon.enabled = sprite != null;
            return icon;
        }

        /// <summary>Sabit yerli bölüm başlığı: adı ve sağına uzanan ince çizgi.</summary>
        /// <summary>Sabit bölüm başlığı (sahneye kurulur): labelKey tr.txt anahtarı; dil değişince FitSectionLines yeniden ölçer.</summary>
        private void StaticSection(RectTransform page, string labelKey, float y, float width)
        {
            var row = HudFactory.Rect(page, "Section" + labelKey, new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(width, 16f));
            SectionContent(row, Loc.Get(labelKey), SectionColor);
            LocalizedText.Set(row.Find("Label").GetComponent<Text>(), labelKey);
        }

        /// <summary>Sabit bölüm başlıklarının çizgisini yazının (seçili dildeki) genişliğine göre yeniden yerleştirir.</summary>
        private void FitSectionLines()
        {
            foreach (var localized in GetComponentsInChildren<LocalizedText>(true))
            {
                var row = localized.transform.parent;
                if (row == null || !row.name.StartsWith("Section") || localized.name != "Label")
                    continue;
                localized.Refresh();
                var text = localized.GetComponent<Text>();
                text.rectTransform.offsetMax = new Vector2(text.preferredWidth, 0f);
                var line = row.Find("Line") as RectTransform;
                if (line != null)
                    line.offsetMin = new Vector2(text.preferredWidth + 8f, line.offsetMin.y);
            }
        }

        private string MapLegend() =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(PlayerColor)}>■</color> {Loc.Get("gamemenu.map.you")}   " +
            $"<color=#{ColorUtility.ToHtmlStringRGB(ExitColor)}>■</color> {Loc.Get("gamemenu.map.exit")}   " +
            $"<color=#{ColorUtility.ToHtmlStringRGB(RelicColor)}>■</color> {Loc.Get("gamemenu.map.relic")}   " +
            Loc.Get("gamemenu.map.close");

        /// <summary>Ses satırı, menünün renklerinde: mor kristal dolgu, gümüş tutamaç, çivit oluk (ana menüdeki altın kalır).</summary>
        private Slider VolumeRow(RectTransform page, string name, string labelKey, float y)
        {
            var slider = MenuWidgets.LocalizedVolumeSlider(page, name, labelKey, font, y, Fine);
            slider.fillRect.GetComponent<Image>().color = SectionColor;
            slider.handleRect.GetComponent<Image>().color = BodyColor;
            slider.transform.Find("Track").GetComponent<Image>().color = InventoryStyle.PanelEdge;
            return slider;
        }

        /// <summary>Ayrıntı kartında bölüm başlığı (renkli) ve sağına uzanan çizgi.</summary>
        private void Section(RectTransform content, string label, Color color)
        {
            var row = HudFactory.Rect(content, "Section", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 20f));
            Fixed(row, 20f);
            SectionContent(row, label, color);
        }

        private void SectionContent(RectTransform row, string label, Color color)
        {
            var text = HudFactory.Label(row, "Label", font, BodySize, TextAnchor.LowerLeft, color);
            // Büyük harfe çevrilmez: yazı tipinde "İ" yok.
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = new Vector2(0f, 1f);
            text.rectTransform.pivot = new Vector2(0f, 0.5f);
            text.rectTransform.offsetMin = new Vector2(0f, 2f);
            text.rectTransform.offsetMax = new Vector2(text.preferredWidth, 0f);
            var line = HudFactory.Fill(row, "Line", new Color(color.r, color.g, color.b, 0.35f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.offsetMin = new Vector2(text.preferredWidth + 8f, 4f);
            line.rectTransform.offsetMax = new Vector2(0f, 6f);
        }

        /// <summary>Kartın başı: çerçeveli büyük simge, yanında ad (büyük) ve altında alt yazı.</summary>
        private void Header(RectTransform content, Sprite icon, string title, Color titleColor, string subtitle)
        {
            var row = HudFactory.Rect(content, "Header", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 60f));
            Fixed(row, 60f);
            IconBox(row, icon, 56f, 36f, Vector2.zero);
            var name = HudFactory.Label(row, "Title", font, HeadingSize, TextAnchor.UpperLeft, titleColor);
            name.text = title;
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(name.rectTransform, 70f, -8f, 22f);
            var sub = HudFactory.Label(row, "Subtitle", font, BodySize, TextAnchor.UpperLeft, DimText);
            sub.supportRichText = true;
            sub.text = subtitle;
            Stretch(sub.rectTransform, 70f, -36f, 10f);
        }

        /// <summary>Ortasında küçük bir elmas olan ince süs çizgisi.</summary>
        private static void Divider(RectTransform content)
        {
            var row = HudFactory.Rect(content, "Divider", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 12f));
            Fixed(row, 12f);
            var line = HudFactory.Fill(row, "Line", DividerColor);
            line.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            line.rectTransform.offsetMin = new Vector2(0f, -1f);
            line.rectTransform.offsetMax = new Vector2(0f, 1f);
            var gem = HudFactory.Fill(row, "Gem", TitleColor);
            Place(gem.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        /// <summary>Madde satırı: solda küçük renkli kare, yanında (sığmazsa alta kayan) yazı.</summary>
        private void Bullet(RectTransform content, string text, Color color, Color bulletColor)
        {
            var row = Indented(content, text, color, 18f);
            var bullet = HudFactory.Fill(row, "Bullet", bulletColor);
            bullet.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(bullet.rectTransform, new Vector2(0f, 1f), new Vector2(4f, -1f), new Vector2(6f, 6f));
        }

        /// <summary>Tuşlu yetenek satırı: solda tuşun harfi kutu içinde, yanında açıklama.</summary>
        private void KeyLine(RectTransform content, string key, string text)
        {
            var row = Indented(content, text, BodyColor, 26f);
            var box = HudFactory.Rect(row, "Key", new Vector2(0f, 1f), new Vector2(0f, 3f), new Vector2(18f, 16f));
            box.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            HudFactory.Fill(box, "Border", TitleColor);
            HudFactory.Fill(box, "Background", new Color(0.08f, 0.06f, 0.14f, 1f), 1f);
            var letter = HudFactory.Label(box, "Letter", font, BodySize, TextAnchor.MiddleCenter, TitleColor);
            letter.text = key;
            UiFactory.Stretch(letter.rectTransform);
            letter.rectTransform.offsetMin = new Vector2(1f, 0f);
        }

        /// <summary>Soldan indent kadar içeride, sarılan yazılı satır (madde ve tuş satırlarının ortak gövdesi).</summary>
        private RectTransform Indented(RectTransform content, string text, Color color, float indent)
        {
            var row = HudFactory.Rect(content, "Line", new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            var layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(Mathf.RoundToInt(indent), 0, 0, 0);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            Body(row, text, color);
            return row;
        }

        private void Paragraph(RectTransform content, string text, Color color) => Body(content, text, color);

        private Text Body(RectTransform parent, string text, Color color)
        {
            var label = HudFactory.Label(parent, "Text", font, BodySize, TextAnchor.UpperLeft, color);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.4f;
            label.text = text;
            return label;
        }

        /// <summary>Kademe noktaları: alınanlar renkli, kalanlar koyu.</summary>
        private static void Pips(RectTransform content, int level, int max, float width, float height)
        {
            var row = HudFactory.Rect(content, "Pips", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, height));
            Fixed(row, height);
            for (var i = 0; i < max; i++)
            {
                var pip = HudFactory.Fill(row, "Pip" + i, i < level ? TitleColor : PipEmpty);
                Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(70f + i * (width + 4f), 0f), new Vector2(width, height));
            }
        }

        private static void Fixed(RectTransform rect, float height)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }

        /// <summary>Üst kenara yaslı, left'ten sağa uzanan şerit (y üstten, yükseklik height).</summary>
        private static void Stretch(RectTransform rect, float left, float y, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.offsetMin = new Vector2(left, y - height);
            rect.offsetMax = new Vector2(0f, y);
        }

        /// <summary>İçeriği boşaltır (eskiler hemen gizlenir, düzene girmez).</summary>
        private static void Clear(RectTransform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        private static void Rebuild(DetailView view)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(view.Content);
            view.Scroll.verticalNormalizedPosition = 1f;
        }

        private static IEnumerable<string> Lines(string text)
        {
            foreach (var line in text.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.Length > 0)
                    yield return Capitalize(trimmed);
            }
        }

        private static string Capitalize(string text) => Loc.Capitalize(text);

        private static string Colored(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
