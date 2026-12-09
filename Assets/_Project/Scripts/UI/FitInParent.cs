using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sabit boylu bir kabı ebeveyninin ortasına koyar; sığmıyorsa oranını bozmadan küçültür, büyütmez (SHA-195: telefonda
    /// harita / yetenek / ayar sayfaları her ekran oranında sekme çubuğu ile başlık arasına sığar).
    /// </summary>
    [DisallowMultipleComponent]
    public class FitInParent : MonoBehaviour
    {
        public Vector2 Size = new Vector2(100f, 100f);

        private void LateUpdate() => Fit();

        public void Fit()
        {
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform parent))
                return;
            var area = parent.rect.size;
            if (area.x <= 1f || area.y <= 1f || Size.x <= 0f || Size.y <= 0f)
                return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            if ((rect.sizeDelta - Size).sqrMagnitude > 0.01f)
                rect.sizeDelta = Size;
            var scale = Mathf.Min(1f, Mathf.Min(area.x / Size.x, area.y / Size.y));
            if (Mathf.Abs(rect.localScale.x - scale) > 0.0001f)
                rect.localScale = Vector3.one * scale;
        }
    }
}
