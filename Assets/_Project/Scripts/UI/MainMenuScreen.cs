using System;
using System.Collections;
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
        public const string GameTitle = "Shards of the Realm";
        public const float PanelFadeSeconds = 0.2f;
        public const float SceneFadeSeconds = 0.4f;

        [SerializeField] private string gameScenePath;
        [SerializeField] private Font font;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject classPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button campButton;
        [SerializeField] private string campScenePath;
        [SerializeField] private Button backButton;
        [SerializeField] private Button[] classCards = new Button[0];
        [SerializeField] private CanvasGroup fade;
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite emblemSprite;
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Sprite shadeSprite;

        private const float MenuLeft = 70f;
        private const float MenuWidth = 400f;
        private const float ButtonWidth = 300f;
        private const float ButtonHeight = 52f;
        private const int ButtonFontSize = 24;
        private const float ButtonGap = 14f;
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

        public string CardLabel(int index) => classCards[index].GetComponentInChildren<Text>(true).text;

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
        public void SetCampScene(string scenePath)
        {
            campScenePath = scenePath;
            if (campButton != null)
                campButton.gameObject.SetActive(HasCamp);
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
        }

        public const string AdventureTitle = "Sınıf seç";
        public const string CampTitle = "Kamp için sınıf seç";

        public ClassSelectFor SelectFor { get; private set; } = ClassSelectFor.Adventure;

        public string ClassTitle => classTitle != null ? classTitle.text : string.Empty;

        public void ShowClassSelect() => ShowClassSelect(ClassSelectFor.Adventure);

        public void ShowClassSelect(ClassSelectFor target)
        {
            SelectFor = target;
            if (classTitle != null)
                classTitle.text = target == ClassSelectFor.Camp ? CampTitle : AdventureTitle;
            mainPanel.SetActive(false);
            classPanel.SetActive(true);
        }

        /// <summary>Sınıf seçimi sonrası açılacak sahne: maceraya karakter yaratma, Kamp'a Kamp.</summary>
        public string SceneAfterClass => SelectFor == ClassSelectFor.Camp ? campScenePath : gameScenePath;

        /// <summary>Sınıfı seçer ve sıradaki sahneyi (karakter yaratma ya da Kamp) açar. Kilitli sınıfta bir şey olmaz.</summary>
        public bool ChooseClass(int index)
        {
            if (index < 0 || index >= ClassCatalog.All.Length || !ClassCatalog.Select(ClassCatalog.All[index].Id))
                return false;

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
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => FadeTo(ShowMain));
            for (var i = 0; i < classCards.Length; i++)
            {
                var index = i;
                classCards[i].onClick.RemoveAllListeners();
                classCards[i].onClick.AddListener(() => ChooseClassFaded(index));
            }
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
            var title = LogoLine(titleGroup, "Name", "Shards", 48, -EmblemSize - 6f, 52f);
            titleGlow = title.gameObject.AddComponent<Shadow>();
            titleGlow.effectColor = new Color(0.75f, 0.45f, 1f, 0.5f);
            titleGlow.effectDistance = new Vector2(0f, -4f);
            LogoLine(titleGroup, "Subtitle", "of the Realm", 24, -EmblemSize - 62f, 28f);

            startButton = CreateMenuButton(panel, "Start", "Başla", 0);
            campButton = CreateMenuButton(panel, "Camp", "Kamp", 1);
            quitButton = CreateMenuButton(panel, "Quit", "Çıkış", 2);
        }

        /// <summary>Ortada çerçeveli pencere: sınıf kartları ve Geri.</summary>
        private void BuildClassPanel(RectTransform root)
        {
            var panel = HudFactory.Rect(root, "ClassPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 400f));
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
            const float cardWidth = 210f;
            const float cardGap = 24f;
            for (var i = 0; i < classCards.Length; i++)
            {
                var option = ClassCatalog.All[i];
                var x = (i - (classCards.Length - 1) / 2f) * (cardWidth + cardGap);
                var card = CreateFramedButton(panel, "Class_" + option.Id, $"{option.Name}\n\n{option.Description}", 16,
                    new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(cardWidth, 210f));
                card.interactable = option.Unlocked;
                if (!option.Unlocked)
                    card.GetComponentInChildren<Text>().color = new Color(0.55f, 0.5f, 0.5f);
                classCards[i] = card;
            }

            backButton = CreateFramedButton(panel, "Back", "Geri", 16, new Vector2(0.5f, 0f), new Vector2(0f, 40f),
                new Vector2(160f, 40f));
        }

        /// <summary>Logonun bir satırı: altın yazı, koyu kalın dış çizgi; top: grubun üstünden aşağı.</summary>
        private Text LogoLine(RectTransform group, string name, string text, int size, float top, float height)
        {
            var label = HudFactory.Label(group, name, font, size, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f));
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(MenuWidth, height));
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        private Button CreateMenuButton(RectTransform panel, string name, string label, int index) =>
            CreateFramedButton(panel, name, label, ButtonFontSize, new Vector2(0.5f, 1f),
                new Vector2(0f, -350f - index * (ButtonHeight + ButtonGap)), new Vector2(ButtonWidth, ButtonHeight));

        private Button CreateFramedButton(RectTransform parent, string name, string label, int size, Vector2 anchor,
            Vector2 position, Vector2 dimensions) =>
            MenuWidgets.FramedButton(parent, name, label, font, size, frameSprite, emblemSprite, PixelScale, anchor, position,
                dimensions, dimensions.y <= ButtonHeight);

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
