using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Parşömen alınınca sol altta, ekranın kenarından kayarak bir levha çıkar (parşömenin simgesi ve "+ adı"), bir süre
    /// durur, sonra kenara geri girer. Levha görünürken yeni parşömen gelirse yazı değişir ve bekleme baştan başlar
    /// (çıkıyorsa geri kayar).
    /// </summary>
    public class LootToast : MonoBehaviour
    {
        public const float SlideSeconds = 0.25f;
        /// <summary>Levhanın yerindeyken ekranın sol kenarına uzaklığı.</summary>
        public const float Margin = 8f;

        [SerializeField] private DungeonRun run;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image icon;
        [SerializeField] private Text label;
        [SerializeField] private Sprite fallbackIcon;
        [SerializeField] private float visibleSeconds = 2f;

        private float shownAt = float.NegativeInfinity;

        public bool IsShowing { get; private set; }
        public string Text => label != null ? label.text : string.Empty;
        public float VisibleSeconds => visibleSeconds;
        public RectTransform Panel => panel;

        public static string Format(ScrollDefinition scroll) => "+ " + scroll.displayName;

        /// <summary>Kayma oranı: 0 kenarın dışında, 1 yerinde. Önce kayarak girer, bekler, kayarak çıkar.</summary>
        public static float SlideAmount(float elapsed, float hold)
        {
            if (elapsed <= 0f)
                return 0f;
            if (elapsed < SlideSeconds)
                return EaseOut(elapsed / SlideSeconds);
            if (elapsed < SlideSeconds + hold)
                return 1f;
            var t = (elapsed - SlideSeconds - hold) / SlideSeconds;
            return t >= 1f ? 0f : 1f - t * t;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        public void Bind(DungeonRun dungeonRun, RectTransform toastPanel, Image toastIcon, Text text, Sprite defaultIcon)
        {
            if (isActiveAndEnabled && run != null)
                run.LootGained -= Show;

            run = dungeonRun;
            panel = toastPanel;
            icon = toastIcon;
            label = text;
            fallbackIcon = defaultIcon;
            Hide();

            if (isActiveAndEnabled && run != null)
                run.LootGained += Show;
        }

        public void Show(ScrollDefinition scroll)
        {
            if (panel == null || label == null || scroll == null)
                return;

            label.text = Format(scroll);
            if (icon != null)
                icon.sprite = scroll.icon != null ? scroll.icon : fallbackIcon;
            panel.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

            // Görünürken gelirse bulunduğu yerden devam eder: giriş eğrisinde aynı noktaya denk gelen ana sarılır.
            var now = Time.unscaledTime;
            var current = IsShowing ? SlideAmount(now - shownAt, visibleSeconds) : 0f;
            shownAt = now - (1f - Mathf.Sqrt(1f - Mathf.Clamp01(current))) * SlideSeconds;
            IsShowing = true;
            Place(SlideAmount(now - shownAt, visibleSeconds));
        }

        private void Hide()
        {
            IsShowing = false;
            if (panel != null)
                panel.gameObject.SetActive(false);
        }

        private void Place(float amount)
        {
            var hidden = -panel.rect.width * panel.localScale.x - Margin;
            panel.anchoredPosition = new Vector2(Mathf.Lerp(hidden, Margin, amount), panel.anchoredPosition.y);
        }

        private void OnEnable()
        {
            if (run != null)
                run.LootGained += Show;
        }

        private void OnDisable()
        {
            if (run != null)
                run.LootGained -= Show;
        }

        private void Update()
        {
            if (!IsShowing)
                return;
            var elapsed = Time.unscaledTime - shownAt;
            if (elapsed >= SlideSeconds * 2f + visibleSeconds)
            {
                Hide();
                return;
            }
            Place(SlideAmount(elapsed, visibleSeconds));
        }
    }
}
