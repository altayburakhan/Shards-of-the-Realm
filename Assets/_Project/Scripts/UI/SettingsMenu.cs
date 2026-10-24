using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyun içi ayarlar: sol üstte "Ayarlar" düğmesi (ya da Esc) oyunu durdurup pencereyi açar. Pencerede üç kaydırıcı
    /// (Ana Ses, Efekt Sesi, Düşman Sesi; kalıcı, AudioPrefs) ve iki düğme: "Devam" kapatır, "Pes Et" ikinci basışta
    /// (önce "Emin misin?" sorar) oyuncuyu öldürür: run ölüm gibi biter (altının yarısı gider, run sonu ekranı açılır).
    /// Açıkken oyuncunun girişi kapalı (kaydırıcıya tıklamak kılıç savurmasın). Run bitmişse (oyun başka ekranla
    /// durmuşsa) açılmaz.
    /// </summary>
    public class SettingsMenu : MonoBehaviour
    {
        public const int SortingOrder = 90;
        public const string GiveUpLabel = "Pes Et";
        public const string ConfirmLabel = "Emin misin?";
        private const float WindowWidth = 250f;
        private const float WindowHeight = 196f;
        private const float RowTop = -48f;
        private const float RowStep = 28f;

        [SerializeField] private Health playerHealth;
        [SerializeField] private Behaviour playerInput;
        [SerializeField] private Font font;
        [SerializeField] private Sprite windowSprite;
        [SerializeField] private Sprite buttonFrame;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button giveUpButton;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Slider enemiesSlider;

        private bool confirmingGiveUp;
        private bool inputWasEnabled;

        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsConfirmingGiveUp => confirmingGiveUp;
        public Slider MasterSlider => masterSlider;
        public Slider EffectsSlider => effectsSlider;
        public Slider EnemiesSlider => enemiesSlider;

        public void Bind(Health health, Behaviour input, Font labelFont, Sprite window, Sprite frame)
        {
            playerHealth = health;
            playerInput = input;
            font = labelFont;
            windowSprite = window;
            buttonFrame = frame;
            EnsureBuilt();
            panel.SetActive(false);
        }

        /// <summary>Oyunu durdurup pencereyi açar (oyun başka sebeple durmuşsa ya da oyuncu ölmüşse açılmaz).</summary>
        public bool Open()
        {
            if (IsOpen || Time.timeScale == 0f || (playerHealth != null && playerHealth.IsDead))
                return false;
            EnsureBuilt();
            Refresh();
            confirmingGiveUp = false;
            SetGiveUpLabel();
            panel.SetActive(true);
            Time.timeScale = 0f;
            if (playerInput != null)
            {
                inputWasEnabled = playerInput.enabled;
                playerInput.enabled = false;
            }
            return true;
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            panel.SetActive(false);
            Time.timeScale = 1f;
            if (playerInput != null)
                playerInput.enabled = inputWasEnabled;
        }

        /// <summary>İlk basış onay ister; ikincisinde pencere kapanır ve oyuncu ölür (run ölüm gibi biter).</summary>
        public bool GiveUp()
        {
            if (!confirmingGiveUp)
            {
                confirmingGiveUp = true;
                SetGiveUpLabel();
                return false;
            }
            confirmingGiveUp = false;
            Close();
            if (playerHealth != null)
                playerHealth.Kill();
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
            openButton.onClick.RemoveAllListeners();
            openButton.onClick.AddListener(() => Open());
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(Close);
            giveUpButton.onClick.RemoveAllListeners();
            giveUpButton.onClick.AddListener(() => GiveUp());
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
            if (IsOpen)
                Close();
            else
                Open();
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

        private void SetGiveUpLabel()
        {
            var label = giveUpButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = confirmingGiveUp ? ConfirmLabel : GiveUpLabel;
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
            openButton = MenuWidgets.FramedButton(root, "SettingsButton", "Ayarlar", font, 8, buttonFrame, null, 1f,
                new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(64f, 18f));
            NoWrap(openButton);

            var dimRect = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dimRect);
            panel = dimRect.gameObject;
            HudFactory.Fill(dimRect, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            var window = HudFactory.Rect(dimRect, "Window", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(WindowWidth, WindowHeight));
            if (windowSprite != null)
                HudFactory.Sliced(window, "Frame", windowSprite, pixelScale: RunEndScreen.WindowPixelScale);
            else
                HudFactory.Frame(window);

            // Başlık pencerenin pirinç plakasında.
            var title = HudFactory.Label(window, "Title", font, 8, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f));
            title.text = "Ayarlar";
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.05f, 0.02f);
            outline.effectDistance = new Vector2(1f, -1f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(76f, 18f));

            masterSlider = BuildSliderRow(window, "Master", "Ana Ses", RowTop);
            effectsSlider = BuildSliderRow(window, "Effects", "Efekt Sesi", RowTop - RowStep);
            enemiesSlider = BuildSliderRow(window, "Enemies", "Düşman Sesi", RowTop - RowStep * 2f);

            resumeButton = MenuWidgets.FramedButton(window, "Resume", "Devam", font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(-50f, 40f), new Vector2(84f, 22f));
            giveUpButton = MenuWidgets.FramedButton(window, "GiveUp", GiveUpLabel, font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(50f, 40f), new Vector2(96f, 22f));
            NoWrap(resumeButton);
            NoWrap(giveUpButton);
            giveUpButton.GetComponentInChildren<Text>().color = new Color(1f, 0.5f, 0.42f);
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
