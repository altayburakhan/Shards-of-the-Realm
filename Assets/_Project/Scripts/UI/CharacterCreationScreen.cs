using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Appearance;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Karakter yaratma ekranı (menüde sınıf seçildikten sonra): solda zindan odasındaki runlu kaidenin üstünde karakter
    /// (bekleme animasyonu, 8 yöne döndürülebilir), sağda parşömen pencerede saç stili, saç / göz / ten rengi.
    /// Renkler palet değiştirme gölgelendiricisiyle anında uygulanır (gövdede ten ve göz tonları, saçta gri tonlar).
    /// "Maceraya Başla" görünümü kaydeder ve oyunu açar; "Geri" menüye döner.
    /// Arayüzünü kendisi kurar; buton tıklamaları her açılışta (Awake) yeniden bağlanır.
    /// </summary>
    public class CharacterCreationScreen : MonoBehaviour
    {
        public const float SceneFadeSeconds = 0.4f;
        /// <summary>Önizlemede karakterin büyütmesi (sprite pikseli başına arayüz birimi).</summary>
        public const int PreviewScale = 3;
        public const float IdleFps = 6f;
        public const int IdleFrames = 4;
        /// <summary>Gövde karesinin boyu ve saç katmanının (kafa kırpıntısı) boyu, piksel.</summary>
        public const int BodyPixels = 84;
        public const int HairPixels = 64;
        /// <summary>Saç kırpıntısının gövde karesindeki sol kenarı: batı yönlerinde 11, aynalanan doğu yönlerinde 9.</summary>
        public const int HairLeftWest = 11;
        public const int HairLeftEast = BodyPixels - HairLeftWest - HairPixels;
        public static readonly Vector4 WindowBorder = new Vector4(46f, 44f, 46f, 46f);

        private const int FontSize = 8;
        private const int TitleSize = 16;
        // Ayakları arka plandaki runlu kaidenin üstünde.
        private static readonly Vector2 PreviewCenter = new Vector2(-172f, 3f);
        private static readonly Vector2 PanelCenter = new Vector2(170f, -6f);
        private static readonly Vector2 PanelSize = new Vector2(290f, 316f);
        private const float SwatchSize = 16f;
        private const float SwatchStep = 24f;
        private const float RowStep = 54f;

        private static readonly Color InkColor = new Color(0.23f, 0.13f, 0.08f, 1f);
        private static readonly Color Heading = new Color(0.45f, 0.15f, 0.09f, 1f);
        private static readonly Color Gold = new Color(1f, 0.84f, 0.45f, 1f);

        [SerializeField] private Font font;
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite windowSprite;
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Shader swapShader;
        [Tooltip("Saçın ince ayarı (asset; önizleme kendi alanlarını kullanır).")]
        [SerializeField] private HairTuning hairTuning;
        [Tooltip("Bekleme kareleri: Facing8 sırasıyla yön başına 4.")]
        [SerializeField] private Sprite[] bodyIdle = new Sprite[0];
        [Tooltip("Her bekleme karesinde kafanın ilk kareye göre kaç piksel aşağıda olduğu (bodyIdle ile aynı sıra).")]
        [SerializeField] private int[] headBob = new int[0];
        [SerializeField] private string[] hairStyleIds = new string[0];
        [Tooltip("Saç katmanları: hairStyleIds sırasıyla stil başına 8 yön (Facing8 sırası).")]
        [SerializeField] private Sprite[] hairSprites = new Sprite[0];
        [SerializeField] private string gameScenePath;
        [SerializeField] private string menuScenePath;

        [SerializeField] private GameObject panel;
        [SerializeField] private Image body;
        [SerializeField] private Image hair;
        [SerializeField] private Text styleName;
        [SerializeField] private Button[] styleArrows = new Button[0];
        [SerializeField] private Button[] rotateArrows = new Button[0];
        [SerializeField] private Button[] hairSwatches = new Button[0];
        [SerializeField] private Button[] eyeSwatches = new Button[0];
        [SerializeField] private Button[] skinSwatches = new Button[0];
        [SerializeField] private CanvasGroup hairColorRow;
        [SerializeField] private Button randomButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button backButton;
        [SerializeField] private CanvasGroup fade;

        private CharacterAppearance appearance;
        private Material bodyMaterial;
        private Material hairMaterial;
        private readonly List<Color32> from = new List<Color32>();
        private readonly List<Color32> to = new List<Color32>();

        public CharacterAppearance Appearance => appearance ??= CharacterAppearance.Current.Clone();
        public int Direction { get; private set; } = Facing8.South;
        public string GameScenePath => gameScenePath;
        public bool IsLoading { get; private set; }
        public string StyleLabel => styleName != null ? styleName.text : string.Empty;
        public Sprite HairSprite => hair != null && hair.enabled ? hair.sprite : null;
        public Sprite BodySprite => body != null ? body.sprite : null;
        public int HairStyleCount => hairStyleIds.Length;

        /// <summary>Sahne kurulurken: çizimler, palet gölgelendiricisi ve geçilecek sahneler (Bind'den önce).</summary>
        public void SetArt(Sprite background, Sprite window, Sprite slot, Shader paletteSwap)
        {
            backgroundSprite = background;
            windowSprite = window;
            slotSprite = slot;
            swapShader = paletteSwap;
        }

        /// <summary>Sahne kurulurken: saç ince ayar asset'i (Play modunda değiştirilince de kalır).</summary>
        public void SetHairTuning(HairTuning tuning) => hairTuning = tuning;

        /// <summary>Sahne kurulurken: bekleme kareleri (ve kafanın her karedeki inişi), saç katmanları.</summary>
        public void SetCharacter(Sprite[] idle, int[] bob, string[] styleIds, Sprite[] styleSprites)
        {
            bodyIdle = idle ?? new Sprite[0];
            headBob = bob ?? new int[0];
            hairStyleIds = styleIds ?? new string[0];
            hairSprites = styleSprites ?? new Sprite[0];
        }

        public void Bind(string gameScene, string menuScene, Font labelFont = null)
        {
            gameScenePath = gameScene;
            menuScenePath = menuScene;
            if (labelFont != null)
                font = labelFont;
            EnsureBuilt();
            Wire();
            Refresh();
        }

        /// <summary>Saç stilini listede ileri/geri çevirir (başa sarar).</summary>
        public void NextStyle(int step)
        {
            var styles = AppearancePalette.HairStyles;
            var index = 0;
            for (var i = 0; i < styles.Length; i++)
            {
                if (styles[i].Id == Appearance.hairStyle)
                    index = i;
            }
            Appearance.hairStyle = styles[(index + step % styles.Length + styles.Length) % styles.Length].Id;
            Refresh();
        }

        public void SetHairColor(int index) => Set(ref Appearance.hairColor, index);
        public void SetEyeColor(int index) => Set(ref Appearance.eyeColor, index);
        public void SetSkinColor(int index) => Set(ref Appearance.skinColor, index);

        /// <summary>Karakteri döndürür (step +1: saat yönünün tersine).</summary>
        public void Rotate(int step)
        {
            Direction = ((Direction + step) % Facing8.Count + Facing8.Count) % Facing8.Count;
            ShowFrame(Time.unscaledTime);
        }

        public void Randomize(int seed)
        {
            appearance = CharacterAppearance.Random(new System.Random(seed));
            Refresh();
        }

        /// <summary>Görünümü kaydeder ve oyunu açar (kısa bir kararmayla).</summary>
        public bool Confirm()
        {
            if (IsLoading)
                return false;
            Appearance.Validate();
            CharacterAppearance.Current = Appearance.Clone();
            CharacterAppearance.Current.Save();
            SfxPlayer.Play(SfxId.UiConfirm);
            Load(gameScenePath);
            return true;
        }

        public bool Back()
        {
            if (IsLoading || string.IsNullOrEmpty(menuScenePath))
                return false;
            Load(menuScenePath);
            return true;
        }

        private void Set(ref int field, int index)
        {
            field = index;
            Appearance.Validate();
            Refresh();
        }

        private void Load(string scenePath)
        {
            IsLoading = true;
            if (Application.isPlaying)
                StartCoroutine(FadeOutAndLoad(scenePath));
        }

        private IEnumerator FadeOutAndLoad(string scenePath)
        {
            if (fade != null)
            {
                fade.blocksRaycasts = true;
                yield return UiFactory.Fade(fade, 0f, 1f, SceneFadeSeconds);
            }
            SceneManager.LoadScene(scenePath);
        }

        // Önceki sahne (menü, Kamp) kararıp geldi: siyahtan açılır.
        private void Start()
        {
            if (fade != null && Application.isPlaying)
                StartCoroutine(UiFactory.Fade(fade, 1f, 0f, SceneFadeSeconds));
        }

        private void Awake()
        {
            EnsureBuilt();
            if (Core.PlatformInfo.IsPortrait)
                ApplyPortraitLayout();
            Wire();
            Refresh();
        }

        /// <summary>Dik ekranda sahne (arka plan, kaide, önizleme, döndürme okları) bu kat büyük ve üstte.</summary>
        public const float PortraitStageScale = 1.8f;
        /// <summary>Dik ekranda önizlemenin (kaidenin) ekrandaki yeri (ortaya göre).</summary>
        public static readonly Vector2 PortraitPreviewSpot = new Vector2(0f, 190f);
        /// <summary>Dik ekranda görünüm penceresi: altta, bu kat büyük.</summary>
        public const float PortraitPanelScale = 1.2f;
        public static readonly Vector2 PortraitPanelCenter = new Vector2(0f, -212f);

        /// <summary>
        /// Dik ekran düzeni (SHA-144): kaide ve önizleme üstte ortada büyük (arka plan, önizleme ve oklar tek parça
        /// büyür; saç önizlemeye göre yerleştiği için birlikte kalır), görünüm penceresi altta, başlık en üstte.
        /// </summary>
        private void ApplyPortraitLayout()
        {
            var root = (RectTransform)panel.transform;
            if (root.Find("PortraitStage") != null)
                return;
            var backdrop = HudFactory.Fill(root, "PortraitBackdrop", new Color(0.04f, 0.035f, 0.055f, 1f));
            backdrop.transform.SetAsFirstSibling();

            var group = HudFactory.Rect(root, "PortraitStage", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            group.gameObject.AddComponent<PortraitLayoutIgnore>();
            group.localScale = Vector3.one * PortraitStageScale;
            group.anchoredPosition = PortraitPreviewSpot - PreviewCenter * PortraitStageScale;
            group.SetSiblingIndex(1);
            foreach (var name in new[] { "Stage", "Body", "Hair", "RotateLeft", "RotateRight" })
                if (root.Find(name) is RectTransform child)
                    child.SetParent(group, false);

            if (root.Find("Window") is RectTransform window)
            {
                window.anchoredPosition = PortraitPanelCenter;
                window.localScale = Vector3.one * PortraitPanelScale;
                window.SetAsLastSibling();
            }
            if (root.Find("Title") is RectTransform title)
            {
                title.anchorMin = title.anchorMax = new Vector2(0.5f, 1f);
                title.anchoredPosition = new Vector2(0f, -40f);
                title.SetAsLastSibling();
            }
            if (backButton != null)
            {
                var back = (RectTransform)backButton.transform;
                back.anchorMin = back.anchorMax = new Vector2(0f, 1f);
                back.anchoredPosition = new Vector2(46f, -18f);
                back.localScale = Vector3.one * 1.3f;
                back.SetAsLastSibling();
            }
            if (fade != null)
                fade.transform.SetAsLastSibling();
        }

        private void Update()
        {
            ShowFrame(Time.unscaledTime);
            if (Application.isPlaying && UiInput.BackPressed)
                Back();
        }

        private void OnDestroy()
        {
            if (bodyMaterial != null)
                Destroy(bodyMaterial);
            if (hairMaterial != null)
                Destroy(hairMaterial);
        }

        /// <summary>Seçimleri ekrana ve önizlemeye yansıtır.</summary>
        private void Refresh()
        {
            if (panel == null)
                return;
            var look = Appearance;
            EnsureMaterials();
            if (bodyMaterial != null)
            {
                AppearancePalette.BodySwaps(look, from, to);
                PaletteSwap.Apply(bodyMaterial, from, to);
                AppearancePalette.HairSwaps(look, from, to);
                PaletteSwap.Apply(hairMaterial, from, to);
            }

            styleName.text = AppearancePalette.StyleName(look.hairStyle);
            MarkSwatches(hairSwatches, look.hairColor);
            MarkSwatches(eyeSwatches, look.eyeColor);
            MarkSwatches(skinSwatches, look.skinColor);
            // Kelde saç rengi seçilemez.
            var bald = look.hairStyle == AppearancePalette.BaldStyle;
            hairColorRow.alpha = bald ? 0.4f : 1f;
            hairColorRow.interactable = !bald;
            ShowFrame(Time.unscaledTime);
        }

        /// <summary>O anki bekleme karesini ve saçı (kafayla birlikte inip kalkar) gösterir.</summary>
        private void ShowFrame(float time)
        {
            if (body == null || bodyIdle.Length < Facing8.Count * IdleFrames)
                return;
            var frame = Mathf.FloorToInt(time * IdleFps) % IdleFrames;
            var index = Direction * IdleFrames + frame;
            body.sprite = bodyIdle[index];

            var sprite = HairSpriteFor(Appearance.hairStyle, Direction);
            hair.enabled = sprite != null;
            if (sprite == null)
                return;
            hair.sprite = sprite;
            var bob = index < headBob.Length ? headBob[index] : 0;
            var left = IsEast(Direction) ? HairLeftEast : HairLeftWest;
            // Kırpıntının ortası gövde karesinin ortasına göre (y yukarı): yatayda sol kenar + 32 - 42, dikeyde 42 - 32.
            var offset = new Vector2(left + HairPixels * 0.5f - BodyPixels * 0.5f, (BodyPixels - HairPixels) * 0.5f - bob)
                + (hairTuning != null ? hairTuning.Creation(Direction) : Vector2.zero);
            hair.rectTransform.anchoredPosition = PreviewCenter + offset * PreviewScale;
        }

        private Sprite HairSpriteFor(string style, int direction)
        {
            for (var i = 0; i < hairStyleIds.Length; i++)
            {
                var index = i * Facing8.Count + direction;
                if (hairStyleIds[i] == style && index < hairSprites.Length)
                    return hairSprites[index];
            }
            return null;
        }

        private static bool IsEast(int direction) =>
            direction == Facing8.East || direction == Facing8.NorthEast || direction == Facing8.SouthEast;

        private void EnsureMaterials()
        {
            if (bodyMaterial != null || swapShader == null)
                return;
            bodyMaterial = new Material(swapShader) { name = "BodyPaletteSwap", hideFlags = HideFlags.DontSave };
            hairMaterial = new Material(swapShader) { name = "HairPaletteSwap", hideFlags = HideFlags.DontSave };
            body.material = bodyMaterial;
            hair.material = hairMaterial;
        }

        private void MarkSwatches(Button[] swatches, int selected)
        {
            for (var i = 0; i < swatches.Length; i++)
                swatches[i].transform.Find("Selected").gameObject.SetActive(i == selected);
        }

        private void Wire()
        {
            if (panel == null)
                return;
            Bind(styleArrows[0], () => NextStyle(-1));
            Bind(styleArrows[1], () => NextStyle(1));
            Bind(rotateArrows[0], () => Rotate(-1));
            Bind(rotateArrows[1], () => Rotate(1));
            for (var i = 0; i < hairSwatches.Length; i++)
            {
                var index = i;
                Bind(hairSwatches[i], () => SetHairColor(index));
            }
            for (var i = 0; i < eyeSwatches.Length; i++)
            {
                var index = i;
                Bind(eyeSwatches[i], () => SetEyeColor(index));
            }
            for (var i = 0; i < skinSwatches.Length; i++)
            {
                var index = i;
                Bind(skinSwatches[i], () => SetSkinColor(index));
            }
            Bind(randomButton, () => Randomize(System.Environment.TickCount));
            Bind(startButton, () => Confirm());
            Bind(backButton, () => Back());
        }

        private static void Bind(Button button, UnityAction action)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        // ---- Arayüz kurulumu: 640x360 referans ekranda, ortaya göre mutlak yerleşim ----

        private void EnsureBuilt()
        {
            if (panel != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();

            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            UiFactory.Stretch((RectTransform)panel.transform);
            var root = (RectTransform)panel.transform;

            // PixelLab arka planı: meşaleli zindan odası, solda runlu kaide.
            // 640x360'a sabit (esnemez): kaide, önizlemenin ayaklarıyla her ekran oranında hizalı kalır.
            var stage = HudFactory.Rect(root, "Stage", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 360f));
            var background = HudFactory.Fill(stage, "Background", Color.white);
            background.sprite = backgroundSprite;
            if (backgroundSprite == null)
                background.color = new Color(0.08f, 0.07f, 0.1f, 1f);

            var title = HudFactory.Label(root, "Title", UiFonts.Title, TitleSize * 3 / 2, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            // Önizlemenin üstünde, Geri ile pencere arasında.
            Place(title.rectTransform, new Vector2(-128f, 159f), new Vector2(180f, 28f));
            LocalizedText.Set(title, "creation.title");

            BuildPreview(root);
            BuildPanel(root);

            // Esc de aynı işi yapar.
            backButton = CreateButton(root, "Back", string.Empty, new Vector2(-282f, 160f), new Vector2(60f, 20f), "common.back");

            fade = UiFactory.CreateFadeOverlay(root);
            fade.alpha = 0f;
            fade.blocksRaycasts = false;
        }

        private void BuildPreview(RectTransform root)
        {
            body = HudFactory.Icon(root, "Body", null, Vector2.one * BodyPixels * PreviewScale);
            body.rectTransform.anchoredPosition = PreviewCenter;
            body.preserveAspect = false;
            hair = HudFactory.Icon(root, "Hair", null, Vector2.one * HairPixels * PreviewScale);
            hair.preserveAspect = false;
            hair.enabled = false;

            rotateArrows = new[]
            {
                CreateButton(root, "RotateLeft", "<", PreviewCenter + new Vector2(-96f, -30f), new Vector2(24f, 24f)),
                CreateButton(root, "RotateRight", ">", PreviewCenter + new Vector2(96f, -30f), new Vector2(24f, 24f)),
            };
        }

        private void BuildPanel(RectTransform root)
        {
            var window = HudFactory.Rect(root, "Window", new Vector2(0.5f, 0.5f), PanelCenter, PanelSize);
            if (windowSprite != null)
                HudFactory.SetSliced(HudFactory.Fill(window, "Frame", Color.white), windowSprite);
            else
                HudFactory.Frame(window);

            var plank = PanelSize.y * 0.5f - 21f;
            var heading = HudFactory.Label(window, "Title", UiFonts.Title, TitleSize, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(heading);
            Place(heading.rectTransform, new Vector2(0f, plank), new Vector2(PanelSize.x, 20f));
            LocalizedText.Set(heading, "creation.appearance");

            // Satırlar: başlık ve altında seçim (kâğıdın üstünden aşağı, RowStep arayla).
            var top = PanelSize.y * 0.5f - 56f;
            var styleRow = top;
            Label(window, "StyleLabel", "creation.hair", styleRow);
            styleArrows = new[]
            {
                CreateButton(window, "StylePrev", "<", new Vector2(-80f, styleRow - 18f), new Vector2(20f, 20f)),
                CreateButton(window, "StyleNext", ">", new Vector2(80f, styleRow - 18f), new Vector2(20f, 20f)),
            };
            styleName = Ink(window, "StyleName", string.Empty, InkColor, new Vector2(0f, styleRow - 18f), new Vector2(130f, 10f));

            var hairRow = HudFactory.Rect(window, "HairColorRow", new Vector2(0.5f, 0.5f), Vector2.zero, PanelSize);
            hairColorRow = hairRow.gameObject.AddComponent<CanvasGroup>();
            Label(hairRow, "HairColorLabel", "creation.hair_color", top - RowStep);
            hairSwatches = Swatches(hairRow, "Hair", AppearancePalette.HairColors, top - RowStep - 18f);

            Label(window, "EyeColorLabel", "creation.eye_color", top - RowStep * 2f);
            eyeSwatches = Swatches(window, "Eye", AppearancePalette.EyeColors, top - RowStep * 2f - 18f);

            Label(window, "SkinColorLabel", "creation.skin_color", top - RowStep * 3f);
            skinSwatches = Swatches(window, "Skin", AppearancePalette.SkinTones, top - RowStep * 3f - 18f);

            var bottom = -PanelSize.y * 0.5f + 22f;
            randomButton = CreateButton(window, "Random", string.Empty, new Vector2(-70f, bottom), new Vector2(90f, 22f), "creation.random");
            startButton = CreateButton(window, "Start", string.Empty, new Vector2(46f, bottom), new Vector2(130f, 22f), "creation.start");
        }

        /// <summary>Renk seçenekleri: her biri koyu kutuda renk; seçilenin çevresinde altın çerçeve.</summary>
        private Button[] Swatches(RectTransform parent, string name, ColorOption[] options, float y)
        {
            var buttons = new Button[options.Length];
            var width = (options.Length - 1) * SwatchStep;
            for (var i = 0; i < options.Length; i++)
            {
                var center = new Vector2(-width * 0.5f + i * SwatchStep, y);
                var button = CreateButton(parent, name + i, string.Empty, center, Vector2.one * (SwatchSize + 4f));
                AddSelectionFrame(button.transform, Vector2.one * (SwatchSize + 8f));
                var fill = HudFactory.Rect(button.transform, "Color", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * SwatchSize);
                HudFactory.Fill(fill, "Fill", options[i].Swatch);
                buttons[i] = button;
            }
            return buttons;
        }

        /// <summary>Seçili seçeneğin çevresindeki altın çerçeve (arkasında, başta gizli).</summary>
        private static void AddSelectionFrame(Transform button, Vector2 size)
        {
            var frame = HudFactory.Rect(button, "Selected", new Vector2(0.5f, 0.5f), Vector2.zero, size);
            frame.SetAsFirstSibling();
            HudFactory.Fill(frame, "Gold", Gold);
            HudFactory.Fill(frame, "Gap", new Color(0.1f, 0.07f, 0.06f, 1f), 1f);
            frame.gameObject.SetActive(false);
        }

        /// <summary>label: sabit yazı (ör. ok); labelKey doluysa yazı tr.txt'den gelir.</summary>
        private Button CreateButton(RectTransform parent, string name, string label, Vector2 center, Vector2 size,
            string labelKey = null)
        {
            if (!string.IsNullOrEmpty(labelKey))
                label = labelKey;
            var rect = HudFactory.Rect(parent, name, new Vector2(0.5f, 0.5f), center, size);
            var image = rect.gameObject.AddComponent<Image>();
            if (slotSprite != null)
                HudFactory.SetSliced(image, slotSprite);
            else
                image.color = HudFactory.Panel;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.92f, 0.7f, 1f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.55f, 1f);
            button.colors = colors;
            if (!string.IsNullOrEmpty(label))
            {
                var text = HudFactory.Label(rect, "Label", font, FontSize, TextAnchor.MiddleCenter, Gold);
                Place(text.rectTransform, Vector2.zero, size);
                if (string.IsNullOrEmpty(labelKey))
                    text.text = label;
                else
                    LocalizedText.Set(text, labelKey);
            }
            return button;
        }

        private void Label(RectTransform parent, string name, string contentKey, float y) =>
            LocalizedText.Set(Ink(parent, name, string.Empty, Heading, new Vector2(0f, y), new Vector2(PanelSize.x - 92f, 10f)),
                contentKey);

        /// <summary>Parşömen üstüne mürekkeple yazı (gölgesiz).</summary>
        private Text Ink(RectTransform parent, string name, string content, Color color, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = FontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = content;
            Place(text.rectTransform, center, size);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }
    }
}
