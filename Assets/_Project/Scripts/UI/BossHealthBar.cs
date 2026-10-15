using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Boss ortaya çıkınca ekranın üstünde adı ve can çubuğu görünür; boss ölünce gizlenir.
    /// Arayüzünü kendisi kurar.
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        public const float BarWidth = 320f;
        public const float BarHeight = 10f;

        [SerializeField] private DungeonRun run;
        [SerializeField] private Font font;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Text label;

        private Health boss;

        public bool IsShown => root != null && root.activeSelf;
        public float FillAmount => fill != null ? fill.anchorMax.x : 0f;
        public string Label => label != null ? label.text : string.Empty;

        public static float Fraction(int current, int max) => max <= 0 ? 0f : Mathf.Clamp01((float)current / max);

        public void Bind(DungeonRun dungeonRun, Font labelFont = null)
        {
            if (isActiveAndEnabled && run != null)
                run.BossSpawned -= Show;

            run = dungeonRun;
            if (labelFont != null)
                font = labelFont;
            EnsureBuilt();
            Hide();

            if (isActiveAndEnabled && run != null)
                run.BossSpawned += Show;
        }

        public void Show(BossController controller)
        {
            EnsureBuilt();
            Detach();
            boss = controller.Health;
            boss.Changed += OnChanged;
            boss.Died += Hide;
            label.text = BossController.DisplayName;
            OnChanged(boss.Current, boss.Max);
            root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void Awake()
        {
            EnsureBuilt();
            if (boss == null)
                Hide();
        }

        private void OnEnable()
        {
            if (run != null)
                run.BossSpawned += Show;
        }

        private void OnDisable()
        {
            if (run != null)
                run.BossSpawned -= Show;
            Detach();
        }

        private void Detach()
        {
            if (boss == null)
                return;
            boss.Changed -= OnChanged;
            boss.Died -= Hide;
            boss = null;
        }

        private void OnChanged(int current, int max)
        {
            fill.anchorMax = new Vector2(Fraction(current, max), 1f);
            fill.offsetMax = Vector2.zero;
        }

        private void EnsureBuilt()
        {
            if (root != null)
                return;
            if (font == null)
                font = UiFactory.DefaultFont();

            root = new GameObject("BossBar", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -30f);
            rootRect.sizeDelta = new Vector2(BarWidth, BarHeight + 20f);

            label = UiFactory.CreateText(root.transform, "Name", BossController.DisplayName, font, 14, BarWidth, 18f);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0.5f, 1f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(BarWidth, 18f);
            label.color = new Color(0.85f, 0.7f, 1f);

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            var backRect = (RectTransform)background.transform;
            backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2(0.5f, 0f);
            backRect.anchoredPosition = Vector2.zero;
            backRect.sizeDelta = new Vector2(BarWidth, BarHeight);
            var backImage = background.GetComponent<Image>();
            backImage.color = new Color(0.1f, 0.05f, 0.1f, 0.9f);
            backImage.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(background.transform, false);
            fill = (RectTransform)fillGo.transform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fillImage = fillGo.GetComponent<Image>();
            fillImage.color = new Color(0.7f, 0.15f, 0.35f, 1f);
            fillImage.raycastTarget = false;
        }
    }
}
