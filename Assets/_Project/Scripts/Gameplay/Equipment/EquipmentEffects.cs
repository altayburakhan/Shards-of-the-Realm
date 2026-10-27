using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Takılı eşyaların oyuncuya gelen hasara etkileri: Demir takımda gelen her vuruşun hasarı sabit miktar azalır
    /// (en az 1 kalır; hasarsız vuruş hasarsız kalır). Süreli hasara (zehir, yanma) dokunmaz.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public class EquipmentEffects : MonoBehaviour, IIncomingDamageFilter
    {
        private PlayerEquipment equipment;

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        /// <summary>Hasardan sabit miktar düşer; en az 1 kalır (hasarsız vuruş hasarsız kalır).</summary>
        public static int ReduceFlat(int amount, float flat) =>
            amount <= 0 || flat <= 0f ? amount : Mathf.Max(1, amount - Mathf.RoundToInt(flat));

        public DamageInfo Filter(DamageInfo hit)
        {
            var flat = Equipment.SetEffect(EquipmentEffect.SetFlatDamageReduction);
            return flat > 0f ? hit.With(ReduceFlat(hit.Amount, flat), hit.Knockback) : hit;
        }
    }
}
