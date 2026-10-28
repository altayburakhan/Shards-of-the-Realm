using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kadim takımı: Kadim Kılıç'ın enerjisi birkaç sn'de bir dolar; doluyken yapılan saldırı güçlenir (ilk vurulana ek hasar,
    /// maviden itibaren kısa süre hız, turuncuda yakındakilere hasar). Kadim Kalkan'ın enerjisi de dolar; doluyken alınan ilk
    /// hasar 0 olur (maviden itibaren hız, mordan itibaren can). Takımda güçlendirilmiş saldırıdan sonra kısa süre tuzaklar ve
    /// çukurlar etkilemez.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float AncientSplashRadius = 1.5f;
        public const float AncientSwordSpeedSeconds = 2f;
        public const string AncientSwordSpeedKey = "ancient-sword";
        public const string AncientShieldSpeedKey = "ancient-shield";

        private float ancientSwordReadyAt = float.NegativeInfinity;
        private float ancientShieldReadyAt = float.NegativeInfinity;
        private int ancientSwing = -1;

        /// <summary>Kılıcın Kadim Enerjisi dolu mu?</summary>
        public bool IsAncientSwordCharged =>
            Equipment.Effect(EquipmentEffect.AncientSwordSeconds) > 0f && Time.time >= ancientSwordReadyAt;

        /// <summary>Kalkanın Kadim Enerjisi dolu mu?</summary>
        public bool IsAncientShieldCharged =>
            Equipment.Effect(EquipmentEffect.AncientShieldSeconds) > 0f && Time.time >= ancientShieldReadyAt;

        /// <summary>Yeni savurma: enerji doluysa bu savurma güçlenir (enerji yeniden dolmaya başlar).</summary>
        private void AncientOnAttack()
        {
            if (!IsAncientSwordCharged)
                return;
            ancientSwordReadyAt = Time.time + Equipment.Effect(EquipmentEffect.AncientSwordSeconds);
            ancientSwing = swingCount;
            var speed = Equipment.Effect(EquipmentEffect.AncientSwordSpeed);
            if (speed > 0f)
                TemporaryStat(AncientSwordSpeedKey, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), AncientSwordSpeedSeconds);
            var immunity = Equipment.SetEffect(EquipmentEffect.SetAncientHazardImmunity);
            if (immunity > 0f && TryGetComponent(out Health health))
                health.GrantHazardImmunity(immunity);
            SfxPlayer.Play(SfxId.AncientPower, transform.position);
        }

        private void AncientOnHit(Health target)
        {
            if (ancientSwing != swingCount)
                return;
            ancientSwing = -1;
            var bonus = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.AncientBonusDamage));
            if (bonus > 0 && !target.IsDead)
                target.TakeDamageOverTime(bonus, gameObject);
            var splash = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.AncientSplashDamage));
            if (splash <= 0)
                return;
            MeleeHitScanner.FindTargets(target.transform.position, Vector2.right, AncientSplashRadius, 360f, Faction.Enemy, targets);
            foreach (var other in targets.ToArray())
                if (other != target)
                    other.TakeDamageOverTime(splash, gameObject);
        }

        /// <summary>Kalkanın enerjisi doluysa gelen vuruşun hasarı 0 olur (can ve hız verir); enerji yeniden dolmaya başlar.</summary>
        private int AncientFilter(int amount)
        {
            if (amount <= 0 || !IsAncientShieldCharged)
                return amount;
            ancientShieldReadyAt = Time.time + Equipment.Effect(EquipmentEffect.AncientShieldSeconds);
            var heal = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.AncientShieldHeal));
            if (heal > 0 && TryGetComponent(out Health health))
                health.Heal(heal);
            var speed = Equipment.Effect(EquipmentEffect.AncientShieldSpeed);
            if (speed > 0f)
                TemporaryStat(AncientShieldSpeedKey, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed),
                    Equipment.Effect(EquipmentEffect.AncientShieldSpeedSeconds));
            SfxPlayer.Play(SfxId.AncientPower, transform.position);
            return 0;
        }

        /// <summary>Enerjileri hemen doldurur (testler, yeni bölüm).</summary>
        public void ChargeAncientNow()
        {
            ancientSwordReadyAt = float.NegativeInfinity;
            ancientShieldReadyAt = float.NegativeInfinity;
        }
    }
}
