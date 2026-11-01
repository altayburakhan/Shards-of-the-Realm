using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD panelinin üstünde açılan tek açıklama kutusu: fare paneldeki bir simgenin (yetenek, parşömen, ekipman)
    /// üstüne gelince o simgenin hizasında adını ve ne işe yaradığını yazar. Kutu metne göre uzar.
    /// </summary>
    public class HudTooltip : MonoBehaviour
    {
        public static readonly Color TitleColor = new Color(1f, 0.85f, 0.45f);
        private const float Padding = 8f;
        private const float TargetGap = 3f;
        private float baseY = float.NaN;

        [SerializeField] private Text label;

        public bool IsShown => gameObject.activeSelf;
        public string Text => label != null ? label.text : string.Empty;

        /// <summary>Renkli başlık satırı ve altında açıklama.</summary>
        public static string Format(string title, string body) => Format(title, body, TitleColor);

        /// <summary>Başlığı verilen renkte (ör. eşyanın adı tier renginde).</summary>
        public static string Format(string title, string body, Color titleColor)
        {
            var head = $"<color=#{ColorUtility.ToHtmlStringRGB(titleColor)}>{title}</color>";
            return string.IsNullOrEmpty(body) ? head : head + "\n" + body;
        }

        public void Configure(Text text)
        {
            label = text;
            Hide();
        }

        /// <summary>Metni hedef simgenin hizasında gösterir; metin boşsa gizler.</summary>
        public void Show(string text, RectTransform target)
        {
            if (label == null || string.IsNullOrEmpty(text))
            {
                Hide();
                return;
            }
            label.text = text;
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, Mathf.Ceil(label.preferredHeight) + Padding);

            // Panel ortadan (pivot x = 0.5) ölçülür; panel ekranın ortasında olduğundan kutu ekrandan taşmaz.
            var panel = (RectTransform)rect.parent;
            var x = panel.InverseTransformPoint(target.TransformPoint(target.rect.center)).x;
            // Kutu normalde can barının üstünde açılır; simge daha yukarıdaysa (durum şeridi) onun üstüne çıkar.
            if (float.IsNaN(baseY))
                baseY = rect.anchoredPosition.y;
            var targetTop = panel.InverseTransformPoint(target.TransformPoint(new Vector3(0f, target.rect.yMax, 0f))).y;
            var y = Mathf.Max(baseY, targetTop - panel.rect.yMax + TargetGap);
            rect.anchoredPosition = new Vector2(x, y);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
