using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Mobil düğme hissi: basılınca görsel içe göçer (küçülür ve dudağına iner), bırakınca yayla zıplayıp oturur.
    /// İstenirse boşta yavaşça nefes alır (ana düğme dikkat çeksin diye). Düğmenin kendisini değil görselini (face)
    /// ölçekler; böylece düğmeye başkasının verdiği ölçek (ör. sahneyle küçülmeyen oklar) bozulmaz.
    /// </summary>
    public class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float PressedScale = 0.9f;
        private const float Stiffness = 420f;
        private const float Damping = 16f;

        [SerializeField] private RectTransform face;
        [Tooltip("Basılınca görselin ne kadar aşağı indiği (dudak payı).")]
        [SerializeField] private float pressDrop;
        [Tooltip("Boşta nefes alma genliği (0: yok).")]
        [SerializeField] private float idlePulse;

        private float scale = 1f;
        private float velocity;
        private bool pressed;
        private Vector2 restPosition;

        public static PressBounce Add(GameObject button, RectTransform face, float pressDrop = 0f, float idlePulse = 0f)
        {
            var bounce = button.AddComponent<PressBounce>();
            bounce.face = face;
            bounce.pressDrop = pressDrop;
            bounce.idlePulse = idlePulse;
            bounce.restPosition = face.anchoredPosition;
            return bounce;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed = true;

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData)
        {
            if (pressed)
                Release();
        }

        private void Release()
        {
            pressed = false;
            // Bırakınca yukarı itilir: 1'in üstüne taşıp oturur.
            velocity += 6f;
        }

        private void OnDisable()
        {
            pressed = false;
            scale = 1f;
            velocity = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (face == null)
                return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var target = pressed ? PressedScale : 1f;
            velocity += (target - scale) * Stiffness * dt;
            velocity *= Mathf.Exp(-Damping * dt);
            scale += velocity * dt;
            Apply(Time.unscaledTime);
        }

        private void Apply(float time)
        {
            if (face == null)
                return;
            var pulse = idlePulse > 0f && !pressed ? 1f + idlePulse * (0.5f + 0.5f * Mathf.Sin(time * 2.4f)) : 1f;
            face.localScale = Vector3.one * (scale * pulse);
            var press = Mathf.Clamp01((1f - scale) / (1f - PressedScale));
            face.anchoredPosition = restPosition + Vector2.down * (pressDrop * press);
        }
    }
}
