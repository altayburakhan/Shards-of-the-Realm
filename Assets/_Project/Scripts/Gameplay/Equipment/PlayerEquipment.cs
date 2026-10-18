using System;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Oyuncunun taktığı silah ve kalkan. Equip ile takılan parçanın görseli ele oturur (EquipmentRig) ve
    /// değerleri oyuncuya işlenir; aynı yuvadaki eski parçanın etkisi kalkar. Oyun başında başlangıç ekipmanı takılır.
    /// </summary>
    [RequireComponent(typeof(EquipmentRig))]
    public class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private EquipmentDefinition startingWeapon;
        [SerializeField] private EquipmentDefinition startingShield;

        private EquipmentRig rig;
        private PlayerUpgrades upgrades;

        public EquipmentDefinition Weapon { get; private set; }
        public EquipmentDefinition Shield { get; private set; }

        public event Action<EquipmentDefinition> Equipped;

        /// <summary>Takılı silah ya da kalkan bu yeteneği kazandırıyor mu?</summary>
        public bool HasAbility(EquipmentAbility ability) =>
            ability != EquipmentAbility.None &&
            ((Weapon != null && Weapon.ability == ability) || (Shield != null && Shield.ability == ability));

        public void Configure(EquipmentDefinition weapon, EquipmentDefinition shield)
        {
            startingWeapon = weapon;
            startingShield = shield;
        }

        private void Awake()
        {
            rig = GetComponent<EquipmentRig>();
            upgrades = GetComponent<PlayerUpgrades>();
        }

        // Start: PlayerUpgrades.Awake değerleri kurduktan sonra.
        private void Start()
        {
            if (startingWeapon != null)
                Equip(startingWeapon);
            if (startingShield != null)
                Equip(startingShield);
        }

        /// <summary>Parçayı kendi yuvasına takar; görsel ve değerler güncellenir.</summary>
        public void Equip(EquipmentDefinition item)
        {
            if (item == null || !item.IsValid)
                return;
            if (rig == null)
                rig = GetComponent<EquipmentRig>();
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();

            if (item.slot == EquipmentSlot.Weapon)
            {
                Weapon = item;
                rig.SetWeapon(item.weaponSprite, EquipmentDefinition.GripOffset(item.weaponSprite, item.gripPixel));
            }
            else
            {
                Shield = item;
                rig.SetShield(item.shieldViews);
            }

            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(item.slot.ToString(), item.modifiers);
            Equipped?.Invoke(item);
        }
    }
}
