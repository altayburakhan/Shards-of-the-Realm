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
        /// <summary>
        /// Yürüme çubuğunun menzili (SHA-235; eski 34): kısa menzilde parmağın küçük titremesi yönü savuruyordu, dar
        /// koridorda karakter duvara sürtüyordu. Tam hız yine menzilin StickFullSpeedAt kadarında. SHA-244: 46 hâlâ küçüktü,
        /// 70 oldu: aynı yan titreme yönü yarı yarıya az saptırır (yön hatası = yan kayma / menzil).
        /// </summary>
        public const float StickRange = 70f;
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
            CharacterButton(root);
            ApplyLayout();
            if (PlatformInfo.IsPortrait)
                ApplyPortraitLayout();
            AttachHealth();
            // İlk girişte hareket dersi (SHA-207): oyun donar, el hayalet çubuğu gösterir.
            MoveLesson.AddTo(root, MoveStick);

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
        /// Takla (büyücüde ışınlanma): sol altta, sağ başparmak çubuktayken sol başparmak basar. Diken ve çukur da bu
        /// düğmeyle geçilir (kendiliğinden takla yok).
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
        public const float PortraitButtonScale = 1.6f;

        private static readonly Color DimBody = new Color(0.55f, 0.52f, 0.62f, 1f);
        private static readonly Color ActiveBody = new Color(1f, 0.9f, 0.65f, 1f);
        private static readonly Color CooldownColor = new Color(0.03f, 0.01f, 0.06f, 0.65f);
        private static readonly Color StickBase = new Color(1f, 1f, 1f, 0.95f);
        private static readonly Color UnavailableIcon = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>Bir tuşun görüntüsü: SkillBar kutusundan simge, bekleme, süre ve sayı kopyalanır.</summary>
        private sealed class ButtonView
        {
            public ButtonSpec Spec;
            public GameObject Root;
            public Image Fill;
            public Image Rim;
            public GameObject Badge;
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

        /// <summary>
        /// Telefonda tuş yok (SHA-226): ekranda yalnız yürüme çubuğu. Takla / ışınlanma kalktı (bağlı etkiler atılım anıyla,
        /// SHA-227), iksir can azalınca kendiliğinden içilir. Tuş görüntüsü kodu ileride gerekirse diye duruyor.
        /// </summary>
        private void BuildButtons(RectTransform root)
        {
        }

        private void Update()
        {
            FitPlaque();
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
            // Rim: düğmenin tombul gövdesi (SHA-189). Kullanılamazken sönük, etkinken (ör. takla sürerken) altına çalar.
            view.Rim.color = !available ? DimBody : skillBar.IsActive(slot) ? ActiveBody : Color.white;
            view.Cooldown.fillAmount = skillBar.FillOf(slot);
            view.Timer.text = skillBar.TimerOf(slot);
            if (view.Count != null)
            {
                var count = skillBar.CountOf(slot);
                view.Count.text = count;
                var showBadge = !string.IsNullOrEmpty(count);
                if (view.Badge != null && view.Badge.activeSelf != showBadge)
                    view.Badge.SetActive(showBadge);
            }
        }

        /// <summary>
        /// Tombul mor düğme (SHA-189, ChunkyArt): görünmez dokunma alanı (Fill: sanal gamepad tuşu ve PressBounce), içinde
        /// gövde (Rim), simge, bekleme dilimi, süre ve sayı rozeti.
        /// </summary>
        private ButtonView BuildButton(RectTransform root, ButtonSpec spec)
        {
            var portrait = PlatformInfo.IsPortrait;
            var radius = spec.Radius;
            var size = Vector2.one * radius * 2f;
            var rect = HudFactory.Rect(root, spec.Name, BottomLeft, portrait ? spec.PortraitPosition : spec.Position, size);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (portrait)
                rect.localScale = Vector3.one * PortraitButtonScale;
            built.Add(rect.gameObject);
            var view = new ButtonView { Spec = spec, Root = rect.gameObject };
            view.Fill = Circle(rect, "Fill", radius, Color.clear);
            view.Fill.raycastTarget = true;

            var face = ChunkyArt.Face(rect, size, ChunkyArt.Violet, true, size.x / ChunkyArt.RoundPixels);
            view.Rim = face.Find("Body").GetComponent<Image>();
            // Simge yüzün ortasında (dudağın üstü), 16 px'lik pikseller tam kat.
            view.Icon = HudFactory.Icon(face, "Icon", null, Vector2.one * 16f * (radius >= 20f ? 2f : 1.5f));
            view.Icon.raycastTarget = false;
            view.Icon.enabled = false;
            Center(view.Icon.rectTransform);
            view.Icon.rectTransform.anchoredPosition = new Vector2(0f, radius * 0.12f);

            view.Cooldown = Circle(face, "Cooldown", radius * 0.86f, CooldownColor);
            view.Cooldown.type = Image.Type.Filled;
            view.Cooldown.fillMethod = Image.FillMethod.Radial360;
            view.Cooldown.fillOrigin = (int)Image.Origin360.Top;
            view.Cooldown.fillClockwise = false;
            view.Cooldown.fillAmount = 0f;
            view.Cooldown.rectTransform.anchoredPosition = new Vector2(0f, radius * 0.1f);

            view.Label = HudFactory.Label(face, "Label", font, 10, TextAnchor.MiddleCenter, Color.white);
            LocalizedText.Set(view.Label, spec.Label);
            UiFactory.Stretch(view.Label.rectTransform);
            ChunkyArt.StyleText(PixelTextEffect.Apply(view.Label), 10, null, 1.5f);
            view.Timer = HudFactory.Label(face, "Timer", font, 14, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(view.Timer.rectTransform);
            ChunkyArt.StyleText(PixelTextEffect.Apply(view.Timer), 14, null, 2f);

            // Sayı rozeti: sağ altta küçük altın hap.
            var badge = HudFactory.Rect(rect, "Badge", new Vector2(1f, 0f), new Vector2(0f, 4f), new Vector2(24f, 18f));
            badge.pivot = new Vector2(0.5f, 0.5f);
            var badgeBody = HudFactory.Sliced(badge, "Body", ChunkyArt.Pill(ChunkyArt.Gold), false, 0.75f);
            badgeBody.raycastTarget = false;
            view.Badge = badge.gameObject;
            view.Count = HudFactory.Label(badge, "Count", font, 11, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(view.Count.rectTransform);
            view.Count.rectTransform.offsetMin = new Vector2(0f, 2f);
            view.Count.horizontalOverflow = HorizontalWrapMode.Overflow;
            ChunkyArt.StyleText(PixelTextEffect.Apply(view.Count), 11, ChunkyArt.GoldInk, 1f);
            badge.gameObject.SetActive(false);

            var go = view.Fill.gameObject;
            go.SetActive(false);
            go.AddComponent<OnScreenButton>().controlPath = spec.ControlPath;
            // Oyuncu basışı aynı karede okusun (sanal gamepad bir kare geç işler).
            view.Press = go.AddComponent<TouchButtonBridge>();
            view.Press.Configure(spec.ControlPath);
            PressBounce.Add(go, face, ChunkyArt.LipPixels * size.x / ChunkyArt.RoundPixels * 0.5f);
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

        /// <summary>
        /// Yürüme çubuğu hayalet mi (SHA-206): görüntüsü yok, merkez dokunulan yerde sabit. false: eski görünür, parmağı
        /// izleyen çubuk.
        /// </summary>
        public const bool GhostMoveStick = true;

        /// <summary>Hayalet çubuğun merkezi parmağı izler mi (SHA-235; false: SHA-206'daki sabit merkez).</summary>
        public const bool GhostStickFollowsFinger = true;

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
            // Çukur yuva ve tombul mor topuz (SHA-189).
            var socket = Circle(visual, "Base", StickRadius * ControlScale, StickBase);
            socket.sprite = ChunkyArt.RoundField;
            var knob = Circle(visual, "Knob", KnobRadius * ControlScale * 1.4f, Color.white);
            knob.sprite = ChunkyArt.Round(ChunkyArt.Violet);
            var knobRect = knob.rectTransform;

            var go = zone.gameObject;
            go.SetActive(false);
            var stick = go.AddComponent<TouchStick>();
            stick.Configure("<Gamepad>/leftStick", visual, knobRect, StickRange * ControlScale, isFloating: true);
            if (GhostMoveStick)
            {
                // Hayalet çubuk (SHA-206): ekranda çubuk görünmez; parmağın değdiği yer merkez olur. SHA-235: merkez
                // yeniden parmağın peşinden gelir (SHA-199 gibi). Sabit merkez 8 yön kilidi içindi; serbest yürümede
                // parmak menzili aşınca ters yöne dönmek gecikiyordu.
                var group = visual.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
                stick.FollowFinger = GhostStickFollowsFinger;
            }
            go.SetActive(true);
            return stick;
        }

        /// <summary>Duraklatma tuşunun yarıçapı (tuval birimi; SHA-175: eski 16 parmağa küçüktü).</summary>
        public const float PauseButtonRadius = 24f;

        /// <summary>
        /// Sol üstte duraklatma tuşu (iki çubuk). Basınca oyun durur ve ortada duraklatma penceresi açılır (SHA-175):
        /// Oyuna Dön, Karakter, Ayarlar, Oyundan Çık. Yan sütun yok. Telefonda sağ üstteki menü
        /// kanadının yerini alır. Duraklatma menüsü olmayan sahnede (Sandbox) oyun menüsü açılır.
        /// </summary>
        private void MenuButton(RectTransform root)
        {
            var rect = SmallButton(root, "Menu", PausePosition, PauseButtonRadius, out var fill);
            var size = PauseButtonRadius * 2f;
            var face = ChunkyArt.Face(rect, Vector2.one * size, ChunkyArt.Violet, true, size / ChunkyArt.RoundPixels);
            var glyph = HudFactory.Icon(face, "Pause", ChunkyArt.PauseGlyph, ChunkyArt.PausePixels * (size / 24f));
            glyph.raycastTarget = false;
            glyph.rectTransform.anchoredPosition = new Vector2(0f, size * 0.07f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OpenPause);
            PressBounce.Add(rect.gameObject, face, ChunkyArt.LipPixels * size / ChunkyArt.RoundPixels * 0.5f);
        }

        /// <summary>Karakter düğmesinin yarıçapı ve sol alt köşeden uzaklığı (tuval birimi).</summary>
        public const float CharacterButtonRadius = 24f;
        public static readonly Vector2 CharacterButtonPosition = new Vector2(34f, 34f);

        /// <summary>
        /// Sol altta Karakter düğmesi (SHA-255): duraklatma penceresinden taşındı. Kahraman simgesi (sekme çubuğundaki);
        /// basınca oyun menüsü envanterde açılır (menü oyunu durdurur). Yürüme bölgesinin üstünde, köşede.
        /// </summary>
        private void CharacterButton(RectTransform root)
        {
            var size = CharacterButtonRadius * 2f;
            var rect = HudFactory.Rect(root, "Character", Vector2.zero, Vector2.zero, Vector2.one * size);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var canvas = root.GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            rect.anchoredPosition = CharacterButtonPosition + new Vector2(Screen.safeArea.xMin / scale, Screen.safeArea.yMin / scale);
            built.Add(rect.gameObject);
            var fill = Circle(rect, "Fill", CharacterButtonRadius, Color.clear);
            fill.raycastTarget = true;
            var face = ChunkyArt.Face(rect, Vector2.one * size, ChunkyArt.Violet, true, size / ChunkyArt.RoundPixels);
            var gameMenu = FindFirstObjectByType<GameMenu>(FindObjectsInactive.Include);
            var sprite = gameMenu != null ? gameMenu.TabIcon(GameMenu.Tab.Inventory) : null;
            if (sprite != null)
            {
                var icon = HudFactory.Icon(face, "Icon", sprite, Vector2.one * size * 0.62f);
                icon.raycastTarget = false;
                icon.rectTransform.anchoredPosition = new Vector2(0f, size * 0.07f);
            }
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OpenCharacter);
            PressBounce.Add(rect.gameObject, face, ChunkyArt.LipPixels * size / ChunkyArt.RoundPixels * 0.5f);
        }

        /// <summary>Oyun menüsünü envanterde açar (oyun başka bir ekranla durmuşsa açılmaz).</summary>
        public void OpenCharacter()
        {
            if (Time.timeScale <= 0f)
                return;
            var gameMenu = FindFirstObjectByType<GameMenu>(FindObjectsInactive.Include);
            if (gameMenu != null && !gameMenu.IsOpen)
                gameMenu.Open(GameMenu.Tab.Inventory);
        }

        /// <summary>Oyunu durdurur: duraklatma penceresi (yoksa oyun menüsü).</summary>
        public void OpenPause()
        {
            var pause = FindFirstObjectByType<PauseMenu>();
            if (pause != null)
            {
                if (!pause.IsOpen)
                    pause.Open();
                return;
            }
            var gameMenu = FindFirstObjectByType<GameMenu>(FindObjectsInactive.Include);
            if (gameMenu != null && !gameMenu.IsOpen)
                gameMenu.Open(GameMenu.Tab.Inventory);
        }

        /// <summary>Sol üstteki küçük yuvarlak tuş (ölçeksiz): dolgu ve kenar.</summary>
        private RectTransform SmallButton(RectTransform parent, string name, Vector2 position, float radius, out Image fill)
        {
            var rect = HudFactory.Rect(parent, name, new Vector2(0f, 1f), position, Vector2.one * radius * 2f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (parent == transform)
                built.Add(rect.gameObject);
            // Görünmez dokunma alanı; görseli çağıran kurar (SHA-189: tombul düğme).
            fill = Circle(rect, "Fill", radius, Color.clear);
            fill.raycastTarget = true;
            return rect;
        }

        public static readonly Vector2 PausePosition = new Vector2(30f, -30f);
        /// <summary>Telefonda HUD şeridi sol üstte, duraklatma tuşunun sağında.</summary>
        public static readonly Vector2 TopPanelPosition = new Vector2(44f, -14f);
        /// <summary>Şerit (ölçeksiz birimde) en az bu kadar geniş ve yüksek: içinde yalnızca can çubuğu olsa da okunsun.</summary>
        /// <summary>Telefonda kanatlar gizli: panel yalnızca küreyi ve hilalleri çevreler.</summary>
        public static readonly Vector2 PanelSize = new Vector2(116f, 116f);
        public const float RulesBannerY = -96f;

        /// <summary>Yükseltme simgeleri duraklatma tuşundan bu kadar sağda; bir satırda en çok bu kadar simge.</summary>
        private const float IconsGap = 8f;
        public const int IconsPerRow = 12;
        /// <summary>Lanet yazısının üstü: duraklatma tuşunun altı (tuval birimi, üstten).</summary>
        public const float CurseLabelTop = -64f;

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
            StylePlaque(canvas);
            BuildStageProgress(canvas);
            if (panel == null)
                return;
            // Yükseltme simgeleri duraklatma tuşunun sağında, satır dolunca alta iner (SHA-175: tuşla çakışıyordu);
            // lanet yazısı tuşun altında.
            var iconsLeft = PausePosition.x + PauseButtonRadius + IconsGap;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "UpgradeIcons")
                {
                    rect.anchoredPosition = new Vector2(iconsLeft, PausePosition.y + PauseButtonRadius - IconsGap);
                    var icons = rect.GetComponent<UpgradeIcons>();
                    if (icons != null)
                        icons.MaxPerRow = IconsPerRow;
                    // SHA-249: telefonda sandık güçleri oyun ekranında gösterilmez (menüdeki Yetenekler sayfasında var).
                    rect.gameObject.SetActive(false);
                }
                else if (rect.name == "CurseLabel")
                    rect.anchoredPosition = new Vector2(8f, CurseLabelTop);
            }
        }

        private RectTransform plaque;

        /// <summary>
        /// Levha sağ üstten sola doğru uzar (altın "+8" gibi eklerle); duraklatma tuşuna değmesin diye sığmayınca küçülür.
        /// </summary>
        private void FitPlaque()
        {
            if (plaque == null)
            {
                if (transform.parent == null || (plaque = transform.parent.Find("RoomPlaque") as RectTransform) == null)
                    return;
            }
            var canvas = transform.parent as RectTransform;
            if (canvas == null)
                return;
            var available = canvas.rect.width - (PausePosition.x + PauseButtonRadius + IconsGap) - 14f;
            var width = plaque.rect.width;
            var scale = width > available && width > 0f ? available / width : 1f;
            if (!Mathf.Approximately(plaque.localScale.x, scale))
                plaque.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Bölüm levhasının yazı boyu (telefonda; PC'de 8).</summary>
        public const int PlaqueFontSize = 12;

        /// <summary>
        /// Sağ üstteki "Bölüm · Düşman · altın" levhası telefonda (SHA-189): ahşap şerit yerine koyu mor levha (ChunkyArt),
        /// yazılar iri ve kalın konturlu, para simgesi büyük. Bir kez uygulanır.
        /// </summary>
        /// <summary>
        /// SHA-249: "Bölüm 2 · Düşman: 5" yazısı yerine üst ortada bölüm ilerleme çubuğu; levhada yalnız altın kalır.
        /// </summary>
        private static void BuildStageProgress(Transform canvas)
        {
            var plaque = canvas.Find("RoomPlaque");
            var label = plaque != null ? plaque.Find("Label") : null;
            var run = Object.FindFirstObjectByType<World.DungeonRun>();
            if (label == null || run == null)
                return;
            var font = label.GetComponent<Text>() is Text text ? text.font : null;
            label.gameObject.SetActive(false);
            var divider = plaque.Find("Divider");
            if (divider != null)
                divider.gameObject.SetActive(false);
            StageProgressBar.Create(canvas, run, font);
        }

        private static void StylePlaque(Transform canvas)
        {
            var plaque = canvas.Find("RoomPlaque") as RectTransform;
            if (plaque == null || plaque.Find("ChunkyStyled") != null)
                return;
            new GameObject("ChunkyStyled", typeof(RectTransform)).transform.SetParent(plaque, false);
            var background = plaque.Find("Background");
            if (background != null && background.GetComponent<Image>() is Image image)
                HudFactory.SetSliced(image, ChunkyArt.PlateSprite, false, 1.5f);
            if (plaque.GetComponent<HorizontalLayoutGroup>() is HorizontalLayoutGroup row)
            {
                row.padding = new RectOffset(16, 16, 8, 10);
                row.spacing = 7f;
            }
            foreach (Transform child in plaque)
            {
                if (child.GetComponent<Text>() is Text text)
                {
                    text.fontSize = PlaqueFontSize;
                    ChunkyArt.StyleText(PixelTextEffect.Apply(text), PlaqueFontSize, null, 1.5f);
                }
                else if (child.name == "Coin" && child.GetComponent<LayoutElement>() is LayoutElement coin)
                    coin.preferredWidth = coin.preferredHeight = 13f;
                else if (child.name == "Divider" && child.GetComponent<Image>() is Image divider)
                {
                    divider.color = new Color(0.42f, 0.32f, 0.6f, 0.8f);
                    if (child.GetComponent<LayoutElement>() is LayoutElement line)
                        line.preferredHeight = 14f;
                }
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
