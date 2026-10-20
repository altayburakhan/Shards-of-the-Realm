using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>Paneldeki simgelerin açıklamasını veren bileşen (yetenek çubuğu, parşömen sayacı).</summary>
    public interface IHudTipSource
    {
        /// <summary>index'inci simgenin açıklaması (boşsa kutu açılmaz).</summary>
        string TipFor(int index);
    }

    /// <summary>Simgenin üstüne gelince panelin açıklama kutusunda kaynağın o simge için verdiği metni gösterir.</summary>
    public class HudHoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private HudTooltip tooltip;
        [Tooltip("IHudTipSource uygulayan bileşen.")]
        [SerializeField] private MonoBehaviour source;
        [SerializeField] private int index;

        public void Bind(HudTooltip hudTooltip, MonoBehaviour tipSource, int tipIndex)
        {
            tooltip = hudTooltip;
            source = tipSource;
            index = tipIndex;
        }

        public void Show()
        {
            if (tooltip != null && source is IHudTipSource tips)
                tooltip.Show(tips.TipFor(index), (RectTransform)transform);
        }

        public void OnPointerEnter(PointerEventData eventData) => Show();

        public void OnPointerExit(PointerEventData eventData)
        {
            if (tooltip != null)
                tooltip.Hide();
        }

        private void OnDisable()
        {
            if (tooltip != null)
                tooltip.Hide();
        }
    }
}
