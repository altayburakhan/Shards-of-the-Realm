using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamp yetenek ağacının penceresi: fareyle sürükleyince ağaç kayar, tekerlekle imlecin altındaki nokta sabit
    /// kalarak yakınlaşır/uzaklaşır (MinZoom-MaxZoom). Ağaç pencereden tümüyle kaçamaz: sınırlarının en az Margin kadarı
    /// görünür kalır. Düğüme basıp sürüklemek de kaydırır (tıklama sayılmaz).
    /// </summary>
    public class SkillTreeView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        public const float MinZoom = 0.5f;
        public const float MaxZoom = 1.8f;
        public const float ZoomStep = 0.12f;
        public const float Margin = 60f;

        [SerializeField] private RectTransform content;
        private Rect bounds;

        /// <summary>
        /// Telefon (dik Kamp, SHA-177): ağaç tek sayfaya sığdırılmaz, küçültülmez. Açılışta en altı (temel sıra) ortada
        /// görünür; parmakla her yöne sürükleyince kayar ve bırakınca süzülerek durur. Kenarları pencere kenarından içeri
        /// kaçmaz.
        /// </summary>
        public bool ScrollMode;
        /// <summary>Kaydırma modunda açılışta yatayda ortalanan yuva (seçili gelişim).</summary>
        public RectTransform Focus;
        /// <summary>Kaydırma modunda kenarlarda bırakılan pay ve süzülmenin sönme hızı.</summary>
        public const float ScrollPad = 24f;
        public const float FlingDamping = 5f;
        private Vector2 velocity;
        private bool dragging;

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
        /// <summary>Son ortalamadaki pencere boyu: tuval sonradan ölçeklenince (ilk kare) yeniden ortalanır.</summary>
        private Vector2 fittedView;

        /// <summary>
        /// Görünen alan değişince (Kamp ağacı yukarı açıldı, SHA-185) sınırı günceller. İlk kez ya da henüz ortalanmadıysa
        /// ortalar; sonra yalnızca yeni sınıra çeker (görüş yerinde kalır).
        /// </summary>
        public void SetBounds(Rect treeBounds, bool refit)
        {
            bounds = treeBounds;
            if (content == null)
                return;
            if (refit || !fitted)
                Fit();
            else
                Clamp();
        }

        /// <summary>Pencerenin boyu belli olunca (tuval ilk karede ölçeklenir) ağacı ortalar.</summary>
        private void Fit()
        {
            var view = Viewport.rect.size;
            fitted = view.x > 1f && view.y > 1f;
            fittedView = view;
            if (!fitted)
                return;
            var fitWidth = (view.x - Margin) / Mathf.Max(1f, bounds.width);
            var fit = ScrollMode ? 1f : Mathf.Min(1f, fitWidth, (view.y - Margin) / Mathf.Max(1f, bounds.height));
            SetZoom(Mathf.Clamp(fit, MinZoom, 1f));
            content.anchoredPosition = -bounds.center * Zoom;
            // Açılışta seçili yuva ortada (yoksa en alt, temel sıra); sınır onu kenara çeker.
            if (ScrollMode)
            {
                var focused = Focus != null && Focus.IsChildOf(content);
                var x = focused ? -Focus.anchoredPosition.x * Zoom : content.anchoredPosition.x;
                var y = focused ? -Focus.anchoredPosition.y * Zoom : -view.y / 2f + ScrollPad - bounds.yMin * Zoom;
                content.anchoredPosition = new Vector2(x, y);
            }
            Clamp();
        }

        /// <summary>Kolla: sağ çubuk kaydırır, tetikler yakınlaştırır (oyun durmuşken de).</summary>
        public const float PadPanSpeed = 600f;
        public const float PadZoomSpeed = 1.2f;
        /// <summary>Kolla seçilen düğüm pencere kenarına bu kadar yaklaşınca ağaç onu içeri alacak kadar kayar.</summary>
        public const float RevealPadding = 48f;

        private void LateUpdate()
        {
            if (content != null && (!fitted || (Viewport.rect.size - fittedView).sqrMagnitude > 1f))
                Fit();
            if (content == null || !fitted)
                return;
            if (ScrollMode && !dragging && velocity.sqrMagnitude > 1f)
            {
                var dt = Time.unscaledDeltaTime;
                Pan(velocity * dt);
                velocity *= Mathf.Exp(-FlingDamping * dt);
            }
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

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = true;
            velocity = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (content == null)
                return;
            if (!Local(eventData.position, eventData.pressEventCamera, out var now) ||
                !Local(eventData.position - eventData.delta, eventData.pressEventCamera, out var before))
                return;
            var delta = now - before;
            var at = content.anchoredPosition;
            Pan(delta);
            var dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            velocity = Vector2.Lerp(velocity, (content.anchoredPosition - at) / dt, 0.5f);
        }

        public void OnEndDrag(PointerEventData eventData) => dragging = false;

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

        /// <summary>Kaydırma modunda bir eksen: içerik sığıyorsa ortalı, sığmıyorsa kenarı pencere kenarından içeri girmez.</summary>
        private static float ClampAxis(float offset, float half, float min, float max)
        {
            var size = max - min;
            if (size + 2f * ScrollPad <= half * 2f)
                return -(min + max) / 2f;
            return Mathf.Clamp(offset, half - ScrollPad - max, -half + ScrollPad - min);
        }

        private bool Local(Vector2 screen, Camera eventCamera, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Viewport, screen, eventCamera, out local);

        /// <summary>Ağacın sınırları pencereyle en az Margin kadar örtüşsün.</summary>
        private void Clamp()
        {
            var half = Viewport.rect.size / 2f;
            var s = Zoom;
            var p = content.anchoredPosition;
            if (ScrollMode)
            {
                p.x = ClampAxis(p.x, half.x, bounds.xMin * s, bounds.xMax * s);
                p.y = ClampAxis(p.y, half.y, bounds.yMin * s, bounds.yMax * s);
                if (!Mathf.Approximately(p.y, content.anchoredPosition.y))
                    velocity.y = 0f;
                if (!Mathf.Approximately(p.x, content.anchoredPosition.x))
                    velocity.x = 0f;
                content.anchoredPosition = p;
                return;
            }
            p.x = Mathf.Clamp(p.x, -half.x + Margin - bounds.xMax * s, half.x - Margin - bounds.xMin * s);
            p.y = Mathf.Clamp(p.y, -half.y + Margin - bounds.yMax * s, half.y - Margin - bounds.yMin * s);
            content.anchoredPosition = p;
        }
    }
}
