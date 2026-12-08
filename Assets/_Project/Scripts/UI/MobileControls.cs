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
    /// Telefonda ekrandaki dokunmatik kontroller (PC'de hiçbir şey kurmaz). Hybrid-casual (SHA-154): ekranda yalnızca
    /// yürüme çubuğu ve sol üstteki menü tuşu. Çubuk ekranın alt kısmının neresine dokunulursa orada açılır. Gerisi
    /// kendiliğinden (PlayerInputReader, TouchCombatAssist): saldırı, blok, büyü, takla / ışınlanma, yetenekler, iksir ve
    /// Kullan. Can karakterin tepesinde (PlayerOverheadBar), düşük canda ekran kenarı kızarır (LowHealthEdges).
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
        /// (SHA-148). İksir kendiliğinden içilir (SHA-153).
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
