using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda ekrandaki dokunmatik kontroller (PC'de hiçbir şey kurmaz). Hybrid-casual (SHA-154): yürüme çubuğu (sağ
    /// altta durur, alt bölgenin neresine dokunulursa orada açılır), sol altta küçük Takla tuşu (SHA-159) ve sol üstteki
    /// menü tuşu; can eksikken Taklanın üstünde küçük iksir tuşu (SHA-161). Gerisi kendiliğinden (PlayerInputReader,
    /// TouchCombatAssist): saldırı, blok, büyü, yetenekler ve Kullan.
    /// Can karakterin tepesinde (PlayerOverheadBar), düşük canda ekran kenarı kızarır (LowHealthEdges).
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        /// <summary>Kontrollerin HUD tuvalindeki (640 genişlik) ölçüleri.</summary>
        public const float StickRadius = 40f;
        public const float StickRange = 34f;
        public const float KnobRadius = 17f;
        public const float SmallButtonRadius = 16f;
        /// <summary>Yürüme çubuğu bu oranda küçük çizilir (yatay ekranda). Sol üstteki menü tuşu ölçeksizdir.</summary>
        public const float ControlScale = 0.75f;
        /// <summary>
        /// Yürüme çubuğunun dinlenme yeri (sağ alttan; SHA-160): parmağın en çok dokunduğu yer sağ alt. Çubuk yine alt
        /// bölgenin neresine dokunulursa orada açılır, bırakınca buraya döner.
        /// </summary>
        public static readonly Vector2 StickRest = new Vector2(-84f, 80f);
        /// <summary>Yatay ekranda yürüme bölgesi: ekranın alt bu oranı (genişliğin tamamı; tuş yok).</summary>
        public const float MoveZoneHeight = 0.6f;

        private static readonly Color FillColor = new Color(0.08f, 0.06f, 0.1f, 0.55f);
        private static readonly Color RimColor = new Color(1f, 0.85f, 0.45f, 0.75f);
        private static readonly Color KnobColor = new Color(1f, 0.85f, 0.45f, 0.65f);
        private static readonly Vector2 BottomLeft = Vector2.zero;
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        [SerializeField] private Font font;

        private static Sprite circleSprite;
        private static Sprite ringSprite;
        private readonly List<GameObject> built = new List<GameObject>();
        public bool IsBuilt => built.Count > 0;

        /// <summary>Yürüme çubuğu (testler ve önizleme için).</summary>
        public TouchStick MoveStick { get; private set; }

        public void Configure(Font labelFont) => font = labelFont;

        private void Start() => BuildIfMobile();

        /// <summary>Telefondaysa (ya da editörde mobil önizleme açıksa) kurar; PC'de hiçbir şey yapmaz.</summary>
        public bool BuildIfMobile()
        {
            if (!PlatformInfo.IsMobile)
                return false;
            Build();
            return true;
        }

        /// <summary>Kontrolleri kurar ve oyuncu girişini dokunmatiğe geçirir (telefonda Start; testlerde elle).</summary>
        public void Build()
        {
            if (IsBuilt)
                return;
            var root = (RectTransform)transform;
            MoveStick = BuildMoveStick(root);
            BuildButtons(root);
            MenuButton(root);
            ApplyLayout();
            if (PlatformInfo.IsPortrait)
                ApplyPortraitLayout();
            AttachHealth();

            var reader = FindFirstObjectByType<PlayerInputReader>();
            if (reader != null)
                reader.TouchControls = true;
        }

        /// <summary>
        /// Canı karakterin tepesindeki çubuğa (PlayerOverheadBar) taşır ve düşük can uyarısını (LowHealthEdges) kurar
        /// (SHA-148). İksiri oyuncu tuşla içer (SHA-161).
        /// </summary>
        private void AttachHealth()
        {
            var reader = FindFirstObjectByType<PlayerInputReader>();
            if (reader != null)
                PlayerOverheadBar.Attach(reader.gameObject);
            var canvas = transform.parent as RectTransform;
            if (canvas != null && GetComponent<LowHealthEdges>() == null)
                gameObject.AddComponent<LowHealthEdges>().Bind(canvas);
        }

        // ---- Küçük tuşlar (SHA-159) ----

        /// <summary>Bir tuş: adı, yazısı (simgesi yoksa görünür), bastığı gamepad kontrolü, yatay / dik yeri (sol alttan), yarıçapı, SkillBar kutusu.</summary>
        public readonly struct ButtonSpec
        {
            public readonly string Name;
            public readonly string Label;
            public readonly string ControlPath;
            public readonly Vector2 Position;
            public readonly Vector2 PortraitPosition;
            public readonly float Radius;
            public readonly int Slot;

            public ButtonSpec(string name, string label, string controlPath, Vector2 position, Vector2 portraitPosition,
                float radius, int slot)
            {
                Name = name;
                Label = label;
                ControlPath = controlPath;
                Position = position;
                PortraitPosition = portraitPosition;
                Radius = radius;
                Slot = slot;
            }
        }

        /// <summary>
        /// Takla (büyücüde ışınlanma): sol altta, sağ başparmak çubuktayken sol başparmak basar. Önde diken / çukur varken
        /// otomatik takla da sürer (PlayerInputReader.AutoHazardDodge).
        /// </summary>
        public static readonly ButtonSpec DodgeButton = new ButtonSpec("Dodge", Core.Localization.Loc.Key("mobile.dodge"),
            "<Gamepad>/buttonSouth", new Vector2(44f, 40f), new Vector2(56f, 84f), 20f, SkillBar.Dodge);

        /// <summary>
        /// İksir (SHA-161): oyuncu kendisi içer (otomatik iksir kalktı). Takla tuşunun üstünde, daha küçük; yalnızca iksir
        /// varken ve can eksikken görünür. Kalan sayı ve bekleme SkillBar'ın iksir kutusundan.
        /// </summary>
        public static readonly ButtonSpec PotionButton = new ButtonSpec("Potion", Core.Localization.Loc.Key("mobile.potion"),
            "<Gamepad>/dpad/up", new Vector2(44f, 88f), new Vector2(56f, 148f), 16f, SkillBar.Potion);

        /// <summary>Dik ekranda tuşlar bu kat büyük (uzun ekranda başparmağa daha kolay).</summary>
        public const float PortraitButtonScale = 1.3f;

        private static readonly Color PressedColor = new Color(1f, 0.85f, 0.45f, 0.35f);
        private static readonly Color DimRimColor = new Color(1f, 0.85f, 0.45f, 0.3f);
        private static readonly Color CooldownColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color UnavailableIcon = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>Bir tuşun görüntüsü: SkillBar kutusundan simge, bekleme, süre ve sayı kopyalanır.</summary>
        private sealed class ButtonView
        {
            public ButtonSpec Spec;
            public GameObject Root;
            public Image Fill;
            public Image Rim;
            public Image Icon;
            public Image Cooldown;
            public Text Label;
            public Text Timer;
            public Text Count;
            public TouchButtonBridge Press;
        }

        private readonly List<ButtonView> views = new List<ButtonView>();
        private SkillBar skillBar;

        /// <summary>Kurulu tuş sayısı (testler için).</summary>
        public int ButtonCount => views.Count;

        private void BuildButtons(RectTransform root)
        {
            views.Add(BuildButton(root, DodgeButton));
            views.Add(BuildButton(root, PotionButton));
        }

        private void Update()
        {
            if (views.Count == 0)
                return;
            if (skillBar == null && (skillBar = FindFirstObjectByType<SkillBar>(FindObjectsInactive.Include)) == null)
                return;
            foreach (var view in views)
            {
                var shown = ShouldShow(view);
                if (view.Root.activeSelf != shown)
                    view.Root.SetActive(shown);
                if (shown)
                    Mirror(view);
            }
        }

        private bool ShouldShow(ButtonView view) => view.Spec.Slot == SkillBar.Potion
            ? PotionWanted()
            : skillBar.IsAvailable(view.Spec.Slot) || skillBar.FillOf(view.Spec.Slot) > 0f;

        private PotionBelt belt;
        private Health playerHealth;

        /// <summary>İksir tuşu: iksir var ve can eksik.</summary>
        private bool PotionWanted()
        {
            if (belt == null || playerHealth == null)
            {
                var reader = FindFirstObjectByType<PlayerInputReader>();
                if (reader == null)
                    return false;
                belt = reader.GetComponent<PotionBelt>();
                playerHealth = reader.GetComponent<Health>();
                if (belt == null || playerHealth == null)
                    return false;
            }
            return belt.Count > 0 && !playerHealth.IsDead && playerHealth.Current < playerHealth.Max;
        }

        /// <summary>Tuşa SkillBar kutusunun durumunu yazar: simge, bekleme dolgusu, süre, sayı, basılıyken parlama.</summary>
        private void Mirror(ButtonView view)
        {
            var slot = view.Spec.Slot;
            var icon = skillBar.IconOf(slot);
            if (view.Icon.sprite != icon)
                view.Icon.sprite = icon;
            view.Icon.enabled = icon != null;
            view.Label.enabled = icon == null;
            var available = skillBar.IsAvailable(slot);
            view.Icon.color = available ? Color.white : UnavailableIcon;
            view.Rim.color = available ? RimColor : DimRimColor;
            view.Cooldown.fillAmount = skillBar.FillOf(slot);
            view.Timer.text = skillBar.TimerOf(slot);
            view.Fill.color = view.Press.IsDown || skillBar.IsActive(slot) ? PressedColor : FillColor;
            if (view.Count != null)
                view.Count.text = skillBar.CountOf(slot);
        }

        private ButtonView BuildButton(RectTransform root, ButtonSpec spec)
        {
            var portrait = PlatformInfo.IsPortrait;
            var radius = spec.Radius;
            var rect = HudFactory.Rect(root, spec.Name, BottomLeft, portrait ? spec.PortraitPosition : spec.Position,
                Vector2.one * radius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (portrait)
                rect.localScale = Vector3.one * PortraitButtonScale;
            built.Add(rect.gameObject);
            var view = new ButtonView { Spec = spec, Root = rect.gameObject };
            view.Fill = Circle(rect, "Fill", radius, FillColor);
            view.Fill.raycastTarget = true;

            // Simge 16 px'lik pikseller tam kat büyüsün.
            view.Icon = HudFactory.Icon(rect, "Icon", null, Vector2.one * 16f);
            view.Icon.raycastTarget = false;
            view.Icon.enabled = false;
            Center(view.Icon.rectTransform);

            view.Cooldown = Circle(rect, "Cooldown", radius, CooldownColor);
            view.Cooldown.type = Image.Type.Filled;
            view.Cooldown.fillMethod = Image.FillMethod.Radial360;
            view.Cooldown.fillOrigin = (int)Image.Origin360.Top;
            view.Cooldown.fillClockwise = false;
            view.Cooldown.fillAmount = 0f;
            view.Rim = Circle(rect, "Rim", radius, RimColor, ring: true);

            view.Label = HudFactory.Label(rect, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
            LocalizedText.Set(view.Label, spec.Label);
            UiFactory.Stretch(view.Label.rectTransform);
            view.Timer = HudFactory.Label(rect, "Timer", font, 8, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(view.Timer.rectTransform);
            view.Count = HudFactory.Label(rect, "Count", font, 8, TextAnchor.LowerRight, HudFactory.KeyText);
            UiFactory.Stretch(view.Count.rectTransform);
            foreach (var text in rect.GetComponentsInChildren<Text>(true))
                Shrink(text.rectTransform);

            var go = view.Fill.gameObject;
            go.SetActive(false);
            go.AddComponent<OnScreenButton>().controlPath = spec.ControlPath;
            // Oyuncu basışı aynı karede okusun (sanal gamepad bir kare geç işler).
            view.Press = go.AddComponent<TouchButtonBridge>();
            view.Press.Configure(spec.ControlPath);
            go.SetActive(true);
            return view;
        }

        /// <summary>Dik ekranda yürüme bölgesi: ekranın alt bu oranı (genişliğin tamamı).</summary>
        public const float PortraitMoveZoneHeight = 0.55f;
        /// <summary>Dik ekranda yürüme çubuğunun dinlenme yeri (sağ alttan, tuval birimi).</summary>
        public static readonly Vector2 PortraitStickRest = new Vector2(-84f, 120f);

        /// <summary>
        /// Dik ekran düzeni (SHA-141): yürüme çubuğu ekranın alt yarısında her yerde açılır.
        /// </summary>
        private void ApplyPortraitLayout()
        {
            if (MoveStick != null)
            {
                var zone = (RectTransform)MoveStick.transform;
                zone.anchorMin = Vector2.zero;
                zone.anchorMax = new Vector2(1f, PortraitMoveZoneHeight);
                zone.offsetMin = zone.offsetMax = Vector2.zero;
                var visual = zone.Find("Stick") as RectTransform;
                if (visual != null)
                    visual.anchoredPosition = PortraitStickRest;
                MoveStick.SnapRestToCurrent();
            }
        }

        /// <summary>Yürüme çubuğu: görünmez geniş bölge; dokunulan yerde çubuk açılır, bırakınca dinlenme yerine döner.</summary>
        private TouchStick BuildMoveStick(RectTransform root)
        {
            var zone = HudFactory.Rect(root, "MoveZone", BottomLeft, Vector2.zero, Vector2.zero);
            zone.pivot = Vector2.zero;
            zone.anchorMin = Vector2.zero;
            zone.anchorMax = new Vector2(1f, MoveZoneHeight);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
            built.Add(zone.gameObject);
            var hit = zone.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            var visual = HudFactory.Rect(zone, "Stick", BottomRight, StickRest * ControlScale, Vector2.one * StickRadius * 2f * ControlScale);
            visual.pivot = new Vector2(0.5f, 0.5f);
            Circle(visual, "Base", StickRadius * ControlScale, FillColor);
            Circle(visual, "Rim", StickRadius * ControlScale, RimColor, ring: true);
            var knob = Circle(visual, "Knob", KnobRadius * ControlScale, KnobColor).rectTransform;

            var go = zone.gameObject;
            go.SetActive(false);
            var stick = go.AddComponent<TouchStick>();
            stick.Configure("<Gamepad>/leftStick", visual, knob, StickRange * ControlScale, isFloating: true);
            go.SetActive(true);
            return stick;
        }

        /// <summary>Sol üstteki menü tuşunun altında açılan düğmeler: envanter, harita, yetenek ağacı, ayarlar, duraklat.</summary>
        public const string MenuItemsName = "MenuItems";
        private const float MenuItemGap = 4f;
        private RectTransform menuItems;

        /// <summary>Menü açık mı (sol üstteki tuşa basınca açılır, bir düğmeye basınca ya da tuşa yeniden basınca kapanır)?</summary>
        public bool IsMenuOpen => menuItems != null && menuItems.gameObject.activeSelf;

        public void ToggleMenu() => SetMenuOpen(!IsMenuOpen);

        public void SetMenuOpen(bool open)
        {
            if (menuItems != null)
                menuItems.gameObject.SetActive(open);
        }

        /// <summary>
        /// Sol üstte menü tuşu (üç çizgi). Basınca altında bir sütun açılır: GameMenu'nün sekmeleri (envanter, harita,
        /// yetenek ağacı, ayarlar; simgeleri menü kanadınınki) ve duraklatma. Telefonda sağ üstteki menü kanadının yerini alır.
        /// </summary>
        private void MenuButton(RectTransform root)
        {
            var rect = SmallButton(root, "Menu", PausePosition, out var fill);
            for (var i = -1; i <= 1; i++)
            {
                var line = HudFactory.Fill(rect, "Line" + (i + 2), Color.white);
                Center(line.rectTransform);
                line.rectTransform.sizeDelta = new Vector2(12f, 2f);
                line.rectTransform.anchoredPosition = new Vector2(0f, 4f * i);
            }
            rect.gameObject.AddComponent<Button>().targetGraphic = fill;
            rect.GetComponent<Button>().onClick.AddListener(ToggleMenu);

            menuItems = HudFactory.Rect(root, MenuItemsName, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            built.Add(menuItems.gameObject);
            var gameMenu = FindFirstObjectByType<GameMenu>(FindObjectsInactive.Include);
            var count = System.Enum.GetValues(typeof(GameMenu.Tab)).Length;
            for (var i = 0; i <= count; i++)
            {
                var position = PausePosition + Vector2.down * (i + 1) * (SmallButtonRadius * 2f + MenuItemGap);
                var isPause = i == count;
                var item = SmallButton(menuItems, isPause ? "Pause" : "Tab" + (GameMenu.Tab)i, position, out var itemFill);
                var icon = isPause || gameMenu == null ? null : gameMenu.BarIcon(i);
                if (icon != null)
                {
                    var image = HudFactory.Icon(item, "Icon", icon, Vector2.one * 16f);
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    Center(image.rectTransform);
                }
                else
                {
                    var label = HudFactory.Label(item, "Label", font, 8, TextAnchor.MiddleCenter, Color.white);
                    label.text = isPause ? "II" : Core.Localization.Loc.Get(GameMenu.BarTips[i]).Substring(0, 1);
                    UiFactory.Stretch(label.rectTransform);
                }
                var button = item.gameObject.AddComponent<Button>();
                button.targetGraphic = itemFill;
                var tab = (GameMenu.Tab)i;
                button.onClick.AddListener(() =>
                {
                    SetMenuOpen(false);
                    if (isPause)
                    {
                        var pause = FindFirstObjectByType<PauseMenu>();
                        if (pause != null && !pause.IsOpen)
                            pause.Open();
                    }
                    else if (gameMenu != null)
                        gameMenu.Toggle(tab);
                });
            }
            menuItems.gameObject.SetActive(false);
        }

        /// <summary>Sol üstteki küçük yuvarlak tuş (ölçeksiz): dolgu ve kenar.</summary>
        private RectTransform SmallButton(RectTransform parent, string name, Vector2 position, out Image fill)
        {
            var rect = HudFactory.Rect(parent, name, new Vector2(0f, 1f), position, Vector2.one * SmallButtonRadius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (parent == transform)
                built.Add(rect.gameObject);
            fill = Circle(rect, "Fill", SmallButtonRadius, FillColor);
            fill.raycastTarget = true;
            Circle(rect, "Rim", SmallButtonRadius, RimColor, ring: true);
            return rect;
        }

        public static readonly Vector2 PausePosition = new Vector2(22f, -22f);
        /// <summary>Telefonda HUD şeridi sol üstte, duraklatma tuşunun sağında.</summary>
        public static readonly Vector2 TopPanelPosition = new Vector2(44f, -14f);
        /// <summary>Şerit (ölçeksiz birimde) en az bu kadar geniş ve yüksek: içinde yalnızca can çubuğu olsa da okunsun.</summary>
        /// <summary>Telefonda kanatlar gizli: panel yalnızca küreyi ve hilalleri çevreler.</summary>
        public static readonly Vector2 PanelSize = new Vector2(116f, 116f);
        public const float RulesBannerY = -96f;
        private const float CurseBelowIcons = 18f;

        /// <summary>Gizli can panelinin yerine: menü tuşunun altı (tuval birimi, üstten).</summary>
        public const float HiddenPanelTop = -40f;

        /// <summary>
        /// Telefon yerleşimi: can paneli gizli (can karakterin tepesinde, SHA-148); yetenek şeridi gizlenir (simgeleri ve
        /// bekleme süreleri tuşlarda), ejderhalar kalkar. Yükseltme simgeleri ve lanet yazısı menü tuşunun altında.
        /// </summary>

        public void ApplyLayout()
        {
            var canvas = transform.parent;
            if (canvas == null)
                return;
            RectTransform panel = null;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                switch (rect.name)
                {
                    case "HudPanel":
                        // Telefonda can arayüzde değil, karakterin tepesinde (SHA-148): panel görünmez, dokunmaları tutmaz,
                        // kapatılmaz (can, Gerilim ve element çubuğu bileşenleri çalışmaya devam eder).
                        panel = rect;
                        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                        rect.anchoredPosition = TopPanelPosition;
                        rect.sizeDelta = PanelSize;
                        var hidden = Ensure<CanvasGroup>(rect);
                        hidden.alpha = 0f;
                        hidden.blocksRaycasts = false;
                        hidden.interactable = false;
                        break;
                    case "SkillBar":
                        // Kapatılmaz: tuşlar durumunu ondan okuyor; görünmez ve düzende yer kaplamaz.
                        var group = Ensure<CanvasGroup>(rect);
                        group.alpha = 0f;
                        group.blocksRaycasts = false;
                        var element = Ensure<LayoutElement>(rect);
                        element.ignoreLayout = true;
                        rect.localScale = Vector3.zero;
                        break;
                    case "HudWings":
                    case "HudGlyphs":
                        rect.gameObject.SetActive(false);
                        break;
                    case "MenuBar":
                        // Telefonda envanter / harita / yetenek / ayarlar sol üstteki menü tuşunun altında açılır.
                        rect.gameObject.SetActive(false);
                        break;
                    case "RoomRules":
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, RulesBannerY);
                        break;
                }
            }
            if (panel == null)
                return;
            // Panel görünmediği için yükseltme simgeleri ve lanet yazısı menü tuşunun hemen altında.
            var below = HiddenPanelTop;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "UpgradeIcons")
                    rect.anchoredPosition = new Vector2(8f, below);
                else if (rect.name == "CurseLabel")
                    rect.anchoredPosition = new Vector2(8f, below - CurseBelowIcons);
            }
        }

        private static T Ensure<T>(Component owner) where T : Component
        {
            var existing = owner.GetComponent<T>();
            return existing != null ? existing : owner.gameObject.AddComponent<T>();
        }

        private static void MoveTo(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(rect.pivot.x, anchor.y);
            rect.anchoredPosition = position;
        }

        /// <summary>Ebeveynini dolduran yazıyı ControlScale oranında küçültür (yine ebeveynini doldurur).</summary>
        private static void Shrink(RectTransform rect)
        {
            rect.localScale = Vector3.one * ControlScale;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = ((RectTransform)rect.parent).sizeDelta / ControlScale;
        }

        private static void Center(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static Image Circle(RectTransform parent, string name, float radius, Color color, bool ring = false)
        {
            var image = HudFactory.Icon(parent, name, ring ? RingSprite() : CircleSprite(), Vector2.one * radius * 2f);
            image.color = color;
            image.raycastTarget = false;
            Center(image.rectTransform);
            return image;
        }

        private const int CircleTexture = 64;

        /// <summary>Dolu yuvarlak (kenarı yumuşak).</summary>
        public static Sprite CircleSprite() => circleSprite != null ? circleSprite : circleSprite = MakeCircle(false);

        /// <summary>İnce halka (çubuğun ve tuşların kenarı).</summary>
        public static Sprite RingSprite() => ringSprite != null ? ringSprite : ringSprite = MakeCircle(true);

        private static Sprite MakeCircle(bool ring)
        {
            var texture = new Texture2D(CircleTexture, CircleTexture, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var center = (CircleTexture - 1) / 2f;
            var outer = CircleTexture / 2f;
            for (var y = 0; y < CircleTexture; y++)
            {
                for (var x = 0; x < CircleTexture; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = Mathf.Clamp01(outer - distance);
                    if (ring)
                        alpha *= Mathf.Clamp01(distance - (outer - 3f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, CircleTexture, CircleTexture), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
