using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ShardsOfTheRealm.Core;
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
    /// Envanter: solda insan silueti ve üstünde yuvalar (kask, zırh, kılıç, kalkan, eldiven, ayakkabı, kolye, iki yüzük;
    /// kask, kolye ve yüzüğün henüz eşyası yok), sağda çanta (EquipmentBag) ve parşömenler. Parçalar sürükle-bırakla ya da
    /// çift tıkla takılır, çıkarılır, yer değiştirir; pencerenin dışına bırakılan yere atılır. Fare üstüne gelince kutunun
    /// yanında ayrıntı kutusu açılır (başlık, tier, Özellikler / Yetenekler / Takım Bonusu); dokunmatikte dokununca açılır. Harita: bölümün keşfedilen kısmı
    /// (MapExploration), oyuncu ve bulunduysa çıkış. Yetenekler: solda kategoriye göre yükseltmeler (simge, ad, kademe
    /// noktaları); seçilenin şu anki ve sonraki kademesi sağda. Ayarlar: ses ayarları (AudioPrefs). Esc ya da sağ
    /// üstteki kırmızı çarpı kapatır. Oyun başka sebeple durmuşsa ya da oyuncu ölmüşse açılmaz.
    /// </summary>
    public partial class GameMenu : MonoBehaviour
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
        /// <summary>Şerit alt HUD ile aynı ölçekte çizilir (HudBuilder.PanelScale).</summary>
        public const float BarScale = 0.6f;
        private static readonly string[] TabLabels =
        {
            Loc.Key("gamemenu.tab.inventory"), Loc.Key("gamemenu.tab.map"), Loc.Key("gamemenu.tab.skills"),
            Loc.Key("gamemenu.tab.settings"),
        };
        private const float LandscapeWindowWidth = 560f;
        private const float LandscapeWindowHeight = 320f;
        /// <summary>
        /// Dik telefonda pencere (SHA-176): dik HUD tuvaline (400 genişlik) sığar, ekranın çoğunu doldurur. Envanterde
        /// ekipman üstte, çanta altta; kutular dokunmaya uygun büyüklükte.
        /// </summary>
        public const float PortraitWindowWidth = 384f;
        public const float PortraitWindowHeight = 660f;
        private static float WindowWidth => PlatformInfo.IsPortrait ? PortraitWindowWidth : LandscapeWindowWidth;
        private static float WindowHeight => PlatformInfo.IsPortrait ? PortraitWindowHeight : LandscapeWindowHeight;

        /// <summary>Pencerenin içi bu kat çözünürlükte kurulur (aşağıdaki ölçüler bu birimde): yazılar yarı boyda.</summary>
        public const float Fine = 2f;
        private const float LandscapeTabWidth = 184f;
        /// <summary>Dikte sekmeler soldan dizilir, sağda kapatma tuşuna yer kalır.</summary>
        private static float TabWidth => PlatformInfo.IsPortrait
            ? (WindowWidth * Fine - 2f * ContentInset - TabHeight - TabLabels.Length * TabGap) / TabLabels.Length
            : LandscapeTabWidth;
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
        /// <summary>Envanterin iki sütunu: ekipman ve çanta (kalan genişlik).</summary>
        private const float EquipWidth = 500f;
        private const float ColumnGap = 12f;
        /// <summary>Yuvarlak yuvaların çapı: ana yuvalar ve en alttaki küçük takı yuvaları (kolye, yüzük).</summary>
        public const float DollSlotSize = 64f;
        public const float AccessorySlotSize = 40f;
        /// <summary>Siluet 96x128 px, pikseli 3 birim (720p'de ekranın 3 pikseli); üst kenarı panelin bu kadar altında.</summary>
        private const float SilhouettePixel = 3f;
        private const float SilhouetteTop = -20f;
        /// <summary>Karakter bilgisi şeridinin üstü (panelin üstünden): takıların altında.</summary>
        private const float StatsTop = -414f;
        // 72 birim = 54 çizim pikseli: hücre çerçevesi keskin kalır.
        private const float CellSize = 72f;
        /// <summary>Dikte ekipman panelinin yüksekliği (Fine birimi): siluet, yuvalar ve karakter bilgisi şeridi.</summary>
        private const float PortraitEquipHeight = 760f;
        /// <summary>Dikte siluet ve yuvalar bu kat büyük (parmakla dokunulur).</summary>
        public const float PortraitDollScale = 1.6f;
        private static float CellSizeFor(bool portrait) => portrait ? MobileCellSize : CellSize;
        private static int BagColumnsFor(bool portrait) => portrait ? ML.bagColumns : EquipmentBag.Columns;

        /// <summary>
        /// Dikte envanter sayfası: parmakla dikey kaydırılan görünüm (yaylanarak durur); içerik verilen yükseklikte, sayfa
        /// genişliğinde. Sütunlar içine kurulur.
        /// </summary>
        /// <summary>
        /// Çanta ızgarasının kaydırılan görünümü (SHA-250): topLeft'ten başlayan width x viewHeight pencere, içinde
        /// contentHeight boyunda içerik. Kutular içeriğe (sol üstten) kurulur; dikey sürükleme kutudan da kaydırır.
        /// </summary>
        private static RectTransform BagScroll(RectTransform parent, Vector2 topLeft, float width, float viewHeight, float contentHeight)
        {
            var viewport = HudFactory.Rect(parent, "BagScroll", new Vector2(0f, 1f), topLeft, new Vector2(width, viewHeight));
            viewport.pivot = new Vector2(0f, 1f);
            viewport.anchoredPosition = topLeft;
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = HudFactory.Fill(viewport, "Catcher", Color.clear);
            catcher.raycastTarget = true;
            var content = HudFactory.Rect(viewport, "Content", new Vector2(0f, 1f), Vector2.zero, new Vector2(width, contentHeight));
            content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        private static RectTransform ScrollPage(RectTransform page, float height)
        {
            var viewport = HudFactory.Rect(page, "ScrollView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = HudFactory.Fill(viewport, "Catcher", Color.clear);
            catcher.raycastTarget = true;
            var content = HudFactory.Rect(viewport, "Content", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0f, height);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            return content;
        }
        /// <summary>Çanta hücreleri arasında ince boşluk: her hücre kendi kenarlı kutusu.</summary>
        private const float CellGap = 6f;
        /// <summary>"En iyisini giy" düğmesinin genişliği (bilgisayar menüsü).</summary>
        private const float EquipBestWidth = 120f;
        /// <summary>Ayrıntı kutusu: genişliği, kutuya ve pencere kenarına uzaklığı, başındaki simgenin boyu, belirme süresi.</summary>
        public const float TipWidth = 340f;
        private const float TipGap = 10f;
        private const float TipMargin = 20f;
        private const float TipIconBox = 56f;
        /// <summary>Ayrıntı kutusunda başlığın genişliği: kutu, simge ve iç boşluklar çıkınca.</summary>
        private const float TipTitleWidth = TipWidth - TipIconBox - 38f;
        private const float TipFadeSeconds = 0.08f;
        /// <summary>Simge kutunun bu kadarı; çapraz duran kılıç köşegene sığdığı için daha büyük.</summary>
        private const float IconScale = 0.72f;
        private const float TiltedIconScale = 0.9f;
        /// <summary>İki tıklama bu kadar saniye içinde aynı kutuya olursa çift tıklama sayılır.</summary>
        public const float DoubleClickSeconds = 0.35f;
        /// <summary>Menü açılırken pencerenin belirme süresi.</summary>
        private const float OpenSeconds = 0.14f;
        /// <summary>Yetenek listesinin satırı: ad ve altında kademe kutucukları / alt yazı (12 punto yazıya göre).</summary>
        private const float SkillRowHeight = 46f;
        private const int MaxPips = 10;
        /// <summary>Gövde yazısı (Fine birimi): 8 ekranda yarı boyda kalıyordu, telefonda ve dizüstünde okunmuyordu (SHA-75).</summary>
        private const int BodySize = 12;
        private const int HeadingSize = 20;
        /// <summary>Ayrıntı kutusundaki eşya adı (SHA-254: 20 alt yazıya değiyordu).</summary>
        private const int TipTitleSize = 17;
        /// <summary>Boş yuvanın adı ("Ayakkabı"): yuvarlak yuvaya sığsın diye gövdeden küçük.</summary>
        private const int SlotLabelSize = 10;
        private const int MinSlotLabelSize = 7;
        /// <summary>Boş yuvadaki adın kutusu halkadan bu kadar geniş (iç ölçekte): en uzun ad halkanın çizgisinde kalır.</summary>
        private const float SlotLabelExtra = 4f;
        /// <summary>Sekme ve değer adları sığmazsa bu puntoya dek küçülür.</summary>
        private const int MinLabelSize = 9;
        private const float TabLabelPadding = 8f;
        /// <summary>BodySize yazının tek satırlık kutu boyu (Pixelify Sans satırı puntonun ~1.9 katı).</summary>
        private const float OneLine = 24f;
        /// <summary>Karakter başlığı değerlerin adlarından bu kadar yukarıda (üst üste binmesin).</summary>
        private const float CharacterTitleLift = 10f;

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
        /// <summary>Altını saklayan Ölüm Meleği (soluk lila; SHA-62).</summary>
        public static readonly Color AngelColor = new Color(0.86f, 0.74f, 1f, 1f);

        private static readonly Color CloseRed = new Color(0.95f, 0.26f, 0.2f);
        private static readonly Color LockedLabel = new Color(0.34f, 0.31f, 0.44f, 1f);
        private static readonly Color SlotLabel = new Color(0.52f, 0.49f, 0.64f, 1f);
        /// <summary>Siluet: kristal ışığında soluk mor bir gölge gibi.</summary>
        private static readonly Color SilhouetteTint = new Color(0.72f, 0.62f, 1f, 0.42f);

        /// <summary>Yuva adlarının tr.txt anahtarları (EquipmentSlot sırasıyla).</summary>
        private static readonly string[] SlotNames =
        {
            Loc.Key("slot.weapon"), Loc.Key("slot.shield"), Loc.Key("slot.armor"), Loc.Key("slot.boots"), Loc.Key("slot.gloves"),
        };
        /// <summary>Yuvanın adı: büyücüde silah yuvası Asa, kalkan yuvası Odak (SHA-38).</summary>
        public static string SlotName(EquipmentSlot slot, bool mage) =>
            mage && slot == EquipmentSlot.Weapon ? Loc.Get("slot.staff") :
            mage && slot == EquipmentSlot.Shield ? Loc.Get("slot.focus") : Loc.Get(SlotNames[(int)slot]);

        private static bool PlayerIsMage => Core.PlayerClasses.IsMage(SpawnDirector.PlayerClass());

        private static readonly EquipmentSlot[] Slots =
        {
            EquipmentSlot.Weapon, EquipmentSlot.Shield, EquipmentSlot.Armor, EquipmentSlot.Boots, EquipmentSlot.Gloves,
        };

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
            Gloves,
            Boots,
        }

        private static readonly string[] DollNames =
        {
            Loc.Key("slot.head"), Loc.Key("slot.necklace"), Loc.Key("slot.armor"), Loc.Key("slot.weapon"), Loc.Key("slot.shield"),
            Loc.Key("slot.ring"), Loc.Key("slot.ring"), Loc.Key("slot.gloves"), Loc.Key("slot.boots"),
        };
        /// <summary>
        /// Yuvaların yeri (x: ortadan birim, y: siluetin piksel satırı; DollSlot sırasıyla): kask başta, zırh göğüste, kılıç
        /// ve kalkan ellerde, altlarında eldiven ve ayakkabı; kolye ve yüzükler en altta küçük bir üçlü.
        /// </summary>
        private static readonly Vector2[] DollSpots =
        {
            new Vector2(0f, 14f), new Vector2(0f, 122f), new Vector2(0f, 42f), new Vector2(-72f, 70f),
            new Vector2(72f, 70f), new Vector2(-50f, 122f), new Vector2(50f, 122f), new Vector2(-72f, 98f),
            new Vector2(72f, 98f),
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
        /// <summary>Çanta hücrelerinin ve parşömenlerin kimlikleri buradan başlar (karakterin yuvaları 0-8).</summary>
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

        /// <summary>Sekmenin simgesi (sekme çubuğundaki; yoksa null).</summary>
        public Sprite TabIcon(Tab tab) => (int)tab < barIcons.Length ? barIcons[(int)tab] : null;
        [Tooltip("Envanterde ve ayrıntı kartında eşya simgesinin ahşap çerçevesi (boşsa düz kutu).")]
        [SerializeField] private Sprite itemFrame;
        [Tooltip("Ekipman yuvalarının arkasındaki insan silueti (PixelLab).")]
        [SerializeField] private Sprite silhouette;
        [Tooltip("Parça pencerenin dışına bırakılınca yere atılan eşya (EquipmentPickup).")]
        [SerializeField] private GameObject pickupPrefab;
        [SerializeField] private Vector2 barOffset = new Vector2(-8f, 8f);

        /// <summary>Yetenekler sekmesinin kartı: kaydırılabilir görünüm ve içine satır satır eklenen içerik.</summary>
        private class DetailView
        {
            public RectTransform Content;
            public ScrollRect Scroll;
        }

        private GameObject panel;
        /// <summary>Pencerenin başlığı: dikte açık sekmenin adı (sekmelerde yalnız simge var).</summary>
        private Text windowTitle;
        private readonly List<Button> barButtons = new List<Button>();
        private Text barTip;
        private readonly List<Button> tabButtons = new List<Button>();
        private readonly List<Image> tabEdges = new List<Image>();
        private readonly List<GameObject> pages = new List<GameObject>();
        private RectTransform window;
        private RectTransform inner;
        private readonly InventorySlot[] dollSlots = new InventorySlot[9];
        private readonly InventorySlot[] bagSlots = new InventorySlot[EquipmentBag.Size];
        private readonly string[] slotDetails = new string[5];
        private readonly List<ScrollDefinition> shownScrolls = new List<ScrollDefinition>();
        private Text bagCount;
        private RectTransform scrollRow;
        private Text scrollEmpty;
        private RectTransform tip;
        private RectTransform tipBody;
        private CanvasGroup tipGroup;
        private int tipId = -1;
        private string tipTitle = string.Empty;
        private float tipShownAt = -1f;
        private readonly Text[] statValues = new Text[3];
        private readonly List<InventorySlot> scrollViews = new List<InventorySlot>();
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
        // Büyük harita (SHA-62): gezilen alana sığar; tekerlekle yakınlaşır (oyuncuya), sürükleyince kayar.
        public const float MapMinZoom = 1f;
        public const float MapMaxZoom = 6f;
        public const float MapZoomStep = 1.25f;
        /// <summary>Gezilen alanın çevresinde bırakılan boşluk (hücre).</summary>
        public const int MapMargin = 3;
        /// <summary>Az yer gezilmişken bir hücre en fazla bu kadar büyür (pencere birimi).</summary>
        public const float MapMaxCell = 24f;
        private RectInt mapExplored;
        private float mapZoom = MapMinZoom;
        private Vector2 mapPan;
        private Vector2? mapDragFrom;
        public float MapZoom => mapZoom;
        private Texture2D mapTexture;
        private Image playerMarker;
        private Image exitMarker;
        private Image angelMarker;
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
        /// <summary>Menü kanadındaki sekme simgesi (yoksa null); telefondaki açılır menü de kullanır.</summary>
        public Sprite BarIcon(int index) => index >= 0 && index < barIcons.Length ? barIcons[index] : null;
        public Texture2D MapTexture => mapTexture;
        public string InventoryText(int slot) => slotDetails[slot] ?? string.Empty;
        /// <summary>Ayrıntı kutusu açık mı, başlığı (kapalıysa boş), boyu ve kutuya göre yeri.</summary>
        public bool IsTipShown => tip != null && tip.gameObject.activeSelf;
        public string TipTitle => IsTipShown ? tipTitle : string.Empty;
        public Vector2 TipSize => tip != null ? tip.sizeDelta : Vector2.zero;
        /// <summary>Ayrıntı kutusunun sığması gereken yükseklik (pencerenin içi).</summary>
        public static float TipMaxHeight => WindowHeight * Fine - 2f * TipMargin;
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
            WatchMaterials();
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
            ShowTip(-1);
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
            ShowTip(-1);
            for (var i = 0; i < pages.Count; i++)
            {
                pages[i].SetActive(i == (int)tab);
                if (mobileShell)
                    continue;
                var label = tabButtons[i].GetComponentInChildren<Text>();
                if (label != null)
                    label.color = i == (int)tab ? ActiveTab : MenuWidgets.ButtonText;
                var background = tabButtons[i].targetGraphic;
                if (background != null)
                    background.color = i == (int)tab ? InventoryStyle.ButtonFill : InventoryStyle.PanelFill;
                tabEdges[i].color = i == (int)tab ? InventoryStyle.Gold : InventoryStyle.PanelEdge;
            }
            if (mobileShell)
                SyncMobileTabs(tab);
            else if (PlatformInfo.IsPortrait && windowTitle != null)
                LocalizedText.Set(windowTitle, TabLabels[(int)tab]);
            switch (tab)
            {
                case Tab.Inventory:
                    RefreshInventory();
                    break;
                case Tab.Map:
                    // Her açılışta gezilen alana sığmış hâlde başlar.
                    mapZoom = MapMinZoom;
                    mapPan = Vector2.zero;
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

        /// <summary>"En iyisini giy" (SHA-251): her yuvaya çantadaki en güçlü parça takılır.</summary>
        private void EquipBest()
        {
            var bag = Bag;
            var changed = bag != null ? bag.EquipBest() : 0;
            SfxPlayer.Play(changed > 0 ? SfxId.ItemPickup : SfxId.UiClick);
            RefreshInventory();
        }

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
                slotDetails[i] = item != null ? EquipmentPanel.Describe(item, equipment.TierOf(Slots[i]), equipment.LevelOf(Slots[i])) : Loc.Format("gamemenu.slot_empty", SlotName(Slots[i], PlayerIsMage));
            }
            for (var i = 0; i < bagSlots.Length; i++)
            {
                var entry = bag != null ? bag[i] : default;
                ShowItem(bagSlots[i], entry.item, entry.tier);
            }
            bagCount.text = Loc.Number(bag != null ? bag.Count : 0);
            RefreshScrolls();
            RefreshMaterials();
            RefreshStats();
            RefreshTip();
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
                case DollSlot.Boots: return EquipmentSlot.Boots;
                case DollSlot.Gloves: return EquipmentSlot.Gloves;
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
                case EquipmentSlot.Boots: return DollSlot.Boots;
                case EquipmentSlot.Gloves: return DollSlot.Gloves;
                default: return DollSlot.Weapon;
            }
        }

        public static int BagId(int cell) => BagIdStart + cell;

        private static bool IsDoll(int id) => id >= 0 && id < DollNames.Length;

        private static bool IsBag(int id) => id >= BagIdStart && id < BagIdStart + EquipmentBag.Size;

        private static bool IsScroll(int id) => id >= ScrollIdStart && id < MaterialIdStart;

        /// <summary>Simgesi parlayan parça: efsane (tier'siz) ya da en üst tier (turuncu).</summary>
        public static bool IsShiny(EquipmentDefinition item, EquipmentTier tier) =>
            item != null && (!item.hasTiers || tier == EquipmentTier.Orange);

        private static void ShowItem(InventorySlot view, EquipmentDefinition item, EquipmentTier tier)
        {
            view.Icon.sprite = item != null ? EquipmentPickup.IconOf(item) : null;
            view.Icon.enabled = view.Icon.sprite != null;
            view.Icon.color = Color.white;
            FitIcon(view.Icon, item, view.Rect.sizeDelta.x);
            tier = item != null ? item.TierFor(tier) : tier;
            Color? rarity = item != null ? InventoryStyle.RarityOf(item.hasTiers, EquipmentTiers.ColorOf(tier)) : (Color?)null;
            // En üst tier (turuncu) ve efsane (tier'siz) parçaların simgesinde ara sıra parıltı süzülür (SHA-194).
            UIShine.Set(view.Icon, view.Icon.enabled && IsShiny(item, tier));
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
            if (view.Chunky)
                ColorChunky(view, item, tier);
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

        /// <summary>Parşömen simgeleri: her tür bir kez, birden fazlaysa köşede "x2" (üstüne gelince ayrıntısı).</summary>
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
            if (mobileShell)
            {
                RefreshMobileScrolls();
                return;
            }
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
        /// (çıkarır ya da aynı yuvanın parçasıyla yer değiştirir), çantada yer değiştirme. Olduysa true.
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
            }
            RefreshInventory();
            if (moved)
                SlotView(to)?.Pulse();
            else
                SlotView(from)?.Deny();
            return moved;
        }

        /// <summary>
        /// Çift tıklama: çantadaki parçayı karakterdeki yuvasına takar (eskisi o hücreye geçer);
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
            if (!entry.IsEmpty && entry.item.IsStarter)
            {
                // Tahta takım envanterde kalmak zorunda.
                SlotView(from)?.Deny();
                RefreshInventory();
                return false;
            }
            if (entry.IsEmpty || !SpawnPickup(entry))
                return false;
            if (equipped.HasValue)
                EquipmentBag.Unequip(equipment, equipped.Value);
            else
                bag.Take(from - BagIdStart);
            SfxPlayer.Play(SfxId.UiClick);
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
            // Bölüm değişince temizlensin diye düşmanların düşürdükleriyle aynı listeye (SHA-9: yoksa yeni haritada kalıyordu).
            var director = run != null ? run.SpawnDirector : null;
            var instance = Instantiate(pickupPrefab, position, Quaternion.identity, director != null ? director.transform : null);
            if (director != null)
                director.Adopt(instance);
            if (!instance.TryGetComponent(out EquipmentPickup pickup))
            {
                DestroyImmediate(instance);
                return false;
            }
            pickup.SetItem(entry.item, entry.tier, entry.level);
            // Hemen geri alınmasın: yerinde küçük bir zıplama.
            pickup.Toss().Begin(position, position, EquipmentPickup.SwapHopSeconds, EquipmentPickup.SwapHopHeight);
            pickup.RefuseUntilPlayerLeaves();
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
            if (IsMaterial(id))
                return MaterialView(id);
            var index = id - ScrollIdStart;
            return IsScroll(id) && index < scrollViews.Count ? scrollViews[index] : null;
        }

        /// <summary>Fare kutuya gelince ayrıntısı yanında açılır.</summary>
        internal void OnSlotEnter(InventorySlot view)
        {
            // Telefonda üstüne gelme yok: dokunuş kartı açar (OnSlotClick).
            if (mobileShell)
                return;
            view.Hovered = true;
            ShowTip(view.Id);
        }

        /// <summary>Fare ayrılınca kapanır; dokunmatikte parmak kalkınca da okunabilsin diye başka kutuya dokunana kadar durur.</summary>
        internal void OnSlotExit(InventorySlot view)
        {
            view.Hovered = false;
            if (tipId == view.Id && !PlatformInfo.IsMobile)
                ShowTip(-1);
        }

        /// <summary>Aynı kutuya DoubleClickSeconds içinde ikinci tıklama QuickMove.</summary>
        internal void OnSlotClick(InventorySlot view)
        {
            if (mobileShell)
            {
                MobileSlotTap(view);
                return;
            }
            var now = Time.unscaledTime;
            if (view.Id == lastClickId && now - lastClickTime <= DoubleClickSeconds)
            {
                lastClickId = -1;
                QuickMove(view.Id);
                return;
            }
            lastClickId = view.Id;
            lastClickTime = now;
        }

        /// <summary>Kolun A'sı / Enter: çift tıklama gibi takar ya da çıkarır; ayrıntı yenilenir.</summary>
        internal void OnSlotSubmit(InventorySlot view)
        {
            lastClickId = -1;
            QuickMove(view.Id);
            if (view.Hovered)
                ShowTip(view.Id);
        }

        /// <summary>Sağ tık: parçayı yere bırakır (SHA-53; sürükleyip dışarı bırakmanın kısa yolu, Tahta takım kalır).</summary>
        internal void OnSlotRightClick(InventorySlot view)
        {
            lastClickId = -1;
            if (DropToGround(view.Id))
                ShowTip(-1);
        }

        internal void OnSlotBeginDrag(InventorySlot view, PointerEventData eventData)
        {
            if (!CanDrag(view.Id))
            {
                eventData.pointerDrag = null;
                return;
            }
            if (mobileShell)
                ShowTip(-1);
            dragSource = view;
            dropped = false;
            RefreshTip();
            var item = ItemAt(view.Id);
            dragGhost.sprite = view.Icon.sprite;
            // Telefonda hayalet iri (parmağın üstünde, OnSlotDrag).
            FitIcon(dragGhost, item, mobileShell ? view.Rect.sizeDelta.x * 1.3f : CellSize);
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
                dragGhost.rectTransform.anchoredPosition = local + (mobileShell ? new Vector2(0f, ML.dragLift) : Vector2.zero);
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

        // ---- Ayrıntı kutusu ----

        /// <summary>Kutunun ayrıntısını yanında açar (-1 ya da boş çanta hücresi: kapatır).</summary>
        public void ShowTip(int id)
        {
            if (mobileShell && id >= 0 && !SheetShows(id))
                id = -1;
            if (mobileShell && id >= 0 && !IsSheetOpen)
                sheetOpenedAt = Application.isPlaying ? Time.unscaledTime : -1f;
            if (id != tipId)
                tipShownAt = Application.isPlaying ? Time.unscaledTime : -1f;
            tipId = id;
            RefreshTip();
        }

        /// <summary>Kutunun şu anki içeriğiyle yeniden kurar (eşya taşınınca da); sürüklerken kapalı.</summary>
        private void RefreshTip()
        {
            if (tip == null)
                return;
            Clear(tipBody);
            tip.gameObject.SetActive(true);
            if (dragSource != null || !FillTip(tipId))
            {
                tip.gameObject.SetActive(false);
                if (mobileShell)
                    HighlightSelected();
                return;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(tipBody);
            if (mobileShell)
            {
                LayoutMobileSheet();
                tipGroup.alpha = tipShownAt >= 0f ? 0f : 1f;
                return;
            }
            var size = new Vector2(TipWidth, Mathf.Ceil(tipBody.rect.height));
            tip.sizeDelta = size;
            var corners = new Vector3[4];
            SlotView(tipId).Rect.GetWorldCorners(corners);
            var min = inner.InverseTransformPoint(corners[0]);
            var max = inner.InverseTransformPoint(corners[2]);
            tip.localPosition = TipPosition(Rect.MinMaxRect(min.x, min.y, max.x, max.y), inner.rect, size);
            tipGroup.alpha = tipShownAt >= 0f ? 0f : 1f;
            tip.SetAsLastSibling();
            dragGhost.transform.SetAsLastSibling();
        }

        /// <summary>
        /// Kutunun sol üst köşesi: kutunun sağında (sığmazsa solunda), üstü kutunun hizasında; pencerenin içinde kalır.
        /// </summary>
        public static Vector2 TipPosition(Rect slot, Rect area, Vector2 size)
        {
            var x = slot.xMax + TipGap;
            if (x + size.x > area.xMax - TipMargin)
                x = slot.xMin - TipGap - size.x;
            if (x < area.xMin + TipMargin)
            {
                // İki yana da sığmıyor (dar, dik pencere): kutunun altında (yer yoksa üstünde), yatayda pencerenin içinde.
                x = Mathf.Clamp(slot.center.x - size.x / 2f, area.xMin + TipMargin, area.xMax - TipMargin - size.x);
                var below = slot.yMin - TipGap;
                var top = below - size.y >= area.yMin + TipMargin ? below : slot.yMax + TipGap + size.y;
                return new Vector2(x, Mathf.Min(top, area.yMax - TipMargin));
            }
            var y = Mathf.Min(slot.yMax, area.yMax - TipMargin);
            y = Mathf.Max(y, area.yMin + TipMargin + size.y);
            return new Vector2(x, y);
        }

        /// <summary>Başlığın alt satırı: yuva adı, varsa yanında "Efsane" (tierli eşyada tier yazılmaz; renginden anlaşılır).</summary>
        private static string TipSubtitle(string slotName, string tierLabel) =>
            string.IsNullOrEmpty(tierLabel) ? slotName : slotName + "  " + tierLabel;

        /// <summary>Kutunun içeriğini yazar: simge, ad (tier renginde), türü ve tier'i, özellikleri. Gösterecek bir şey yoksa false.</summary>
        private bool FillTip(int id)
        {
            var item = ItemAt(id);
            if (item != null)
            {
                var worn = IsDoll(id);
                var slot = item.slot;
                var entry = worn ? new EquipmentBag.Entry(item, equipment.TierOf(slot), equipment.LevelOf(slot)) : Bag[id - BagIdStart];
                var tier = item.TierFor(entry.tier);
                var rarity = InventoryStyle.RarityOf(item.hasTiers, EquipmentTiers.ColorOf(tier));
                TipHeader(EquipmentPickup.IconOf(item), item, rarity, item.Name, EquipmentTiers.ColorOf(item, tier),
                    TipSubtitle(Colored(SlotName(slot, item.classId == Core.PlayerClasses.Mage), DimText), EquipmentPanel.TierLabel(item)));
                DescribeItem(tipBody, item, tier, worn, entry.level);
                if (!worn)
                {
                    // Karşılaştırma için o yuvada takılı olan.
                    var current = ItemIn(slot);
                    if (current != null)
                    {
                        var currentTier = current.TierFor(equipment.TierOf(slot));
                        Paragraph(tipBody, Colored(Loc.Get("gamemenu.worn") + " ", DimText) +
                                           Colored(current.Name, EquipmentTiers.ColorOf(currentTier)), DimText);
                    }
                }
                else if (!EquipmentBag.CanUnequip(slot))
                    Paragraph(tipBody, Colored(Loc.Get("gamemenu.weapon_locked"), DimText), DimText);
                return true;
            }
            if (IsScroll(id) && id - ScrollIdStart < shownScrolls.Count)
            {
                var scroll = shownScrolls[id - ScrollIdStart];
                var count = run != null ? run.Inventory.CountOf(scroll.id) : 1;
                TipHeader(scroll.icon, null, null, scroll.Name, TitleColor,
                    Colored(Loc.Get("gamemenu.scroll"), DimText) + (count > 1 ? Colored("  x" + count, TitleColor) : string.Empty));
                if (!string.IsNullOrEmpty(scroll.Description))
                {
                    Section(tipBody, Loc.Get("gamemenu.section.effect"), SectionColor);
                    Paragraph(tipBody, scroll.Description, BodyColor);
                }
                return true;
            }
            if (FillMaterialTip(id))
                return true;
            if (IsDoll(id))
            {
                // Boş yuva: adı ve ne takılacağı.
                var name = Loc.Get(DollNames[id]);
                tipTitle = name;
                Paragraph(tipBody, Colored(name, SectionColor), SectionColor);
                return true;
            }
            return false;
        }

        /// <summary>Kutunun başı: yuvanın diliyle küçük simge kutusu (soluk tier rengi), yanında ad ve alt yazı.</summary>
        private void TipHeader(Sprite icon, EquipmentDefinition item, Color? rarity, string title, Color titleColor, string subtitle)
        {
            tipTitle = title;
            var row = HudFactory.Rect(tipBody, "Header", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, TipIconBox));
            Fixed(row, TipIconBox + 6f);
            var box = HudFactory.Rect(row, "IconBox", new Vector2(0f, 1f), Vector2.zero, Vector2.one * TipIconBox);
            box.pivot = new Vector2(0f, 1f);
            InventoryStyle.SlotBackground(box, false, TipIconBox);
            var tint = InventoryStyle.SlotRarity(box, false, TipIconBox, Color.clear);
            tint.enabled = rarity.HasValue;
            if (rarity.HasValue)
                tint.color = new Color(rarity.Value.r, rarity.Value.g, rarity.Value.b, InventoryStyle.RarityAlpha);
            InventoryStyle.SlotFrame(box, false, TipIconBox).color = InventoryStyle.EdgeFor(rarity);
            var image = HudFactory.Icon(box, "Icon", icon, Vector2.one * TipIconBox * IconScale);
            image.enabled = icon != null;
            if (item != null)
                FitIcon(image, item, TipIconBox);
            var name = HudFactory.Label(row, "Title", font, TipTitleSize, TextAnchor.UpperLeft, titleColor);
            name.text = title;
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Uzun ad ("Rünbilimci Nişanı") alt satıra kayıp alt yazının üstüne biniyordu: sığana dek punto küçülür.
            while (name.fontSize > BodySize && name.preferredWidth > TipTitleWidth)
                name.fontSize -= 4;
            Stretch(name.rectTransform, TipIconBox + 10f, -4f, 22f);
            var sub = HudFactory.Label(row, "Subtitle", font, BodySize, TextAnchor.UpperLeft, DimText);
            sub.supportRichText = true;
            sub.text = subtitle;
            // Başlığın kuyruklu harfleri (ğ, ş) alt yazıya değmesin.
            Stretch(sub.rectTransform, TipIconBox + 10f, -38f, 12f);
        }

        private void DescribeItem(RectTransform content, EquipmentDefinition item, EquipmentTier tier, bool worn,
            int level = ItemLevel.Max)
        {
            var sections = EquipmentPanel.Sections(item, tier, level);
            if (!sections.Type.HasValue && sections.Stats.Count == 0 && sections.Effects.Count == 0 &&
                sections.Abilities.Count == 0 && sections.SetBonus.Count == 0)
            {
                Paragraph(content, Loc.Get("gamemenu.no_extras"), DimText);
                return;
            }
            // SHA-254: hasar tipi simgesiyle tek satır, kısa değerler iki sütunlu tablo, uzun etkiler ayrı bölümde.
            if (sections.Type.HasValue)
                TypeRow(content, sections.Type.Value, EquipmentPanel.TraitBody(sections.TypeTrait));
            if (sections.Stats.Count > 0)
            {
                Section(content, Loc.Get("gamemenu.section.stats"), SectionColor);
                StatTable(content, sections.Stats, EquipmentTiers.ColorOf(item, tier));
            }
            if (sections.Effects.Count > 0)
            {
                Section(content, Loc.Get("gamemenu.section.effects"), SectionColor);
                foreach (var line in sections.Effects)
                    Bullet(content, NamedLine(line), BodyColor, EquipmentTiers.ColorOf(item, tier));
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
                if (angelMarker != null)
                    angelMarker.enabled = false;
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
            PlaceAngelMarker(bounds);
            PlaceRelicMarkers(bounds);
        }

        /// <summary>
        /// Henüz konuşulmamış Ölüm Meleği görüldüyse (keşfedilmiş hücrede) haritada lila bir nokta: altını sonra bırakmaya
        /// dönen oyuncu yerini hatırlasın (SHA-62). Konuşunca kaybolur.
        /// </summary>
        private void PlaceAngelMarker(BoundsInt bounds)
        {
            Vector2Int? cell = null;
            foreach (var angel in FindObjectsByType<DeathAngel>(FindObjectsInactive.Exclude))
            {
                if (angel.HasTalked)
                    continue;
                var at = exploration.CellOf(angel.transform.position);
                if (exploration.IsExplored(at))
                {
                    cell = at;
                    break;
                }
            }
            if (angelMarker == null)
            {
                if (cell == null)
                    return;
                angelMarker = HudFactory.Fill(mapImage.rectTransform, "Angel", AngelColor);
                Place(angelMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f));
                angelMarker.transform.SetSiblingIndex(0);
            }
            PlaceMarker(angelMarker, cell, bounds);
        }

        private readonly List<Image> relicMarkers = new List<Image>();

        /// <summary>
        /// Alınmamış Kayıp Yadigârlar haritada altın baklava (harita zaten açık olduğu için hepsi görünür); hazine haritası
        /// tamamlandıysa saklı sandık da.
        /// </summary>
        private void PlaceRelicMarkers(BoundsInt bounds)
        {
            var targets = RelicTargets();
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

        /// <summary>Altın baklava işaretlerinin yerleri: yadigârlar, işaretli saklı sandık, Gizli Bilgi'yle gizli duvarlar.</summary>
        private static List<Vector3> RelicTargets()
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
            return targets;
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
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            for (var y = 0; y < bounds.size.y; y++)
            for (var x = 0; x < bounds.size.x; x++)
            {
                var type = exploration.VisibleTypeOf(new Vector2Int(bounds.xMin + x, bounds.yMin + y));
                if (type == MapExploration.MapCell.Floor || type == MapExploration.MapCell.Wall || type == MapExploration.MapCell.Pit)
                {
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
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
            mapExplored = maxX < minX ? new RectInt(0, 0, bounds.size.x, bounds.size.y)
                : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>
        /// Haritayı gezilen alana (çevresinde MapMargin hücre) en-boy oranını koruyarak sığdırır; yakınlaştırınca oyuncuyu
        /// ortalar, sürükleme kaydırır. Pencerenin dışında kalan kısım kesilir (RectMask2D).
        /// </summary>
        private void FitMap(BoundsInt bounds)
        {
            var area = ((RectTransform)mapImage.transform.parent).rect.size;
            if (area.x <= 0f || area.y <= 0f)
                area = new Vector2(WindowWidth * Fine - 2f * ContentInset, WindowHeight * Fine - ContentTop - ContentBottom);
            var view = mapExplored.width > 0 ? mapExplored : new RectInt(0, 0, bounds.size.x, bounds.size.y);
            var w = Mathf.Min(bounds.size.x, view.width + 2 * MapMargin);
            var h = Mathf.Min(bounds.size.y, view.height + 2 * MapMargin);
            var fit = Mathf.Min(MapMaxCell, Mathf.Min(area.x / w, area.y / h));
            var scale = fit * mapZoom;
            mapImage.rectTransform.sizeDelta = new Vector2(bounds.size.x, bounds.size.y) * scale;
            // Odak (hücre, dokunun sol altından): yakınken oyuncu, değilse gezilen alanın ortası; üstüne kaydırma.
            var focus = view.center;
            if (mapZoom > MapMinZoom + 0.01f && exploration.Player != null)
            {
                var cell = exploration.CellOf(exploration.Player.position);
                focus = new Vector2(cell.x - bounds.xMin + 0.5f, cell.y - bounds.yMin + 0.5f);
            }
            focus += mapPan;
            mapImage.rectTransform.anchoredPosition = -(focus - new Vector2(bounds.size.x, bounds.size.y) * 0.5f) * scale;
            mapScale = scale;
        }

        private float mapScale = 1f;

        /// <summary>Haritada tekerlek (yakınlaştır / uzaklaştır) ve sürükleme (kaydır); harita sekmesi açıkken her kare.</summary>
        /// <summary>Kolla harita: sağ çubuk kaydırır (sn'de bu kadar pencere birimi), tetikler yakınlaştırır.</summary>
        public const float MapPadPanSpeed = 240f;
        public const float MapPadZoomSpeed = 1.5f;

        private void MapInput()
        {
            var pad = Gamepad.current;
            if (pad != null && mapImage != null && mapScale > 0f)
            {
                var dt = Time.unscaledDeltaTime;
                var stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                    mapPan += stick * MapPadPanSpeed * dt / mapScale;
                var zoom = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(zoom) > 0.1f)
                {
                    mapZoom = Mathf.Clamp(mapZoom * (1f + zoom * MapPadZoomSpeed * dt), MapMinZoom, MapMaxZoom);
                    if (mapZoom <= MapMinZoom + 0.01f)
                        mapPan = Vector2.zero;
                }
            }
            var mouse = Mouse.current;
            if (mouse == null || mapImage == null)
                return;
            var page = (RectTransform)mapImage.transform.parent;
            var screen = mouse.position.ReadValue();
            var camera = page.GetComponentInParent<Canvas>()?.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : page.GetComponentInParent<Canvas>()?.worldCamera;
            var inside = RectTransformUtility.RectangleContainsScreenPoint(page, screen, camera);
            var scroll = mouse.scroll.ReadValue().y;
            if (inside && Mathf.Abs(scroll) > 0.01f)
            {
                mapZoom = Mathf.Clamp(scroll > 0f ? mapZoom * MapZoomStep : mapZoom / MapZoomStep, MapMinZoom, MapMaxZoom);
                if (mapZoom <= MapMinZoom + 0.01f)
                    mapPan = Vector2.zero;
            }
            if (mouse.leftButton.wasPressedThisFrame && inside)
                mapDragFrom = Local(page, screen, camera);
            else if (!mouse.leftButton.isPressed)
                mapDragFrom = null;
            if (mapDragFrom.HasValue && mapScale > 0f)
            {
                var now = Local(page, screen, camera);
                mapPan -= (now - mapDragFrom.Value) / mapScale;
                mapDragFrom = now;
            }
        }

        private static Vector2 Local(RectTransform rect, Vector2 screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, camera, out var local);
            return local;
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
            if (mobileShell)
            {
                RefreshMobileSkills();
                return;
            }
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
            // Büyücüde listenin başında hep Büyü Kitabı (türetme tablosu, SHA-42).
            var spellbook = PlayerIsMage;
            skillsEmpty.enabled = !hasSkills && !spellbook;
            skillList.Scroll.gameObject.SetActive(hasSkills || spellbook);
            skillDetail.Scroll.gameObject.SetActive(hasSkills || spellbook);
            spellbookBackground = null;
            if (spellbook)
            {
                Section(skillList.Content, Loc.Get("spellbook.section"), SectionColor);
                SpellbookRow(skillList.Content);
            }
            if (!hasSkills)
            {
                skillsSummary = spellbook ? Loc.Get("spellbook.title") : skillsEmpty.text;
                if (spellbook)
                {
                    Rebuild(skillList);
                    ShowSpellbook();
                }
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
            if (mobileShell)
                HighlightMobileSkills(selectedSkill, false);
            for (var i = 0; i < skillBackgrounds.Count; i++)
                Highlight(skillBackgrounds[i], i == selectedSkill);
            if (spellbookBackground != null)
                Highlight(spellbookBackground, false);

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
            if (mobileShell)
                StyleMobileDetail(content);
            Rebuild(skillDetail);
        }

        private Image spellbookBackground;

        /// <summary>Büyü Kitabı satırı: tıklanınca sağda türetme tablosu.</summary>
        private void SpellbookRow(RectTransform list)
        {
            var row = HudFactory.Rect(list, "Spellbook", new Vector2(0f, 1f), Vector2.zero, new Vector2(ListWidth, SkillRowHeight));
            Fixed(row, SkillRowHeight);
            spellbookBackground = Card(row, ShowSpellbook);
            var box = HudFactory.Rect(row, "IconBox", new Vector2(0f, 0.5f), new Vector2(4f, 0f), Vector2.one * 30f);
            HudFactory.Fill(box, "Background", new Color(0f, 0f, 0f, 0.5f), 2f);
            var icon = MageCasting.ElementIcon(MagicElement.Steam);
            HudFactory.Icon(box, "Icon", icon, Vector2.one * 24f).enabled = icon != null;
            var name = HudFactory.Label(row, "Name", font, BodySize, TextAnchor.UpperLeft, BodyColor);
            name.text = Loc.Get("spellbook.title");
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(42f, -8f), new Vector2(200f, 12f));
            var hint = HudFactory.Label(row, "Hint", font, BodySize, TextAnchor.UpperLeft, DimText);
            hint.text = Loc.Get("spellbook.row_hint");
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(42f, -26f), new Vector2(240f, 12f));
        }

        private static string ElementName(MagicElement element) => Loc.Get("element." + element.ToString().ToLowerInvariant());

        private static string ElementColored(MagicElement element) =>
            Colored(ElementName(element), MageCasting.ElementColor(element));

        /// <summary>Türetme tablosu: temel elementler, ikili birleşmeler, Simya'nın üçlüleri ve tepkime kuralı.</summary>
        public void ShowSpellbook()
        {
            for (var i = 0; i < skillBackgrounds.Count; i++)
                Highlight(skillBackgrounds[i], false);
            if (spellbookBackground != null)
                Highlight(spellbookBackground, true);
            if (mobileShell)
                HighlightMobileSkills(-1, true);
            var content = skillDetail.Content;
            Clear(content);
            Header(content, MageCasting.ElementIcon(MagicElement.Steam), Loc.Get("spellbook.title"), TitleColor,
                Colored(Loc.Get("spellbook.subtitle"), DimText));
            Divider(content);
            Section(content, Loc.Get("spellbook.base"), SectionColor);
            for (var i = 0; i < 4; i++)
            {
                var element = (MagicElement)i;
                Bullet(content, ElementColored(element) + ": " + Loc.Get("element." + element.ToString().ToLowerInvariant() + ".effect"),
                    BodyColor, MageCasting.ElementColor(element));
            }
            Section(content, Loc.Get("spellbook.pairs"), SectionColor);
            foreach (var (a, b, result) in ElementRecipes.PairRecipes)
                Bullet(content, ElementColored(a) + " + " + ElementColored(b) + " = " + ElementColored(result) + ": " +
                    Loc.Get("element." + result.ToString().ToLowerInvariant() + ".effect"), BodyColor, MageCasting.ElementColor(result));
            var alchemy = upgrades != null && upgrades.Stats != null && upgrades.Stats.Get(PlayerStat.TripleDerive) > 0f;
            Section(content, Loc.Get(alchemy ? "spellbook.triples" : "spellbook.triples_locked"), alchemy ? SectionColor : DimText);
            foreach (var (a, b, result) in ElementRecipes.TripleRecipes)
                Bullet(content, ElementColored(a) + " + " + ElementColored(b) + " = " + ElementColored(result) + ": " +
                    Loc.Get("element." + result.ToString().ToLowerInvariant() + ".effect"), alchemy ? BodyColor : DimText,
                    MageCasting.ElementColor(result));
            Section(content, Loc.Get("spellbook.reactions"), SectionColor);
            Paragraph(content, Loc.Get("spellbook.reactions_text"), BodyColor);
            if (mobileShell)
                StyleMobileDetail(content);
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
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(42f, -8f), new Vector2(200f, 12f));

            var level = upgrades.LevelOf(upgrade);
            var max = upgrade.MaxLevel;
            var levelText = HudFactory.Label(row, "Level", font, BodySize, TextAnchor.UpperRight,
                level >= max ? TitleColor : DimText);
            levelText.text = $"{level}/{max}";
            Place(levelText.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -8f), new Vector2(60f, 12f));

            if (max <= MaxPips)
            {
                var pips = HudFactory.Rect(row, "Pips", new Vector2(0f, 1f), new Vector2(42f, -28f), new Vector2(200f, 6f));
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
            // Telefonda efekt ve düşman sesi kaydırıcısı yok (SHA-255).
            void Show(Slider slider, float value)
            {
                if (slider == null)
                    return;
                slider.SetValueWithoutNotify(value);
                MenuWidgets.ShowPercent(slider);
            }
            Show(masterSlider, AudioPrefs.Master);
            Show(effectsSlider, AudioPrefs.Effects);
            Show(enemiesSlider, AudioPrefs.Enemies);
            Show(musicSlider, AudioPrefs.Music);
            RefreshDisplaySettings();
        }

        // ---- Kurulum ----

        private void Awake()
        {
            WatchMaterials();
            EnsureBuilt();
            LocalizedText.HideRetired(this);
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

        private void OnDestroy()
        {
            OpenMenus.Remove(this);
            UnwatchMaterials();
        }

        private void Update()
        {
            WatchMobileLayout();
            if (mobileShell && IsOpen && CurrentTab == Tab.Inventory)
                FitMobileInventory();
            if (mobileShell && IsOpen && CurrentTab == Tab.Map)
                MobileMapInput();
            if (mobileShell && IsOpen && CurrentTab == Tab.Skills)
                FitMobileSkills();
            // Tuşlar penceresi açıkken (ya da Esc ile bu karede kapandıysa) kısayollar ve Esc / B ona ait.
            if (KeyBindingsWindow.BlocksBack || BestiaryScreen.BlocksBack)
            {
                Animate();
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                var pressed = PressedTab(keyboard);
                if (pressed.HasValue)
                    Toggle(pressed.Value);
            }
            GamepadInput();
            if (IsOpen && CurrentTab == Tab.Map)
            {
                MapInput();
                RefreshMap();
            }
            Animate();
        }

        /// <summary>
        /// Kol ve Esc: Select envanteri açar / menüyü kapatır; açıkken LB/RB sekme değiştirir, B ya da Esc kapatır.
        /// </summary>
        private void GamepadInput()
        {
            if (UiInput.GameMenuPressed)
            {
                if (IsOpen)
                    Close();
                else
                    Open(Tab.Inventory);
                return;
            }
            if (!IsOpen)
                return;
            if (UiInput.BackPressed)
            {
                Close();
                return;
            }
            var pad = Gamepad.current;
            if (pad == null)
                return;
            var step = pad.rightShoulder.wasPressedThisFrame ? 1 : pad.leftShoulder.wasPressedThisFrame ? -1 : 0;
            if (step != 0)
            {
                var count = System.Enum.GetValues(typeof(Tab)).Length;
                ShowTab((Tab)(((int)CurrentTab + step + count) % count));
            }
        }

        /// <summary>Açılış ve ayrıntı kutusunun belirmesi (oyun durmuşken de: Time.unscaledTime).</summary>
        private void Animate()
        {
            if (mobileShell)
                AnimateMobileSheet();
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
            if (tipShownAt >= 0f && tipGroup != null)
            {
                var t = Mathf.Clamp01((now - tipShownAt) / TipFadeSeconds);
                tipGroup.alpha = t;
                if (t >= 1f)
                    tipShownAt = -1f;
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

        /// <summary>Sekmelerin kısayol eylemleri (tuşları ayarlardan değişir: KeyBindings).</summary>
        public static readonly string[] TabActions = { "inventory", "map", "skills", null };

        private static Tab? PressedTab(Keyboard keyboard)
        {
            for (var i = 0; i < TabActions.Length; i++)
            {
                if (TabActions[i] != null && Gameplay.Player.KeyBindings.WasPressed(TabActions[i]))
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
            BuildMinimap(root);

            var dim = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dim);
            panel = dim.gameObject;
            panelGroup = panel.AddComponent<CanvasGroup>();
            HudFactory.Fill(dim, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;
            tabButtons.Clear();
            tabEdges.Clear();
            pages.Clear();
            mobileShell = false;
            if (PlatformInfo.IsPortrait)
            {
                // Telefonda tam ekran mobil menü (SHA-195).
                BuildMobileShell(dim);
                BuildInventoryOverlay();
                panel.SetActive(false);
                return;
            }

            window = HudFactory.Rect(dim, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
            InventoryStyle.Window(window);
            var plaque = InventoryStyle.TitlePlaque(window, new Vector2(TitlePlaqueWidth, TitlePlaqueHeight));
            var title = HudFactory.Label(plaque, "Title", font, 8, TextAnchor.MiddleCenter, TitleColor);
            LocalizedText.Set(title, "gamemenu.title");
            windowTitle = title;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 1f);

            // Pencerenin içi iki kat çözünürlükte: aynı yer, yarı boyda yazı.
            inner = HudFactory.Rect(window, "Fine", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(WindowWidth, WindowHeight) * Fine);
            inner.localScale = Vector3.one / Fine;

            BuildCloseButton();
            if (!PlatformInfo.IsPortrait)
                BuildBestiaryButton();

            var tabsWidth = TabLabels.Length * TabWidth + (TabLabels.Length - 1) * TabGap;
            var tabsLeft = PlatformInfo.IsPortrait ? -WindowWidth * Fine / 2f + ContentInset : -tabsWidth / 2f;
            for (var i = 0; i < TabLabels.Length; i++)
            {
                var tab = (Tab)i;
                var button = MenuWidgets.FramedButton(inner, "Tab" + tab, Loc.Get(TabLabels[i]), font, BodySize, null, null, Fine,
                    new Vector2(0.5f, 1f), new Vector2(tabsLeft + TabWidth / 2f + i * (TabWidth + TabGap), TabY),
                    new Vector2(TabWidth, TabHeight));
                // Sekme: kabartmalı yüz (seçiliyken kırmızı-kahve, kenarı altın).
                Reface(button);
                tabEdges.Add(button.transform.Find("Edge").GetComponent<Image>());
                var label = button.GetComponentInChildren<Text>();
                LocalizedText.Set(label, TabLabels[i]);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.rectTransform.offsetMax = new Vector2(-TabLabelPadding, 0f);
                if (PlatformInfo.IsPortrait && i < barIcons.Length && barIcons[i] != null)
                {
                    // Dikte sekme dar: yalnız simge, ortada; açık sekmenin adı başlık plakasında.
                    var icon = HudFactory.Icon(button.transform, "Icon", barIcons[i], Vector2.one * 28f);
                    Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 28f);
                    label.enabled = false;
                }
                else if (i < barIcons.Length && barIcons[i] != null)
                {
                    // Sekmede şeritteki simgesi ve yanında adı.
                    var icon = HudFactory.Icon(button.transform, "Icon", barIcons[i], Vector2.one * 24f);
                    Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), Vector2.one * 24f);
                    label.alignment = TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new Vector2(50f, 6f);
                }
                // Uzun sekme adı (Yetenekler) kenara taşmasın: sığmazsa küçülür.
                UiFactory.ShrinkToFit(label, MinLabelSize);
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

        /// <summary>Kapatma tuşunun solunda kitap: Canavar Ansiklopedisi'ni açar (SHA-212).</summary>
        private void BuildBestiaryButton()
        {
            var rect = HudFactory.Rect(inner, "Bestiary", new Vector2(1f, 1f),
                new Vector2(-ContentInset - TabHeight - TabGap, TabY), Vector2.one * TabHeight);
            var background = InventoryStyle.ButtonFace(rect, new Color(0.16f, 0.1f, 0.2f, 1f), new Color(0.55f, 0.42f, 0.26f, 1f));
            var icon = HudFactory.Icon(rect, "Icon", Resources.Load<Sprite>(MainMenuScreen.HomeArt + "home_tab_bestiary"),
                Vector2.one * (TabHeight - 4f));
            icon.raycastTarget = false;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.8f, 1.6f, 1.3f, 1f);
            colors.pressedColor = new Color(0.7f, 0.6f, 0.6f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => BestiaryScreen.Open());
        }

        /// <summary>Sol üst köşedeki tek menü düğmesinin yeri (canvas birimi, düğmenin sol üstü).</summary>
        public static readonly Vector2 MenuButtonOffset = new Vector2(8f, -8f);
        /// <summary>Düğmeyle sağındaki güç simgeleri / lanet yazısı arası.</summary>
        private const float MenuButtonGap = 6f;

        /// <summary>
        /// Sol üstte tek düğme (SHA-93): menüyü envanterde açar; harita, yetenek ağacı ve ayarlar pencerenin üstündeki
        /// sekmelerden. Alt HUD'la aynı dilde yuvarlak yuva ve çanta simgesi; üstüne gelince adı yanında yazar. Güç simgeleri
        /// ve lanet yazısı düğmenin sağına kayar. (Telefonda MobileControls gizler; orada sol üstteki menü tuşu var.)
        /// </summary>
        private void BuildBar(RectTransform root)
        {
            var bar = HudFactory.Rect(root, "MenuBar", new Vector2(0f, 1f), MenuButtonOffset, Vector2.one * BarSlotSize);
            bar.pivot = new Vector2(0f, 1f);
            bar.localScale = Vector3.one * BarScale;

            var slot = HudFactory.Rect(bar, "Button" + Tab.Inventory, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * BarSlotSize);
            slot.pivot = new Vector2(0.5f, 0.5f);
            var background = HudFactory.Fill(slot, "Background", barSocket != null ? Color.white : CardColor);
            background.sprite = barSocket;
            background.raycastTarget = true;
            var index = (int)Tab.Inventory;
            var icon = HudFactory.Icon(slot, "Icon", index < barIcons.Length ? barIcons[index] : null, Vector2.one * BarIconSize);
            icon.preserveAspect = true;
            if (icon.sprite == null)
            {
                var fallback = HudFactory.Label(slot, "Label", font, 8, TextAnchor.MiddleCenter, MenuWidgets.ButtonText);
                fallback.text = Loc.Get(TabLabels[index]).Substring(0, 1);
                UiFactory.Stretch(fallback.rectTransform);
            }
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.6f, 1.4f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.9f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => Toggle(Tab.Inventory));
            var hover = slot.gameObject.AddComponent<HoverRelay>();
            hover.Entered = () => ShowBarTip(index);
            hover.Exited = () => ShowBarTip(-1);
            barButtons.Add(button);

            barTip = HudFactory.Label(bar, "Tip", font, 8, TextAnchor.MiddleLeft, MenuWidgets.ButtonText);
            barTip.horizontalOverflow = HorizontalWrapMode.Overflow;
            PixelTextEffect.Apply(barTip).OutlineColor = new Color(0.05f, 0.03f, 0.02f);
            Place(barTip.rectTransform, new Vector2(1f, 0.5f), new Vector2(4f, 0f), new Vector2(120f, 12f));
            barTip.rectTransform.pivot = new Vector2(0f, 0.5f);
            barTip.transform.localScale = Vector3.one / BarScale;
            barTip.text = string.Empty;

            // Telefonda envantere duraklatma tuşundan ulaşılır: bu düğme hiç görünmez (menü yeniden kurulunca da).
            if (PlatformInfo.IsMobile)
                bar.gameObject.SetActive(false);
            else
                MakeRoomForMenuButton();
        }

        /// <summary>Sol üstteki güç simgeleri ve lanet yazısı menü düğmesinin sağından başlar.</summary>
        private void MakeRoomForMenuButton()
        {
            var canvas = transform.parent;
            if (canvas == null)
                return;
            var left = MenuButtonOffset.x + BarSlotSize * BarScale + MenuButtonGap;
            foreach (Transform child in canvas)
            {
                if (child.name != "UpgradeIcons" && child.name != "CurseLabel")
                    continue;
                var rect = (RectTransform)child;
                rect.anchoredPosition = new Vector2(left, rect.anchoredPosition.y);
            }
        }

        /// <summary>Küçük haritanın kenarı ve sol üst köşedeki yeri (canvas birimi): güç simgeleri ve lanet yazısının altı.</summary>
        /// <summary>Çerçevesiz, arka plansız: yalnız görülen yerler ekranın üstünde kendi başına durur (SHA-61).</summary>
        public const float MinimapSize = 64f;
        /// <summary>Küçük harita kendi tuvalinde, kök arayüzün altında: güç seçimi gibi ekranların üstüne çıkmasın.</summary>
        public const int MinimapSortingOrder = -1;
        public static readonly Vector2 MinimapOffset = new Vector2(8f, -52f);

        /// <summary>
        /// Sol üste küçük harita (SHA-61; yalnız bilgisayarda). Büyük haritanın işaretlerini (MapMarkers) kullanır.
        /// </summary>
        private void BuildMinimap(RectTransform root)
        {
            if (PlatformInfo.IsMobile)
                return;
            var area = HudFactory.Rect(root, "Minimap", new Vector2(0f, 1f), MinimapOffset, Vector2.one * MinimapSize);
            area.pivot = new Vector2(0f, 1f);
            var layer = area.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = MinimapSortingOrder;
            var view = new GameObject("View", typeof(RectTransform), typeof(RawImage));
            view.transform.SetParent(area, false);
            var raw = view.GetComponent<RawImage>();
            raw.raycastTarget = false;
            UiFactory.Stretch(raw.rectTransform);
            area.gameObject.AddComponent<Minimap>().Bind(() => exploration, raw, MapMarkers);
        }

        /// <summary>
        /// Haritadaki işaretler (konum, renk, yalnız keşfedilince mi): çıkış, konuşulmamış Ölüm Meleği, alınmamış
        /// yadigârlar, işaretli saklı sandık ve Gizli Bilgi'yle gizli duvarlar.
        /// </summary>
        private List<(Vector3 position, Color color, bool needsExplored)> MapMarkers()
        {
            var list = new List<(Vector3 position, Color color, bool needsExplored)>();
            if (exit != null && exit.gameObject.activeInHierarchy)
                list.Add((exit.transform.position, ExitColor, true));
            foreach (var angel in FindObjectsByType<DeathAngel>(FindObjectsInactive.Exclude))
            {
                if (!angel.HasTalked)
                    list.Add((angel.transform.position, AngelColor, true));
            }
            foreach (var target in RelicTargets())
                list.Add((target, RelicColor, false));
            return list;
        }

        /// <summary>Şeridin üstündeki ad yazısı (index &lt; 0 gizler).</summary>
        private void ShowBarTip(int index) => barTip.text = index >= 0 && index < BarTips.Length ? Loc.Get(BarTips[index]) : string.Empty;

        /// <summary>
        /// Envanter: iki düz panel. Solda ekipman (siluetin üstünde yuvalar) ve altında karakter bilgisi şeridi; sağda
        /// çanta, parşömenler ve kısa kullanım notu. Ayrıntılar kutunun yanında açılır (ShowTip).
        /// </summary>
        private void BuildInventory(RectTransform page)
        {
            var pageHeight = WindowHeight * Fine - ContentTop - ContentBottom;
            var pageWidth = WindowWidth * Fine - 2f * ContentInset;
            var portrait = PlatformInfo.IsPortrait;
            var cellSize = CellSizeFor(portrait);
            var bagColumns = BagColumnsFor(portrait);
            var allRows = (EquipmentBag.Size + bagColumns - 1) / bagColumns;
            var bagRows = Mathf.Min(allRows, EquipmentBag.VisibleRows);
            // Dikte (SHA-176) ekipman üstte tam genişlikte, çanta altında; yatayda yan yana. Dikte sayfa ekrana
            // sığdırılmaz: büyük kutular, parmakla aşağı kaydırılır (SHA-176).
            var equipWidth = portrait ? pageWidth : EquipWidth;
            var equipHeight = portrait ? PortraitEquipHeight : pageHeight;
            var bagWidth = portrait ? pageWidth : pageWidth - EquipWidth - ColumnGap;
            var bagHeight = portrait
                ? 40f + bagRows * (cellSize + CellGap) + 6f + 30f + ScrollCell + 24f
                : pageHeight;
            if (portrait)
                page = ScrollPage(page, equipHeight + ColumnGap + bagHeight);

            // Ekipman: yuvarlak yuvalar siluetin üstünde, en altta küçük takı üçlüsü.
            var equip = Column(page, "Equipment", 0f, equipWidth, equipHeight, "gamemenu.section.equipment");
            // Siluet ve yuvalar bir kapta: dikte üst kenarından büyütülür.
            var doll = HudFactory.Rect(equip, "Doll", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(equipWidth, -StatsTop));
            doll.pivot = new Vector2(0.5f, 1f);
            var dollScale = portrait ? PortraitDollScale : 1f;
            doll.localScale = Vector3.one * dollScale;
            var statsTop = StatsTop * dollScale;
            // Arkada soluk insan silueti: yuvalar onun başına, göğsüne ve ellerine oturur; takılar ayakların üstünde.
            var figure = HudFactory.Icon(doll, "Silhouette", silhouette, new Vector2(96f, 128f) * SilhouettePixel);
            figure.enabled = silhouette != null;
            figure.color = SilhouetteTint;
            Place(figure.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, SilhouetteTop), new Vector2(96f, 128f) * SilhouettePixel);
            for (var i = 0; i < DollNames.Length; i++)
            {
                var slot = (DollSlot)i;
                var accessory = IsAccessory(slot);
                dollSlots[i] = CreateSlot(doll, slot.ToString(), i, new Vector2(0.5f, 1f), DollPosition(slot), DollSizeOf(slot),
                    accessory ? null : DollNames[i], true,
                    accessory ? InventoryStyle.Art(slot == DollSlot.Necklace ? "inv_glyph_necklace" : "inv_glyph_ring") : null);
                dollSlots[i].Rect.pivot = new Vector2(0.5f, 0.5f);
            }
            // Karakter bilgisi: yan yana üç değer, üstte adı altta değeri.
            ColumnTitle(equip, "gamemenu.section.character", statsTop + CharacterTitleLift);
            var cellWidth = (equipWidth - 32f) / StatNames.Length;
            for (var i = 0; i < StatNames.Length; i++)
            {
                var x = 16f + i * cellWidth;
                var name = HudFactory.Label(equip, "Stat" + i, font, BodySize, TextAnchor.MiddleCenter, DimText);
                LocalizedText.Set(name, StatNames[i]);
                // Başlığın altına (Karakter yazısı adın üstüne binmesin); uzun ad (Kritik ihtimali) hücreye sığana dek küçülür.
                Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(x + 2f, statsTop - 28f), new Vector2(cellWidth - 4f, OneLine));
                UiFactory.ShrinkToFit(name, MinLabelSize);
                statValues[i] = HudFactory.Label(equip, "Value" + i, font, BodySize, TextAnchor.MiddleCenter, BodyColor);
                Place(statValues[i].rectTransform, new Vector2(0f, 1f), new Vector2(x, statsTop - 50f), new Vector2(cellWidth, 16f));
            }

            // Çanta: başlıkta Çanta / Malzemeler sekmeleri ve doluluk, 6x4 hücre; altında parşömenler ve kullanım notu.
            var bagColumn = portrait
                ? Column(page, "Bag", 0f, bagWidth, bagHeight, null, -(equipHeight + ColumnGap))
                : Column(page, "Bag", EquipWidth + ColumnGap, bagWidth, bagHeight, null);
            BuildBagTabs(bagColumn);
            var bagArea = HudFactory.Rect(bagColumn, "BagView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(bagArea);
            bagView = bagArea.gameObject;
            bagCount = HudFactory.Label(bagColumn, "Count", font, BodySize, TextAnchor.MiddleRight, TitleColor);
            Place(bagCount.rectTransform, new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(80f, 16f));
            var best = UiFactory.CreateButton(bagView.transform, "EquipBest", font, BodySize, EquipBestWidth, 18f);
            Place((RectTransform)best.transform, new Vector2(1f, 1f), new Vector2(-104f, -8f), new Vector2(EquipBestWidth, 18f));
            var bestLabel = best.GetComponentInChildren<Text>();
            LocalizedText.Set(bestLabel, "gamemenu.equip_best");
            UiFactory.ShrinkToFit(bestLabel, BodySize / 2);
            best.onClick.AddListener(EquipBest);
            var gridWidth = bagColumns * (cellSize + CellGap) - CellGap;
            var left = (bagWidth - gridWidth) / 2f;
            var bagGrid = BagScroll(bagArea, new Vector2(left, -40f), gridWidth, bagRows * (cellSize + CellGap) - CellGap,
                allRows * (cellSize + CellGap) - CellGap);
            for (var i = 0; i < EquipmentBag.Size; i++)
            {
                var column = i % bagColumns;
                var row = i / bagColumns;
                bagSlots[i] = CreateSlot(bagGrid, "Cell" + i, BagId(i), new Vector2(0f, 1f),
                    new Vector2(column * (cellSize + CellGap), -row * (cellSize + CellGap)), cellSize, null);
            }

            var scrollsTop = -40f - bagRows * (cellSize + CellGap) - 6f;
            ColumnTitle(bagArea, "gamemenu.section.scrolls", scrollsTop);
            scrollRow = HudFactory.Rect(bagArea, "Scrolls", new Vector2(0f, 1f), new Vector2(left, scrollsTop - 30f),
                new Vector2(gridWidth, ScrollCell));
            scrollEmpty = HudFactory.Label(bagArea, "NoScrolls", font, BodySize, TextAnchor.UpperLeft, DimText);
            LocalizedText.Set(scrollEmpty, "gamemenu.no_scrolls");
            Place(scrollEmpty.rectTransform, new Vector2(0f, 1f), new Vector2(left, scrollsTop - 32f), new Vector2(gridWidth, 10f));


            BuildMaterialsView(bagColumn, bagWidth);
            ShowBagPage(false);
        }

        /// <summary>Envanterin bir sütunu: düz panel ve (titleKey varsa) sol üstte başlığı (top: sayfanın üstünden, dikte çanta).</summary>
        private RectTransform Column(RectTransform page, string name, float left, float width, float height, string titleKey,
            float top = 0f)
        {
            var rect = HudFactory.Rect(page, name, new Vector2(0f, 1f), new Vector2(left, top), new Vector2(width, height));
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

        /// <summary>
        /// Envanter kutusu: ince kenar (dolu kutuda soluk tier rengine çalar; üstüne gelince açılır),
        /// koyu zemin, alttan yükselen soluk tier rengi, simge ve takınca yanan katman; label (tr.txt anahtarı) varsa
        /// boş yuvanın ortasında adı.
        /// </summary>
        private InventorySlot CreateSlot(RectTransform parent, string name, int id, Vector2 anchor, Vector2 position, float size,
            string label, bool round = false, Sprite glyph = null)
        {
            if (mobileShell)
                return CreateChunkySlot(parent, name, id, anchor, position, size, label, round, glyph);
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
                view.Label = HudFactory.Label(rect, "Label", font, SlotLabelSize, TextAnchor.MiddleCenter, SlotLabel);
                LocalizedText.Set(view.Label, label);
                // Tek satır, halkanın içinde: uzun ad (Ayakkabı) halkadan taşmaz, sığana dek küçülür.
                Place(view.Label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(size + SlotLabelExtra, SlotLabelSize * 2f + 2f));
                UiFactory.ShrinkToFit(view.Label, MinSlotLabelSize);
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

        /// <summary>Ayrıntı kutusu ve sürüklenen parçanın hayaleti (her şeyin üstünde; fareyi kapmazlar).</summary>
        private void BuildInventoryOverlay()
        {
            if (mobileShell)
            {
                // Telefonda ayrıntı kutusu yerine alttan kayan eşya kartı (SHA-195).
                BuildMobileSheet();
                return;
            }
            tip = HudFactory.Rect(inner, "ItemTip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TipWidth, 0f));
            tip.pivot = new Vector2(0f, 1f);
            InventoryStyle.Panel(tip);
            tipGroup = tip.gameObject.AddComponent<CanvasGroup>();
            tipGroup.interactable = tipGroup.blocksRaycasts = false;
            tipBody = HudFactory.Rect(tip, "Body", new Vector2(0f, 1f), Vector2.zero, new Vector2(TipWidth, 0f));
            tipBody.pivot = new Vector2(0f, 1f);
            var layout = tipBody.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 14);
            layout.spacing = 4f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            tipBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tip.gameObject.SetActive(false);

            dragGhost = HudFactory.Icon(inner, "DragGhost", null, Vector2.one * CellSize * IconScale);
            dragGhost.rectTransform.anchorMin = dragGhost.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dragGhost.enabled = false;
        }

        private void BuildMap(RectTransform page)
        {
            InventoryStyle.Panel(page);
            // Yakınlaşınca pencerenin dışına taşan harita kesilir.
            page.gameObject.AddComponent<RectMask2D>();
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
            if (PlatformInfo.IsPortrait)
            {
                // Dikte (SHA-176) liste üstte, ayrıntı kartı altında; ikisi de tam genişlik.
                Split((RectTransform)page.Find("List"), 0.5f, 1f, ListGap / 2f, 0f);
                Split((RectTransform)page.Find("Details"), 0f, 0.5f, 0f, -ListGap / 2f);
            }
            skillsEmpty = HudFactory.Label(page, "Empty", font, BodySize, TextAnchor.MiddleCenter, DimText);
            LocalizedText.Set(skillsEmpty, "gamemenu.no_skills");
            UiFactory.Stretch(skillsEmpty.rectTransform);
        }

        private static void Split(RectTransform rect, float bottom, float top, float bottomInset, float topInset)
        {
            rect.anchorMin = new Vector2(0f, bottom);
            rect.anchorMax = new Vector2(1f, top);
            rect.offsetMin = new Vector2(0f, bottomInset);
            rect.offsetMax = new Vector2(0f, topInset);
        }

        /// <summary>Ayarlar iki sütun: solda ses, sağda görüntü (HUD ölçeği, küçük harita, bilgisayarda ekran; SHA-73).</summary>
        private const float SettingsColumnX = 256f;
        /// <summary>Dikte (SHA-176) ses ve görüntü bölümleri ortada alt alta; yatayda yan yana iki sütun.</summary>
        private static float SoundX => PlatformInfo.IsPortrait ? 0f : -SettingsColumnX;
        private static float DisplayX => PlatformInfo.IsPortrait ? 0f : SettingsColumnX;
        private static float DisplayDrop => PlatformInfo.IsPortrait ? -300f : 0f;

        private Slider hudScaleSlider;
        private Button minimapButton;
        private Button screenModeButton;
        private Button resolutionButton;

        private void BuildSettings(RectTransform page)
        {
            Heading(page, "SoundTitle", "settings.section.sound", SoundX);
            masterSlider = VolumeRow(page, "Master", "settings.master", -56f);
            effectsSlider = VolumeRow(page, "Effects", "settings.effects", -120f);
            enemiesSlider = VolumeRow(page, "Enemies", "settings.enemies", -184f);
            musicSlider = VolumeRow(page, "Music", "settings.music", -248f);
            foreach (var slider in new[] { masterSlider, effectsSlider, enemiesSlider, musicSlider })
                Column(slider.transform.parent, SoundX);
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
            Listen(musicSlider, v => AudioPrefs.Music = v);

            Heading(page, "DisplayTitle", "settings.section.display", DisplayX, DisplayDrop);
            hudScaleSlider = VolumeRow(page, "HudScale", "settings.hud_scale", -56f);
            Column(hudScaleSlider.transform.parent, DisplayX, DisplayDrop);
            hudScaleSlider.onValueChanged.AddListener(v =>
            {
                DisplaySettings.HudScale = Mathf.Lerp(DisplaySettings.HudScaleMin, DisplaySettings.HudScaleMax, v);
                ShowHudScale();
            });
            var y = -128f;
            if (!PlatformInfo.IsMobile)
            {
                minimapButton = MenuWidgets.ButtonRow(page, "Minimap", "settings.minimap", font, y, Fine, null);
                Column(minimapButton.transform.parent, DisplayX, DisplayDrop);
                minimapButton.onClick.AddListener(() =>
                {
                    DisplaySettings.ShowMinimap = !DisplaySettings.ShowMinimap;
                    RefreshDisplaySettings();
                });
                y -= 52f;
                screenModeButton = MenuWidgets.ButtonRow(page, "ScreenMode", "settings.screen_mode", font, y, Fine, null);
                Column(screenModeButton.transform.parent, DisplayX, DisplayDrop);
                screenModeButton.onClick.AddListener(() =>
                {
                    DisplaySettings.ToggleFullscreen();
                    RefreshDisplaySettings();
                });
                y -= 52f;
                resolutionButton = MenuWidgets.ButtonRow(page, "Resolution", "settings.resolution", font, y, Fine, null);
                Column(resolutionButton.transform.parent, DisplayX, DisplayDrop);
                resolutionButton.onClick.AddListener(() =>
                {
                    DisplaySettings.NextResolution();
                    RefreshDisplaySettings();
                });
                y -= 52f;
                var keysButton = MenuWidgets.ButtonRow(page, "Keys", "settings.keys", font, y, Fine, null);
                Column(keysButton.transform.parent, DisplayX, DisplayDrop);
                LocalizedText.Set(keysButton, "settings.keys.open");
                keysButton.onClick.AddListener(() => KeyBindingsWindow.Open());
            }
            RefreshDisplaySettings();
        }

        private void Heading(RectTransform page, string name, string key, float x, float drop = 0f)
        {
            var title = HudFactory.Label(page, name, font, HeadingSize, TextAnchor.MiddleLeft, SectionColor);
            LocalizedText.Set(title, key);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -18f + drop), new Vector2(340f, 24f));
        }

        private static void Column(Transform row, float x, float drop = 0f)
        {
            var rect = (RectTransform)row;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y + drop);
        }

        /// <summary>Görüntü ayarlarının değerlerini yazar (sekme açılınca ve değişince).</summary>
        public void RefreshDisplaySettings()
        {
            if (hudScaleSlider != null)
            {
                hudScaleSlider.SetValueWithoutNotify(Mathf.InverseLerp(DisplaySettings.HudScaleMin, DisplaySettings.HudScaleMax,
                    DisplaySettings.HudScale));
                ShowHudScale();
            }
            SetButtonText(minimapButton, Loc.Get(DisplaySettings.ShowMinimap ? "settings.on" : "settings.off"));
            SetButtonText(screenModeButton, Loc.Get(DisplaySettings.Fullscreen ? "settings.fullscreen" : "settings.windowed"));
            SetButtonText(resolutionButton, DisplaySettings.ResolutionText(DisplaySettings.CurrentResolution));
        }

        /// <summary>HUD ölçeği kaydırıcısının yanında gerçek ölçek ("%100").</summary>
        private void ShowHudScale()
        {
            var percent = hudScaleSlider != null ? hudScaleSlider.transform.parent.Find("Percent") : null;
            if (percent != null && percent.TryGetComponent(out Text text))
                text.text = Loc.PercentText(Mathf.Round(DisplaySettings.HudScale * 100f) / 100f);
        }

        private static void SetButtonText(Button button, string value)
        {
            if (button == null)
                return;
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
                label.text = value;
        }

        private static void Listen(Slider slider, System.Action<float> save)
        {
            if (slider == null)
                return;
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
            $"<color=#{ColorUtility.ToHtmlStringRGB(AngelColor)}>■</color> {Loc.Get("gamemenu.map.angel")}";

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

        /// <summary>
        /// Kısa değerler iki sütunlu tablo: her hücrede solda ad (soluk), sağda değer (tier renginde). Hücreye sığmayan
        /// satır tam genişlik kaplar.
        /// </summary>
        private void StatTable(RectTransform content, List<string> lines, Color valueColor)
        {
            var height = Mathf.Round(BodySize * 1.9f);
            var width = content.rect.width > 0f ? content.rect.width : TipWidth;
            var half = (width - StatCellGap) * 0.5f;
            // Biri bile yarım hücreye sığmıyorsa hepsi tek sütun (karışık dizilim dağınık duruyordu).
            var single = lines.Count == 1;
            foreach (var line in lines)
                if (EquipmentPanel.SplitStat(line, out var n, out var v) && StatWidth(n, v) > half - StatCellPad * 2f)
                    single = true;
            RectTransform row = null;
            var column = 0;
            foreach (var line in lines)
            {
                if (!EquipmentPanel.SplitStat(line, out var name, out var value))
                {
                    Bullet(content, line, BodyColor, valueColor);
                    row = null;
                    continue;
                }
                var wide = single;
                if (row == null || column >= 2 || wide)
                {
                    row = HudFactory.Rect(content, "StatRow", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, height));
                    Fixed(row, height);
                    column = 0;
                }
                var cell = HudFactory.Rect(row, "Stat", new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                cell.anchorMin = new Vector2(wide ? 0f : column * 0.5f, 0f);
                cell.anchorMax = new Vector2(wide ? 1f : column * 0.5f + 0.5f, 1f);
                cell.offsetMin = new Vector2(!wide && column == 1 ? StatCellGap * 0.5f : 0f, 1f);
                cell.offsetMax = new Vector2(!wide && column == 0 ? -StatCellGap * 0.5f : 0f, -1f);
                HudFactory.Fill(cell, "Back", new Color(1f, 1f, 1f, 0.05f));
                var nameLabel = HudFactory.Label(cell, "Name", font, BodySize, TextAnchor.MiddleLeft, DimText);
                nameLabel.text = name;
                UiFactory.Stretch(nameLabel.rectTransform);
                nameLabel.rectTransform.offsetMin = new Vector2(StatCellPad, 0f);
                var valueLabel = HudFactory.Label(cell, "Value", font, BodySize, TextAnchor.MiddleRight, valueColor);
                valueLabel.text = value;
                UiFactory.Stretch(valueLabel.rectTransform);
                valueLabel.rectTransform.offsetMax = new Vector2(-StatCellPad, 0f);
                column = wide ? 2 : column + 1;
            }
        }

        private const float StatCellGap = 6f;
        private const float StatCellPad = 6f;

        private Text statProbe;

        /// <summary>Ad ve değerin yan yana kapladığı genişlik (görünmez ölçü yazısıyla).</summary>
        private float StatWidth(string name, string value)
        {
            if (statProbe == null)
            {
                statProbe = HudFactory.Label(transform, "StatProbe", font, BodySize, TextAnchor.MiddleLeft, BodyColor);
                statProbe.enabled = false;
            }
            statProbe.text = name + "  " + value;
            return statProbe.preferredWidth;
        }

        /// <summary>Kılıcın hasar tipi: simge, tipin adı (altın) ve altında tipin vuruş etkisi.</summary>
        private void TypeRow(RectTransform content, DamageType type, string trait)
        {
            var size = Mathf.Round(BodySize * 1.8f);
            var iconSize = Mathf.Round(BodySize * 2.4f);
            var row = HudFactory.Rect(content, "DamageType", new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, size));
            Fixed(row, size);
            // Simge çizimlerinin kenarında boşluk var: satırdan biraz büyük çizilir.
            var icon = HudFactory.Icon(row, "Icon", DamageTypeIcons.Icon(type), Vector2.one * iconSize);
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(size * 0.5f, 0f), Vector2.one * iconSize);
            var label = HudFactory.Label(row, "Label", font, BodySize, TextAnchor.MiddleLeft, TitleColor);
            label.text = Loc.Format("equipment.damage_type", Loc.Get(DamageTypes.Key(type)));
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(size + 6f, 0f);
            if (!string.IsNullOrEmpty(trait))
                Indented(content, trait, BodyColor, size + 6f);
        }

        /// <summary>"Gölge Örtüsü: ..." gibi adlı etkide ad altın renkte.</summary>
        private static string NamedLine(string line)
        {
            var at = line.IndexOf(": ", System.StringComparison.Ordinal);
            if (at <= 0 || at > 28 || line.IndexOf('<') >= 0)
                return line;
            for (var i = 0; i < at; i++)
                if (char.IsDigit(line[i]))
                    return line;
            return Colored(line.Substring(0, at + 1), TitleColor) + line.Substring(at + 1);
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
            label.lineSpacing = 1.15f;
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
