using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kutsal takımı: Kutsal Kılıç ölümsüzlere (iskeletler) %200 fazla, canlılara %50 az hasar verir. Yeşilden itibaren
    /// yakındaki ölümsüzler can yenileyemez; maviden itibaren ölümsüz öldürmek can yeniler ve çevredeki ölümsüzlere vurur;
    /// mordan itibaren ölümsüzler oyuncuya yaklaşamaz (kaçar, saldıramaz). Kutsal Kalkan ölümsüzlerden gelen hasarı azaltır;
    /// maviden itibaren ölümsüz vurunca hızlanırsın, turuncuda bloklanan ölümsüz saldırısı iyileştirir. Takımda ölümsüzlerin
    /// hasarı daha da azalır (turuncuda hiç hasar veremezler).
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float HolyUndeadMultiplier = 3f;
        public const float HolyLivingMultiplier = 0.5f;
        public const float UndeadKillBlastRadius = 6f;
        public const string UndeadSpeedKey = "holy-speed";

        public static bool IsUndead(Health health) =>
            health != null && health.TryGetComponent(out EnemyController enemy) && enemy.IsUndead;

        private static bool IsUndeadSource(DamageInfo hit) => hit.Source != null && IsUndead(hit.Source.GetComponentInParent<Health>());

        private int HolyOutgoing(Health target, int damage)
        {
            if (Equipment.Effect(EquipmentEffect.HolyBlade) <= 0f || damage <= 0)
                return damage;
            return Mathf.Max(1, Mathf.RoundToInt(damage * (IsUndead(target) ? HolyUndeadMultiplier : HolyLivingMultiplier)));
        }

        /// <summary>Ölümsüzlerin iyileşme engeli ve korkusu takılı eşyaya göre (her karede).</summary>
        public void UpdateHoly()
        {
            // Yarıçaplar alana yazılır, delegeler bir kez kurulur (yakalayan lambda her kare çöp üretiyordu).
            holyBlockRadius = Equipment.Effect(EquipmentEffect.UndeadHealBlockRadius);
            holyHealBlock ??= h => IsUndead(h) && Vector2.Distance(h.transform.position, transform.position) <= holyBlockRadius;
            Health.HealBlocked = holyBlockRadius > 0f ? holyHealBlock : null;
            holyFearRadius = Equipment.Effect(EquipmentEffect.UndeadFearRadius);
            holyFear ??= e => e.IsUndead && Vector2.Distance(e.transform.position, transform.position) < holyFearRadius
                ? (Vector2?)transform.position : null;
            EnemyController.FearSource = holyFearRadius > 0f ? holyFear : null;
        }

        private float holyBlockRadius;
        private float holyFearRadius;
        private System.Func<Health, bool> holyHealBlock;
        private System.Func<EnemyController, Vector2?> holyFear;

        private static void ClearHoly()
        {
            Health.HealBlocked = null;
            EnemyController.FearSource = null;
        }

        /// <summary>Kılıç bir ölümsüzü öldürdü: can yeniler, çevredeki ölümsüzler hasar alır. Vurulan sayısını döner.</summary>
        public int HolyOnKill(Health target)
        {
            if (!IsUndead(target))
                return 0;
            var heal = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.UndeadKillHeal));
            if (heal > 0 && TryGetComponent(out Health health))
                health.Heal(heal);
            var blast = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.UndeadKillBlast));
            if (blast <= 0)
                return 0;
            MeleeHitScanner.FindTargets(target.transform.position, Vector2.right, UndeadKillBlastRadius, 360f, Faction.Enemy, targets);
            var hits = 0;
            foreach (var other in targets.ToArray())
            {
                if (other == target || !IsUndead(other))
                    continue;
                other.TakeDamageOverTime(blast, gameObject);
                hits++;
            }
            return hits;
        }

        private int HolyFilter(DamageInfo hit, int amount)
        {
            if (!IsUndeadSource(hit))
                return amount;
            amount = ReduceFraction(amount, Equipment.Effect(EquipmentEffect.UndeadDamageReduction));
            var set = Equipment.SetEffect(EquipmentEffect.SetUndeadDamageReduction);
            return set >= 1f ? 0 : ReduceFraction(amount, set);
        }

        /// <summary>Ölümsüz vurdu: Kutsal Kalkan kısa süre hareket hızı verir.</summary>
        public void HolyOnHurt(DamageInfo hit, int dealt)
        {
            var speed = Equipment.Effect(EquipmentEffect.UndeadHitSpeed);
            if (speed > 0f && IsUndeadSource(hit))
                TemporaryStat(UndeadSpeedKey, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed),
                    Equipment.Effect(EquipmentEffect.UndeadHitSpeedSeconds));
        }

        /// <summary>Ölümsüzün saldırısı bloklandı: turuncu Kutsal Kalkan vuruşun hasarı kadar iyileştirir.</summary>
        private void HolyOnBlock(DamageInfo hit, Health attacker)
        {
            if (Equipment.Effect(EquipmentEffect.UndeadBlockHeal) > 0f && IsUndead(attacker) && TryGetComponent(out Health health))
                health.Heal(hit.Amount);
        }
    }
}
