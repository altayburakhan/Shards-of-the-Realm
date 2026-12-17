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

        /// <summary>Parmak şu an sürüklüyor mu (bölge sayfası bırakılınca en yakın bölgeye oturur, SHA-281).</summary>
        public bool Dragging { get; private set; }

        public void OnBeginDrag(PointerEventData eventData)
        {
            start = eventData.position;
            Dragging = true;
        }

        // IDragHandler olmadan OnEndDrag gelmez.
        public void OnDrag(PointerEventData eventData)
        {
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Dragging = false;
            var delta = eventData.position - start;
            if (Mathf.Abs(delta.x) < Screen.width * MinScreenFraction || Mathf.Abs(delta.x) < Mathf.Abs(delta.y))
                return;
            // Parmak sola kayınca sıradaki (sağdaki) sınıf gelir.
            Swiped?.Invoke(delta.x < 0f ? 1 : -1);
        }
    }
}
