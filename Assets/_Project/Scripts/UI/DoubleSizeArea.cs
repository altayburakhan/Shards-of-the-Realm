using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Küçük referanslı tuvalde (dik HUD tuvali 400 birim) büyük düzen kurmak için kap: kendi ölçeğinin tersi kadar büyük
    /// olur, böylece ölçeklenince ebeveynini tam kaplar (ölçek 0,5 ise iç ölçüsü iki katı: 800 birimlik düzen). Ebeveyn
    /// ölçüsü değişince (tuval ilk karede ölçeklenir, ekran döner) yeniden uyar.
    /// </summary>
    [DisallowMultipleComponent]
    public class DoubleSizeArea : MonoBehaviour
    {
        private void LateUpdate() => Fit();

        public void Fit()
        {
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform parent) || rect.localScale.x <= 0f)
                return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            var size = parent.rect.size / rect.localScale.x;
            if (size.x > 1f && size.y > 1f && (rect.sizeDelta - size).sqrMagnitude > 0.01f)
                rect.sizeDelta = size;
        }
    }
}
