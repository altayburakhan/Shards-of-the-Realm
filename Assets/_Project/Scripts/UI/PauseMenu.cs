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
    /// Efekt Sesi, Düşman Sesi; kalıcı, AudioPrefs; "Geri" ya da Esc menüye döner); "Ana Menüye Dön" ikinci basışta
    /// (önce "Emin misin?" sorar) run'ı ölüm gibi kapatır (güvencedeki altın ve risktekinin yarısı kasaya) ve ana menüyü
    /// açar. Açıkken oyuncunun girişi kapalı (düğmeye tıklamak kılıç savurmasın). Run bitmişse (oyun başka ekranla
    /// durmuşsa) ya da oyuncu ölmüşse açılmaz.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public const int SortingOrder = 90;
        public const string ResumeLabel = "Oyuna Dön";
        public const string SettingsLabel = "Ayarlar";
        public const string MainMenuLabel = "Ana Menüye Dön";
        public const string ConfirmLabel = "Emin misin?";
        // Pencere düğmeleri geniş bir payla sarar (çerçeve düğmelere sıkışık durmasın).
        private const float MenuWidth = 260f;
        private const float MenuHeight = 200f;
        // Başlık plakasının altındaki alanda düğme yığını dikeyde ortalı.
        private const float MenuTitleSpace = 30f;
        private const float SettingsWidth = 250f;
        private const float SettingsHeight = 196f;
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
        [SerializeField] private Button backButton;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Slider enemiesSlider;

        private bool confirmingMainMenu;
        private bool inputWasEnabled;

        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsShowingSettings => IsOpen && settingsWindow.activeSelf;
        public bool IsConfirmingMainMenu => confirmingMainMenu;
        public Slider MasterSlider => masterSlider;
        public Slider EffectsSlider => effectsSlider;
        public Slider EnemiesSlider => enemiesSlider;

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
            SetMainMenuLabel();
            menuWindow.SetActive(false);
            settingsWindow.SetActive(true);
        }

        /// <summary>Üç düğmeli menü sayfası.</summary>
        public void ShowMenu()
        {
            confirmingMainMenu = false;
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

        /// <summary>Kaydırıcıları kayıtlı ayarlara getirir.</summary>
        public void Refresh()
        {
            masterSlider.SetValueWithoutNotify(AudioPrefs.Master);
            effectsSlider.SetValueWithoutNotify(AudioPrefs.Effects);
            enemiesSlider.SetValueWithoutNotify(AudioPrefs.Enemies);
            UpdatePercent(masterSlider);
            UpdatePercent(effectsSlider);
            UpdatePercent(enemiesSlider);
        }

        private void Awake()
        {
            EnsureBuilt();
            OnClick(resumeButton, Close);
            OnClick(settingsButton, ShowSettings);
            OnClick(mainMenuButton, () => ReturnToMainMenu());
            OnClick(backButton, ShowMenu);
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
            panel.SetActive(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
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
                UpdatePercent(slider);
            });
        }

        private static void UpdatePercent(Slider slider)
        {
            var percent = slider.transform.parent.Find("Percent");
            if (percent != null && percent.TryGetComponent(out Text text))
                text.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        }

        private void SetMainMenuLabel()
        {
            var label = mainMenuButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = confirmingMainMenu ? ConfirmLabel : MainMenuLabel;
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

            var menu = Window(dimRect, "Menu", "Oyun Durdu", new Vector2(MenuWidth, MenuHeight));
            menuWindow = menu.gameObject;
            resumeButton = MenuButton(menu, "Resume", ResumeLabel, 0);
            settingsButton = MenuButton(menu, "Settings", SettingsLabel, 1);
            mainMenuButton = MenuButton(menu, "MainMenu", MainMenuLabel, 2);
            mainMenuButton.GetComponentInChildren<Text>().color = WarningText;

            var settings = Window(dimRect, "SettingsWindow", SettingsLabel, new Vector2(SettingsWidth, SettingsHeight));
            settingsWindow = settings.gameObject;
            masterSlider = BuildSliderRow(settings, "Master", "Ana Ses", RowTop);
            effectsSlider = BuildSliderRow(settings, "Effects", "Efekt Sesi", RowTop - RowStep);
            enemiesSlider = BuildSliderRow(settings, "Enemies", "Düşman Sesi", RowTop - RowStep * 2f);
            backButton = MenuWidgets.FramedButton(settings, "Back", "Geri", font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(84f, ButtonHeight));
            NoWrap(backButton);
            settingsWindow.SetActive(false);
        }

        /// <summary>Çerçeveli pencere; başlık pencerenin pirinç plakasında.</summary>
        private RectTransform Window(RectTransform parent, string name, string titleText, Vector2 size)
        {
            var window = HudFactory.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            if (windowSprite != null)
                HudFactory.Sliced(window, "Frame", windowSprite, pixelScale: RunEndScreen.WindowPixelScale);
            else
                HudFactory.Frame(window);
            var title = HudFactory.Label(window, "Title", font, 8, TextAnchor.MiddleCenter, TitleColor);
            title.text = titleText;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.05f, 0.02f);
            outline.effectDistance = new Vector2(1f, -1f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(76f, 18f));
            return window;
        }

        private const int MenuButtonCount = 3;
        private static float FirstButtonTop =>
            MenuTitleSpace + (MenuHeight - MenuTitleSpace - ((MenuButtonCount - 1) * ButtonStep + ButtonHeight)) / 2f;

        /// <summary>Menünün index'inci düğmesi (yukarıdan aşağı, ortalı).</summary>
        private Button MenuButton(RectTransform window, string name, string label, int index)
        {
            var button = MenuWidgets.FramedButton(window, name, label, font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 1f), new Vector2(0f, -FirstButtonTop - index * ButtonStep), new Vector2(ButtonWidth, ButtonHeight));
            NoWrap(button);
            return button;
        }

        /// <summary>Bir ayar satırı: üstte ad ve yüzde, altında kaydırıcı (çubuk, altın dolgu, tutamak).</summary>
        private Slider BuildSliderRow(RectTransform window, string name, string label, float y)
        {
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(170f, 24f));
            var text = HudFactory.Label(row, "Label", font, 8, TextAnchor.MiddleLeft, new Color(0.9f, 0.88f, 0.84f));
            text.text = label;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(120f, 10f));
            var percent = HudFactory.Label(row, "Percent", font, 8, TextAnchor.MiddleRight, CampScreen.GoldText);
            Place(percent.rectTransform, new Vector2(1f, 1f), Vector2.zero, new Vector2(50f, 10f));

            var sliderRect = HudFactory.Rect(row, "Slider", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(170f, 10f));
            var track = HudFactory.Fill(sliderRect, "Track", new Color(0.12f, 0.09f, 0.1f, 1f));
            Place(track.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 4f));
            track.raycastTarget = true;

            var fillArea = HudFactory.Rect(sliderRect, "FillArea", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 4f));
            var fill = HudFactory.Fill(fillArea, "Fill", new Color(0.95f, 0.72f, 0.3f, 1f));
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = HudFactory.Rect(sliderRect, "HandleArea", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(164f, 10f));
            var handle = HudFactory.Fill(handleArea, "Handle", new Color(1f, 0.9f, 0.6f, 1f));
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(6f, 0f);
            handle.raycastTarget = true;

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            // Kaydırıcı satırın içinde: Percent yazısını kardeşi olarak bulur (UpdatePercent).
            sliderRect.SetParent(row, false);
            return slider;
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
