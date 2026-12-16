using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda bölümün ilerleme çubuğu (SHA-249): ekranın üst ortasında, solunda bölüm numarası madalyonda. Bölümün
    /// düşmanları öldükçe dolar; hepsi ölünce (çıkış açık) yeşile döner ve hafifçe parlar. Boss odasında gizlenir (boss can
    /// çubuğu var). "Bölüm 2 · Düşman: 5" yazısının yerine geçer.
    /// </summary>
    public class StageProgressBar : MonoBehaviour
    {
        public static readonly Vector2 Position = new Vector2(0f, -30f);
        public const float BarWidth = 150f;
        public const float BarHeight = 16f;
        public const float MedalSize = 30f;
        public const int NumberSize = 16;
        /// <summary>Dolum bu hızla hedefe yaklaşır (saniyede kalan farkın katı).</summary>
        public const float FillSpeed = 8f;

        private static readonly Color FillColor = new Color(0.98f, 0.7f, 0.2f, 1f);
        private static readonly Color DoneColor = new Color(0.45f, 0.9f, 0.4f, 1f);

        private DungeonRun run;
        private RectTransform fill;
        private Image fillImage;
        private Text number;
        private int total;
        private float shown;
        private float target;

        /// <summary>Tuvale çubuğu kurar ve run'a bağlar.</summary>
        public static StageProgressBar Create(Transform canvas, DungeonRun run, Font font)
        {
            var existing = canvas.Find("StageProgress");
            if (existing != null)
                return existing.GetComponent<StageProgressBar>();
            var root = HudFactory.Rect(canvas, "StageProgress", new Vector2(0.5f, 1f), Position,
                new Vector2(BarWidth + MedalSize * 0.5f, MedalSize));
            var bar = root.gameObject.AddComponent<StageProgressBar>();
            bar.Build(root, font);
            bar.Bind(run);
            return bar;
        }

        private void Build(RectTransform root, Font font)
        {
            var well = ChunkyArt.Field(root, "Well", 1.5f);
            var wellRect = well.rectTransform;
            wellRect.anchorMin = new Vector2(0f, 0.5f);
            wellRect.anchorMax = new Vector2(1f, 0.5f);
            wellRect.offsetMin = new Vector2(MedalSize * 0.5f, -BarHeight * 0.5f);
            wellRect.offsetMax = new Vector2(0f, BarHeight * 0.5f);

            var track = HudFactory.Rect(wellRect, "Track", Vector2.zero, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(track);
            track.offsetMin = new Vector2(MedalSize * 0.5f, 3f);
            track.offsetMax = new Vector2(-3f, -4f);
            fillImage = HudFactory.Fill(track, "Fill", FillColor);
            fillImage.raycastTarget = false;
            fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var shine = HudFactory.Fill(fill, "Shine", new Color(1f, 1f, 1f, 0.28f));
            shine.raycastTarget = false;
            var shineRect = shine.rectTransform;
            shineRect.anchorMin = new Vector2(0f, 0.6f);
            shineRect.anchorMax = Vector2.one;
            shineRect.offsetMin = shineRect.offsetMax = Vector2.zero;

            var medal = HudFactory.Icon(root, "Medal", ChunkyArt.Round(ChunkyArt.Gold), Vector2.one * MedalSize);
            medal.raycastTarget = false;
            var medalRect = medal.rectTransform;
            medalRect.anchorMin = medalRect.anchorMax = new Vector2(0f, 0.5f);
            medalRect.anchoredPosition = new Vector2(MedalSize * 0.5f, 0f);
            number = HudFactory.Label(medalRect, "Number", font, NumberSize, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(number.rectTransform);
            number.raycastTarget = false;
            ChunkyArt.StyleText(PixelTextEffect.Apply(number), NumberSize, ChunkyArt.GoldInk, 1.5f);
        }

        public void Bind(DungeonRun dungeonRun)
        {
            Unsubscribe();
            run = dungeonRun;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (run == null)
                return;
            Unsubscribe();
            run.RoomStarted += OnRoomStarted;
            run.EnemiesRemainingChanged += OnEnemies;
            run.BossRoomStarted += OnBoss;
            run.RunCompleted += OnBoss;
            if (run.Progress != null)
                OnRoomStarted(run.Progress.RoomIndex, run.Progress.TotalRooms);
            if (run.IsInBossRoom)
                OnBoss();
        }

        private void Unsubscribe()
        {
            if (run == null)
                return;
            run.RoomStarted -= OnRoomStarted;
            run.EnemiesRemainingChanged -= OnEnemies;
            run.BossRoomStarted -= OnBoss;
            run.RunCompleted -= OnBoss;
        }

        private void OnRoomStarted(int roomIndex, int totalRooms)
        {
            SetVisible(true);
            total = 0;
            shown = target = 0f;
            if (number != null)
                number.text = Core.Localization.Loc.Number(roomIndex + 1);
            OnEnemies(run.EnemiesRemaining);
            Apply();
        }

        private void OnEnemies(int remaining)
        {
            total = Mathf.Max(total, remaining);
            target = Fraction(total, remaining);
        }

        /// <summary>Öldürülenlerin oranı (düşman yoksa 0: bölüm henüz kurulmadı).</summary>
        public static float Fraction(int total, int remaining) =>
            total <= 0 ? 0f : Mathf.Clamp01(1f - (float)Mathf.Max(0, remaining) / total);

        // Nesne kapatılmaz (olaylardan düşerdi): görünmez yapılır.
        private void OnBoss() => SetVisible(false);

        private void SetVisible(bool visible)
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = false;
        }

        private void Update()
        {
            if (Mathf.Abs(shown - target) > 0.0005f)
                shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-FillSpeed * Time.unscaledDeltaTime));
            Apply();
        }

        private void Apply()
        {
            if (fill == null)
                return;
            fill.anchorMax = new Vector2(shown, 1f);
            var done = total > 0 && target >= 1f;
            var color = done ? DoneColor : FillColor;
            if (done)
                color = Color.Lerp(color, Color.white, 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)));
            fillImage.color = color;
        }
    }
}
