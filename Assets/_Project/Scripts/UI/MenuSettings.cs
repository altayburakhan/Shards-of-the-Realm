using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana menünün ayarları: sağ üstte altın çark düğmesi (üstüne gelince büyür ve döner) ses ayarları penceresini açar:
    /// Ana Ses, Müzik, Efekt Sesi, Düşman Sesi (kalıcı, AudioPrefs; Esc menüsündekilerle aynı ayarlar) ve Dil (Languages
    /// klasöründeki dosyalar arasında sırayla geçer, sahne yeniden yüklenir). "Geri" ya da Esc kapatır. Oyunu durdurmaz. 1280x720 menü tuvalinde: Esc menüsünün ölçüleri Scale katı.
    /// </summary>
    public partial class MenuSettings : MonoBehaviour
    {
        public const float Scale = 2f;
        /// <summary>Çark çizimi 26 piksel: tuvalde 52 birim.</summary>
        public const float GearSize = 52f;
        private const float Margin = 20f;
        /// <summary>Üstüne gelinince dönme hızı (derece/saniye).</summary>
        private const float GearSpin = 120f;
        private const float WindowWidth = 250f;
        private const float WindowHeight = 288f;
        private const float RowTop = -48f;
        private const float RowStep = 28f;
        private static readonly Color TitleColor = new Color(1f, 0.85f, 0.4f);

        [SerializeField] private Font font;
        [SerializeField] private Sprite gearSprite;
        [SerializeField] private Sprite windowSprite;
        [SerializeField] private Sprite buttonFrame;
        [SerializeField] private Button gearButton;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button backButton;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Slider enemiesSlider;
        [SerializeField] private Button languageButton;
        [Tooltip("Tuşlar penceresini açar (KeyBindingsWindow). Telefonda yok.")]
        [SerializeField] private Button keysButton;

        /// <summary>Veri paylaşımı açık / kapalı (yalnız telefon penceresinde, SHA-128).</summary>
        private Button analyticsButton;
        private MenuButton gearHover;

        public bool IsOpen => panel != null && panel.activeSelf;
        public Button GearButton => gearButton;
        public Slider MasterSlider => masterSlider;
        public Slider MusicSlider => musicSlider;
        public Slider EffectsSlider => effectsSlider;
        public Slider EnemiesSlider => enemiesSlider;
        public Button LanguageButton => languageButton;

        public void Bind(Font labelFont, Sprite gear, Sprite window, Sprite frame)
        {
            font = labelFont;
            gearSprite = gear;
            windowSprite = window;
            buttonFrame = frame;
            EnsureBuilt();
            panel.SetActive(false);
        }

        public void Open()
        {
            EnsureBuilt();
            Refresh();
            // Telefonda ana ekranın sonradan kurulan parçaları (göbek, dock) karartmanın üstünde kalmasın (SHA-203).
            if (Core.PlatformInfo.IsPortrait)
                transform.SetAsLastSibling();
            panel.SetActive(true);
        }

        public void Close()
        {
            if (panel != null && panel.activeSelf)
                closedFrame = Time.frameCount;
            if (panel != null)
                panel.SetActive(false);
        }

        private static int closedFrame = -1;

        /// <summary>Ayarlar açık ya da bu karede kapandı: aynı Esc / B arkadaki ekranı da geri götürmesin.</summary>
        public static bool BlocksBack
        {
            get
            {
                if (Time.frameCount == closedFrame || KeyBindingsWindow.BlocksBack)
                    return true;
                foreach (var settings in FindObjectsByType<MenuSettings>(FindObjectsSortMode.None))
                    if (settings.IsOpen)
                        return true;
                return false;
            }
        }

        /// <summary>Kaydırıcıları kayıtlı ayarlara getirir.</summary>
        public void Refresh()
        {
            Show(masterSlider, AudioPrefs.Master);
            Show(musicSlider, AudioPrefs.Music);
            Show(effectsSlider, AudioPrefs.Effects);
            Show(enemiesSlider, AudioPrefs.Enemies);
            ShowLanguage();
            ShowAnalytics();
        }

        private void ShowLanguage()
        {
            if (languageButton == null)
                return;
            var code = Loc.Language;
            var name = code;
            foreach (var (available, display) in Loc.Available())
            {
                if (available == code)
                    name = display;
            }
            languageButton.GetComponentInChildren<Text>(true).text = name;
        }

        /// <summary>Sıradaki dile geçer; yazıların hepsi yenilensin diye sahne yeniden yüklenir.</summary>
        public void NextLanguage()
        {
            var languages = Loc.Available();
            if (languages.Count < 2)
                return;
            var index = languages.FindIndex(l => l.code == Loc.Language);
            if (!Loc.SetLanguage(languages[(index + 1) % languages.Count].code))
                return;
            if (Application.isPlaying)
                SceneManager.LoadScene(gameObject.scene.path);
            else
                ShowLanguage();
        }

        private static void Show(Slider slider, float value)
        {
            if (slider == null)
                return;
            slider.SetValueWithoutNotify(value);
            MenuWidgets.ShowPercent(slider);
        }

        private void Awake()
        {
            EnsureBuilt();
            // Telefonda (dik) mobil oyun düzeni: tombul çark ve iri pencere (SHA-203).
            if (Core.PlatformInfo.IsPortrait)
                BuildMobile();
            OnClick(gearButton, Open);
            OnClick(backButton, Close);
            if (languageButton != null)
                OnClick(languageButton, NextLanguage);
            if (analyticsButton != null)
                OnClick(analyticsButton, ToggleAnalytics);
            if (keysButton != null)
            {
                OnClick(keysButton, () => KeyBindingsWindow.Open());
                keysButton.transform.parent.gameObject.SetActive(!Core.PlatformInfo.IsMobile);
            }
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(musicSlider, v => AudioPrefs.Music = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
            gearHover = gearButton.GetComponent<MenuButton>();
            panel.SetActive(false);
        }

        private void Update()
        {
            if (gearHover != null && gearHover.IsHovered)
                gearButton.transform.Rotate(0f, 0f, -GearSpin * Time.unscaledDeltaTime);
            if (IsOpen && UiInput.BackPressed && !KeyBindingsWindow.BlocksBack)
                Close();
        }

        private static void OnClick(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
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

        private void EnsureBuilt()
        {
            if (panel != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();
            var root = (RectTransform)transform;
            UiFactory.Stretch(root);

            var gear = HudFactory.Icon(root, "Settings", gearSprite, Vector2.one * GearSize);
            gear.rectTransform.anchorMin = gear.rectTransform.anchorMax = Vector2.one;
            gear.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            gear.rectTransform.anchoredPosition = new Vector2(-Margin - GearSize / 2f, -Margin - GearSize / 2f);
            gear.raycastTarget = true;
            gearButton = gear.gameObject.AddComponent<Button>();
            gearButton.targetGraphic = gear;
            var colors = gearButton.colors;
            colors.highlightedColor = new Color(1.2f, 1.15f, 1.05f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f, 1f);
            gearButton.colors = colors;
            gear.gameObject.AddComponent<MenuButton>().Configure(null, null);

            var dimRect = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dimRect);
            panel = dimRect.gameObject;
            HudFactory.Fill(dimRect, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            var window = HudFactory.Rect(dimRect, "Window", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(WindowWidth, WindowHeight) * Scale);
            if (windowSprite != null)
                HudFactory.Sliced(window, "Frame", windowSprite, pixelScale: RunEndScreen.WindowPixelScale * Scale);
            else
                HudFactory.Frame(window);
            // Başlık pencerenin pirinç plakasında.
            var title = HudFactory.Label(window, "Title", font, Mathf.RoundToInt(8f * Scale), TextAnchor.MiddleCenter, TitleColor);
            LocalizedText.Set(title, "settings.title");
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            PixelTextEffect.Apply(title).OutlineColor = new Color(0.1f, 0.05f, 0.02f);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -9f * Scale);
            titleRect.sizeDelta = new Vector2(76f, 18f) * Scale;

            masterSlider = Row(window, "Master", "settings.master", 0);
            musicSlider = Row(window, "Music", "settings.music", 1);
            effectsSlider = Row(window, "Effects", "settings.effects", 2);
            enemiesSlider = Row(window, "Enemies", "settings.enemies", 3);
            languageButton = MenuWidgets.LanguageRow(window, font, (RowTop - RowStep * 4f - 4f) * Scale, Scale, buttonFrame);
            keysButton = MenuWidgets.ButtonRow(window, "Keys", "settings.keys", font, (RowTop - RowStep * 5f - 2f) * Scale, Scale,
                buttonFrame);
            LocalizedText.Set(keysButton, "settings.keys.open");
            backButton = MenuWidgets.FramedButton(window, UiSfx.BackButtonName, Loc.Get("common.back"), font,
                Mathf.RoundToInt(8f * Scale), buttonFrame, null, Scale, new Vector2(0.5f, 0f), new Vector2(0f, 34f * Scale),
                new Vector2(84f, 22f) * Scale);
            LocalizedText.Set(backButton, "common.back");
            backButton.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private Slider Row(RectTransform window, string name, string labelKey, int index) =>
            MenuWidgets.LocalizedVolumeSlider(window, name, labelKey, font, (RowTop - RowStep * index) * Scale, Scale);
    }
}
