using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Basılı tutulan düğme işini tekrarlar (SHA-239, demircide geliştirme): kısa basış normal tıklamadır; parmak / fare
    /// FirstDelay kadar basılı kalırsa Step tekrar tekrar çağrılır, aralık her adımda kısalır (hızlanan çekiç). Step false
    /// dönerse (malzeme bitti, yeni tier'a geçildi) tekrar durur. Tutma sırasında en az bir adım yapıldıysa bırakınca gelen
    /// tıklama SwallowClick ile yutulur (bir fazla geliştirme olmasın).
    /// </summary>
    public class HoldRepeat : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float FirstDelay = 0.4f;
        public const float StartInterval = 0.16f;
        public const float MinInterval = 0.05f;
        /// <summary>Her adımda aralık bu katına iner.</summary>
        public const float Acceleration = 0.85f;

        /// <summary>Bir adım; false: tekrar dursun.</summary>
        public Func<bool> Step;

        /// <summary>Tekrara izin var mı (ör. yalnız geliştirme sekmesinde); boşsa hep.</summary>
        public Func<bool> CanRepeat;

        private Selectable selectable;
        private bool held;
        private bool repeated;
        private float next;
        private float interval;

        public bool IsHeld => held;

        private void Awake() => selectable = GetComponent<Selectable>();

        public void OnPointerDown(PointerEventData eventData)
        {
            repeated = false;
            if (eventData.button != PointerEventData.InputButton.Left || !Interactable())
                return;
            held = true;
            interval = StartInterval;
            next = Time.unscaledTime + FirstDelay;
        }

        public void OnPointerUp(PointerEventData eventData) => held = false;

        public void OnPointerExit(PointerEventData eventData) => held = false;

        private void OnDisable() => held = false;

        private void Update()
        {
            if (!held || Time.unscaledTime < next)
                return;
            if (Step == null || !Interactable() || (CanRepeat != null && !CanRepeat()))
            {
                held = false;
                return;
            }
            repeated = true;
            if (!Step())
            {
                held = false;
                return;
            }
            interval = Mathf.Max(MinInterval, interval * Acceleration);
            next = Time.unscaledTime + interval;
        }

        /// <summary>Bırakınca gelen tıklama tutmanın parçası mı (öyleyse tıklama işi yapılmasın).</summary>
        public bool SwallowClick()
        {
            var swallow = repeated;
            repeated = false;
            return swallow;
        }

        private bool Interactable() => selectable == null || selectable.IsInteractable();
    }
}
