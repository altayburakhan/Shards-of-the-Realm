using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kolla gezinirken seçili öğenin çevresindeki imleç: dört köşede koyu konturlu altın köşebent, nefes alır gibi
    /// hafifçe açılıp kapanır, öğeden öğeye kayarak geçer. Bütün tuvallerin üstünde kendi tuvalinde (640x360 sanat
    /// pikseli) çizilir; hiçbir tıklamayı tutmaz. GamepadNavigator kurar ve yönetir.
    /// </summary>
    public class SelectionCursor : MonoBehaviour
    {
        public const float ArmLength = 6f;
        public const float Thickness = 2f;
        public const float Margin = 2f;
        public const float Breath = 1.5f;
        public const float SlideSeconds = 0.07f;

        private static readonly Color Gold = new Color(1f, 0.84f, 0.42f, 1f);
        private static readonly Color Outline = new Color(0.1f, 0.05f, 0.02f, 1f);

        private RectTransform root;
        private RectTransform frame;
        private CanvasGroup group;
        private Vector2 min;
        private Vector2 max;
        private bool visible;
        private bool placed;

        public bool IsVisible => visible;

        public static SelectionCursor Create(Transform parent)
        {
            var go = new GameObject("SelectionCursor", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 360f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var cursor = go.AddComponent<SelectionCursor>();
            cursor.Build();
            return cursor;
        }

        private void Build()
        {
            root = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            frame = HudFactory.Rect(root, "Frame", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            frame.pivot = new Vector2(0.5f, 0.5f);
            // Köşeler: (sol/sağ, alt/üst). Önce kontur, üstüne altın.
            for (var corner = 0; corner < 4; corner++)
            {
                var anchor = new Vector2(corner % 2, corner / 2);
                var sign = new Vector2(anchor.x < 0.5f ? 1f : -1f, anchor.y < 0.5f ? 1f : -1f);
                foreach (var outline in new[] { true, false })
                {
                    var grow = outline ? 1f : 0f;
                    Bar(anchor, sign, new Vector2(ArmLength + grow * 2f, Thickness + grow * 2f), grow, outline);
                    Bar(anchor, sign, new Vector2(Thickness + grow * 2f, ArmLength + grow * 2f), grow, outline);
                }
            }
        }

        private void Bar(Vector2 anchor, Vector2 sign, Vector2 size, float grow, bool outline)
        {
            var bar = HudFactory.Fill(frame, outline ? "Outline" : "Gold", outline ? Outline : Gold);
            var rect = bar.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = size;
            // Köşe dışa doğru: kontur bir piksel taşar.
            rect.anchoredPosition = new Vector2(-sign.x * grow, -sign.y * grow);
        }

        public void Show(RectTransform target)
        {
            if (!TargetBounds(target, out var targetMin, out var targetMax))
            {
                Hide();
                return;
            }
            if (!visible || !placed)
            {
                min = targetMin;
                max = targetMax;
                placed = true;
            }
            else
            {
                var t = 1f - Mathf.Exp(-Time.unscaledDeltaTime / SlideSeconds);
                min = Vector2.Lerp(min, targetMin, t);
                max = Vector2.Lerp(max, targetMax, t);
            }
            visible = true;
            group.alpha = 1f;

            var breath = (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)) * Breath;
            var pad = Margin + breath;
            frame.anchoredPosition = Snap((min + max) * 0.5f);
            frame.sizeDelta = Snap(max - min + Vector2.one * pad * 2f);
        }

        public void Hide()
        {
            visible = false;
            placed = false;
            if (group != null)
                group.alpha = 0f;
        }

        /// <summary>Hedefin köşeleri bu tuvalin yerel biriminde (ortadan).</summary>
        private bool TargetBounds(RectTransform target, out Vector2 targetMin, out Vector2 targetMax)
        {
            targetMin = targetMax = Vector2.zero;
            if (target == null)
                return false;
            var canvas = target.GetComponentInParent<Canvas>();
            if (canvas == null)
                return false;
            var camera = canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            targetMin = new Vector2(float.MaxValue, float.MaxValue);
            targetMax = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in corners)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(camera, corner);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
                targetMin = Vector2.Min(targetMin, local);
                targetMax = Vector2.Max(targetMax, local);
            }
            return targetMax.x > targetMin.x && targetMax.y > targetMin.y;
        }

        private static Vector2 Snap(Vector2 value) => new Vector2(Mathf.Round(value.x), Mathf.Round(value.y));
    }
}
