using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Gümüş takımı: Gümüş Kılıç tam canlı düşmana ek hasar verir; Gümüş Kalkan tam canlı düşmanlardan gelen hasarı azaltır.
    /// Takımda tam canlı bir düşmanı (tek vuruşta) öldürmek kısa süre hasar almamayı sağlar.
    /// </summary>
    public partial class EquipmentEffects
    {
        // Kılıcın şu an vurduğu düşman vuruştan önce tam canlıydı (öldürünce takım bonusu için).
        private Health fullHealthTarget;

        public static bool IsAtFullHealth(Health target) => target != null && !target.IsDead && target.Current >= target.Max;

        /// <summary>Kılıç vuruşu: tam canlı düşmana ek hasar (PlayerCombat her hedef için çağırır).</summary>
        private int SilverOutgoing(Health target, int damage)
        {
            fullHealthTarget = IsAtFullHealth(target) ? target : null;
            var bonus = Equipment.Effect(EquipmentEffect.FullHealthDamageBonus);
            return fullHealthTarget != null && bonus > 0f ? Mathf.RoundToInt(damage * (1f + bonus)) : damage;
        }

        private int SilverFilter(DamageInfo hit, int amount)
        {
            var reduction = Equipment.Effect(EquipmentEffect.FullHealthDamageReduction);
            if (reduction <= 0f || hit.Source == null)
                return amount;
            return IsAtFullHealth(hit.Source.GetComponentInParent<Health>()) ? ReduceFraction(amount, reduction) : amount;
        }

        /// <summary>Kılıç bir düşmanı öldürdü: vuruştan önce tam canlıysa takımda kısa süre hasar alınmaz.</summary>
        public void SilverOnKill(Health target)
        {
            var seconds = Equipment.SetEffect(EquipmentEffect.SetFullHealthKillInvulnerable);
            var wasFull = target != null && target == fullHealthTarget;
            fullHealthTarget = null;
            if (seconds > 0f && wasFull && TryGetComponent(out Health health))
                health.GrantInvulnerability(seconds);
        }
    }
}
