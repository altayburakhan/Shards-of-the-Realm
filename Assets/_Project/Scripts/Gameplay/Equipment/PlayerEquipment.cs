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
        public event Action<EquipmentSlot> Unequipped;

        /// <summary>Takılı silah ya da kalkan bu yeteneği kazandırıyor mu?</summary>
        public bool HasAbility(EquipmentAbility ability) =>
            ability != EquipmentAbility.None &&
            ((Weapon != null && Weapon.ability == ability) || (Shield != null && Shield.ability == ability));

        /// <summary>Takılı parçaların sandık olasılığı eklemelerinin toplamı (üretimde sandık şansına eklenir).</summary>
        public float ChestChanceBonus =>
            (Weapon != null ? Weapon.chestChanceBonus : 0f) + (Shield != null ? Shield.chestChanceBonus : 0f);

        /// <summary>Kalkan elden bırakıldı (ör. yere duvar olarak dikildi); kalkan takılınca biter. Bu sürede blok yok.</summary>
        public bool ShieldRemoved { get; private set; }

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
                ShieldRemoved = false;
                rig.SetShield(item.shieldViews);
            }

            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(item.slot.ToString(), item.modifiers);
            Equipped?.Invoke(item);
        }

        /// <summary>Kalkanı elden bırakır (ör. yere duvar olarak dikilince): görsel ve değerleri kalkar, blok yapılamaz.</summary>
        public void UnequipShield()
        {
            if (Shield == null)
                return;
            if (rig == null)
                rig = GetComponent<EquipmentRig>();
            if (upgrades == null)
                upgrades = GetComponent<PlayerUpgrades>();
            Shield = null;
            ShieldRemoved = true;
            rig.SetShield(null);
            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetEquipmentModifiers(EquipmentSlot.Shield.ToString(), System.Array.Empty<StatModifier>());
            if (TryGetComponent(out Player.PlayerCombat combat))
                combat.SetBlocking(false);
            Unequipped?.Invoke(EquipmentSlot.Shield);
        }
    }
}
