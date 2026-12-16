using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Keten takımı.
    /// Gambeson, Kapitone Dolgu: PaddingSeconds sn hasar almayınca dolgu dolar; dolu dolgu sonraki darbeden PaddingBlock
    /// düşer (en az 1) ve boşalır. Emince 2 sn hız (PaddingSpeedBoost), turuncuda 1 takla hakkı. Takımda dolguyken hız,
    /// emince vuranı itme.
    /// Keten Eldiven, Seri Vuruş: SeriSeconds içinde art arda isabet eden savurmalar Seri biriktirir (en fazla StreakMax),
    /// Seri başına saldırı hızı; doluyken takla bekleme süresi kısa, savurma ikinci kez vurabilir (yarı hasar). Takımda
    /// Seri doluyken dolgu erken (ya da hemen) dolar.
    /// Keten Ayakkabı, Hafif Adım: takla bekleme süresi kısa (değer), takladan sonra hız, uzun takla. Takımda taklayla
    /// vuruştan kaçmak dolguyu doldurur ve saldırı hızı verir.
    /// </summary>
    public partial class WearEffects
    {
        public const float PaddingSpeedSeconds = 2f;
        public const float StreakSeconds = 1.5f;
        /// <summary>Aynı savurmanın öteki isabetleri Seri saymaz (bu kadar sn içinde).</summary>
        public const float SameSwingSeconds = 0.05f;
        /// <summary>WearSetStreakPaddingEarly bu değer ve üstündeyse Seri dolunca dolgu hemen dolar.</summary>
        public const float InstantFill = 10f;
        public const float EvadeAttackSpeedSeconds = 1f;

        private float lastHurtAt = float.NegativeInfinity;
        private bool paddingWasFull;
        private int streak;
        private float lastStreakHitAt = float.NegativeInfinity;
        private int shownStreak = -1;
        private bool doubleHitting;

        public int Streak => streak;

        /// <summary>Dolgunun dolma süresi: Seri doluyken giysi takımı kısaltır.</summary>
        public float PaddingFillSeconds
        {
            get
            {
                var seconds = Wear(EquipmentEffect.PaddingSeconds);
                if (StreakFull)
                    seconds -= WearSet(EquipmentEffect.WearSetStreakPaddingEarly);
                return Mathf.Max(0f, seconds);
            }
        }

        /// <summary>Dolgu dolu mu (Gambeson takılıysa).</summary>
        public bool PaddingFull => Wear(EquipmentEffect.PaddingBlock) > 0f && Now - lastHurtAt >= PaddingFillSeconds;

        public bool StreakFull
        {
            get
            {
                var max = Mathf.RoundToInt(Wear(EquipmentEffect.StreakMax));
                return max > 0 && streak >= max;
            }
        }

        /// <summary>Dolguyu hemen doldurur.</summary>
        public void FillPadding() => lastHurtAt = float.NegativeInfinity;

        private int PaddingFilter(DamageInfo hit)
        {
            if (!PaddingFull)
                return hit.Amount;
            var amount = EquipmentEffects.ReduceFlat(hit.Amount, Wear(EquipmentEffect.PaddingBlock));
            lastHurtAt = Now;
            var speed = Wear(EquipmentEffect.PaddingSpeedBoost);
            if (speed > 0f)
                Timed("padding-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), PaddingSpeedSeconds);
            if (Wear(EquipmentEffect.PaddingDodgeRefund) > 0f && dodge != null)
                dodge.RefundCharge();
            var push = WearSet(EquipmentEffect.WearSetPaddingPush);
            if (push > 0f && hit.Source != null && hit.Source.TryGetComponent(out Stagger stagger))
            {
                var away = (Vector2)(hit.Source.transform.position - transform.position);
                stagger.Apply((away.sqrMagnitude > 0.0001f ? away.normalized : -hit.Direction) * push * 4f, 0.25f);
            }
            return amount;
        }

        private void PaddingOnHurt() => lastHurtAt = Now;

        private void StreakOnHit(Health target, Vector2 direction, int dealt)
        {
            var per = Wear(EquipmentEffect.StreakAttackSpeed);
            if (per <= 0f || doubleHitting)
                return;
            var now = Now;
            if (now - lastStreakHitAt >= SameSwingSeconds)
            {
                var max = Mathf.RoundToInt(Wear(EquipmentEffect.StreakMax));
                var wasFull = StreakFull;
                streak = now - lastStreakHitAt <= StreakSeconds ? Mathf.Min(max, streak + 1) : 1;
                lastStreakHitAt = now;
                if (!wasFull && StreakFull && WearSet(EquipmentEffect.WearSetStreakPaddingEarly) >= InstantFill)
                    FillPadding();
            }
            var chance = Wear(EquipmentEffect.StreakDoubleHit);
            if (StreakFull && chance > 0f && !target.IsDead && Roll() < chance)
            {
                doubleHitting = true;
                target.TakeDamage(new DamageInfo(Mathf.Max(1, dealt / 2), direction, 0f, gameObject)
                    .WithType(Equipment.WeaponType));
                doubleHitting = false;
            }
        }

        private void LinenOnDodge()
        {
            var boost = Wear(EquipmentEffect.DodgeSpeedBoost);
            if (boost > 0f)
                Timed("dodge-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + boost),
                    Wear(EquipmentEffect.DodgeSpeedSeconds));
        }

        private void LinenOnEvade()
        {
            if (WearSet(EquipmentEffect.WearSetEvadeFillsPadding) > 0f)
                FillPadding();
            var speed = WearSet(EquipmentEffect.WearSetEvadeAttackSpeed);
            if (speed > 0f)
                Timed("evade-attack", StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + speed), EvadeAttackSpeedSeconds);
        }

        private void TickLinen()
        {
            if (streak > 0 && Now - lastStreakHitAt > StreakSeconds)
                streak = 0;
            if (streak != shownStreak)
            {
                shownStreak = streak;
                var per = Wear(EquipmentEffect.StreakAttackSpeed);
                SetGroup("streak", streak > 0 && per > 0f, StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + per * streak));
                var cooldown = Wear(EquipmentEffect.StreakDodgeCooldown);
                // Telefonda takla yok (SHA-246): Seri doluyken takla beklemesi yerine aynı oranda saldırı hızı.
                SetGroup("streak-full", StreakFull && cooldown > 0f, Core.MobileTuning.Active
                    ? StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + cooldown)
                    : StatModifier.Multiply(PlayerStat.DodgeCooldown, 1f - cooldown));
            }
            var full = PaddingFull;
            if (full != paddingWasFull)
            {
                paddingWasFull = full;
                var speed = WearSet(EquipmentEffect.WearSetPaddingFullSpeed);
                SetGroup("padding-full", full && speed > 0f, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed));
            }
        }
    }
}
