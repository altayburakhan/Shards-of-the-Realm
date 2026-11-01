using System;
using System.Collections;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Giriş hikâyesi (giriş sahnesinde, amblemden önce): PixelLab resimleri tam ekran, yavaşça yakınlaşıp kayar; altta
    /// metin daktilo gibi yazılır (tr.txt: story.1 ...), sahneler kararıp geçer. Kristal parçalanma sahnesinde ekran
    /// parlar ve sarsılır (buz kırılması ve derin vuruş). Yazı akarken her harfte 8-bit bip. Arkada iki katmanlı müzik:
    /// huzurlu sahnelerde aydınlık (DarkPanels dışı), parçalanma ve çarpıklaşmada karanlık ortam; aralarında yumuşak geçiş.
    /// Tık / Boşluk / Enter: yazıyı tamamlar, sonra sonraki sahne; Esc: hikâyeyi atlar.
    /// İlk açılışta bir kez oynar (SeenPrefKey); ana menüdeki "Hikâye" düğmesi ReplayRequested ile yeniden oynatır.
    /// </summary>
    public class StoryScreen : MonoBehaviour
    {
        public const string SeenPrefKey = "Shards.StorySeen";
        public const float CharsPerSecond = 32f;
        /// <summary>Yazı bittikten sonra okuma ve resmi inceleme süresi.</summary>
        public const float HoldSeconds = 6.8f;
        public const float FadeSeconds = 0.7f;
        /// <summary>Resmin yakınlaşması (sahne boyunca 1'den bu kata).</summary>
        public const float ZoomTo = 1.07f;
        /// <summary>Patlama (parlama ve sarsıntı) olan sahnenin sırası.</summary>
        public const int ShatterPanel = 1;
        /// <summary>Karanlık müziğin çaldığı sahneler (parçalanma, çarpıklaşma).</summary>
        public static readonly int[] DarkPanels = { 1, 2 };
        /// <summary>İki müzik arasındaki geçiş süresi.</summary>
        public const float MusicCrossfadeSeconds = 2.5f;
        private const float PanelWidth = 1280f;
        private const float PanelHeight = 720f;
        private static readonly Color TextColor = new Color(0.95f, 0.92f, 0.86f);

        /// <summary>Ana menüden "Hikâye": giriş sahnesi hikâyeyi yeniden oynatır, sonra menüye döner.</summary>
        public static bool ReplayRequested { get; set; }

        /// <summary>Oynatılmalı mı: ilk açılış ya da menüden istendi.</summary>
        public static bool ShouldPlay => ReplayRequested || PlayerPrefs.GetInt(SeenPrefKey, 0) == 0;

        [SerializeField] private Sprite[] panels = new Sprite[0];
        [SerializeField] private string[] textKeys = new string[0];
        [SerializeField] private Font font;
        [SerializeField] private AudioClip lightMusic;
        [SerializeField] private AudioClip darkMusic;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.5f;

        private AudioSource lightSource;
        private AudioSource darkSource;
        /// <summary>Müziğin hedefi: 0 aydınlık, 1 karanlık; ses düzeyi (sonda sıfıra iner).</summary>
        private float darkTarget;
        private float darkMix;
        private float musicLevel;
        private float musicLevelTarget = 1f;

        private RectTransform root;
        private Image picture;
        private Text caption;
        private Text hint;
        private CanvasGroup black;
        private Image flash;
        private bool advance;
        private bool skipAll;

        public bool IsPlaying { get; private set; }
        public int PanelCount => panels != null ? panels.Length : 0;
        public string CaptionText => caption != null ? caption.text : string.Empty;

        public void Bind(Sprite[] pictures, string[] captionKeys, Font labelFont)
        {
            panels = pictures ?? new Sprite[0];
            textKeys = captionKeys ?? new string[0];
            font = labelFont;
        }

        public void SetMusic(AudioClip light, AudioClip dark, float volume)
        {
            lightMusic = light;
            darkMusic = dark;
            musicVolume = Mathf.Clamp01(volume);
        }

        public bool HasMusic => lightMusic != null && darkMusic != null;

        private AudioSource MusicSource(string name, AudioClip clip)
        {
            if (clip == null)
                return null;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.Play();
            return source;
        }

        private void UpdateMusic()
        {
            var step = Time.unscaledDeltaTime / MusicCrossfadeSeconds;
            darkMix = Mathf.MoveTowards(darkMix, darkTarget, step);
            musicLevel = Mathf.MoveTowards(musicLevel, musicLevelTarget, step);
            var volume = musicVolume * AudioPrefs.Music * musicLevel;
            if (lightSource != null)
                lightSource.volume = volume * (1f - darkMix);
            if (darkSource != null)
                darkSource.volume = volume * darkMix;
        }

        /// <summary>Hikâyeyi oynatır; bitince (ya da atlanınca) onDone çağrılır.</summary>
        public void Play(Action onDone)
        {
            EnsureBuilt();
            StartCoroutine(Run(onDone));
        }

        private IEnumerator Run(Action onDone)
        {
            IsPlaying = true;
            lightSource ??= MusicSource("StoryMusicLight", lightMusic);
            darkSource ??= MusicSource("StoryMusicDark", darkMusic);
            musicLevel = 0f;
            musicLevelTarget = 1f;
            darkMix = darkTarget = 0f;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            black.alpha = 1f;
            hint.text = Loc.Get("story.skip_hint");
            for (var i = 0; i < panels.Length && !skipAll; i++)
                yield return ShowPanel(i);
            // Kararıp biter; müzik de söner.
            musicLevelTarget = 0f;
            for (var t = 0f; t < MusicCrossfadeSeconds; t += Time.unscaledDeltaTime)
            {
                black.alpha = Mathf.Max(black.alpha, t / FadeSeconds);
                yield return null;
            }
            if (lightSource != null)
                lightSource.Stop();
            if (darkSource != null)
                darkSource.Stop();
            black.alpha = 1f;
            PlayerPrefs.SetInt(SeenPrefKey, 1);
            PlayerPrefs.Save();
            ReplayRequested = false;
            IsPlaying = false;
            root.gameObject.SetActive(false);
            onDone?.Invoke();
        }

        private IEnumerator ShowPanel(int index)
        {
            picture.sprite = panels[index];
            caption.text = string.Empty;
            darkTarget = System.Array.IndexOf(DarkPanels, index) >= 0 ? 1f : 0f;
            var full = index < textKeys.Length ? Loc.Get(textKeys[index]) : string.Empty;
            var pan = (index % 2 == 0 ? 1f : -1f) * 24f;
            var elapsed = 0f;
            var shownChars = 0f;
            advance = false;

            void Animate()
            {
                // Ken Burns: yavaş yakınlaşma ve yana kayma (sahne süresine göre değil, zamana göre; uzun sahnede durur).
                var k = Mathf.Clamp01(elapsed / 13f);
                picture.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, ZoomTo, k);
                picture.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-pan, pan, k), 0f);
            }

            // Karanlıktan açılır.
            for (var t = 0f; t < FadeSeconds && !skipAll; t += Time.unscaledDeltaTime)
            {
                elapsed += Time.unscaledDeltaTime;
                black.alpha = 1f - t / FadeSeconds;
                Animate();
                yield return null;
            }
            black.alpha = 0f;
            if (index == ShatterPanel && !skipAll)
                yield return Shatter();

            // Yazı daktilo gibi; tık yazıyı tamamlar.
            while (shownChars < full.Length && !skipAll)
            {
                elapsed += Time.unscaledDeltaTime;
                shownChars += Time.unscaledDeltaTime * CharsPerSecond;
                if (advance)
                {
                    shownChars = full.Length;
                    advance = false;
                }
                var visible = Mathf.Min(full.Length, Mathf.FloorToInt(shownChars));
                // Yeni beliren her harfte (boşluk değilse) yazı bipi.
                if (visible > caption.text.Length && !char.IsWhiteSpace(full[visible - 1]))
                    SfxPlayer.Play(SfxId.StoryType);
                caption.text = full.Substring(0, visible);
                Animate();
                yield return null;
            }
            caption.text = full;

            // Okuma süresi; tık geçer.
            for (var t = 0f; t < HoldSeconds && !advance && !skipAll; t += Time.unscaledDeltaTime)
            {
                elapsed += Time.unscaledDeltaTime;
                Animate();
                yield return null;
            }
            advance = false;

            // Kararır.
            for (var t = 0f; t < FadeSeconds && !skipAll; t += Time.unscaledDeltaTime)
            {
                elapsed += Time.unscaledDeltaTime;
                black.alpha = t / FadeSeconds;
                Animate();
                yield return null;
            }
            black.alpha = 1f;
        }

        /// <summary>Kristalin parçalanması: beyaz-mor parlama ve sönen sarsıntı.</summary>
        private IEnumerator Shatter()
        {
            // Kristal kırılır: buz parçalanması ve altında derin vuruş.
            SfxPlayer.Play(SfxId.CrystalShatter);
            SfxPlayer.Play(SfxId.BossSlam, 0.7f);
            flash.enabled = true;
            const float seconds = 0.8f;
            for (var t = 0f; t < seconds && !skipAll; t += Time.unscaledDeltaTime)
            {
                var k = t / seconds;
                flash.color = new Color(0.95f, 0.85f, 1f, (1f - k) * 0.85f);
                root.anchoredPosition = UnityEngine.Random.insideUnitCircle * (1f - k) * 14f;
                yield return null;
            }
            flash.enabled = false;
            root.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            UpdateMusic();
            if (!IsPlaying)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                skipAll = true;
                return;
            }
            var mouse = Mouse.current;
            var touch = Touchscreen.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                                      keyboard.eKey.wasPressedThisFrame)) ||
                (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                (touch != null && touch.primaryTouch.press.wasPressedThisFrame) ||
                (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame))
                advance = true;
            if (gamepad != null && gamepad.startButton.wasPressedThisFrame)
                skipAll = true;
        }

        private void EnsureBuilt()
        {
            if (root != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();
            root = HudFactory.Rect(transform, "Story", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(root);
            HudFactory.Fill(root, "Background", Color.black).raycastTarget = true;

            // Resim ekranı biraz taşacak kadar büyük: kayınca kenar görünmez.
            picture = HudFactory.Icon(root, "Picture", null, new Vector2(PanelWidth, PanelHeight) * 1.08f);
            picture.preserveAspect = false;
            var pictureRect = picture.rectTransform;
            pictureRect.anchorMin = pictureRect.anchorMax = pictureRect.pivot = new Vector2(0.5f, 0.5f);

            // Altta okunurluk için karartma şeridi ve metin.
            var band = HudFactory.Fill(root, "Band", new Color(0f, 0f, 0f, 0.6f));
            band.rectTransform.anchorMin = Vector2.zero;
            band.rectTransform.anchorMax = new Vector2(1f, 0f);
            band.rectTransform.pivot = new Vector2(0.5f, 0f);
            band.rectTransform.offsetMin = Vector2.zero;
            band.rectTransform.offsetMax = new Vector2(0f, 150f);
            caption = HudFactory.Label(root, "Caption", font, 28, TextAnchor.MiddleCenter, TextColor);
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            caption.lineSpacing = 1.2f;
            var captionRect = caption.rectTransform;
            captionRect.anchorMin = captionRect.anchorMax = captionRect.pivot = new Vector2(0.5f, 0f);
            captionRect.anchoredPosition = new Vector2(0f, 30f);
            captionRect.sizeDelta = new Vector2(1160f, 104f);
            var outline = caption.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.02f, 0.08f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            hint = HudFactory.Label(root, "Hint", font, 20, TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.45f));
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            var hintRect = hint.rectTransform;
            hintRect.anchorMin = hintRect.anchorMax = hintRect.pivot = Vector2.one;
            hintRect.anchoredPosition = new Vector2(-20f, -16f);
            hintRect.sizeDelta = new Vector2(400f, 30f);

            flash = HudFactory.Fill(root, "Flash", Color.white);
            flash.enabled = false;
            var blackGo = HudFactory.Fill(root, "Black", Color.black);
            black = blackGo.gameObject.AddComponent<CanvasGroup>();
            black.blocksRaycasts = false;
            root.gameObject.SetActive(false);
        }
    }
}
