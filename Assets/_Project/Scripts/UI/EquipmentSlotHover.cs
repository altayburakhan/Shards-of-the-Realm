using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>Ekipman yuvasının üstüne gelince panelin açıklamasını gösterir.</summary>
    public class EquipmentSlotHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private EquipmentPanel owner;
        [SerializeField] private EquipmentSlot slot;

        public void Bind(EquipmentPanel panel, EquipmentSlot equipmentSlot)
        {
            owner = panel;
            slot = equipmentSlot;
        }

        public void OnPointerEnter(PointerEventData eventData) => owner.ShowTooltip(slot);

        public void OnPointerExit(PointerEventData eventData) => owner.HideTooltip();
    }
}
