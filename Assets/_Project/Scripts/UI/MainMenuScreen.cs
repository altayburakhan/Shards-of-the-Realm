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
    public partial class MainMenuScreen : MonoBehaviour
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
        [Tooltip("Jenerik: sağ alt köşede küçük tablet. Eski sahnelerde açılışta kurulur.")]
        [SerializeField] private Button creditsButton;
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
        private const float ButtonWidth = 320f;
        private const float ButtonHeight = 56f;
        private const int ButtonFontSize = 24;
        /// <summary>Ana menü düğmeleri (Başla, Kamp, Demirci, Hikâye, Çık): ilkinin üst kenarı ve düğmeler arası adım.</summary>
        private const float MenuButtonsTop = -320f;
        private const float MenuButtonStep = 64f;
        public const string ArtResources = "MainMenu/";
        /// <summary>Sancakların sınıf sırası (ClassCatalog.All): Resources/MainMenu/banner_&lt;id&gt;.</summary>
        public static readonly string[] BannerIds = { "warrior", "mage", "ranger" };
        // Arka plandaki büyük kristalin çizimdeki yeri (0..1, sol alttan): düğmenin üstüne gelince nabız gibi atar.
        private static readonly Vector2 CrystalSpot = new Vector2(0.648f, 0.667f);
        private static readonly Color CrystalViolet = new Color(0.78f, 0.55f, 1f);

        // Kodla kurulup sahneye kaydedilen görseller; kodla çizilen parıltı sahneye kaydedilmez, Awake'te yeniden takılır.
        [SerializeField] private Sprite tabletSprite;
        [SerializeField] private Sprite[] bannerSprites = new Sprite[0];
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Image crystalGlow;
        [SerializeField] private Image emblemGlow;
        [SerializeField] private Image[] sparkles = new Image[0];
        [SerializeField] private RectTransform[] bannerCloths = new RectTransform[0];
        [SerializeField] private List<Image> glowImages = new List<Image>();
        private MenuButton[] menuHovers = new MenuButton[0];
        private MenuButton[] bannerHovers = new MenuButton[0];
        private float crystalHover;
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
        public bool IsCreditsShown => credits != null;
        public Button CreditsButton => creditsButton;
        private CreditsRoll credits;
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
            CloseCreditsNow();
            // Telefonda (dik) ana ekran yerine geçer (SHA-166).
            var mobileHome = home != null;
            mainPanel.SetActive(!mobileHome);
            classPanel.SetActive(false);
            if (creditsButton != null)
                creditsButton.gameObject.SetActive(!mobileHome);
            if (mobileHome)
            {
                home.gameObject.SetActive(true);
                RefreshGold();
            }
        }

        /// <summary>Jenerik: menü manzarası perdenin ardında kalır, yazılar akar (CreditsRoll). Esc / Geri menüye döner.</summary>
        public void ShowCredits()
        {
            CloseCreditsNow();
            mainPanel.SetActive(false);
            classPanel.SetActive(false);
            creditsButton.gameObject.SetActive(false);
            if (home != null)
                home.gameObject.SetActive(false);
            // Kararma perdesinin altında açılsın.
            credits = CreditsRoll.Open((RectTransform)transform, emblemSprite, () => FadeTo(ShowMain));
            credits.transform.SetSiblingIndex(fade != null ? fade.transform.GetSiblingIndex() : transform.childCount - 1);
            var back = CreateTabletButton(credits.Chrome, "Back", "common.back", 18, new Vector2(0f, 1f),
                new Vector2(24f, -20f), new Vector2(190f, 48f));
            back.onClick.AddListener(() => FadeTo(ShowMain));
        }

        private void CloseCreditsNow()
        {
            if (credits == null)
                return;
            Destroy(credits.gameObject);
            credits = null;
        }

        /// <summary>Sağ alt köşede küçük tablet düğme: Jenerik.</summary>
        private Button CreateCreditsButton(RectTransform root)
        {
            var button = CreateTabletButton(root, "Credits", "credits.button", 18, new Vector2(1f, 0f),
                new Vector2(-24f, 20f), new Vector2(236f, 48f));
            return button;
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
            if (creditsButton != null)
                creditsButton.gameObject.SetActive(false);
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
            if (Core.PlatformInfo.IsPortrait)
            {
                ApplyPortraitLayout();
                BuildHome();
            }
            foreach (var glow in glowImages)
                if (glow != null)
                    glow.sprite = PixelSprites.Glow;
            EnsureBestiaryButton();
            LayoutMenuButtons();
            menuHovers = System.Array.ConvertAll(new[] { startButton, campButton, smithyButton, storyButton, bestiaryButton, quitButton, creditsButton },
                b => b != null ? b.GetComponent<MenuButton>() : null);
            bannerHovers = System.Array.ConvertAll(classCards, c => c != null ? c.GetComponent<MenuButton>() : null);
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
            creditsButton.onClick.RemoveAllListeners();
            creditsButton.onClick.AddListener(() => FadeTo(ShowCredits));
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
            // Telefonda ilk açılışta veri paylaşımı onayı (SHA-128); tanıtım cevaptan sonra.
            if (ConsentPrompt.ShowIfNeeded((RectTransform)transform, font, TryStartTour))
                yield break;
            // İlk koşudan dönüşte Kamp ve Demirci tanıtımı (SHA-208).
            TryStartTour();
        }

        // Başlık hafifçe süzülür, yazının parıltısı nefes alır.
        private void Update()
        {
            var time = Time.unscaledTime;
            TickTour(time);
            if (titleGroup != null)
                titleGroup.anchoredPosition = titleRest + new Vector2(0f, Mathf.Sin(time * 0.9f) * TitleBob);
            if (titleGlow != null)
            {
                var color = titleGlow.effectColor;
                color.a = 0.35f + 0.25f * Mathf.Sin(time * 1.6f);
                titleGlow.effectColor = color;
            }
            UpdateCrystal(time);
            UpdateLogo(time);
            UpdateBanners(time);
            UpdateHome(time);
            // Kolun B'si / Esc sınıf seçiminden ana menüye döner (jenerik kendi tuşlarını okur).
            if (Application.isPlaying && IsClassSelectShown && credits == null && UiInput.BackPressed &&
                !MenuSettings.BlocksBack)
                FadeTo(ShowMain);
        }

        // Bir menü düğmesinin üstüne gelince gökteki kristal nabız gibi atar; boşta yavaşça nefes alır.
        private void UpdateCrystal(float time)
        {
            if (crystalGlow == null)
                return;
            var hovered = false;
            foreach (var hover in menuHovers)
                hovered |= hover != null && hover.IsHovered && hover.isActiveAndEnabled;
            crystalHover = Mathf.MoveTowards(crystalHover, hovered ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            var alpha = 0.18f + 0.07f * Mathf.Sin(time * 1.1f) + crystalHover * (0.45f + 0.2f * Mathf.Sin(time * 5f));
            crystalGlow.color = WithAlpha(CrystalViolet, alpha);
            crystalGlow.rectTransform.localScale = Vector3.one * (1f + 0.12f * crystalHover + 0.03f * Mathf.Sin(time * 1.1f));
        }

        // Amblemin arkasındaki parıltı nefes alır; çevresinde yıldızcıklar sırayla pırıldar.
        private void UpdateLogo(float time)
        {
            if (emblemGlow != null)
            {
                emblemGlow.color = WithAlpha(CrystalViolet, 0.32f + 0.14f * Mathf.Sin(time * 1.6f));
                emblemGlow.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(time * 1.6f));
            }
            for (var i = 0; i < sparkles.Length; i++)
            {
                if (sparkles[i] == null)
                    continue;
                var phase = Mathf.Sin(time * (1.3f + i * 0.17f) + i * 2.1f);
                var twinkle = Mathf.Pow(Mathf.Max(0f, phase), 6f);
                sparkles[i].color = WithAlpha(Color.white, twinkle);
                sparkles[i].rectTransform.localScale = Vector3.one * (0.5f + twinkle);
            }
        }

        // Sancaklar rüzgârda üstten asılı salınır; üstüne gelinen daha çok dalgalanır.
        private void UpdateBanners(float time)
        {
            for (var i = 0; i < bannerCloths.Length; i++)
            {
                if (bannerCloths[i] == null)
                    continue;
                var hovered = i < bannerHovers.Length && bannerHovers[i] != null && bannerHovers[i].IsHovered &&
                    classCards[i].interactable;
                var amplitude = hovered ? 3.2f : 1.2f;
                var angle = Mathf.Sin(time * 1.3f + i * 1.9f) * amplitude + Mathf.Sin(time * 2.9f + i) * 0.4f;
                bannerCloths[i].localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        /// <summary>Dik ekranda menü düğmeleri ortada ve bu kat büyük.</summary>
        public const float PortraitMenuScale = 1.3f;
        /// <summary>Dik ekranda menünün dikey yeri (ekran yüksekliği oranı; kristal üstte görünsün).</summary>
        public const float PortraitMenuY = 0.4f;
        /// <summary>Dik ekranda sınıf açıklama kutusu bu kat büyük.</summary>
        public const float PortraitDetailScale = 1.2f;

        /// <summary>
        /// Dik ekran düzeni (SHA-142): manzara bozulmadan ekranı kaplar (kristal ortada), menü ortada ve büyük; sınıf
        /// seçiminde sancaklar üstte ortalı, açıklama kutusu altlarında.
        /// </summary>
        private void ApplyPortraitLayout()
        {
            var root = (RectTransform)transform;
            var backdrop = root.Find("Backdrop") as RectTransform;
            var background = backdrop != null ? backdrop.Find("Background") as RectTransform : null;
            if (background != null && backgroundSprite != null)
            {
                // Manzarayı oranını koruyarak dolduracak kadar büyüt; kristal ekranın ortasına gelsin.
                background.pivot = new Vector2(CrystalSpot.x, 0.5f);
                var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
                if (crystalGlow != null)
                {
                    crystalGlow.rectTransform.SetParent(background, false);
                    crystalGlow.rectTransform.anchorMin = crystalGlow.rectTransform.anchorMax = CrystalSpot;
                    crystalGlow.rectTransform.anchoredPosition = Vector2.zero;
                }
            }
            var shade = root.Find("LeftShade");
            if (shade != null)
                shade.gameObject.SetActive(false);

            if (mainPanel != null)
            {
                var panel = (RectTransform)mainPanel.transform;
                panel.anchorMin = panel.anchorMax = new Vector2(0.5f, PortraitMenuY);
                panel.pivot = new Vector2(0.5f, 0.5f);
                panel.anchoredPosition = Vector2.zero;
                panel.localScale = Vector3.one * PortraitMenuScale;
            }

            if (classPanel == null)
                return;
            var classRoot = (RectTransform)classPanel.transform;
            if (classTitle != null)
            {
                var title = classTitle.rectTransform;
                title.anchoredPosition = new Vector2(0f, title.anchoredPosition.y - 40f);
            }
            for (var i = 0; i < classCards.Length; i++)
            {
                var card = (RectTransform)classCards[i].transform;
                var x = (i - (classCards.Length - 1) / 2f) * (BannerSize.x + BannerGap);
                card.anchoredPosition = new Vector2(x, BannerTop - 40f);
            }
            if (classRoot.Find("Description") is RectTransform box)
            {
                box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
                box.pivot = new Vector2(0.5f, 1f);
                box.localScale = Vector3.one * PortraitDetailScale;
                box.anchoredPosition = new Vector2(0f, BannerTop - 40f - BannerSize.y - 36f);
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
                if (creditsButton == null)
                {
                    if (font == null)
                        font = UiFactory.DefaultFont();
                    creditsButton = CreateCreditsButton((RectTransform)mainPanel.transform.parent);
                    // Kararma perdesi en üstte kalsın.
                    if (fade != null)
                        fade.transform.SetAsLastSibling();
                }
                EnsureBestiaryButton();
                LayoutMenuButtons();
                return;
            }

            if (font == null)
                font = UiFactory.DefaultFont();
            var root = (RectTransform)transform;
            tabletSprite = Resources.Load<Sprite>(ArtResources + "menu_tablet");
            bannerSprites = System.Array.ConvertAll(BannerIds, id => Resources.Load<Sprite>(ArtResources + "banner_" + id));
            panelSprite = Resources.Load<Sprite>(CampScreen.SmithyResources + "smithy_panel");
            glowImages.Clear();

            BuildBackdrop(root);
            BuildMainPanel(root);
            BuildClassPanel(root);
            creditsButton = CreateCreditsButton(root);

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
            // Kristalin üstünde nabız gibi atan mor ışık (manzarayla birlikte kayar).
            crystalGlow = Glow(backdrop, "CrystalGlow", new Vector2(540f, 540f));
            crystalGlow.rectTransform.anchorMin = crystalGlow.rectTransform.anchorMax = CrystalSpot;
            crystalGlow.rectTransform.anchoredPosition = Vector2.zero;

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
            emblemGlow = Glow(titleGroup, "EmblemGlow", Vector2.one * EmblemSize * 1.7f);
            Place(emblemGlow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, EmblemSize * 0.35f), Vector2.one * EmblemSize * 1.7f);
            if (emblemSprite != null)
            {
                var emblem = HudFactory.Icon(titleGroup, "Emblem", emblemSprite, Vector2.one * EmblemSize);
                Place(emblem.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), Vector2.one * EmblemSize);
            }
            // Amblemin ve yazının çevresinde sırayla pırıldayan yıldızcıklar (45° döndürülmüş küçük kareler).
            var sparkleSpots = new[]
            {
                new Vector2(-70f, -30f), new Vector2(66f, -52f), new Vector2(-52f, -128f), new Vector2(80f, -150f),
                new Vector2(-150f, -200f), new Vector2(150f, -222f), new Vector2(-8f, -14f),
            };
            sparkles = new Image[sparkleSpots.Length];
            for (var i = 0; i < sparkleSpots.Length; i++)
            {
                var sparkle = HudFactory.Fill(titleGroup, "Sparkle" + i, Color.clear);
                Place(sparkle.rectTransform, new Vector2(0.5f, 1f), sparkleSpots[i], Vector2.one * (i % 3 == 0 ? 8f : 6f));
                sparkle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                sparkle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                sparkle.raycastTarget = false;
                sparkles[i] = sparkle;
            }
            // Gotik başlık fontu (Jacquard 12): 96 puntoda her harf pikseli üç sanat pikseli, 32'de bir.
            var title = LogoLine(titleGroup, "Name", "game.title_1", 96, -EmblemSize + 2f, 92f);
            titleGlow = title.gameObject.AddComponent<Shadow>();
            titleGlow.effectColor = new Color(0.75f, 0.45f, 1f, 0.5f);
            titleGlow.effectDistance = new Vector2(0f, -4f);
            var subtitle = LogoLine(titleGroup, "Subtitle", "game.title_2", 40, -EmblemSize - 84f, 44f);
            PixelTextEffect.ApplyGradient(subtitle, new Color(0.97f, 0.93f, 1f), new Color(0.74f, 0.64f, 0.9f));

            startButton = CreateMenuButton(panel, "Start", "menu.start", 0);
            campButton = CreateMenuButton(panel, "Camp", "menu.camp", 1);
            smithyButton = CreateMenuButton(panel, "Smithy", "menu.smithy", 2);
            storyButton = CreateMenuButton(panel, "Story", "menu.story", 3);
            quitButton = CreateMenuButton(panel, "Quit", "menu.quit", 5);
            EnsureBestiaryButton();
        }

        /// <summary>
        /// Canavar Ansiklopedisi düğmesi (SHA-212): Hikâye ile Çık arasında. Çalışma anında kurulur (sahnede kayıtlı
        /// değilse); sahnede aynı adla varsa o kullanılır.
        /// </summary>
        private void EnsureBestiaryButton()
        {
            if (bestiaryButton != null || mainPanel == null && quitButton == null)
                return;
            var panel = (RectTransform)(mainPanel != null ? mainPanel.transform : quitButton.transform.parent);
            var existing = panel.Find("Bestiary");
            bestiaryButton = existing != null ? existing.GetComponent<Button>() : null;
            if (bestiaryButton == null)
            {
                if (font == null)
                    font = UiFactory.DefaultFont();
                bestiaryButton = CreateMenuButton(panel, "Bestiary", "menu.bestiary", 4);
            }
            bestiaryButton.onClick.RemoveAllListeners();
            bestiaryButton.onClick.AddListener(() => BestiaryScreen.Open());
        }

        private Button bestiaryButton;

        /// <summary>Düğmeleri sırasıyla dizer (sahnede eski yerlerinde kayıtlı olabilirler).</summary>
        private void LayoutMenuButtons()
        {
            var order = new[] { startButton, campButton, smithyButton, storyButton, bestiaryButton, quitButton };
            for (var i = 0; i < order.Length; i++)
            {
                if (order[i] != null)
                    ((RectTransform)order[i].transform).anchoredPosition = MenuButtonPosition(i);
            }
        }

        private static Vector2 MenuButtonPosition(int index) => new Vector2(0f, MenuButtonsTop - index * MenuButtonStep);

        // Sınıf seçimi (1280x720 tuval): üstte başlık, üç sancak (çizim 80x128, 2,5 kat), altında ayrıntı kutusu.
        private static readonly Vector2 BannerSize = new Vector2(200f, 320f);
        private const float BannerGap = 24f;
        private const float BannerTop = -164f;
        private const float BannerCrestSize = 96f;
        private const float BannerCrestTop = 62f;
        private const float BannerNameTop = 182f;
        // Ayrıntı paneli sağda, uzun; sancaklar solda kalan alanın ortasında.
        private static readonly Vector2 DetailBoxSize = new Vector2(600f, 644f);
        private const float DetailBoxRight = -24f;
        private const float DetailBoxY = -32f;
        private const float DetailPad = 38f;
        private const float ColumnsTop = 118f;
        private const float SectionGap = 12f;
        // Ayrıntı yazıları: bu puntodan başlar, kutuya sığana dek küçülür (LayoutDetails); bölüm başlıkları biraz büyük.
        private const int DetailBodySize = 12;
        private const int DetailMinSize = 8;
        private const int DetailHeadingExtra = 3;
        private const float DetailBottomPad = 34f;
        private const float RoleTop = 70f;
        /// <summary>Sancak grubunun merkezi (x): ekranın ayrıntı panelinden kalan sol kısmının ortası.</summary>
        private static float BannersCenterX => -(DetailBoxSize.x - DetailBoxRight) * 0.5f;
        /// <summary>Ayrıntı kutusunun demir çerçevesi: çizimin 1 pikseli 1 birim (Demirci panelleriyle aynı).</summary>
        private const float PanelPixelScale = 1f;
        public static string DescriptionHint => string.Empty;
        private static readonly Color CardGold = new Color(1f, 0.85f, 0.4f);
        private static readonly Color DescriptionColor = new Color(0.9f, 0.86f, 0.78f);
        private static readonly Color RoleColor = new Color(0.66f, 0.61f, 0.58f);
        private static readonly Color FeatureColor = new Color(0.78f, 0.69f, 1f);
        private static readonly Color LockedCrest = new Color(0.16f, 0.13f, 0.2f, 1f);
        /// <summary>Sancak çizimi yoksa kumaşın koyu zemini: sınıf rengi buna doğru koyulaşır.</summary>
        private static readonly Color CardShade = new Color(0.08f, 0.06f, 0.1f, 1f);
        private static readonly Color LockedBanner = new Color(0.4f, 0.38f, 0.45f, 1f);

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
                classDescription.text = string.Empty;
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
            LayoutDetails();
        }

        /// <summary>
        /// Bölümleri yazılarının boyuna göre alt alta dizer (sınıftan sınıfa uzunluk değişir). Kutuya sığmazsa yazılar
        /// bir punto küçülerek yeniden dizilir; en uzun sınıf da çerçevenin içinde kalır.
        /// </summary>
        private void LayoutDetails()
        {
            for (var size = DetailBodySize; size >= DetailMinSize; size--)
            {
                foreach (var body in new[] { classRole, classOverview, classControls, classFeature })
                    if (body != null)
                        body.fontSize = size;
                foreach (var heading in new[] { classControlsTitle, classFeatureTitle })
                    if (heading != null)
                        heading.fontSize = size + DetailHeadingExtra;
                if (PlaceDetails() <= DetailBoxSize.y - DetailBottomPad)
                    return;
            }
        }

        /// <summary>Bölümleri alt alta koyar; en alttaki yazının kutunun üstünden derinliğini döner.</summary>
        private float PlaceDetails()
        {
            if (classRole != null)
            {
                // Rol iki satıra kırılabilir: başlığın altından aşağı doğru yazılır, başlıkla çakışmaz.
                classRole.alignment = TextAnchor.UpperCenter;
                var role = classRole.rectTransform;
                role.anchoredPosition = new Vector2(role.anchoredPosition.x, -RoleTop);
            }
            var y = -ColumnsTop;
            foreach (var (text, gapAfter) in new[]
            {
                (classOverview, SectionGap * 1.5f), (classControlsTitle, 4f), (classControls, SectionGap * 1.5f),
                (classFeatureTitle, 4f), (classFeature, 0f),
            })
            {
                if (text == null)
                    continue;
                var rect = text.rectTransform;
                var height = Mathf.Ceil(text.preferredHeight);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
                y -= height + gapAfter;
            }
            return -y;
        }

        private void SetDetails(string role, bool columns)
        {
            if (classRole != null)
                classRole.text = role;
            if (classColumns != null)
                classColumns.SetActive(columns);
        }

        /// <summary>
        /// Sınıf seçimi: manzara kararır, üstte başlık, ortada rüzgârda salınan üç sınıf sancağı (armalı, adı kumaşta),
        /// altında demir çerçeveli ayrıntı kutusu; sol üstte Geri.
        /// </summary>
        private void BuildClassPanel(RectTransform root)
        {
            var panel = HudFactory.Rect(root, "ClassPanel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(panel);
            classPanel = panel.gameObject;
            var veil = HudFactory.Fill(panel, "Veil", new Color(0.02f, 0.01f, 0.05f, 0.55f));
            veil.raycastTarget = true;

            var title = HudFactory.Label(panel, "Title", UiFonts.Title, 64, TextAnchor.MiddleCenter, Color.white);
            title.text = AdventureTitle;
            classTitle = title;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(BannersCenterX, -92f), new Vector2(700f, 70f));
            PixelTextEffect.ApplyGold(title).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);

            classCards = new Button[ClassCatalog.All.Length];
            bannerCloths = new RectTransform[classCards.Length];
            for (var i = 0; i < classCards.Length; i++)
            {
                var x = BannersCenterX + (i - (classCards.Length - 1) / 2f) * (BannerSize.x + BannerGap);
                classCards[i] = BuildClassCard(panel, i, new Vector2(x, BannerTop));
            }

            BuildDetailBox(panel);

            backButton = CreateTabletButton(panel, "Back", "common.back", 18, new Vector2(0f, 1f), new Vector2(24f, -20f),
                new Vector2(190f, 48f));
            ((RectTransform)backButton.transform).pivot = new Vector2(0f, 1f);
        }

        /// <summary>Kartların altındaki ayrıntı kutusu: fare bir kartın üstündeyken onun ayrıntıları.</summary>
        private void BuildDetailBox(RectTransform panel)
        {
            var box = HudFactory.Rect(panel, "Description", new Vector2(1f, 0.5f), new Vector2(DetailBoxRight, DetailBoxY), DetailBoxSize);
            if (panelSprite != null)
            {
                HudFactory.Sliced(box, "Frame", panelSprite, false, PanelPixelScale).raycastTarget = false;
            }
            else
            {
                HudFactory.Fill(box, "Background", new Color(0.06f, 0.04f, 0.09f, 0.82f), 2f).raycastTarget = false;
                if (frameSprite != null)
                    HudFactory.Sliced(box, "Frame", frameSprite, false, PixelScale);
            }

            var inner = DetailBoxSize.x - 2f * DetailPad;
            classDescription = DetailLabel(box, "Header", 32, TextAnchor.MiddleCenter, DescriptionColor,
                new Vector2(0f, -28f), new Vector2(inner, 40f));
            classDescription.supportRichText = true;
            classDescription.font = UiFonts.Title;
            classDescription.fontSize = 32;
            // Rol iki satıra kırılabilir.
            classRole = DetailLabel(box, "Role", 12, TextAnchor.MiddleCenter, RoleColor, new Vector2(0f, -60f), new Vector2(inner, 40f));

            // Tek sütun: genel bakış, kontroller, sınıf özelliği; yükseklikleri yazıya göre (LayoutDetails).
            var columns = HudFactory.Rect(box, "Columns", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            columns.anchorMin = Vector2.zero;
            columns.anchorMax = Vector2.one;
            columns.offsetMin = columns.offsetMax = Vector2.zero;
            classColumns = columns.gameObject;
            var rule = HudFactory.Fill(columns, "Rule", new Color(1f, 0.85f, 0.4f, 0.3f));
            rule.raycastTarget = false;
            Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(inner, 2f));

            classOverview = DetailLabel(columns, "Overview", 12, TextAnchor.UpperLeft, DescriptionColor,
                new Vector2(0f, -ColumnsTop), new Vector2(inner, 100f));
            classControlsTitle = DetailLabel(columns, "ControlsTitle", 16, TextAnchor.UpperLeft, CardGold,
                Vector2.zero, new Vector2(inner, 22f));
            classControls = DetailLabel(columns, "Controls", 12, TextAnchor.UpperLeft, DescriptionColor,
                Vector2.zero, new Vector2(inner, 74f));
            classFeatureTitle = DetailLabel(columns, "FeatureTitle", 16, TextAnchor.UpperLeft, FeatureColor,
                Vector2.zero, new Vector2(inner, 22f));
            classFeature = DetailLabel(columns, "Feature", 12, TextAnchor.UpperLeft, DescriptionColor,
                Vector2.zero, new Vector2(inner, 100f));
            // Uzun panelde sıkı satır aralığı: en uzun sınıf da sığsın.
            foreach (var body in new[] { classOverview, classControls, classFeature })
                body.lineSpacing = 1.1f;
            ShowClassDescription(-1);
        }

        private Text DetailLabel(RectTransform parent, string name, int size, TextAnchor anchor, Color color, Vector2 position,
            Vector2 dimensions)
        {
            var label = HudFactory.Label(parent, name, font, size, anchor, color);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.1f;
            Place(label.rectTransform, new Vector2(0.5f, 1f), position, dimensions);
            return label;
        }

        /// <summary>
        /// Sınıf sancağı: üstten asılı kumaş (sınıf renginde çizim), ortasında arma, altında adı. Kilitli sınıfta sancak
        /// kararır, armanın üstünde kilit. Üstüne gelince sancak öne çıkar, arkasında sınıf renginde parıltı yanar, daha çok
        /// dalgalanır (UpdateBanners) ve açıklaması alttaki kutuda yazar.
        /// </summary>
        private Button BuildClassCard(RectTransform panel, int index, Vector2 position)
        {
            var option = ClassCatalog.All[index];
            var rect = HudFactory.Rect(panel, "Class_" + option.Id, new Vector2(0.5f, 1f), position, BannerSize);
            var glow = Glow(rect, "Glow", new Vector2(BannerSize.x * 1.9f, BannerSize.y * 1.35f));
            // Sınıf renginin açığı: koyu gökte de görünsün.
            glow.color = WithAlpha(Color.Lerp(option.Accent, Color.white, 0.45f), 0f);
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, glow.rectTransform.sizeDelta);

            // Kumaş üstten asılı: salınım üst kenarın ortası etrafında.
            var cloth = HudFactory.Rect(rect, "Cloth", new Vector2(0.5f, 1f), Vector2.zero, BannerSize);
            bannerCloths[index] = cloth;
            var bannerSprite = index < bannerSprites.Length ? bannerSprites[index] : null;
            Image band;
            if (bannerSprite != null)
            {
                band = HudFactory.Icon(cloth, "Band", bannerSprite, BannerSize);
                band.preserveAspect = false;
            }
            else
            {
                band = HudFactory.Fill(cloth, "Band", Color.Lerp(CardShade, option.Accent, 0.42f));
            }
            Place(band.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, BannerSize);
            band.raycastTarget = true;

            var crestSprite = index < classCrests.Length ? classCrests[index] : null;
            var crest = HudFactory.Icon(cloth, "Crest", crestSprite, Vector2.one * BannerCrestSize);
            crest.enabled = crestSprite != null;
            Place(crest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -BannerCrestTop), Vector2.one * BannerCrestSize);
            if (padlockSprite != null)
            {
                var padlock = HudFactory.Icon(cloth, "Padlock", padlockSprite, Vector2.one * 56f);
                Place(padlock.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -BannerCrestTop - 20f), Vector2.one * 56f);
                padlock.gameObject.SetActive(!option.Unlocked);
            }

            var name = HudFactory.Label(cloth, "Name", UiFonts.Title, 32, TextAnchor.MiddleCenter, CardGold);
            LocalizedText.Set(name, option.NameKey);
            Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -BannerNameTop), new Vector2(BannerSize.x, 36f));
            PixelTextEffect.Apply(name).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);

            var card = rect.gameObject.AddComponent<Button>();
            card.targetGraphic = band;
            var colors = card.colors;
            colors.highlightedColor = new Color(1.1f, 1.08f, 1.05f, 1f);
            colors.pressedColor = new Color(0.85f, 0.82f, 0.8f, 1f);
            colors.disabledColor = LockedBanner;
            card.colors = colors;
            // Kilitli sancak da fareyi yakalasın (açıklaması görünsün).
            rect.gameObject.AddComponent<HoverRelay>();
            rect.gameObject.AddComponent<MenuButton>();
            SyncClassCard(index, card);
            return card;
        }

        /// <summary>
        /// Sahnede kayıtlı sancağı kataloğa uydurur: sahne bir sınıf kilitliyken kurulduysa (ör. büyücü açılmadan önce)
        /// sancak tıklanamaz ve kilitli kalırdı. Açık sınıfta kilit gizlenir, arma ve ad renklenir, sancak tıklanır.
        /// </summary>
        private void SyncClassCard(int index) => SyncClassCard(index, classCards[index]);

        private void SyncClassCard(int index, Button card)
        {
            if (card == null || index >= ClassCatalog.All.Length)
                return;
            var option = ClassCatalog.All[index];
            card.interactable = option.Unlocked;
            var rect = card.transform;
            var padlock = FindPart(rect, "Padlock");
            if (padlock != null)
                padlock.gameObject.SetActive(!option.Unlocked);
            if (FindPart(rect, "Band") is Transform band && band.TryGetComponent(out Image bandImage) && bandImage.sprite == null)
                bandImage.color = Color.Lerp(CardShade, option.Accent, option.Unlocked ? 0.42f : 0.16f);
            if (FindPart(rect, "Crest") is Transform crestT && crestT.TryGetComponent(out Image crest))
            {
                if (crest.sprite == null && index < classCrests.Length && classCrests[index] != null)
                    crest.sprite = classCrests[index];
                crest.enabled = crest.sprite != null;
                crest.color = option.Unlocked ? Color.white : LockedCrest;
            }
            Graphic glow = FindPart(rect, "Glow") is Transform glowT && glowT.TryGetComponent(out Image glowImage) ? glowImage : null;
            if (FindPart(rect, "Name") is Transform nameT && nameT.TryGetComponent(out Text name))
            {
                name.color = option.Unlocked ? CardGold : new Color(0.55f, 0.5f, 0.5f);
                if (card.TryGetComponent(out MenuButton hover))
                    hover.Configure(option.Unlocked ? name : null, option.Unlocked ? glow : null);
            }
        }

        /// <summary>Sancağın parçası: kumaşın içinde (Cloth/...) ya da eski kartlarda doğrudan altında.</summary>
        private static Transform FindPart(Transform card, string part) => card.Find("Cloth/" + part) ?? card.Find(part);

        /// <summary>Kodla çizilen parıltı (Awake'te yeniden takılır); başta saydam.</summary>
        private Image Glow(RectTransform parent, string name, Vector2 size)
        {
            var glow = HudFactory.Icon(parent, name, PixelSprites.Glow, size);
            glow.preserveAspect = false;
            glow.color = WithAlpha(CrystalViolet, 0f);
            glowImages.Add(glow);
            return glow;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>Logonun bir satırı: gotik başlık fontu, altın renk geçişi, koyu piksel kontur; top: grubun üstünden aşağı.</summary>
        private Text LogoLine(RectTransform group, string name, string textKey, int size, float top, float height)
        {
            var label = HudFactory.Label(group, name, UiFonts.Title, size, TextAnchor.MiddleCenter, Color.white);
            LocalizedText.Set(label, textKey);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(MenuWidth, height));
            PixelTextEffect.ApplyGold(label).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            return label;
        }

        private Button CreateMenuButton(RectTransform panel, string name, string labelKey, int index) =>
            CreateTabletButton(panel, name, labelKey, ButtonFontSize, new Vector2(0.5f, 1f),
                MenuButtonPosition(index), new Vector2(ButtonWidth, ButtonHeight));

        /// <summary>
        /// Rün oyulmuş taş tablet düğme: üstüne gelince büyür, yazısı altına döner, arkasında mor parıltı yanar
        /// (MenuButton). Tablet çizimi yoksa eski çerçeveli düğme.
        /// </summary>
        private Button CreateTabletButton(RectTransform parent, string name, string labelKey, int size, Vector2 anchor,
            Vector2 position, Vector2 dimensions)
        {
            if (tabletSprite == null)
                return CreateFramedButton(parent, name, labelKey, size, anchor, position, dimensions);
            var rect = HudFactory.Rect(parent, name, anchor, position, dimensions);
            var glow = Glow(rect, "Glow", new Vector2(dimensions.x * 1.45f, dimensions.y * 3.2f));
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, glow.rectTransform.sizeDelta);
            var tablet = HudFactory.Sliced(rect, "Tablet", tabletSprite, false, PixelScale);
            tablet.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = tablet;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.1f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.9f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.8f);
            button.colors = colors;

            var text = HudFactory.Label(rect, "Label", font, size, TextAnchor.MiddleCenter, MenuWidgets.ButtonText);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.Stretch(text.rectTransform);
            // Tabletin uçlarındaki rünlerin arasına.
            text.rectTransform.offsetMin = new Vector2(dimensions.x * 0.16f, 4f);
            text.rectTransform.offsetMax = new Vector2(-dimensions.x * 0.16f, 0f);
            PixelTextEffect.Apply(text).OutlineColor = new Color(0.08f, 0.04f, 0.12f, 1f);
            rect.gameObject.AddComponent<MenuButton>().Configure(text, glow);
            if (!string.IsNullOrEmpty(labelKey))
                LocalizedText.Set(button, labelKey);
            return button;
        }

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
