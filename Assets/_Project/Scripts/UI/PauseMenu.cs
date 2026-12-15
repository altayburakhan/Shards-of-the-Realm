using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Esc menüsü: oyunu durdurur ve üç düğme gösterir. "Oyuna Dön" kapatır; "Ayarlar" ses ayarlarını açar (Ana Ses,
    /// Efekt Sesi, Düşman Sesi, Müzik; kalıcı, AudioPrefs; "Geri" ya da Esc menüye döner); "Ana Menüye Dön" ikinci basışta
    /// (önce "Emin misin?" sorar) run'ı ölüm gibi kapatır (güvencedeki altın ve risktekinin yarısı kasaya) ve ana menüyü
    /// açar. Açıkken oyuncunun girişi kapalı (düğmeye tıklamak kılıç savurmasın). Run bitmişse (oyun başka ekranla
    /// durmuşsa) ya da oyuncu ölmüşse açılmaz.
    /// </summary>
    public partial class PauseMenu : MonoBehaviour
    {
        public const int SortingOrder = 90;
        public static string ResumeLabel => Core.Localization.Loc.Get("pause.resume");
        public static string SettingsLabel => Core.Localization.Loc.Get("settings.title");
        public static string MainMenuLabel => Core.Localization.Loc.Get("pause.main_menu");
        public static string ConfirmLabel => Core.Localization.Loc.Get("pause.confirm");
        public static string SurrenderLabel => Core.Localization.Loc.Get("pause.surrender");
        // Pencere düğmeleri geniş bir payla sarar (çerçeve düğmelere sıkışık durmasın).
        private const float MenuWidth = 260f;
        private const float MenuHeight = 220f;
        // Başlık plakasının altındaki alanda düğme yığını dikeyde ortalı.
        private const float MenuTitleSpace = 30f;
        private const float SettingsWidth = 250f;
        private const float SettingsHeight = 228f;
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 22f;
        private const float ButtonStep = 36f;
        private const float RowTop = -48f;
        private const float RowStep = 28f;
        private static readonly Color TitleColor = new Color(1f, 0.85f, 0.4f);
        private static readonly Color WarningText = new Color(1f, 0.5f, 0.42f);

        [SerializeField] private Health playerHealth;
        [SerializeField] private Behaviour playerInput;
        [SerializeField] private RunGoldKeeper goldKeeper;
        [SerializeField] private string menuScenePath;
        [SerializeField] private Font font;
        [SerializeField] private Sprite windowSprite;
        [SerializeField] private Sprite buttonFrame;
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject menuWindow;
        [SerializeField] private GameObject settingsWindow;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button surrenderButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Slider enemiesSlider;
        [SerializeField] private Slider musicSlider;

        private bool confirmingMainMenu;
        private bool confirmingSurrender;
        private bool inputWasEnabled;

        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsShowingSettings => IsOpen && settingsWindow.activeSelf;
        public bool IsConfirmingMainMenu => confirmingMainMenu;
        public bool IsConfirmingSurrender => confirmingSurrender;
        public Button SurrenderButton => surrenderButton;
        public Slider MasterSlider => masterSlider;
        public Slider EffectsSlider => effectsSlider;
        public Slider EnemiesSlider => enemiesSlider;
        public Slider MusicSlider => musicSlider;

        public void Bind(Health health, Behaviour input, Font labelFont, Sprite window, Sprite frame,
            RunGoldKeeper keeper = null, string mainMenuScenePath = null)
        {
            playerHealth = health;
            playerInput = input;
            goldKeeper = keeper;
            menuScenePath = mainMenuScenePath;
            font = labelFont;
            windowSprite = window;
            buttonFrame = frame;
            EnsureBuilt();
            panel.SetActive(false);
        }

        /// <summary>Oyunu durdurup menüyü açar (oyun başka sebeple durmuşsa ya da oyuncu ölmüşse açılmaz).</summary>
        public bool Open()
        {
            if (IsOpen || Time.timeScale == 0f || (playerHealth != null && playerHealth.IsDead))
                return false;
            EnsureBuilt();
            ShowMenu();
            panel.SetActive(true);
            Time.timeScale = 0f;
            if (playerInput != null)
            {
                inputWasEnabled = playerInput.enabled;
                playerInput.enabled = false;
            }
            return true;
        }

        /// <summary>Oyuna döner.</summary>
        public void Close()
        {
            if (!IsOpen)
                return;
            panel.SetActive(false);
            Time.timeScale = 1f;
            if (playerInput != null)
                playerInput.enabled = inputWasEnabled;
        }

        /// <summary>Ses ayarları sayfası.</summary>
        public void ShowSettings()
        {
            Refresh();
            confirmingMainMenu = false;
            confirmingSurrender = false;
            SetMainMenuLabel();
            menuWindow.SetActive(false);
            settingsWindow.SetActive(true);
        }

        /// <summary>Üç düğmeli menü sayfası.</summary>
        public void ShowMenu()
        {
            confirmingMainMenu = false;
            confirmingSurrender = false;
            SetMainMenuLabel();
            settingsWindow.SetActive(false);
            menuWindow.SetActive(true);
        }

        /// <summary>
        /// İlk basış onay ister; ikincisinde run ölüm gibi kapanır (altın kasaya, yarısı riskten gider) ve ana menü açılır.
        /// </summary>
        public bool ReturnToMainMenu()
        {
            if (!confirmingMainMenu)
            {
                confirmingMainMenu = true;
                confirmingSurrender = false;
                SetMainMenuLabel();
                return false;
            }
            confirmingMainMenu = false;
            if (goldKeeper != null)
                goldKeeper.Settle(false);
            Close();
            if (!string.IsNullOrEmpty(menuScenePath) && SceneUtility.GetBuildIndexByScenePath(menuScenePath) >= 0)
                SceneManager.LoadScene(menuScenePath);
            return true;
        }

        /// <summary>
        /// Pes Et (SHA-236): ilk basış onay ister; ikincisinde oyun açılır ve karakter ölür. Koşu ölümle bitmiş gibi
        /// kapanır (run sonu ekranı, altın kasaya, yarısı riskten gider); Anka dirilişi gibi kurtarmalar işlemez.
        /// </summary>
        public bool Surrender()
        {
            if (!confirmingSurrender)
            {
                confirmingSurrender = true;
                confirmingMainMenu = false;
                SetMainMenuLabel();
                return false;
            }
            confirmingSurrender = false;
            SetMainMenuLabel();
            Close();
            if (playerHealth == null || playerHealth.IsDead)
                return false;
            RunTelemetry.NoteSurrender();
            playerHealth.Kill();
            return true;
        }

        /// <summary>Kaydırıcıları kayıtlı ayarlara getirir.</summary>
        public void Refresh()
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

        private void Awake()
        {
            EnsureBuilt();
            if (Core.PlatformInfo.IsMobile)
                BuildMobileMenu();
            else
                EnsureSurrenderButton();
            OnClick(resumeButton, Close);
            if (surrenderButton != null)
                OnClick(surrenderButton, () => Surrender());
            OnClick(settingsButton, ShowSettings);
            OnClick(mainMenuButton, () => ReturnToMainMenu());
            OnClick(backButton, ShowMenu);
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
            Listen(musicSlider, v => AudioPrefs.Music = v);
            // Telefonda Ayarlar oyun menüsünün telefon Ayarlar sayfasını açar (SHA-203).
            if (Core.PlatformInfo.IsMobile)
                OnClick(settingsButton, () => OpenGameMenu(GameMenu.Tab.Settings));
            panel.SetActive(false);
        }

        private void Update()
        {
            ReturnFromGameMenu();
            // Esc ve Start açar/kapatır; kolun B'si yalnız açıkken geri götürür (oyunda B büyücünün Su elementi).
            var back = UiInput.BackPressed && IsOpen;
            if ((!UiInput.PausePressed && !back) || GameMenu.BlocksPause || KeyBindingsWindow.BlocksBack || BestiaryScreen.BlocksBack)
                return;
            if (IsShowingSettings)
                ShowMenu();
            else if (IsOpen)
                Close();
            else
                Open();
        }

        private static void OnClick(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void Listen(Slider slider, System.Action<float> save)
        {
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(v =>
            {
                save(v);
                MenuWidgets.ShowPercent(slider);
            });
        }

        /// <summary>Çıkış ve Pes Et düğmelerinin yazısı (onay sorusu ya da asıl adı).</summary>
        private void SetMainMenuLabel()
        {
            var label = mainMenuButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = confirmingMainMenu ? ConfirmLabel : Core.PlatformInfo.IsMobile ? QuitLabel : MainMenuLabel;
            var surrender = surrenderButton != null ? surrenderButton.GetComponentInChildren<Text>() : null;
            if (surrender != null)
                surrender.text = confirmingSurrender ? ConfirmLabel : SurrenderLabel;
        }

        /// <summary>
        /// PC penceresine Pes Et düğmesi (SHA-236): sahnede kayıtlı üç düğmeli pencereye çalışırken eklenir (sahne kaydı
        /// gerekmez); Ana Menüye Dön en alta iner.
        /// </summary>
        private void EnsureSurrenderButton()
        {
            if (surrenderButton != null || menuWindow == null)
                return;
            var menu = (RectTransform)menuWindow.transform;
            menu.sizeDelta = new Vector2(MenuWidth, MenuHeight);
            surrenderButton = MenuButton(menu, "Surrender", "pause.surrender", 2);
            surrenderButton.GetComponentInChildren<Text>().color = WarningText;
            PlaceMenuButton(resumeButton, 0);
            PlaceMenuButton(settingsButton, 1);
            PlaceMenuButton(mainMenuButton, 3);
            SetMainMenuLabel();
        }

        private static void PlaceMenuButton(Button button, int index)
        {
            if (button != null)
                ((RectTransform)button.transform).anchoredPosition = new Vector2(0f, -FirstButtonTop - index * ButtonStep);
        }

        private void EnsureBuilt()
        {
            if (panel != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();

            // Kendi alt Canvas'ı: HUD'un üstünde, run sonu ekranının altında.
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
                canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            var root = (RectTransform)transform;
            var dimRect = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dimRect);
            panel = dimRect.gameObject;
            HudFactory.Fill(dimRect, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            var menu = Window(dimRect, "Menu", "pause.title", new Vector2(MenuWidth, MenuHeight));
            menuWindow = menu.gameObject;
            resumeButton = MenuButton(menu, "Resume", "pause.resume", 0);
            settingsButton = MenuButton(menu, "Settings", "settings.title", 1);
            mainMenuButton = MenuButton(menu, "MainMenu", "pause.main_menu", 3);
            mainMenuButton.GetComponentInChildren<Text>().color = WarningText;

            var settings = Window(dimRect, "SettingsWindow", "settings.title", new Vector2(SettingsWidth, SettingsHeight));
            settingsWindow = settings.gameObject;
            masterSlider = MenuWidgets.LocalizedVolumeSlider(settings, "Master", "settings.master", font, RowTop);
            effectsSlider = MenuWidgets.LocalizedVolumeSlider(settings, "Effects", "settings.effects", font, RowTop - RowStep);
            enemiesSlider = MenuWidgets.LocalizedVolumeSlider(settings, "Enemies", "settings.enemies", font, RowTop - RowStep * 2f);
            musicSlider = MenuWidgets.LocalizedVolumeSlider(settings, "Music", "settings.music", font, RowTop - RowStep * 3f);
            backButton = MenuWidgets.FramedButton(settings, "Back", Core.Localization.Loc.Get("common.back"), font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(84f, ButtonHeight));
            LocalizedText.Set(backButton, "common.back");
            NoWrap(backButton);
            settingsWindow.SetActive(false);
        }

        /// <summary>Çerçeveli pencere; başlık pencerenin pirinç plakasında.</summary>
        /// <summary>titleKey: tr.txt anahtarı.</summary>
        private RectTransform Window(RectTransform parent, string name, string titleKey, Vector2 size)
        {
            var window = HudFactory.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            if (windowSprite != null)
                HudFactory.Sliced(window, "Frame", windowSprite, pixelScale: RunEndScreen.WindowPixelScale);
            else
                HudFactory.Frame(window);
            var title = HudFactory.Label(window, "Title", font, 8, TextAnchor.MiddleCenter, TitleColor);
            LocalizedText.Set(title, titleKey);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            PixelTextEffect.Apply(title).OutlineColor = new Color(0.1f, 0.05f, 0.02f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(76f, 18f));
            return window;
        }

        private const int MenuButtonCount = 4;
        private static float FirstButtonTop =>
            MenuTitleSpace + (MenuHeight - MenuTitleSpace - ((MenuButtonCount - 1) * ButtonStep + ButtonHeight)) / 2f;

        /// <summary>Menünün index'inci düğmesi (yukarıdan aşağı, ortalı).</summary>
        /// <summary>labelKey: tr.txt anahtarı (ana menü düğmesini SetMainMenuLabel ayrıca değiştirir).</summary>
        private Button MenuButton(RectTransform window, string name, string labelKey, int index)
        {
            var button = MenuWidgets.FramedButton(window, name, Core.Localization.Loc.Get(labelKey), font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 1f), new Vector2(0f, -FirstButtonTop - index * ButtonStep), new Vector2(ButtonWidth, ButtonHeight));
            // Ana menü ve Pes Et düğmelerinin yazısını SetMainMenuLabel yönetir (onay sorusu).
            if (name != "MainMenu" && name != "Surrender")
                LocalizedText.Set(button, labelKey);
            NoWrap(button);
            return button;
        }

        private static void NoWrap(Button button) =>
            button.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
