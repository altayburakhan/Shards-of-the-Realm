using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Envanterde bir kutu (karakter üstündeki yuva, çanta hücresi ya da parşömen): fare üstüne gelince ayrıntı kutusu,
    /// sürükleyip başka bir kutuya ya da pencerenin dışına (yere) bırakma. Olayları sahibine (GameMenu) iletir.
    /// </summary>
    public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IDropHandler
    {
        public GameMenu Owner;
        /// <summary>Kutunun kimliği (GameMenu.DollId / BagId / ScrollId).</summary>
        public int Id;
        public Image Background;
        public Image Frame;
        /// <summary>Üstüne gelince ya da sürüklenen parçayı alabilecekken parlayan katman.</summary>
        public Image Glow;
        public Image Icon;
        public Image TierBar;
        public Text Label;

        public RectTransform Rect => (RectTransform)transform;

        public void OnPointerEnter(PointerEventData eventData) => Owner?.OnSlotEnter(this);

        public void OnPointerExit(PointerEventData eventData) => Owner?.OnSlotExit(this);

        public void OnBeginDrag(PointerEventData eventData) => Owner?.OnSlotBeginDrag(this, eventData);

        public void OnDrag(PointerEventData eventData) => Owner?.OnSlotDrag(eventData);

        public void OnEndDrag(PointerEventData eventData) => Owner?.OnSlotEndDrag(eventData);

        public void OnDrop(PointerEventData eventData) => Owner?.OnSlotDrop(this);
    }
}
