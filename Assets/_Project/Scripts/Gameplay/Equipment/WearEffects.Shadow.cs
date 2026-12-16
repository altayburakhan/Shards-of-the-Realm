using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Gölge takımı.
    /// Gölge Zırhı, Gölge Örtüsü: takladan sonra kısa süre Gölge; Gölge'deki ilk vuruş sert (mordan itibaren kesin
    /// kritik); mavi itibaren okçular Gölge'deyken ok atamaz; turuncuda Gölge'de alınan hasar az. Çürüme direnci değerdedir.
    /// Takımda Gölge'den öldürme takla hakkı (turuncuda yeniden Gölge) verir.
    /// Gölge Eldiveni, Gölge Bıçağı: arkadan (düşman sırtı dönükken) vuruş fazla hasar, kritik olabilir; arkadan öldürme
    /// hız (turuncuda takla beklemesini sıfırlar). Takımda Gölge'de her vuruş arkadan sayılır, Gölge uzar.
    /// Gölge Çizmesi, Sessiz Adım: düşmanlar seni geç fark eder; fark etmemiş düşmana ilk vuruş sert (turuncuda kritik);
    /// turuncuda Gölge'de hız. Takımda Gölge uzar, Gölge'den öldürme hız verir.
    /// </summary>
    public partial class WearEffects : IStealth
    {
        public const float BackstabKillSpeedSeconds = 1f;
        public const float ShadowKillSpeedSeconds = 1f;

        private float shadowUntil = float.NegativeInfinity;
        private bool shadowStrikeReady;
        private Health shadowHitTarget;
        private bool shownShadow;

        public bool InShadow => Now < shadowUntil;

        public float AwarenessScale => 1f - Mathf.Clamp(Wear(EquipmentEffect.StealthAwareness), 0f, 0.9f);

        public bool HiddenFromRanged => InShadow && Wear(EquipmentEffect.ShadowHideRanged) > 0f;

        private float ShadowLength =>
            Wear(EquipmentEffect.ShadowSeconds) + WearSet(EquipmentEffect.WearSetShadowSeconds);

        private void EnterShadow(float seconds)
        {
            if (seconds <= 0f)
                return;
            shadowUntil = Mathf.Max(shadowUntil, Now + seconds);
            shadowStrikeReady = true;
            if (Wear(EquipmentEffect.ShadowCrit) > 0f && combat != null)
                combat.ForceNextCrit = true;
        }

        private void ShadowOnDodge()
        {
            if (Wear(EquipmentEffect.ShadowSeconds) > 0f)
                EnterShadow(ShadowLength);
        }

        /// <summary>Hedef sana sırtı dönük mü (düşmanın baktığı yönle sana doğru yön arasındaki açı 90°'den büyük)?</summary>
        private bool IsBehind(Health target)
        {
            if (target == null || !target.TryGetComponent(out EnemyController enemy))
                return false;
            var toPlayer = (Vector2)(transform.position - target.transform.position);
            return enemy.Facing.sqrMagnitude > 0.0001f && toPlayer.sqrMagnitude > 0.0001f &&
                   Vector2.Angle(enemy.Facing, toPlayer) > 90f;
        }

        private static bool IsUnaware(Health target) =>
            target != null && target.TryGetComponent(out EnemyController enemy) && enemy.State == EnemyState.Idle;

        private float CritMultiplier => combat != null ? combat.CritDamageMultiplier : 2f;

        private int Shadow(Health target, int damage)
        {
            if (target == null)
                return damage;
            var multiplier = 1f;
            if (InShadow && shadowStrikeReady)
            {
                shadowStrikeReady = false;
                multiplier *= 1f + Wear(EquipmentEffect.ShadowStrike);
            }
            if (InShadow)
                shadowHitTarget = target;
            var backstab = Wear(EquipmentEffect.BackstabDamage);
            if (backstab > 0f && (IsBehind(target) || (InShadow && WearSet(EquipmentEffect.WearSetShadowBackstab) > 0f)))
            {
                multiplier *= 1f + backstab;
                var crit = Wear(EquipmentEffect.BackstabCrit);
                if (crit > 0f && Roll() < crit)
                    multiplier *= CritMultiplier;
                backstabTarget = target;
            }
            var ambush = Wear(EquipmentEffect.AmbushDamage);
            if (ambush > 0f && IsUnaware(target))
            {
                multiplier *= 1f + ambush;
                if (Wear(EquipmentEffect.AmbushCrit) > 0f)
                    multiplier *= CritMultiplier;
            }
            return Mathf.Approximately(multiplier, 1f) ? damage : Mathf.RoundToInt(damage * multiplier);
        }

        private Health backstabTarget;

        private void ShadowOnKill(Health target)
        {
            if (target == null)
                return;
            if (target == backstabTarget)
            {
                backstabTarget = null;
                var speed = Wear(EquipmentEffect.BackstabKillSpeed);
                if (speed > 0f)
                    Timed("backstab-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), BackstabKillSpeedSeconds);
                if (Wear(EquipmentEffect.BackstabKillDodge) > 0f)
                {
                    // Telefonda takla yok (SHA-246): sonraki vuruş kesin kritik.
                    if (Core.MobileTuning.Active)
                    {
                        if (combat != null)
                            combat.ForceNextCrit = true;
                    }
                    else if (dodge != null)
                        dodge.RestoreCharges();
                }
            }
            if (target != shadowHitTarget)
                return;
            shadowHitTarget = null;
            if (WearSet(EquipmentEffect.WearSetShadowKillDodge) > 0f)
            {
                // Telefonda takla yok (SHA-246): takla hakkı yerine azami canın bir kısmı.
                if (Core.MobileTuning.Active)
                    HealFraction(MobileShadowKillHeal);
                else if (dodge != null)
                    dodge.RefundCharge();
            }
            EnterShadow(WearSet(EquipmentEffect.WearSetShadowKillShadow));
            var killSpeed = WearSet(EquipmentEffect.WearSetShadowKillSpeed);
            if (killSpeed > 0f)
                Timed("shadow-kill-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + killSpeed), ShadowKillSpeedSeconds);
        }

        private int ShadowFilter(int amount)
        {
            var guard = Wear(EquipmentEffect.ShadowGuard);
            return guard > 0f && InShadow ? EquipmentEffects.ReduceFraction(amount, guard) : amount;
        }

        private void TickShadow()
        {
            var inShadow = InShadow;
            if (inShadow == shownShadow)
                return;
            shownShadow = inShadow;
            var speed = Wear(EquipmentEffect.ShadowSpeed);
            SetGroup("shadow-speed", inShadow && speed > 0f, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed));
        }
    }
}
