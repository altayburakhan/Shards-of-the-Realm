using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Fare üstüne gelince / ayrılınca haber verir (ör. parşömen kartının açıklamasını göstermek).
    /// Geri çağrılar sahneye kaydedilmez: sahibi her açılışta yeniden bağlar.
    /// </summary>
    public class HoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Entered;
        public Action Exited;

        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();

        public void OnPointerExit(PointerEventData eventData) => Exited?.Invoke();
    }
}
