using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Menü düğmesinin canlılığı: üstüne gelince hafifçe büyür, yazısı altın rengine döner ve yanında küçük bir kristal
    /// parlar; ayrılınca yumuşakça eski haline döner. Tıklanamayan (kilitli) düğmede bir şey olmaz.
    /// </summary>
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public const float HoverScale = 1.06f;
        private const float Speed = 12f;

        [SerializeField] private Text label;
        [SerializeField] private Graphic marker;
        [SerializeField] private Color normalColor = new Color(0.88f, 0.82f, 0.7f);
        [SerializeField] private Color hoverColor = new Color(1f, 0.85f, 0.4f);

        private Button button;
        private float hover;
        private bool pointerOver;

        public bool IsHovered => pointerOver;

        public void Configure(Text text, Graphic hoverMarker)
        {
            label = text;
            marker = hoverMarker;
            Apply(0f);
        }

        /// <summary>Yazının durgun ve üstüne gelinceki rengi (ör. seçili levha altın, tier rengi).</summary>
        public void SetColors(Color normal, Color hovered)
        {
            normalColor = normal;
            hoverColor = hovered;
            Apply(hover);
        }

        public void OnPointerEnter(PointerEventData eventData) => pointerOver = true;

        public void OnPointerExit(PointerEventData eventData) => pointerOver = false;

        private void Awake() => button = GetComponent<Button>();

        private void OnDisable()
        {
            pointerOver = false;
            hover = 0f;
            Apply(0f);
        }

        private void Update()
        {
            var target = pointerOver && (button == null || button.interactable) ? 1f : 0f;
            hover = Mathf.MoveTowards(hover, target, Time.unscaledDeltaTime * Speed);
            Apply(hover);
        }

        private void Apply(float amount)
        {
            transform.localScale = Vector3.one * Mathf.Lerp(1f, HoverScale, amount);
            if (label != null && (button == null || button.interactable))
                label.color = Color.Lerp(normalColor, hoverColor, amount);
            if (marker != null)
            {
                var color = marker.color;
                color.a = amount * (0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f));
                marker.color = color;
            }
        }
    }
}
