using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefon ana ekranındaki sınıf sahnesi: parmak yatayda yeterince kayınca Swiped(+1 sağa geç / -1 sola geç) çağrılır.
    /// Dokunmayı alması için aynı nesnede raycast alan bir Graphic olmalı.
    /// </summary>
    public class HomeSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Kaydırma sayılması için ekran genişliğinin bu oranı kadar yatay hareket.</summary>
        public const float MinScreenFraction = 0.08f;

        public Action<int> Swiped;
        private Vector2 start;

        public void OnBeginDrag(PointerEventData eventData) => start = eventData.position;

        // IDragHandler olmadan OnEndDrag gelmez.
        public void OnDrag(PointerEventData eventData)
        {
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            var delta = eventData.position - start;
            if (Mathf.Abs(delta.x) < Screen.width * MinScreenFraction || Mathf.Abs(delta.x) < Mathf.Abs(delta.y))
                return;
            // Parmak sola kayınca sıradaki (sağdaki) sınıf gelir.
            Swiped?.Invoke(delta.x < 0f ? 1 : -1);
        }
    }
}
