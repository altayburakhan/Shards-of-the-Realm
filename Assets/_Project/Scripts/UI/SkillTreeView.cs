using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamp yetenek ağacının penceresi: fareyle sürükleyince ağaç kayar, tekerlekle imlecin altındaki nokta sabit
    /// kalarak yakınlaşır/uzaklaşır (MinZoom-MaxZoom). Ağaç pencereden tümüyle kaçamaz: sınırlarının en az Margin kadarı
    /// görünür kalır. Düğüme basıp sürüklemek de kaydırır (tıklama sayılmaz).
    /// </summary>
    public class SkillTreeView : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        public const float MinZoom = 0.5f;
        public const float MaxZoom = 1.8f;
        public const float ZoomStep = 0.12f;
        public const float Margin = 60f;

        [SerializeField] private RectTransform content;
        private Rect bounds;

        private RectTransform Viewport => (RectTransform)transform;
        public float Zoom => content != null ? content.localScale.x : 1f;
        public Vector2 Offset => content != null ? content.anchoredPosition : Vector2.zero;

        /// <summary>İçeriği (ortasına bağlı) ve düğümlerin kapladığı alanı verir; ağaç ortalanır, sığmıyorsa küçültülür.</summary>
        public void Bind(RectTransform tree, Rect treeBounds)
        {
            content = tree;
            bounds = treeBounds;
            Fit();
        }

        private bool fitted;

        /// <summary>Pencerenin boyu belli olunca (tuval ilk karede ölçeklenir) ağacı ortalar.</summary>
        private void Fit()
        {
            var view = Viewport.rect.size;
            fitted = view.x > 1f && view.y > 1f;
            if (!fitted)
                return;
            var fit = Mathf.Min(1f, (view.x - Margin) / Mathf.Max(1f, bounds.width), (view.y - Margin) / Mathf.Max(1f, bounds.height));
            SetZoom(Mathf.Clamp(fit, MinZoom, 1f));
            content.anchoredPosition = -bounds.center * Zoom;
            Clamp();
        }

        /// <summary>Kolla: sağ çubuk kaydırır, tetikler yakınlaştırır (oyun durmuşken de).</summary>
        public const float PadPanSpeed = 600f;
        public const float PadZoomSpeed = 1.2f;
        /// <summary>Kolla seçilen düğüm pencere kenarına bu kadar yaklaşınca ağaç onu içeri alacak kadar kayar.</summary>
        public const float RevealPadding = 48f;

        private void LateUpdate()
        {
            if (!fitted && content != null)
                Fit();
            if (content == null || !fitted)
                return;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && GamepadNavigator.Active)
            {
                var dt = Time.unscaledDeltaTime;
                var stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                    Pan(-stick * PadPanSpeed * dt);
                var zoom = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(zoom) > 0.1f)
                    ZoomAround(Vector2.zero, Zoom * (1f + zoom * PadZoomSpeed * dt));
            }
        }

        /// <summary>Kolla seçilen düğüm pencerenin dışında kaldıysa yumuşakça içeri kaydırır.</summary>
        public void Reveal(RectTransform item)
        {
            if (content == null || item == null || !item.IsChildOf(content))
                return;
            var center = (Vector2)Viewport.InverseTransformPoint(item.TransformPoint(item.rect.center));
            var half = Viewport.rect.size / 2f - Vector2.one * RevealPadding;
            var shift = Vector2.zero;
            if (center.x > half.x) shift.x = half.x - center.x;
            else if (center.x < -half.x) shift.x = -half.x - center.x;
            if (center.y > half.y) shift.y = half.y - center.y;
            else if (center.y < -half.y) shift.y = -half.y - center.y;
            if (shift.sqrMagnitude > 0.25f)
                Pan(shift * (1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f)));
        }

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            if (content == null)
                return;
            if (!Local(eventData.position, eventData.pressEventCamera, out var now) ||
                !Local(eventData.position - eventData.delta, eventData.pressEventCamera, out var before))
                return;
            Pan(now - before);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (content == null || Mathf.Approximately(eventData.scrollDelta.y, 0f))
                return;
            var pivot = Local(eventData.position, eventData.enterEventCamera, out var at) ? at : Vector2.zero;
            ZoomAround(pivot, Zoom * (1f + Mathf.Sign(eventData.scrollDelta.y) * ZoomStep));
        }

        /// <summary>Ağacı pencerede kaydırır (pencere birimiyle).</summary>
        public void Pan(Vector2 delta)
        {
            content.anchoredPosition += delta;
            Clamp();
        }

        /// <summary>Penceredeki pivot noktası yerinde kalarak yakınlaşır.</summary>
        public void ZoomAround(Vector2 pivot, float zoom)
        {
            var old = Zoom;
            var target = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            if (Mathf.Approximately(old, target))
                return;
            // Pivotun altındaki ağaç noktası: (pivot - offset) / eski; yenisinde aynı yere düşsün.
            var point = (pivot - content.anchoredPosition) / old;
            SetZoom(target);
            content.anchoredPosition = pivot - point * target;
            Clamp();
        }

        private void SetZoom(float zoom) => content.localScale = new Vector3(zoom, zoom, 1f);

        private bool Local(Vector2 screen, Camera eventCamera, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Viewport, screen, eventCamera, out local);

        /// <summary>Ağacın sınırları pencereyle en az Margin kadar örtüşsün.</summary>
        private void Clamp()
        {
            var half = Viewport.rect.size / 2f;
            var s = Zoom;
            var p = content.anchoredPosition;
            p.x = Mathf.Clamp(p.x, -half.x + Margin - bounds.xMax * s, half.x - Margin - bounds.xMin * s);
            p.y = Mathf.Clamp(p.y, -half.y + Margin - bounds.yMax * s, half.y - Margin - bounds.yMin * s);
            content.anchoredPosition = p;
        }
    }
}
