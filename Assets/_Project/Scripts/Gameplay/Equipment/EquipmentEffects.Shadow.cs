using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Gölge takımı: Gölge Kılıcı kritik ihtimali ve kritik hasarı verir (genel ×2'nin üstüne). Gölge Kalkanı'yla başarılı
    /// bloktan sonra kısa süre kritik ihtimali artar; kalkan kritik hasarı da artırır. Takımda kritik vuruşlar can yeniler.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Bloktan sonraki kritik ihtimalinin süresi (sn).</summary>
        public const float BlockCritSeconds = 1f;
        public const string BlockCritKey = "shadow-block";

        /// <summary>Gölge Kalkanı'nın bloktan sonra verdiği kritik ihtimali sürüyor mu?</summary>
        public bool HasBlockCrit => IsBoosted(BlockCritKey);

        private void ShadowOnBlock()
        {
            var chance = Equipment.Effect(EquipmentEffect.BlockCritChance);
            if (chance > 0f)
                TemporaryStat(BlockCritKey, StatModifier.Add(PlayerStat.CritChance, chance), BlockCritSeconds);
        }

        private void ShadowOnHit()
        {
            if (Combat == null || !Combat.LastHitWasCritical)
                return;
            var heal = Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetHealPerCrit));
            if (heal > 0 && TryGetComponent(out Health health))
                health.Heal(heal);
        }
    }
}
