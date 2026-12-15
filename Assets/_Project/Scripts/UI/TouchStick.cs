using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Dokunmatik çubuk: üstüne kurulduğu alanın (görünmez geniş bir bölge ya da bir tuş) herhangi bir yerine dokununca
    /// orası merkez olur, parmak sürüklendikçe sanal gamepad çubuğuna yazar; bırakınca sıfırlar. Topuza tam dokunmak
    /// gerekmez. Yüzen modda (yürüme çubuğu) çubuğun görüntüsü dokunulan yere taşınır, bırakınca yerine döner. Tuş
    /// modunda (saldırı ve blok) aynı nesnedeki OnScreenButton tuşa basar, bu bileşen sürüklemeyle nişan verir.
    /// </summary>
    public class TouchStick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [InputControl(layout = "Vector2")]
        [SerializeField] private string stickPath = "<Gamepad>/leftStick";
        [SerializeField] private RectTransform visual;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float range = 34f;
        [SerializeField] private bool floating;
        [SerializeField] private bool followFinger = true;

        private Vector2 restPosition;
        private Vector2 origin;
        private Vector2 lastLocal;

        /// <summary>
        /// Merkez parmağı izlerken yönün parmağın son hareketine ne kadar döneceği (SHA-241). Yoksa ilk dokunuştaki yana
        /// sapma, parmak dümdüz çekilse de uzun süre çapraz yürüme olarak kalıyordu (33 birim sonra hâlâ 7°).
        /// </summary>
        public const float FollowSteer = 0.35f;

        /// <summary>Bu kadar (tuval birimi) kısa hareket yönü çevirmez (titreme).</summary>
        public const float MinSteerMotion = 2f;
        private int pointerId = int.MinValue;
        private string registeredPath;

        protected override string controlPathInternal
        {
            get => stickPath;
            set => stickPath = value;
        }

        /// <summary>Basılı mı (bir parmak bu çubuğu tutuyor).</summary>
        public bool IsHeld => pointerId != int.MinValue;

        /// <summary>Son yazılan değer (-1..1).</summary>
        public Vector2 Value { get; private set; }

        public float Range => range;

        /// <summary>
        /// Yüzen çubukta merkez, menzili aşan parmağın peşinden gelsin mi (SHA-199). false: merkez dokunulan yerde sabit
        /// kalır (SHA-206, hayalet çubuk).
        /// </summary>
        public bool FollowFinger
        {
            get => followFinger;
            set => followFinger = value;
        }

        /// <summary>visual: taşınan çubuk görüntüsü (yüzen modda); knob: parmağı izleyen topuz.</summary>
        public void Configure(string path, RectTransform stickVisual, RectTransform stickKnob, float stickRange, bool isFloating)
        {
            if (isActiveAndEnabled && path != registeredPath)
            {
                Gameplay.Player.TouchInput.Unregister(registeredPath);
                Gameplay.Player.TouchInput.Register(registeredPath = path);
            }
            stickPath = path;
            visual = stickVisual;
            knob = stickKnob;
            range = stickRange;
            floating = isFloating;
            if (visual != null)
                restPosition = visual.anchoredPosition;
        }

        /// <summary>Çubuğun dinlenme yerini şimdiki yerine alır (düzen değişince, ör. dik ekran).</summary>
        public void SnapRestToCurrent()
        {
            if (visual != null)
                restPosition = visual.anchoredPosition;
        }

        private void Awake()
        {
            if (visual != null)
                restPosition = visual.anchoredPosition;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            registeredPath = stickPath;
            Gameplay.Player.TouchInput.Register(registeredPath);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsHeld)
                return;
            pointerId = eventData.pointerId;
            if (!ToLocal(eventData, out var local))
                return;
            lastLocal = local;
            if (floating && visual != null)
            {
                visual.anchoredPosition = LocalToVisualParent(local);
                origin = local;
            }
            else
                origin = visual != null ? VisualCenterLocal() : local;
            Move(local);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId || !ToLocal(eventData, out var local))
                return;
            Move(local);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId)
                return;
            Release();
        }

        protected override void OnDisable()
        {
            Release();
            Gameplay.Player.TouchInput.Unregister(registeredPath);
            registeredPath = null;
            base.OnDisable();
        }

        /// <summary>Çubuğu bırakır: değer sıfır, topuz ortada, yüzen çubuk yerinde.</summary>
        public void Release()
        {
            pointerId = int.MinValue;
            Value = Vector2.zero;
            if (knob != null)
                knob.anchoredPosition = Vector2.zero;
            if (floating && visual != null)
                visual.anchoredPosition = restPosition;
            Gameplay.Player.TouchInput.SetVector(registeredPath, Vector2.zero);
            if (control != null)
                SendValueToControl(Vector2.zero);
        }

        /// <summary>Merkezden bu kadar uzaktaki parmak için çubuk değeri (menzilde 1'e ulaşır, ötesi kırpılır).</summary>
        public static Vector2 ValueFor(Vector2 offset, float range) =>
            range <= 0f ? Vector2.zero : Vector2.ClampMagnitude(offset / range, 1f);

        /// <summary>
        /// Menzili aşan parmakta merkezin parmağa göre yönü: ofset yönü, parmağın son hareketine FollowSteer kadar döner
        /// (SHA-241). Kısa hareket (titreme) yönü değiştirmez.
        /// </summary>
        public static Vector2 FollowDirection(Vector2 offset, Vector2 motion)
        {
            var direction = offset.normalized;
            if (motion.sqrMagnitude < MinSteerMotion * MinSteerMotion)
                return direction;
            var steered = Vector2.Lerp(direction, motion.normalized, FollowSteer);
            return steered.sqrMagnitude > 0.0001f ? steered.normalized : direction;
        }

        private void Move(Vector2 local)
        {
            // Yüzen çubukta merkez parmağın peşinden gelir (SHA-199): parmak menzili aşınca merkez menzil uzaklığında
            // kalır. Yoksa ileri taşan parmak ters yöne dönmek için önce taştığı yolu geri gelmek zorundaydı; dönüş
            // gecikiyor, karakter buzda kayıyor gibiydi.
            if (floating && followFinger && visual != null)
            {
                var offset = local - origin;
                if (offset.sqrMagnitude > range * range)
                {
                    origin = local - FollowDirection(offset, local - lastLocal) * range;
                    visual.anchoredPosition = LocalToVisualParent(origin);
                }
            }
            // Son hareket, titreme birikmesin diye yalnız MinSteerMotion kadar ilerleyince yenilenir.
            if ((local - lastLocal).sqrMagnitude >= MinSteerMotion * MinSteerMotion)
                lastLocal = local;
            Value = ValueFor(local - origin, range);
            if (knob != null)
                knob.anchoredPosition = Value * range;
            // Oyuncu girdisi aynı karede buradan okur; sanal gamepad'e yazılan bir kare sonra işlenir.
            Gameplay.Player.TouchInput.SetVector(registeredPath, Value);
            if (control != null)
                SendValueToControl(Value);
        }

        private bool ToLocal(PointerEventData eventData, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, eventData.position, eventData.pressEventCamera, out local);

        private Vector2 LocalToVisualParent(Vector2 local)
        {
            var parent = (RectTransform)visual.parent;
            var world = transform.TransformPoint(local);
            return (Vector2)parent.InverseTransformPoint(world) - AnchorOffset(visual, parent);
        }

        private Vector2 VisualCenterLocal() => transform.InverseTransformPoint(visual.position);

        /// <summary>anchoredPosition'ın ebeveyn yerel uzayındaki sıfır noktası (çapa ve pivot farkı).</summary>
        private static Vector2 AnchorOffset(RectTransform rect, RectTransform parent)
        {
            var anchor = Vector2.Lerp(rect.anchorMin, rect.anchorMax, 0.5f);
            return parent.rect.min + Vector2.Scale(parent.rect.size, anchor);
        }
    }
}
