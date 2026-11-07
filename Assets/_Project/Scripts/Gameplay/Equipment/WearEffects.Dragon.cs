using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Ejder Pulu takımı.
    /// Ejder Pulu Zırh, Ejder Kanı: Ateş direnci (değer); mavi itibaren kılıç vuruşu yakabilir; mordan itibaren yanan
    /// düşmanlardan az hasar; turuncuda can %30'un altına düşünce bölümde bir kez Ejder Kükremesi. Takımda yanan düşman
    /// ölünce yanma yakındakilere sıçrar.
    /// Ejder Pulu Eldiven, Ejder Pençesi: yanan düşmanlara fazla hasar; kılıçla vurulan yananın yanması bir kez uzar;
    /// mordan itibaren yanan düşman ölünce patlar (turuncuda yakar). Takımda yakma olasılığı ve Kükreme artar.
    /// Ejder Pulu Çizme, Ateş İzi: takla yolunda yanan iz; üstünden geçen düşman yanar; mordan itibaren iz üstünde hız.
    /// Ateş direnci değerdedir. Takımda yakmalar uzar, Kükreme genişler.
    /// </summary>
    public partial class WearEffects
    {
        public const float RoarThreshold = 0.3f;
        public const float RoarRadius = 2.5f;
        public const float BurnSpreadRadius = 3f;
        public const float BurnBlastRadius = 2f;
        public const float BlastBurnSeconds = 2f;
        public const float TrailBurnSeconds = 2f;
        public const float TrailStep = 0.35f;
        public const float TrailRadius = 0.5f;

        private struct TrailPoint
        {
            public Vector2 position;
            public float until;
        }

        private bool roarUsedThisRoom;
        private bool wasRoarLow;
        private readonly List<TrailPoint> trail = new List<TrailPoint>();
        private readonly HashSet<Burn> extendedBurns = new HashSet<Burn>();
        private float trailUntil = float.NegativeInfinity;
        private Vector2 lastTrailPoint;
        private bool shownOnTrail;
        private static readonly Collider2D[] FireHits = new Collider2D[24];

        private int Dragon(Health target, int damage)
        {
            var bonus = Wear(EquipmentEffect.BurningDamage);
            return bonus > 0f && Burn.IsBurningNow(target) ? Mathf.RoundToInt(damage * (1f + bonus)) : damage;
        }

        private void DragonOnHit(Health target)
        {
            if (target == null || target.IsDead)
                return;
            var extend = Wear(EquipmentEffect.BurnExtend);
            if (extend > 0f && target.TryGetComponent(out Burn burn) && burn.IsBurning && extendedBurns.Add(burn))
                burn.Extend(extend, burn.DamagePerTick, 1f, gameObject);
            var chance = Wear(EquipmentEffect.DragonIgnite) + WearSet(EquipmentEffect.WearSetDragonIgnite);
            if (chance > 0f && Roll() < chance)
                Burn.Ignite(target, Wear(EquipmentEffect.DragonBurnSeconds) + WearSet(EquipmentEffect.WearSetDragonBurnSeconds),
                    Mathf.RoundToInt(Wear(EquipmentEffect.DragonBurnDamage)), gameObject);
        }

        private int BurningGuardFilter(DamageInfo hit, int amount)
        {
            var guard = Wear(EquipmentEffect.BurningGuard);
            if (guard <= 0f || hit.Source == null || !Burn.IsBurningNow(hit.Source.GetComponentInParent<Health>()))
                return amount;
            return EquipmentEffects.ReduceFraction(amount, guard);
        }

        /// <summary>Yanan bir düşman öldü: patlama (Ejder Pençesi) ve yanmanın sıçraması (takım).</summary>
        private void DragonOnEnemyDeath(Health target)
        {
            if (!target.TryGetComponent(out Burn burn) || !burn.IsBurning)
                return;
            Vector2 origin = target.transform.position;
            var blast = Mathf.RoundToInt(Wear(EquipmentEffect.BurnDeathBlast));
            var ignite = Wear(EquipmentEffect.BurnDeathIgnite) > 0f;
            if (blast > 0)
                FireAround(origin, BurnBlastRadius, blast, ignite ? BlastBurnSeconds : 0f, burn.DamagePerTick, target);
            var spread = Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetBurnSpread));
            if (spread <= 0)
                return;
            var near = new List<Health>();
            var count = Physics2D.OverlapCircleNonAlloc(origin, BurnSpreadRadius, FireHits);
            for (var i = 0; i < count; i++)
            {
                var other = FireHits[i].GetComponentInParent<Health>();
                if (other != null && other != target && !other.IsDead && other.Faction == Faction.Enemy && !near.Contains(other))
                    near.Add(other);
            }
            near.Sort((a, b) => ((Vector2)a.transform.position - origin).sqrMagnitude
                .CompareTo(((Vector2)b.transform.position - origin).sqrMagnitude));
            for (var i = 0; i < near.Count && i < spread; i++)
                Burn.Ignite(near[i], Mathf.Max(1f, burn.Remaining), Mathf.Max(1, burn.DamagePerTick), gameObject);
        }

        /// <summary>Çevreye Ateş hasarı (isteğe bağlı yakma ve itme).</summary>
        private void FireAround(Vector2 origin, float radius, int damage, float burnSeconds, int burnDamage, Health except,
            float push = 0f)
        {
            var count = Physics2D.OverlapCircleNonAlloc(origin, radius, FireHits);
            var done = new List<Health>();
            for (var i = 0; i < count; i++)
            {
                var other = FireHits[i].GetComponentInParent<Health>();
                if (other == null || other == except || other.IsDead || other.Faction != Faction.Enemy || done.Contains(other))
                    continue;
                done.Add(other);
                var away = (Vector2)other.transform.position - origin;
                other.TakeDamage(new DamageInfo(damage, away, 0f, gameObject).WithType(DamageType.Fire));
                if (burnSeconds > 0f && !other.IsDead)
                    Burn.Ignite(other, burnSeconds, Mathf.Max(1, burnDamage), gameObject);
                if (push > 0f && !other.IsDead && other.TryGetComponent(out Stagger stagger))
                    stagger.Apply((away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up) * push * 4f, 0.25f);
            }
        }

        private void DragonOnDodge()
        {
            var seconds = Wear(EquipmentEffect.FireTrailSeconds);
            if (seconds <= 0f)
                return;
            trailUntil = Now + (dodge != null ? dodge.Duration : 0.2f);
            lastTrailPoint = transform.position;
            trail.Add(new TrailPoint { position = lastTrailPoint, until = Now + seconds });
        }

        private bool OnTrail(Vector2 position)
        {
            foreach (var point in trail)
            {
                if (Now < point.until && (point.position - position).sqrMagnitude <= TrailRadius * TrailRadius)
                    return true;
            }
            return false;
        }

        private void TickDragon()
        {
            if (extendedBurns.Count > 0)
                extendedBurns.RemoveWhere(b => b == null || !b.IsBurning);

            // Ejder Kükremesi: eşiğe ilk düşüşte, bölümde bir kez.
            var roar = Wear(EquipmentEffect.DragonRoar);
            var low = roar > 0f && Below(RoarThreshold);
            if (low && !wasRoarLow && !roarUsedThisRoom)
            {
                roarUsedThisRoom = true;
                FireAround(transform.position, RoarRadius + WearSet(EquipmentEffect.WearSetRoarRadius),
                    Mathf.RoundToInt(roar + WearSet(EquipmentEffect.WearSetRoarDamage)), 0f, 0, null, 2f);
            }
            wasRoarLow = low;

            // Ateş İzi: takla boyunca nokta bırakır; üstündeki düşmanlar yanar.
            var seconds = Wear(EquipmentEffect.FireTrailSeconds);
            if (seconds > 0f && Now < trailUntil && ((Vector2)transform.position - lastTrailPoint).sqrMagnitude >= TrailStep * TrailStep)
            {
                lastTrailPoint = transform.position;
                trail.Add(new TrailPoint { position = lastTrailPoint, until = Now + seconds });
            }
            if (trail.Count == 0)
                return;
            trail.RemoveAll(p => Now >= p.until);
            var damage = Mathf.RoundToInt(Wear(EquipmentEffect.FireTrailDamage));
            if (damage > 0)
            {
                foreach (var point in trail)
                {
                    var count = Physics2D.OverlapCircleNonAlloc(point.position, TrailRadius, FireHits);
                    for (var i = 0; i < count; i++)
                    {
                        var other = FireHits[i].GetComponentInParent<Health>();
                        if (other != null && !other.IsDead && other.Faction == Faction.Enemy && !Burn.IsBurningNow(other))
                            Burn.Ignite(other, TrailBurnSeconds, damage, gameObject);
                    }
                }
            }
            var onTrail = OnTrail(transform.position);
            if (onTrail != shownOnTrail)
            {
                shownOnTrail = onTrail;
                var speed = Wear(EquipmentEffect.FireTrailSpeed);
                SetGroup("fire-trail", onTrail && speed > 0f, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed));
            }
        }
    }
}
