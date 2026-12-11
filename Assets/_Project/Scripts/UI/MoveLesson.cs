using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda ilk hareket dersi (SHA-207, onboarding'in ilk adımı). Oyuna ilk girişte oyun donar; yürüme bölgesinde
    /// bir el belirir, ekrana basar, sağa sola sürükler, kalkar ve bunu tekrarlar. Oyuncu parmağıyla sürükleyince (hayalet
    /// çubuk itilince) el kaybolur, oyun sürer. Yazı yok. Bir kez görülür (PlayerPrefs); Sandbox'ta ipuçlarıyla sıfırlanır.
    /// MobileControls kurulurken eklenir, sahne dosyasına dokunmaz.
    /// </summary>
    public class MoveLesson : MonoBehaviour
    {
        public const string PrefKey = "lesson.move.seen";

        /// <summary>Sahne açıldıktan bu kadar sonra (gerçek zaman) ders başlar: bölüm levhası ve kamera otursun.</summary>
        public const float StartDelaySeconds = 0.6f;

        /// <summary>Çubuk bu kadar itilince ders biter (0..1).</summary>
        public const float DoneAtStick = 0.5f;

        /// <summary>Elin bir döngüsü (sn): iner, sağa, sola, ortaya sürükler, kalkar, bekler.</summary>
        public const float LoopSeconds = 2.6f;

        /// <summary>Elin sağa / sola sürükleme mesafesi (tuval birimi).</summary>
        public const float DragDistance = 64f;

        /// <summary>El piksel başına bu kadar tuval birimi.</summary>
        public const float HandUnit = 3.5f;

        /// <summary>Ekranı karartma (oyunun durduğu belli olsun; dokunuşu engellemez).</summary>
        public const float DimAlpha = 0.35f;

        private static bool? seenCache;

        public static bool Seen => seenCache ??= PlayerPrefs.GetInt(PrefKey, 0) == 1;

        public static void ResetSeen()
        {
            seenCache = false;
            PlayerPrefs.DeleteKey(PrefKey);
        }

        private TouchStick stick;
        private RectTransform zone;
        private RectTransform root;
        private RectTransform hand;
        private Image handImage;
        private Image ring;
        private Image dim;
        private float startAt;
        private float timeScaleBefore = 1f;
        private PlayerInputReader pausedInput;

        /// <summary>Ders sürüyor mu (oyun donuk, el ekranda).</summary>
        public bool IsRunning { get; private set; }

        /// <summary>Dersi ekler (görülmemişse); controls: MobileControls'ün kökü, moveStick: hayalet yürüme çubuğu.</summary>
        public static MoveLesson AddTo(RectTransform controls, TouchStick moveStick)
        {
            if (Seen || moveStick == null || !Application.isPlaying)
                return null;
            var lesson = controls.gameObject.AddComponent<MoveLesson>();
            lesson.stick = moveStick;
            lesson.zone = (RectTransform)moveStick.transform;
            lesson.startAt = Time.unscaledTime + StartDelaySeconds;
            return lesson;
        }

        private void Update()
        {
            if (!IsRunning)
            {
                // Başka bir pencere oyunu durdurmuşsa (duraklatma, düşman tanıtımı) ders onun kapanmasını bekler.
                if (Time.unscaledTime < startAt || Time.timeScale <= 0f || stick == null || !ScreenClear())
                    return;
                Begin();
                return;
            }
            if (stick == null || (stick.IsHeld && stick.Value.magnitude >= DoneAtStick))
            {
                Finish();
                return;
            }
            Animate(Time.unscaledTime - startAt);
        }

        private ScreenFader fader;

        /// <summary>
        /// Bölüm açılışındaki siyahtan açılma bitti mi: açılma ölçekli zamanla ilerler, oyun erken donarsa ekran siyah kalır.
        /// </summary>
        private bool ScreenClear()
        {
            if (fader == null)
                fader = FindFirstObjectByType<ScreenFader>();
            return fader == null || fader.IsClear;
        }

        private void Begin()
        {
            IsRunning = true;
            startAt = Time.unscaledTime;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            // Donukken otomatik saldırı / iksir tetiklenmesin; çubuk yine yazar (TouchInput), ders onu okur.
            pausedInput = FindFirstObjectByType<PlayerInputReader>();
            if (pausedInput != null)
                pausedInput.enabled = false;
            Build();
            Animate(0f);
        }

        private void Finish()
        {
            IsRunning = false;
            seenCache = true;
            PlayerPrefs.SetInt(PrefKey, 1);
            PlayerPrefs.Save();
            if (root != null)
                Destroy(root.gameObject);
            if (Time.timeScale <= 0f)
                Time.timeScale = timeScaleBefore > 0f ? timeScaleBefore : 1f;
            if (pausedInput != null)
                pausedInput.enabled = true;
            pausedInput = null;
            Destroy(this);
        }

        private void OnDestroy()
        {
            // Sahne ders sürerken kapanırsa oyun donuk kalmasın.
            if (IsRunning && Time.timeScale <= 0f)
                Time.timeScale = timeScaleBefore > 0f ? timeScaleBefore : 1f;
        }

        private void Build()
        {
            var parent = (RectTransform)transform;
            root = HudFactory.Rect(parent, "MoveLesson", Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsLastSibling();

            dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, DimAlpha);
            dim.raycastTarget = false;

            // Dersin alanı yürüme bölgesiyle aynı (dik ekranda alt yarı).
            var area = HudFactory.Rect(root, "Area", Vector2.zero, Vector2.zero, Vector2.zero);
            area.anchorMin = zone.anchorMin;
            area.anchorMax = zone.anchorMax;
            area.offsetMin = area.offsetMax = Vector2.zero;

            var origin = HudFactory.Rect(area, "Origin", new Vector2(0.5f, 0.45f), Vector2.zero, Vector2.zero);

            ring = HudFactory.Rect(origin, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 46f)
                .gameObject.AddComponent<Image>();
            ring.sprite = ChunkyArt.SlotRim(true);
            ring.raycastTarget = false;

            var pixels = ChunkyArt.PointerHandPixels;
            hand = HudFactory.Rect(origin, "Hand", new Vector2(0.5f, 0.5f), Vector2.zero, pixels * HandUnit);
            hand.pivot = ChunkyArt.PointerHandTip;
            handImage = hand.gameObject.AddComponent<Image>();
            handImage.sprite = ChunkyArt.PointerHand;
            handImage.raycastTarget = false;
        }

        /// <summary>Elin bir döngüdeki hali: konum (x), basılı mı, saydamlık.</summary>
        public static void Pose(float t, out float x, out float press, out float alpha)
        {
            t = Mathf.Repeat(t, LoopSeconds);
            x = 0f;
            press = 0f;
            alpha = 1f;
            if (t < 0.25f)
            {
                alpha = t / 0.25f;
                return;
            }
            if (t < 0.4f)
            {
                press = (t - 0.25f) / 0.15f;
                return;
            }
            press = 1f;
            if (t < 0.85f)
                x = Ease((t - 0.4f) / 0.45f) * DragDistance;
            else if (t < 1.55f)
                x = Mathf.Lerp(DragDistance, -DragDistance, Ease((t - 0.85f) / 0.7f));
            else if (t < 1.95f)
                x = Mathf.Lerp(-DragDistance, 0f, Ease((t - 1.55f) / 0.4f));
            else if (t < 2.15f)
                press = 1f - (t - 1.95f) / 0.2f;
            else
            {
                press = 0f;
                alpha = 1f - Mathf.Clamp01((t - 2.15f) / 0.3f);
            }
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void Animate(float t)
        {
            if (hand == null)
                return;
            Pose(t, out var x, out var press, out var alpha);
            // Kalkıkken el biraz yukarıda ve büyük; basınca iner, ufalır (parmak ekrana değiyor).
            var lift = (1f - press) * 10f;
            hand.anchoredPosition = new Vector2(x, lift);
            hand.localScale = Vector3.one * Mathf.Lerp(1.08f, 0.94f, press);
            handImage.color = new Color(1f, 1f, 1f, alpha);
            // Dokunulan yer: halka basınca açılır, el kalkınca söner (hayalet çubuğun merkezi).
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, press);
            ring.color = new Color(ChunkyArt.Violet.Light.r, ChunkyArt.Violet.Light.g, ChunkyArt.Violet.Light.b,
                0.8f * press * alpha);
        }
    }
}
