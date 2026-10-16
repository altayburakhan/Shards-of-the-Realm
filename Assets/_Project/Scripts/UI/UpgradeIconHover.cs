using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShardsOfTheRealm.UI
{
    /// <summary>Bir yükseltme kutusunun üstüne gelince açıklamayı gösterir.</summary>
    public class UpgradeIconHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private UpgradeIcons owner;
        private UpgradeDefinition upgrade;

        public void Bind(UpgradeIcons icons, UpgradeDefinition definition)
        {
            owner = icons;
            upgrade = definition;
        }

        public void OnPointerEnter(PointerEventData eventData) => owner.ShowTooltip(upgrade);

        public void OnPointerExit(PointerEventData eventData) => owner.HideTooltip();

        private void OnDisable()
        {
            if (owner != null)
                owner.HideTooltip();
        }
    }
}
