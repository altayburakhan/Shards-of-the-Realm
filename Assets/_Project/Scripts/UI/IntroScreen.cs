using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyun açılırken Unity logosunun yerine çıkan giriş: siyahta kristal amblem (PixelLab animasyonu) parlayarak büyür,
    /// altında oyunun adı belirir, sonra kararıp ana menüye geçer. Herhangi bir tuş, tık ya da dokunuş atlatır.
    /// Hikâye (StoryScreen) oynanacaksa önce o oynar; menüden yeniden izlenince hikâyeden sonra doğrudan menüye dönülür.
    /// </summary>
    public class IntroScreen : MonoBehaviour
    {
        public const float EmblemAppearSeconds = 1.1f;
        public const float TitleDelaySeconds = 1.0f;
        public const float TitleFadeSeconds = 0.9f;
        public const float HoldUntilSeconds = 4.2f;
        public const float FadeOutSeconds = 0.7f;
        public const float FramesPerSecond = 10f;
        private const float EmblemSize = 288f;
        private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);

        [SerializeField] private Sprite[] frames;
        [SerializeField] private Font font;
        [SerializeField] private string nextScene;
        [SerializeField] private StoryScreen story;

        private Image emblem;
        private CanvasGroup emblemGroup;
        private CanvasGroup titleGroup;
        private CanvasGroup fade;
        private Shadow titleGlow;
        private float startTime;
        private bool leaving;

        public string NextScene => nextScene;
        public int FrameCount => frames != null ? frames.Length : 0;

        public void Bind(Sprite[] emblemFrames, Font titleFont, string sceneAfter, StoryScreen storyScreen = null)
        {
            frames = emblemFrames;
            font = titleFont;
            nextScene = sceneAfter;
            story = storyScreen;
        }

        private bool storyPlaying;
        private bool skipEmblem;

        private void Awake()
        {
            if (font == null)
                font = UiFactory.DefaultFont();
            var root = (RectTransform)transform;
            HudFactory.Fill(root, "Background", Color.black);

            var emblemRect = HudFactory.Rect(root, "Emblem", new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), Vector2.one * EmblemSize);
            emblemGroup = emblemRect.gameObject.AddComponent<CanvasGroup>();
            emblem = HudFactory.Icon(emblemRect, "Frames", frames != null && frames.Length > 0 ? frames[0] : null,
                Vector2.one * EmblemSize);
            emblemGroup.alpha = 0f;

            var title = HudFactory.Rect(root, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(900f, 120f));
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            var name = TitleLine(title, "Name", Core.Localization.Loc.Get("game.title_1"), 64, 0f, 70f);
            titleGlow = name.gameObject.AddComponent<Shadow>();
            titleGlow.effectColor = new Color(0.75f, 0.45f, 1f, 0.5f);
            titleGlow.effectDistance = new Vector2(0f, -5f);
            TitleLine(title, "Subtitle", Core.Localization.Loc.Get("game.title_2"), 32, -72f, 36f);

            fade = UiFactory.CreateFadeOverlay(transform);
        }

        private Text TitleLine(RectTransform parent, string name, string text, int size, float top, float height)
        {
            var label = HudFactory.Label(parent, name, font, size, TextAnchor.MiddleCenter, Gold);
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, top);
            rect.sizeDelta = new Vector2(900f, height);
            return label;
        }

        private void Start()
        {
            startTime = Time.unscaledTime;
            if (story == null || !StoryScreen.ShouldPlay)
                return;
            var replay = StoryScreen.ReplayRequested;
            storyPlaying = true;
            story.Play(() =>
            {
                storyPlaying = false;
                startTime = Time.unscaledTime;
                // Menüden izlendiyse amblem yeniden oynamaz.
                if (replay)
                {
                    skipEmblem = true;
                    StartCoroutine(Leave());
                }
            });
        }

        private void Update()
        {
            if (storyPlaying || skipEmblem)
                return;
            var time = Time.unscaledTime - startTime;

            if (frames != null && frames.Length > 0)
                emblem.sprite = frames[(int)(time * FramesPerSecond) % frames.Length];

            // Amblem: saydamdan belirir ve hafifçe büyüyerek yerine oturur.
            var appear = Mathf.Clamp01(time / EmblemAppearSeconds);
            var eased = 1f - (1f - appear) * (1f - appear);
            emblemGroup.alpha = eased;
            emblemGroup.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, eased);

            titleGroup.alpha = Mathf.Clamp01((time - TitleDelaySeconds) / TitleFadeSeconds);
            var glow = titleGlow.effectColor;
            glow.a = 0.35f + 0.25f * Mathf.Sin(time * 2f);
            titleGlow.effectColor = glow;

            if (!leaving && (time >= HoldUntilSeconds || (time > 0.2f && SkipPressed())))
                StartCoroutine(Leave());
        }

        private static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return true;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                return true;
            var gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame ||
                                       gamepad.startButton.wasPressedThisFrame);
        }

        private IEnumerator Leave()
        {
            leaving = true;
            yield return UiFactory.Fade(fade, fade.alpha, 1f, FadeOutSeconds);
            if (!string.IsNullOrEmpty(nextScene))
                SceneManager.LoadScene(nextScene);
        }
    }
}
