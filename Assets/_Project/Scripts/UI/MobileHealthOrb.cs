using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda can küresi (SHA-147; PC'de kurulmaz, MobileControls ekler):
    /// - Can yazısı büyük (küçük ekranda okunur) ve kalın gölgeli.
    /// - İksir rozeti büyük (başparmakla kolay dokunulur).
    /// - Can LowFraction'ın altına inince küre nabız gibi atar, yazı kızarır, ekran kenarları kırmızı yanıp söner;
    ///   eşiğin altına ilk düşüşte telefon kısa titrer.
    /// </summary>
    public class MobileHealthOrb : MonoBehaviour
    {
        /// <summary>Can bu oranın altındayken uyarı.</summary>
        public const float LowFraction = 0.3f;
        /// <summary>Can yazısı bu kat büyük.</summary>
        public const float LabelScale = 1.5f;
        /// <summary>İksir rozeti bu kat büyük.</summary>
        public const float PotionScale = 1.3f;
        /// <summary>Düşük canda kürenin nabız genliği ve hızı.</summary>
        public const float PulseAmount = 0.07f;
        public const float PulseSpeed = 7f;
        /// <summary>Düşük canda ekran kenarı kırmızısının en yüksek görünürlüğü.</summary>
        public const float EdgeMaxAlpha = 0.35f;

        private static readonly Color LowLabel = new Color(1f, 0.45f, 0.4f, 1f);
        private static readonly Color EdgeColor = new Color(0.75f, 0.05f, 0.05f, 1f);

        private Health health;
        private Text label;
        private Color labelColor = Color.white;
        private Vector3 baseScale = Vector3.one;
        private Image[] edges;
        private bool wasLow;

        /// <summary>Küreyi (HealthBar), iksir rozetini ve kenar uyarısının tuvalini bağlar.</summary>
        public void Bind(RectTransform potionBadge, RectTransform canvasRoot)
        {
            baseScale = transform.localScale;
            var plate = transform.Find("Plate");
            label = plate != null ? plate.GetComponentInChildren<Text>(true) : null;
            if (label != null)
            {
                labelColor = label.color;
                label.fontSize = Mathf.RoundToInt(label.fontSize * LabelScale);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                var shadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
                shadow.effectDistance = new Vector2(1f, -1f);
            }
            if (potionBadge != null)
                potionBadge.localScale = Vector3.one * PotionScale;
            if (canvasRoot != null)
                edges = BuildEdges(canvasRoot);
        }

        /// <summary>Ekranın dört kenarında içe doğru solan kırmızı şeritler (dokunmaları tutmaz).</summary>
        private static Image[] BuildEdges(RectTransform canvasRoot)
        {
            var holder = HudFactory.Rect(canvasRoot, "LowHealthEdges", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(holder);
            holder.SetAsFirstSibling();
            var sprite = PixelSprites.Glow;
            var result = new Image[4];
            // Alt, üst, sol, sağ: her biri kenara yapışık geniş parıltı.
            var specs = new[]
            {
                (new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 60f)),
                (new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 60f)),
                (new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(60f, 0f)),
                (new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(60f, 0f)),
            };
            for (var i = 0; i < specs.Length; i++)
            {
                var (min, max, size) = specs[i];
                var image = HudFactory.Fill(holder, "Edge" + i, Color.clear);
                image.sprite = sprite;
                image.raycastTarget = false;
                var rect = image.rectTransform;
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size * 2f;
                result[i] = image;
            }
            return result;
        }

        private void Update()
        {
            if (health == null && (health = FindPlayerHealth()) == null)
                return;
            var fraction = health.Max > 0 ? (float)health.Current / health.Max : 1f;
            var low = fraction > 0f && fraction <= LowFraction;
            var pulse = low ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseSpeed) : 0f;
            transform.localScale = baseScale * (1f + PulseAmount * pulse);
            if (label != null)
                label.color = low ? Color.Lerp(labelColor, LowLabel, 0.5f + 0.5f * pulse) : labelColor;
            if (edges != null)
            {
                // Can azaldıkça kırmızı koyulaşır.
                var strength = low ? Mathf.Lerp(0.5f, 1f, 1f - fraction / LowFraction) : 0f;
                var color = EdgeColor;
                color.a = EdgeMaxAlpha * strength * (0.6f + 0.4f * pulse);
                foreach (var edge in edges)
                    if (edge != null)
                        edge.color = color;
            }
            if (low && !wasLow)
                Buzz();
            wasLow = low;
        }

        private static void Buzz()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Application.isMobilePlatform)
                Handheld.Vibrate();
#endif
        }

        private static Health FindPlayerHealth()
        {
            var player = FindFirstObjectByType<Gameplay.Player.PlayerInputReader>();
            return player != null ? player.GetComponent<Health>() : null;
        }
    }
}
