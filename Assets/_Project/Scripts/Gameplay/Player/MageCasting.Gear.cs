using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Asa ve Odak (SHA-38): silah yuvasındaki asa kendi elementini güçlendirir ve her çubuk atışından sonra çubuğa o
    /// elementten bedava bir tane koyar; kalkan yuvasındaki odak çubuğu ya da tarifleri değiştirir (Magma: yanık uzun,
    /// Deniz: tarif atışı ek beklemesiz, Fırtına: zincir +1, Kristal: ağır mermi deler). Aynı malzemeden asa + odak
    /// takımı: her SetStaffDerivedEvery'inci atışın başında çubuğa takımın türetilmiş elementi gelir.
    /// </summary>
    public partial class MageCasting
    {
        private PlayerEquipment gear;
        private int staffCasts;

        private PlayerEquipment Gear => gear != null ? gear : gear = GetComponent<PlayerEquipment>();

        /// <summary>Takılı asa ve odaktaki etkinin toplamı (tierleriyle).</summary>
        public float GearEffect(EquipmentEffect effect) => Gear != null ? Gear.Effect(effect) : 0f;

        /// <summary>Asaların etkisi, desteklediği temel element ve onun türettiği element.</summary>
        public static readonly (EquipmentEffect effect, MagicElement element, MagicElement derived)[] Staffs =
        {
            (EquipmentEffect.StaffFire, MagicElement.Fire, MagicElement.Magma),
            (EquipmentEffect.StaffWater, MagicElement.Water, MagicElement.Steam),
            (EquipmentEffect.StaffLightning, MagicElement.Lightning, MagicElement.Storm),
            (EquipmentEffect.StaffEarth, MagicElement.Earth, MagicElement.Crystal),
        };

        /// <summary>Takılı asanın elementi (asa etkisi yoksa null).</summary>
        public MagicElement? StaffElement
        {
            get
            {
                foreach (var (effect, element, _) in Staffs)
                    if (GearEffect(effect) > 0f)
                        return element;
                return null;
            }
        }

        /// <summary>Büyü asanın elementini (ya da onun türettiğini) taşıyorsa hasar çarpanı.</summary>
        public float StaffMultiplier(ElementSpell spell)
        {
            var multiplier = 1f;
            foreach (var (effect, element, derived) in Staffs)
            {
                var bonus = GearEffect(effect);
                if (bonus > 0f && (spell.Has(element) || spell.Has(derived)))
                    multiplier += bonus;
            }
            return multiplier;
        }

        /// <summary>Asa: çubuk atışından sonra elementinden bedava bir tane.</summary>
        private void AddStaffElement()
        {
            var element = StaffElement;
            if (element.HasValue)
                queue.Add(element.Value);
        }

        /// <summary>Takım bonusu: her n. çubuk atışının başında takımın türetilmiş elementi çubuğa gelir.</summary>
        private void ApplyStaffSet()
        {
            var every = Mathf.RoundToInt(Gear != null ? Gear.SetEffect(EquipmentEffect.SetStaffDerivedEvery) : 0f);
            if (every <= 0)
            {
                staffCasts = 0;
                return;
            }
            staffCasts++;
            if (staffCasts % every != 0)
                return;
            foreach (var (effect, _, derived) in Staffs)
            {
                if (GearEffect(effect) <= 0f)
                    continue;
                SyncBar();
                queue.Add(derived);
                return;
            }
        }

        /// <summary>Magma Odak: yanık süresi çarpanı.</summary>
        public float BurnDurationMultiplier => 1f + GearEffect(EquipmentEffect.FocusBurnDuration);

        /// <summary>Tarif atışının bekleme çarpanı: Deniz Odak'la ek bekleme yok.</summary>
        public float RecipeMultiplier => GearEffect(EquipmentEffect.FocusRecipeHaste) > 0f ? 1f : RecipeCooldownMultiplier;
    }
}
