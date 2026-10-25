using System.Collections.Generic;
using System.Globalization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekipman kutuları (HUD panelinin sağında): takılı kılıç ve kalkanın ikonu. Fare bir kutunun üstüne gelince
    /// üstünde parçanın adı ve özellikleri (değerler, yetenek, sandık bonusu) yazar. Parça değişince güncellenir;
    /// kalkan duvar olarak dikiliyse kalkan kutusu boş görünür.
    /// </summary>
    public class EquipmentPanel : MonoBehaviour
    {
        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private Image weaponIcon;
        [SerializeField] private Image shieldIcon;
        [SerializeField] private HudTooltip tooltip;

        public Sprite WeaponIcon => weaponIcon != null ? weaponIcon.sprite : null;
        public Sprite ShieldIcon => shieldIcon != null ? shieldIcon.sprite : null;
        public bool IsTooltipShown => tooltip != null && tooltip.IsShown;
        public string TooltipText => tooltip != null ? tooltip.Text : string.Empty;

        public void Configure(Image weapon, Image shield, HudTooltip hudTooltip)
        {
            weaponIcon = weapon;
            shieldIcon = shield;
            tooltip = hudTooltip;
        }

        public void Bind(PlayerEquipment playerEquipment)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            equipment = playerEquipment;
            if (isActiveAndEnabled)
                Subscribe();
            Refresh();
        }

        /// <summary>Yuvaları takılı parçalara göre çizer (parça değişince; testlerde elle).</summary>
        public void Refresh()
        {
            Show(weaponIcon, equipment != null ? equipment.Weapon : null);
            Show(shieldIcon, equipment != null ? equipment.Shield : null);
        }

        public void ShowTooltip(EquipmentSlot slot)
        {
            var item = Item(slot);
            var icon = slot == EquipmentSlot.Weapon ? weaponIcon : shieldIcon;
            if (tooltip == null || item == null || icon == null)
                return;
            // Kutunun (ikonun ebeveyni) hizasında.
            tooltip.Show(Describe(item, equipment.TierOf(slot)), (RectTransform)icon.transform.parent);
        }

        public void HideTooltip()
        {
            if (tooltip != null)
                tooltip.Hide();
        }

        public EquipmentDefinition Item(EquipmentSlot slot) =>
            equipment == null ? null : slot == EquipmentSlot.Weapon ? equipment.Weapon : equipment.Shield;

        /// <summary>
        /// Parçanın açıklaması: adı (renkli), tieri (kendi renginde), değer eklemeleri (tierinkiler dahil), yeteneği ve
        /// sandık bonusu; yoksa "Ek özelliği yok".
        /// </summary>
        public static string Describe(EquipmentDefinition item, EquipmentTier tier = EquipmentTier.White)
        {
            if (item == null)
                return string.Empty;
            var lines = new List<string> { EquipmentTiers.Colored(EquipmentTiers.NameOf(tier) + " tier", tier) };
            foreach (var modifier in item.ModifiersFor(tier))
            {
                var line = DescribeModifier(modifier);
                if (!string.IsNullOrEmpty(line))
                    lines.Add(line);
            }
            var ability = DescribeAbility(item.ability);
            if (!string.IsNullOrEmpty(ability))
                lines.Add(ability);
            if (item.chestChanceBonus > 0f)
                lines.Add($"2. sandık şansı +%{Percent(item.chestChanceBonus)}");
            if (lines.Count == 1)
                lines.Add("Ek özelliği yok");
            return HudTooltip.Format(item.displayName, string.Join("\n", lines));
        }

        public static string DescribeModifier(StatModifier modifier)
        {
            var add = modifier.operation == StatOperation.Add;
            switch (modifier.stat)
            {
                case PlayerStat.AttackDamage:
                    return add ? $"Hasar +{Number(modifier.value)}" : $"Hasar +%{Percent(modifier.value - 1f)}";
                case PlayerStat.AttackRange:
                    return add ? $"Menzil +{Number(modifier.value)} birim" : $"Menzil +%{Percent(modifier.value - 1f)}";
                case PlayerStat.BlockReduction:
                    return add ? $"Blok +%{Percent(modifier.value)}" : null;
                case PlayerStat.AttackSpeed:
                    return add ? null : $"Saldırı hızı +%{Percent(modifier.value - 1f)}";
                default:
                    return null;
            }
        }

        public static string DescribeAbility(EquipmentAbility ability)
        {
            switch (ability)
            {
                case EquipmentAbility.ShieldBash: return "Kalkan vuruşu: sağ tık basılıyken sol tık";
                case EquipmentAbility.BreakTraps: return "Kılıcın değdiği tuzakları kırar";
                case EquipmentAbility.PlaceableWall: return "E: yere duvar olarak dikilir, E ile geri alınır";
                default: return null;
            }
        }

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static string Percent(float fraction) => Mathf.RoundToInt(fraction * 100f).ToString(CultureInfo.InvariantCulture);

        private static void Show(Image icon, EquipmentDefinition item)
        {
            if (icon == null)
                return;
            icon.sprite = EquipmentPickup.IconOf(item);
            icon.enabled = icon.sprite != null;
        }

        private void OnEquipped(EquipmentDefinition item) => Refresh();

        private void OnUnequipped(EquipmentSlot slot)
        {
            Refresh();
            HideTooltip();
        }

        private void Subscribe()
        {
            if (equipment == null)
                return;
            equipment.Equipped += OnEquipped;
            equipment.Unequipped += OnUnequipped;
        }

        private void Unsubscribe()
        {
            if (equipment == null)
                return;
            equipment.Equipped -= OnEquipped;
            equipment.Unequipped -= OnUnequipped;
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            HideTooltip();
        }
    }
}
