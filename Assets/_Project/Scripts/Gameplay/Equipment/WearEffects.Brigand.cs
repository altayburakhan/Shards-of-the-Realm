using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Brigandin takımı.
    /// Brigandin, Savaş Yarası: can eşiğin altındayken kılıç hasarı fazla; mordan itibaren öldürmeler can yeniler,
    /// turuncuda saldırı hızı. Kan direnci değerdedir. Takımda bölümde eşiğe ilk düşüşte kısa dokunulmazlık (turuncuda
    /// çevreyi iter).
    /// Brigandin Eldiven, Öfke: her hasar alışta bir Öfke katı (4 sn), kat başına kılıç hasarı; doluyken can çalma. Takımda
    /// eşik altında iki kat birikir, turuncuda sönmez.
    /// Brigandin Çizme, Son Koşu: eşik altında hız ve kısa takla beklemesi; turuncuda eşiğe ilk düşüşte takla hakları
    /// dolar. Takımda eşik altında öldürmeler ek can yeniler.
    /// </summary>
    public partial class WearEffects
    {
        public const float FurySeconds = 4f;
        public const float WoundPushRadius = 2.5f;

        private int fury;
        private float furyEndsAt;
        private int shownFury = -1;
        private bool wasWounded;
        private bool wasLastRun;
        private bool woundUsedThisRoom;
        private bool lastRunUsedThisRoom;
        private bool shownWound;
        private bool shownLastRun;
        private static readonly Collider2D[] PushHits = new Collider2D[24];

        public int Fury => fury;

        private bool Below(float threshold) =>
            threshold > 0f && health != null && !health.IsDead && health.Current < health.Max * threshold;

        public bool IsWounded => Below(Wear(EquipmentEffect.WoundThreshold));
        public bool IsLastRun => Below(Wear(EquipmentEffect.LastRunThreshold));

        private int Brigand(int damage)
        {
            var multiplier = 1f;
            if (IsWounded)
                multiplier *= 1f + Wear(EquipmentEffect.WoundDamage);
            if (fury > 0)
                multiplier *= 1f + Wear(EquipmentEffect.FuryDamage) * fury;
            return Mathf.Approximately(multiplier, 1f) ? damage : Mathf.RoundToInt(damage * multiplier);
        }

        private void BrigandOnKill()
        {
            var heal = 0f;
            if (IsWounded)
                heal += Wear(EquipmentEffect.WoundKillHeal);
            if (IsLastRun || IsWounded)
                heal += WearSet(EquipmentEffect.WearSetLastRunKillHeal);
            var amount = Mathf.RoundToInt(heal);
            if (amount > 0 && health != null && !health.IsDead)
                health.Heal(amount);
        }

        private void FuryOnHurt()
        {
            var max = Mathf.RoundToInt(Wear(EquipmentEffect.FuryMax));
            if (max <= 0)
                return;
            var gain = IsWounded && WearSet(EquipmentEffect.WearSetFuryDouble) > 0f ? 2 : 1;
            fury = Mathf.Min(max, fury + gain);
            furyEndsAt = Now + FurySeconds;
        }

        private void FuryOnHit(int dealt)
        {
            var max = Mathf.RoundToInt(Wear(EquipmentEffect.FuryMax));
            var steal = Wear(EquipmentEffect.FuryLifesteal);
            if (max <= 0 || fury < max || steal <= 0f || health == null || health.IsDead)
                return;
            var heal = Mathf.RoundToInt(dealt * steal);
            if (heal > 0)
                health.Heal(heal);
        }

        private void TickBrigand()
        {
            var hold = IsWounded && WearSet(EquipmentEffect.WearSetFuryHold) > 0f;
            if (fury > 0 && !hold && Now >= furyEndsAt)
                fury = 0;

            var wounded = IsWounded;
            if (wounded && !wasWounded && !woundUsedThisRoom)
            {
                woundUsedThisRoom = true;
                var invulnerable = WearSet(EquipmentEffect.WearSetWoundInvulnerable);
                if (invulnerable > 0f && health != null)
                    health.GrantInvulnerability(invulnerable);
                PushAround(WearSet(EquipmentEffect.WearSetWoundPush));
            }
            wasWounded = wounded;

            var lastRun = IsLastRun;
            if (lastRun && !wasLastRun && !lastRunUsedThisRoom)
            {
                lastRunUsedThisRoom = true;
                if (Wear(EquipmentEffect.LastRunRestoreDodge) > 0f)
                {
                    // Telefonda takla yok (SHA-246): takla hakları yerine azami canın bir kısmı geri gelir.
                    if (Core.MobileTuning.Active)
                        HealFraction(MobileLastRunHeal);
                    else if (dodge != null)
                        dodge.RestoreCharges();
                }
            }
            wasLastRun = lastRun;

            if (wounded != shownWound)
            {
                shownWound = wounded;
                var speed = Wear(EquipmentEffect.WoundAttackSpeed);
                SetGroup("wound", wounded && speed > 0f, StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + speed));
            }
            if (lastRun != shownLastRun)
            {
                shownLastRun = lastRun;
                var speed = Wear(EquipmentEffect.LastRunSpeed);
                var cooldown = Wear(EquipmentEffect.LastRunDodgeCooldown);
                SetGroup("last-run", lastRun && (speed > 0f || cooldown > 0f),
                    StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed),
                    Core.MobileTuning.Active
                        ? StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + cooldown)
                        : StatModifier.Multiply(PlayerStat.DodgeCooldown, 1f - cooldown));
            }
            if (fury != shownFury)
                shownFury = fury;
        }

        /// <summary>Çevredeki düşmanları distance birim geri iter.</summary>
        private void PushAround(float distance)
        {
            if (distance <= 0f)
                return;
            Vector2 origin = transform.position;
            var count = Physics2D.OverlapCircleNonAlloc(origin, WoundPushRadius, PushHits);
            for (var i = 0; i < count; i++)
            {
                var target = PushHits[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Faction != Faction.Enemy || !target.TryGetComponent(out Stagger stagger))
                    continue;
                var away = (Vector2)target.transform.position - origin;
                stagger.Apply((away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up) * distance * 4f, 0.25f);
            }
        }
    }
}
