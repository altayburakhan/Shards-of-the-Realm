using System;
using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana menü: "Başla" / "Kamp" / "Çıkış". Başla sınıf seçimini açar; açık bir sınıfa tıklayınca oyun sahnesi yüklenir.
    /// Arkada yavaşça yakınlaşıp kayan fantastik manzara, süzülen kristal kırıntıları, ateş böcekleri ve sis (MenuAmbience);
    /// solda süzülen amblem ve başlık, üstüne gelince canlanan çerçeveli düğmeler (MenuButton).
    /// Arayüzünü kendisi kurar; buton tıklamaları Awake'te bağlanır. Ekran geçişleri kısa bir kararmayla yapılır.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        public const float PanelFadeSeconds = 0.2f;
        public const float SceneFadeSeconds = 0.4f;

        [SerializeField] private string gameScenePath;
        [SerializeField] private Font font;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject classPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button storyButton;
        [SerializeField] private string introScenePath;
        [SerializeField] private Button campButton;
        [Tooltip("Demirci (SHA-100): sınıf seçilir, Kamp sahnesi Demirci penceresi açık gelir. Eski sahnelerde açılışta kurulur.")]
        [SerializeField] private Button smithyButton;
        [SerializeField] private string campScenePath;
        [SerializeField] private Button backButton;
        [SerializeField] private Button[] classCards = new Button[0];
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite emblemSprite;
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Sprite shadeSprite;
        [Tooltip("Sınıf armaları (ClassCatalog.All sırasıyla) ve kilitli sınıfın kilidi.")]
        [SerializeField] private Sprite[] classCrests = new Sprite[0];
        [SerializeField] private Sprite padlockSprite;

        private const float MenuLeft = 70f;
        private const float MenuWidth = 400f;
        private const float ButtonWidth = 300f;
        private const float ButtonHeight = 52f;
        private const int ButtonFontSize = 24;
        /// <summary>Ana menü düğmeleri (Başla, Kamp, Demirci, Hikâye, Çık): ilkinin üst kenarı ve düğmeler arası adım.</summary>
        private const float MenuButtonsTop = -330f;
        private const float MenuButtonStep = 62f;
        private const float EmblemSize = 176f;
        private const float TitleBob = 4f;
        /// <summary>Menü 1280x720 tuvalde: çizimlerin 1 pikseli 2 birim (640x360 HUD'la aynı kalınlık).</summary>
        public const float PixelScale = 2f;

        private RectTransform titleGroup;
        private Vector2 titleRest;
        private Shadow titleGlow;
        [SerializeField] private Text classTitle;

        public string GameScenePath => gameScenePath;
        public bool IsMainShown => mainPanel != null && mainPanel.activeSelf;
        public bool IsClassSelectShown => classPanel != null && classPanel.activeSelf;
        public int ClassCardCount => classCards.Length;
        public bool HasFade => fade != null;
        public bool IsFading { get; private set; }

        public bool IsCardClickable(int index) => classCards[index].interactable;

        /// <summary>Kartın bütün yazıları (ad, özellikler ya da "Yakında") alt alta.</summary>
        public string CardLabel(int index)
        {
            var lines = new List<string>();
            foreach (var text in classCards[index].GetComponentsInChildren<Text>(true))
            {
                if (!string.IsNullOrEmpty(text.text))
                    lines.Add(text.text);
            }
            return string.Join("\n", lines);
        }

        /// <summary>Sınıf kartlarının çizimleri: her sınıfın arması (ClassCatalog.All sırasıyla) ve kilit (Bind'den önce).</summary>
        public void SetClassArt(Sprite[] crests, Sprite padlock)
        {
            classCrests = crests ?? new Sprite[0];
            padlockSprite = padlock;
        }

        /// <summary>Görseller: arka plan manzarası, başlık amblemi (düğmelerde de parlar) ve düğme / pencere çerçevesi.</summary>
        public void SetArt(Sprite background, Sprite emblem, Sprite frame, Sprite shade = null)
        {
            backgroundSprite = background;
            emblemSprite = emblem;
            frameSprite = frame;
            shadeSprite = shade;
        }

        /// <summary>Soldaki karartmanın ekrana oranla genişliği.</summary>
        public const float ShadeWidth = 0.55f;

        public void Bind(string scenePath, Font labelFont = null)
        {
            gameScenePath = scenePath;
            if (labelFont != null)
                font = labelFont;
            EnsureBuilt();
            ShowMain();
        }

        /// <summary>Kamp sahnesi (kalıcı gelişimler); build ayarlarında varsa "Kamp" düğmesi görünür.</summary>
        /// <summary>"Hikâye" düğmesinin açtığı giriş sahnesi (hikâyeyi yeniden oynatır, sonra menüye döner).</summary>
        public void SetIntroScene(string scenePath) => introScenePath = scenePath;

        public Button StoryButton => storyButton;

        /// <summary>Hikâyeyi yeniden izlemek için giriş sahnesine geçer.</summary>
        public void ReplayStory()
        {
            if (string.IsNullOrEmpty(introScenePath) || IsFading)
                return;
            StoryScreen.ReplayRequested = true;
            if (Application.isPlaying)
                StartCoroutine(FadeOutAndLoad(introScenePath));
        }

        public void SetCampScene(string scenePath)
        {
            campScenePath = scenePath;
            if (campButton != null)
                campButton.gameObject.SetActive(HasCamp);
            if (smithyButton != null)
                smithyButton.gameObject.SetActive(HasCamp);
        }

        public bool HasCamp =>
            !string.IsNullOrEmpty(campScenePath) && SceneUtility.GetBuildIndexByScenePath(campScenePath) >= 0;

        public void ShowMain()
        {
            mainPanel.SetActive(true);
            classPanel.SetActive(false);
        }

        /// <summary>Sınıf seçimi neye açıldı: maceraya (karakter yaratma) mı, Kamp'a mı (her sınıfın ağacı ayrı).</summary>
        public enum ClassSelectFor
        {
            Adventure,
            Camp,
            Smithy,
        }

        public static string AdventureTitle => Loc.Get("menu.class_select");
        public static string CampTitle => Loc.Get("menu.class_select_camp");
        public static string SmithyTitle => Loc.Get("menu.class_select_smithy");
        public Button SmithyButton => smithyButton;

        public ClassSelectFor SelectFor { get; private set; } = ClassSelectFor.Adventure;

        public string ClassTitle => classTitle != null ? classTitle.text : string.Empty;

        public void ShowClassSelect() => ShowClassSelect(ClassSelectFor.Adventure);

        public void ShowClassSelect(ClassSelectFor target)
        {
            SelectFor = target;
            if (classTitle != null)
                classTitle.text = target == ClassSelectFor.Camp ? CampTitle :
                    target == ClassSelectFor.Smithy ? SmithyTitle : AdventureTitle;
            mainPanel.SetActive(false);
            classPanel.SetActive(true);
        }

        /// <summary>Sınıf seçimi sonrası açılacak sahne: maceraya karakter yaratma, Kamp'a Kamp.</summary>
        public string SceneAfterClass => SelectFor == ClassSelectFor.Adventure ? gameScenePath : campScenePath;

        /// <summary>Sınıfı seçer ve sıradaki sahneyi (karakter yaratma ya da Kamp) açar. Kilitli sınıfta bir şey olmaz.</summary>
        public bool ChooseClass(int index)
        {
            if (index < 0 || index >= ClassCatalog.All.Length || !ClassCatalog.Select(ClassCatalog.All[index].Id))
                return false;

            // Demirci: Kamp sahnesi Demirci penceresi açık gelir, kapatınca menüye dönülür.
            CampScreen.OpenSmithyOnLoad = SelectFor == ClassSelectFor.Smithy;
            if (Application.isPlaying)
                StartCoroutine(FadeOutAndLoad(SceneAfterClass));
            return true;
        }

        private IEnumerator FadeOutAndLoad(string scenePath)
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, fade.alpha, 1f, SceneFadeSeconds);
            Time.timeScale = 1f;
            SceneManager.LoadScene(scenePath);
        }

        /// <summary>Kararır, paneli değiştirir, açılır. Kararma sürerken başka geçiş başlamaz.</summary>
        private void FadeTo(Action swap)
        {
            if (!IsFading)
                StartCoroutine(FadeSwap(swap));
        }

        private IEnumerator FadeSwap(Action swap)
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, fade.alpha, 1f, PanelFadeSeconds);
            swap();
            yield return UiFactory.Fade(fade, 1f, 0f, PanelFadeSeconds);
            IsFading = false;
        }

        private void ChooseClassFaded(int index)
        {
            if (!IsFading)
                ChooseClass(index);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Awake()
        {
            EnsureBuilt();
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(() => FadeTo(() => ShowClassSelect(ClassSelectFor.Adventure)));
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(Quit);
            if (storyButton != null)
            {
                storyButton.onClick.RemoveAllListeners();
                storyButton.onClick.AddListener(ReplayStory);
            }
            if (campButton != null)
            {
                campButton.onClick.RemoveAllListeners();
                // Her sınıfın Kamp'ı ayrı: önce sınıf seçilir.
                campButton.onClick.AddListener(() =>
                {
                    if (HasCamp)
                        FadeTo(() => ShowClassSelect(ClassSelectFor.Camp));
                });
                campButton.gameObject.SetActive(HasCamp);
            }
            if (smithyButton != null)
            {
                smithyButton.onClick.RemoveAllListeners();
                smithyButton.onClick.AddListener(() =>
                {
                    if (HasCamp)
                        FadeTo(() => ShowClassSelect(ClassSelectFor.Smithy));
                });
                smithyButton.gameObject.SetActive(HasCamp);
            }
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => FadeTo(ShowMain));
            for (var i = 0; i < classCards.Length; i++)
            {
                var index = i;
                SyncClassCard(index);
                classCards[i].onClick.RemoveAllListeners();
                classCards[i].onClick.AddListener(() => ChooseClassFaded(index));
                // Fare geri çağrıları sahneye kaydedilmez: her açılışta bağlanır.
                if (classCards[i].TryGetComponent(out HoverRelay hover))
                {
                    hover.Entered = () => ShowClassDescription(index);
                    hover.Exited = () => ShowClassDescription(-1);
                }
            }
            // Sahnede kurulurken yazılan ipucu: seçili dilde yeniden.
            ShowClassDescription(-1);
            ShowMain();
        }

        // Menüye (ör. run sonundan) dönüldüğünde siyahtan açılır.
        private void Start() => StartCoroutine(FadeIn());

        private IEnumerator FadeIn()
        {
            IsFading = true;
            yield return UiFactory.Fade(fade, 1f, 0f, SceneFadeSeconds);
            IsFading = false;
        }

        // Başlık hafifçe süzülür, yazının parıltısı nefes alır.
        private void Update()
        {
            var time = Time.unscaledTime;
            if (titleGroup != null)
                titleGroup.anchoredPosition = titleRest + new Vector2(0f, Mathf.Sin(time * 0.9f) * TitleBob);
            if (titleGlow != null)
            {
                var color = titleGlow.effectColor;
                color.a = 0.35f + 0.25f * Mathf.Sin(time * 1.6f);
                titleGlow.effectColor = color;
            }
        }

        private void EnsureBuilt()
        {
            if (mainPanel != null)
            {
                // Kararmadan önce kurulmuş sahneler için.
                if (fade == null)
                    fade = UiFactory.CreateFadeOverlay(transform);
                // Demirci düğmesinden önce kurulmuş sahneler: düğme eklenir, fade'in altında kalsın.
                if (smithyButton == null)
                {
                    if (font == null)
                        font = UiFactory.DefaultFont();
                    smithyButton = CreateMenuButton((RectTransform)mainPanel.transform, "Smithy", "menu.smithy", 2);
                }
                LayoutMenuButtons();
                return;
            }

            if (font == null)
                font = UiFactory.DefaultFont();
            var root = (RectTransform)transform;

            BuildBackdrop(root);
            BuildMainPanel(root);
            BuildClassPanel(root);

            // En son eklenir ki panellerin üstünde çizilsin.
            fade = UiFactory.CreateFadeOverlay(transform);
        }

        /// <summary>Manzara (yavaşça yakınlaşıp kayar), solda okunurluk için karartma, parçacıklar ve sis.</summary>
        private void BuildBackdrop(RectTransform root)
        {
            var backdrop = HudFactory.Rect(root, "Backdrop", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(backdrop);
            var image = HudFactory.Fill(backdrop, "Background", new Color(0.05f, 0.04f, 0.08f, 1f));
            if (backgroundSprite != null)
            {
                image.sprite = backgroundSprite;
                image.color = Color.white;
            }

            // Solda okunurluk için karartma: sol kenarda koyu, sağa doğru yumuşakça kaybolur (keskin kenar yok).
            var shade = HudFactory.Fill(root, "LeftShade", shadeSprite != null ? Color.white : new Color(0.02f, 0.01f, 0.04f, 0.45f));
            shade.sprite = shadeSprite;
            shade.rectTransform.anchorMax = new Vector2(ShadeWidth, 1f);

            var ambienceRect = HudFactory.Rect(root, "Ambience", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(ambienceRect);
            ambienceRect.gameObject.AddComponent<MenuAmbience>().Bind(backdrop);
        }

        /// <summary>Solda amblem, başlık, alt yazı ve düğmeler.</summary>
        private void BuildMainPanel(RectTransform root)
        {
            var panel = HudFactory.Rect(root, "MainPanel", new Vector2(0f, 0.5f), new Vector2(MenuLeft, 0f), new Vector2(MenuWidth, 600f));
            mainPanel = panel.gameObject;

            titleGroup = HudFactory.Rect(panel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(MenuWidth, 300f));
            titleRest = titleGroup.anchoredPosition;
            // Logo: kristal amblem, hemen altında büyük "Shards", onun altında küçük "of the Realm" (tek bir bütün).
            if (emblemSprite != null)
            {
                var emblem = HudFactory.Icon(titleGroup, "Emblem", emblemSprite, Vector2.one * EmblemSize);
                Place(emblem.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), Vector2.one * EmblemSize);
            }
            var title = LogoLine(titleGroup, "Name", "game.title_1", 48, -EmblemSize - 6f, 52f);
            titleGlow = title.gameObject.AddComponent<Shadow>();
            titleGlow.effectColor = new Color(0.75f, 0.45f, 1f, 0.5f);
            titleGlow.effectDistance = new Vector2(0f, -4f);
            LogoLine(titleGroup, "Subtitle", "game.title_2", 24, -EmblemSize - 62f, 28f);

            startButton = CreateMenuButton(panel, "Start", "menu.start", 0);
            campButton = CreateMenuButton(panel, "Camp", "menu.camp", 1);
            smithyButton = CreateMenuButton(panel, "Smithy", "menu.smithy", 2);
            storyButton = CreateMenuButton(panel, "Story", "menu.story", 3);
            quitButton = CreateMenuButton(panel, "Quit", "menu.quit", 4);
        }

        /// <summary>Düğmeleri sırasıyla dizer (sahnede eski yerlerinde kayıtlı olabilirler).</summary>
        private void LayoutMenuButtons()
        {
            var order = new[] { startButton, campButton, smithyButton, storyButton, quitButton };
            for (var i = 0; i < order.Length; i++)
            {
                if (order[i] != null)
                    ((RectTransform)order[i].transform).anchoredPosition = MenuButtonPosition(i);
            }
        }

        private static Vector2 MenuButtonPosition(int index) => new Vector2(0f, MenuButtonsTop - index * MenuButtonStep);

        private const float CardWidth = 280f;
        private const float CardHeight = 196f;
        private const float CardGap = 24f;
        private const float CrestSize = 128f;
        // Pencere ve ayrıntı kutusu (1280x720 tuval): kartlar üstte, altında iki sütunlu ayrıntı, en altta Geri.
        private static readonly Vector2 ClassPanelSize = new Vector2(1120f, 700f);
        private const float CardsCenterY = 184f;
        private static readonly Vector2 DetailBoxSize = new Vector2(1040f, 356f);
        private const float DetailBoxCenterY = -106f;
        private const float DetailPad = 24f;
        private const float LeftColumnWidth = 420f;
        private const float ColumnGap = 40f;
        private const float ColumnsTop = 92f;
        public static string DescriptionHint => Loc.Get("menu.class_hint");
        private static readonly Color CardGold = new Color(1f, 0.85f, 0.4f);
        private static readonly Color DescriptionColor = new Color(0.9f, 0.86f, 0.78f);
        private static readonly Color RoleColor = new Color(0.66f, 0.61f, 0.58f);
        private static readonly Color FeatureColor = new Color(0.78f, 0.69f, 1f);
        private static readonly Color LockedCrest = new Color(0.16f, 0.13f, 0.2f, 1f);
        /// <summary>Kartın koyu zemini: şeridin rengi buna doğru koyulaşır.</summary>
        private static readonly Color CardShade = new Color(0.08f, 0.06f, 0.1f, 1f);

        // Ayrıntı kutusu: başlık (ad ya da "üstüne gel"), rol, solda genel bakış ve kontroller, sağda sınıf özelliği.
        [SerializeField] private Text classDescription;
        [SerializeField] private Text classRole;
        [SerializeField] private Text classOverview;
        [SerializeField] private Text classControlsTitle;
        [SerializeField] private Text classControls;
        [SerializeField] private Text classFeatureTitle;
        [SerializeField] private Text classFeature;
        [SerializeField] private GameObject classColumns;

        /// <summary>Ayrıntı kutusunun bütün yazısı (başlık, rol, sütunlar).</summary>
        public string ClassDescriptionText
        {
            get
            {
                var parts = new List<string>();
                foreach (var text in new[] { classDescription, classRole, classOverview, classControlsTitle, classControls, classFeatureTitle, classFeature })
                {
                    if (text != null && text.isActiveAndEnabled && !string.IsNullOrEmpty(text.text))
                        parts.Add(text.text);
                }
                return string.Join("\n", parts);
            }
        }

        /// <summary>
        /// Kartın üstüne gelindi (-1: ayrıldı): altta sınıfın adı, rolü, genel bakışı, kontrolleri ve sınıf özelliği.
        /// Kilitli sınıfta yalnız adı ve "Yakında". Telefonda fare olmadığı için ayrılınca ilk açık sınıf yazar.
        /// </summary>
        public void ShowClassDescription(int index)
        {
            if (classDescription == null)
                return;
            if ((index < 0 || index >= ClassCatalog.All.Length) && Core.PlatformInfo.IsMobile)
                index = System.Array.FindIndex(ClassCatalog.All, option => option.Unlocked);
            if (index < 0 || index >= ClassCatalog.All.Length)
            {
                classDescription.text = $"<color=#9a8f86>{DescriptionHint}</color>";
                SetDetails(string.Empty, false);
                return;
            }
            var option = ClassCatalog.All[index];
            classDescription.text = $"<color=#ffd966>{option.Name}</color>";
            if (!option.HasDetails)
            {
                SetDetails(option.Description, false);
                return;
            }
            SetDetails(option.Detail("role"), true);
            var touch = Core.PlatformInfo.IsMobile;
            classOverview.text = option.Detail("overview");
            classControlsTitle.text = Loc.Get("class.controls_title");
            classControls.text = option.Detail("controls", touch);
            classFeatureTitle.text = option.Detail("feature_title");
            classFeature.text = option.Detail("feature", touch);
        }

        private void SetDetails(string role, bool columns)
        {
            if (classRole != null)
                classRole.text = role;
            if (classColumns != null)
                classColumns.SetActive(columns);
        }

        /// <summary>Ortada çerçeveli pencere: sınıf kartları, altında iki sütunlu ayrıntı kutusu ve Geri.</summary>
        private void BuildClassPanel(RectTransform root)
        {
            var panel = HudFactory.Rect(root, "ClassPanel", new Vector2(0.5f, 0.5f), Vector2.zero, ClassPanelSize);
            classPanel = panel.gameObject;
            if (frameSprite != null)
                HudFactory.Sliced(panel, "Frame", frameSprite, false, PixelScale);
            else
                HudFactory.Frame(panel);
            var dim = HudFactory.Fill(panel, "Dim", new Color(0.03f, 0.02f, 0.05f, 0.75f), 6f);
            dim.raycastTarget = false;

            var title = HudFactory.Label(panel, "Title", font, 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f));
            title.text = AdventureTitle;
            classTitle = title;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(600f, 30f));

            classCards = new Button[ClassCatalog.All.Length];
            for (var i = 0; i < classCards.Length; i++)
            {
                var x = (i - (classCards.Length - 1) / 2f) * (CardWidth + CardGap);
                classCards[i] = BuildClassCard(panel, i, new Vector2(x, CardsCenterY));
            }

            BuildDetailBox(panel);

            backButton = CreateFramedButton(panel, "Back", "common.back", 16, new Vector2(0.5f, 0f), new Vector2(0f, 16f),
                new Vector2(160f, 40f));
        }

        /// <summary>Kartların altındaki ayrıntı kutusu: fare bir kartın üstündeyken onun ayrıntıları.</summary>
        private void BuildDetailBox(RectTransform panel)
        {
            var box = HudFactory.Rect(panel, "Description", new Vector2(0.5f, 0.5f), new Vector2(0f, DetailBoxCenterY), DetailBoxSize);
            var boxFill = HudFactory.Fill(box, "Background", new Color(0.06f, 0.04f, 0.09f, 0.82f), 2f);
            boxFill.raycastTarget = false;
            if (frameSprite != null)
                HudFactory.Sliced(box, "Frame", frameSprite, false, PixelScale);

            var inner = DetailBoxSize.x - 2f * DetailPad;
            classDescription = DetailLabel(box, "Header", 24, TextAnchor.MiddleCenter, DescriptionColor,
                new Vector2(0f, -14f), new Vector2(inner, 30f));
            classDescription.supportRichText = true;
            classRole = DetailLabel(box, "Role", 16, TextAnchor.MiddleCenter, RoleColor, new Vector2(0f, -48f), new Vector2(inner, 22f));

            var columns = HudFactory.Rect(box, "Columns", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            columns.anchorMin = Vector2.zero;
            columns.anchorMax = Vector2.one;
            columns.offsetMin = columns.offsetMax = Vector2.zero;
            classColumns = columns.gameObject;
            var rule = HudFactory.Fill(columns, "Rule", new Color(1f, 0.85f, 0.4f, 0.3f));
            rule.raycastTarget = false;
            Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(inner, 2f));
            var split = HudFactory.Fill(columns, "Split", new Color(1f, 0.85f, 0.4f, 0.18f));
            split.raycastTarget = false;
            var splitX = -DetailBoxSize.x / 2f + DetailPad + LeftColumnWidth + ColumnGap / 2f;
            var columnHeight = DetailBoxSize.y - ColumnsTop - 14f;
            Place(split.rectTransform, new Vector2(0.5f, 1f), new Vector2(splitX, -ColumnsTop), new Vector2(2f, columnHeight));

            // Sol sütun: genel bakış, altında kontroller.
            var leftX = -DetailBoxSize.x / 2f + DetailPad + LeftColumnWidth / 2f;
            classOverview = DetailLabel(columns, "Overview", 14, TextAnchor.UpperLeft, DescriptionColor,
                new Vector2(leftX, -ColumnsTop), new Vector2(LeftColumnWidth, 120f));
            classControlsTitle = DetailLabel(columns, "ControlsTitle", 16, TextAnchor.UpperLeft, CardGold,
                new Vector2(leftX, -ColumnsTop - 124f), new Vector2(LeftColumnWidth, 22f));
            classControls = DetailLabel(columns, "Controls", 14, TextAnchor.UpperLeft, DescriptionColor,
                new Vector2(leftX, -ColumnsTop - 150f), new Vector2(LeftColumnWidth, 80f));

            // Sağ sütun: sınıf özelliği.
            var rightWidth = inner - LeftColumnWidth - ColumnGap;
            var rightX = DetailBoxSize.x / 2f - DetailPad - rightWidth / 2f;
            classFeatureTitle = DetailLabel(columns, "FeatureTitle", 16, TextAnchor.UpperLeft, FeatureColor,
                new Vector2(rightX, -ColumnsTop), new Vector2(rightWidth, 22f));
            classFeature = DetailLabel(columns, "Feature", 14, TextAnchor.UpperLeft, DescriptionColor,
                new Vector2(rightX, -ColumnsTop - 28f), new Vector2(rightWidth, columnHeight - 28f));
            ShowClassDescription(-1);
        }

        private Text DetailLabel(RectTransform parent, string name, int size, TextAnchor anchor, Color color, Vector2 position,
            Vector2 dimensions)
        {
            var label = HudFactory.Label(parent, name, font, size, anchor, color);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.22f;
            Place(label.rectTransform, new Vector2(0.5f, 1f), position, dimensions);
            return label;
        }

        /// <summary>
        /// Sınıf kartı: sınıf renginde şeritte arma, altında adı. Kilitli sınıfta arma kararır, üstünde kilit.
        /// Üstüne gelince kart büyür, adı parlar ve açıklaması alttaki kutuda yazar.
        /// </summary>
        private Button BuildClassCard(RectTransform panel, int index, Vector2 position)
        {
            var option = ClassCatalog.All[index];
            var card = CreateFramedButton(panel, "Class_" + option.Id, string.Empty, 16, new Vector2(0.5f, 0.5f), position,
                new Vector2(CardWidth, CardHeight));
            card.interactable = option.Unlocked;
            var rect = (RectTransform)card.transform;
            // Kilitli kart da fareyi yakalasın (açıklaması görünsün).
            card.gameObject.AddComponent<HoverRelay>();

            var band = HudFactory.Fill(rect, "Band", Color.Lerp(CardShade, option.Accent, option.Unlocked ? 0.42f : 0.16f));
            band.raycastTarget = false;
            Place(band.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(CardWidth - 16f, CrestSize + 12f));

            var crestSprite = index < classCrests.Length ? classCrests[index] : null;
            var crest = HudFactory.Icon(rect, "Crest", crestSprite, Vector2.one * CrestSize);
            crest.enabled = crestSprite != null;
            Place(crest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), Vector2.one * CrestSize);
            if (!option.Unlocked)
            {
                crest.color = LockedCrest;
                if (padlockSprite != null)
                {
                    var padlock = HudFactory.Icon(rect, "Padlock", padlockSprite, Vector2.one * 64f);
                    Place(padlock.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f - (CrestSize - 64f) / 2f),
                        Vector2.one * 64f);
                }
            }

            // Ad: MenuButton üstüne gelince altına boyar.
            var name = HudFactory.Label(rect, "Name", font, 24, TextAnchor.MiddleCenter, CardGold);
            LocalizedText.Set(name, option.NameKey);
            Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -CrestSize - 36f), new Vector2(CardWidth, 30f));
            var outline = name.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
            if (!option.Unlocked)
                name.color = new Color(0.55f, 0.5f, 0.5f);

            if (card.TryGetComponent(out MenuButton hover))
                hover.Configure(option.Unlocked ? name : null, null);
            return card;
        }

        /// <summary>
        /// Sahnede kayıtlı kartı kataloğa uydurur: sahne bir sınıf kilitliyken kurulduysa (ör. büyücü açılmadan önce)
        /// kart tıklanamaz ve kilitli kalırdı. Açık sınıfta kilit gizlenir, arma ve ad renklenir, kart tıklanır.
        /// </summary>
        private void SyncClassCard(int index)
        {
            var card = classCards[index];
            if (card == null || index >= ClassCatalog.All.Length)
                return;
            var option = ClassCatalog.All[index];
            card.interactable = option.Unlocked;
            var rect = card.transform;
            var padlock = rect.Find("Padlock");
            if (padlock != null)
                padlock.gameObject.SetActive(!option.Unlocked);
            if (rect.Find("Band") is Transform band && band.TryGetComponent(out Image bandImage))
                bandImage.color = Color.Lerp(CardShade, option.Accent, option.Unlocked ? 0.42f : 0.16f);
            if (rect.Find("Crest") is Transform crestT && crestT.TryGetComponent(out Image crest))
            {
                if (crest.sprite == null && index < classCrests.Length && classCrests[index] != null)
                    crest.sprite = classCrests[index];
                crest.enabled = crest.sprite != null;
                crest.color = option.Unlocked ? Color.white : LockedCrest;
            }
            if (rect.Find("Name") is Transform nameT && nameT.TryGetComponent(out Text name))
            {
                name.color = option.Unlocked ? CardGold : new Color(0.55f, 0.5f, 0.5f);
                if (card.TryGetComponent(out MenuButton hover))
                    hover.Configure(option.Unlocked ? name : null, null);
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>Logonun bir satırı: altın yazı, koyu kalın dış çizgi; top: grubun üstünden aşağı.</summary>
        private Text LogoLine(RectTransform group, string name, string textKey, int size, float top, float height)
        {
            var label = HudFactory.Label(group, name, font, size, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f));
            LocalizedText.Set(label, textKey);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(MenuWidth, height));
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        private Button CreateMenuButton(RectTransform panel, string name, string labelKey, int index) =>
            CreateFramedButton(panel, name, labelKey, ButtonFontSize, new Vector2(0.5f, 1f),
                MenuButtonPosition(index), new Vector2(ButtonWidth, ButtonHeight));

        /// <summary>labelKey: tr.txt anahtarı (boşsa yazısız düğme).</summary>
        private Button CreateFramedButton(RectTransform parent, string name, string labelKey, int size, Vector2 anchor,
            Vector2 position, Vector2 dimensions)
        {
            var button = MenuWidgets.FramedButton(parent, name, string.Empty, font, size, frameSprite, emblemSprite, PixelScale,
                anchor, position, dimensions, dimensions.y <= ButtonHeight);
            if (!string.IsNullOrEmpty(labelKey))
                LocalizedText.Set(button, labelKey);
            return button;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
