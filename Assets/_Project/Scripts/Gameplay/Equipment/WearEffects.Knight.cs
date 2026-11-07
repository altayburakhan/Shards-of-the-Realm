using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Şövalye takımı.
    /// Şövalye Zırhı, Düello: odada ilk vurduğun düşman Rakip olur (boss hep Rakip'tir); Rakip'e fazla hasar, ondan az
    /// hasar; Rakip ölünce en yakın düşman yeni Rakip; mordan itibaren can, turuncuda bedava Kalkan Darbesi. Takımda
    /// Gerilim, turuncuda hız.
    /// Şövalye Eldiveni, Onur: aynı düşmana art arda vuruşlar Onur biriktirir (kat başına hasar); turuncuda dolu Onur
    /// Yemin Darbesi'ne döner. Takımda Rakip'e vuruş iki kat, Rakip'e Yemin Darbesi iki kat hasar.
    /// Şövalye Çizmesi, Hücum: 1 sn aynı yöne koşunca sonraki vuruş sert iner ve iter; turuncuda koşarken oklar az acıtır.
    /// Takımda Rakip'e Hücum Gerilim verir, turuncuda Rakip'i sersemletir.
    /// </summary>
    public partial class WearEffects
    {
        public const float NewRivalRadius = 8f;
        public const float DuelSpeedSeconds = 2f;
        public const float ChargeSeconds = 1f;
        public const float ChargePushForce = 3f;

        private Health rival;
        private Health honorTarget;
        private int honor;
        private float chargeFor;
        private Vector2 chargeDirection;
        private bool charged;
        private bool chargeSpent;
        private bool oathThisHit;
        private bool chargeThisHit;
        private static readonly Collider2D[] RivalHits = new Collider2D[32];

        public Health Rival => rival != null && !rival.IsDead ? rival : null;
        public int Honor => honor;
        public bool Charged => charged;

        private void ChooseRival(Health target)
        {
            if (Wear(EquipmentEffect.DuelDamage) <= 0f || target == null || target.IsDead)
                return;
            var isBoss = target.GetComponent<BossController>() != null;
            if (Rival == null || (isBoss && Rival.GetComponent<BossController>() == null))
                rival = target;
        }

        private int Knight(Health target, int damage)
        {
            ChooseRival(target);
            var multiplier = 1f;
            var isRival = target != null && target == Rival;
            if (isRival)
                multiplier *= 1f + Wear(EquipmentEffect.DuelDamage);

            // Onur: aynı hedefe art arda.
            var perHonor = Wear(EquipmentEffect.HonorDamage);
            oathThisHit = false;
            if (perHonor > 0f && target != null)
            {
                var max = Mathf.RoundToInt(Wear(EquipmentEffect.HonorMax));
                var oath = Wear(EquipmentEffect.OathStrike);
                if (oath > 0f && honor >= max)
                {
                    multiplier *= isRival && WearSet(EquipmentEffect.WearSetOathRival) > 0f ? WearSet(EquipmentEffect.WearSetOathRival) : oath;
                    honor = 0;
                    oathThisHit = true;
                }
                else
                {
                    if (honorTarget != target)
                        honor = Wear(EquipmentEffect.HonorKeepHalf) > 0f ? honor / 2 : 0;
                    honorTarget = target;
                    multiplier *= 1f + perHonor * honor;
                    var gain = isRival ? Mathf.Max(1, Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetHonorRival))) : 1;
                    honor = Mathf.Min(max, honor + gain);
                }
            }

            // Hücum: dolu koşunun ilk vuruşu.
            chargeThisHit = false;
            if (charged && Wear(EquipmentEffect.ChargeDamage) > 0f)
            {
                multiplier *= 1f + Wear(EquipmentEffect.ChargeDamage);
                charged = false;
                chargeSpent = true;
                chargeFor = 0f;
                chargeThisHit = true;
            }
            return Mathf.Approximately(multiplier, 1f) ? damage : Mathf.RoundToInt(damage * multiplier);
        }

        private void KnightOnHit(Health target, Vector2 direction)
        {
            if (target == null || target.IsDead)
                return;
            if (oathThisHit)
                Stun(target, Wear(EquipmentEffect.OathStun));
            if (!chargeThisHit)
                return;
            chargeThisHit = false;
            var push = Wear(EquipmentEffect.ChargePush);
            if (target.TryGetComponent(out Stagger stagger))
                stagger.Apply(direction.normalized * ChargePushForce * (1f + push), 0.15f, Wear(EquipmentEffect.ChargeStun));
            if (target != Rival)
                return;
            var grit = Grit;
            var gain = WearSet(EquipmentEffect.WearSetChargeRivalGrit);
            if (grit != null && gain > 0f)
                grit.Add(gain);
            Stun(target, WearSet(EquipmentEffect.WearSetChargeRivalStun));
        }

        private void KnightOnKill(Health target)
        {
            if (target == null)
                return;
            if (target == honorTarget && honor >= Mathf.RoundToInt(Wear(EquipmentEffect.HonorMax)) && honor > 0)
                HealSelf(Wear(EquipmentEffect.HonorKillHeal));
            if (target != rival)
                return;
            rival = null;
            HealSelf(Wear(EquipmentEffect.DuelKillHeal));
            if (Wear(EquipmentEffect.DuelFreeBash) > 0f && TryGetComponent(out ShieldBash bash))
                bash.FreeNext = true;
            var grit = Grit;
            var gain = WearSet(EquipmentEffect.WearSetDuelGrit);
            if (grit != null && gain > 0f)
                grit.Add(gain);
            var speed = WearSet(EquipmentEffect.WearSetDuelSpeed);
            if (speed > 0f)
                Timed("duel-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), DuelSpeedSeconds);
            rival = NearestEnemy(target.transform.position, target);
        }

        private void HealSelf(float amount)
        {
            var heal = Mathf.RoundToInt(amount);
            if (heal > 0 && health != null && !health.IsDead)
                health.Heal(heal);
        }

        private Health NearestEnemy(Vector2 from, Health except)
        {
            Health best = null;
            var bestDistance = float.MaxValue;
            var count = Physics2D.OverlapCircleNonAlloc(from, NewRivalRadius, RivalHits);
            for (var i = 0; i < count; i++)
            {
                var other = RivalHits[i].GetComponentInParent<Health>();
                if (other == null || other == except || other.IsDead || other.Faction != Faction.Enemy || !other.CountsAsKill)
                    continue;
                var distance = ((Vector2)other.transform.position - from).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = other;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private int DuelFilter(DamageInfo hit, int amount)
        {
            var guard = Wear(EquipmentEffect.DuelGuard);
            if (guard > 0f && hit.Source != null && Rival != null && hit.Source.GetComponentInParent<Health>() == Rival)
                amount = EquipmentEffects.ReduceFraction(amount, guard);
            var arrows = Wear(EquipmentEffect.ChargeArrowGuard);
            if (arrows > 0f && (charged || chargeFor > 0.1f) && hit.Source != null && !IsMelee(hit))
                amount = EquipmentEffects.ReduceFraction(amount, arrows);
            return amount;
        }

        private void TickKnight(float deltaTime)
        {
            if (Wear(EquipmentEffect.ChargeDamage) <= 0f || !TryGetComponent(out PlayerMovement movement))
                return;
            var input = movement.MoveInput;
            if (input.sqrMagnitude < 0.25f || (dodge != null && dodge.IsDodging))
            {
                chargeFor = 0f;
                charged = false;
                chargeSpent = false;
                return;
            }
            var direction = input.normalized;
            if (chargeFor > 0f && Vector2.Angle(direction, chargeDirection) > 30f)
            {
                chargeFor = 0f;
                charged = false;
                chargeSpent = false;
            }
            chargeDirection = direction;
            chargeFor += deltaTime;
            if (chargeFor >= ChargeSeconds && !chargeSpent)
                charged = true;
        }
    }
}
