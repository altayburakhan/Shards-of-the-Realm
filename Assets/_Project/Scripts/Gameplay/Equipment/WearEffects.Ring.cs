using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Halkalı takımı.
    /// Halkalı Zırh, İletken Halkalar: her SparkEveryHits darbede 1 Kıvılcım (en fazla 3); sonraki kılıç vuruşu Kıvılcım
    /// başına SparkDamage Yıldırım hasarı boşaltır ve yakındakilere sıçrar (yarı hasar); turuncuda Yıldırım hasarı alınca
    /// hemen Kıvılcım. Yıldırım direnci değerdedir. Takımda blok da sayılır, Kıvılcım dolunca hız.
    /// Halkalı Eldiven, Kıvılcım Kıvrımı: her ArcEveryHits isabette yakındaki düşmanlara yıldırım sıçrar; turuncuda
    /// Yıldırım'a zayıf olanlar sersemler. Takımda sıçramalar Kıvılcım doldurur.
    /// Halkalı Çizme, Statik Adım: her StaticEveryUnits birim yürüyüşte Statik dolar; sonraki vuruş ek Yıldırım hasarı.
    /// Takımda Statik Kıvılcım ve hız verir.
    /// </summary>
    public partial class WearEffects
    {
        public const int SparkMax = 3;
        public const float JumpRadius = 3f;
        public const float SparkSpeedSeconds = 2f;
        public const float StaticSpeedSeconds = 1f;

        private int sparks;
        private int sparkHits;
        private int arcHits;
        private bool staticCharged;
        private float walked;
        private Vector2 lastPosition;
        private bool hasLastPosition;
        private static readonly Collider2D[] JumpHits = new Collider2D[24];
        private readonly List<Health> jumpTargets = new List<Health>();

        public int Sparks => sparks;
        public bool StaticCharged => staticCharged;

        private void AddSparkHits(int hits)
        {
            var every = Mathf.RoundToInt(Wear(EquipmentEffect.SparkEveryHits));
            if (every <= 0 || hits <= 0)
                return;
            sparkHits += hits;
            while (sparkHits >= every)
            {
                sparkHits -= every;
                AddSparks(1);
            }
        }

        private void AddSparks(int count)
        {
            if (Wear(EquipmentEffect.SparkEveryHits) <= 0f || count <= 0)
                return;
            var before = sparks;
            sparks = Mathf.Min(SparkMax, sparks + count);
            var speed = WearSet(EquipmentEffect.WearSetSparkFullSpeed);
            if (before < SparkMax && sparks >= SparkMax && speed > 0f)
                Timed("spark-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), SparkSpeedSeconds);
        }

        /// <summary>Darbe alındı: Kıvılcım sayacı (blok yalnız takımda sayılır).</summary>
        private void RingOnHurt(DamageInfo hit, bool blocked)
        {
            if (hit.Amount <= 0 && !blocked)
                return;
            if (!blocked || WearSet(EquipmentEffect.WearSetSparkBlocks) > 0f)
                AddSparkHits(1);
            if (hit.Type == DamageType.Lightning && Wear(EquipmentEffect.SparkOnLightningHurt) > 0f)
                AddSparks(1);
        }

        /// <summary>Kılıç isabeti: Kıvılcım ve Statik boşalır, Kıvrım sayılır.</summary>
        private void RingOnHit(Health target)
        {
            if (sparks > 0)
            {
                var damage = Mathf.RoundToInt(Wear(EquipmentEffect.SparkDamage) * sparks);
                sparks = 0;
                Zap(target, damage, Mathf.RoundToInt(Wear(EquipmentEffect.SparkJumps)), damage / 2, 0f);
            }
            if (staticCharged)
            {
                staticCharged = false;
                var damage = Mathf.RoundToInt(Wear(EquipmentEffect.StaticDamage));
                Zap(target, damage, Mathf.RoundToInt(Wear(EquipmentEffect.StaticJumps)), damage / 2, 0f);
            }
            var every = Mathf.RoundToInt(Wear(EquipmentEffect.ArcEveryHits));
            if (every > 0 && ++arcHits >= every)
            {
                arcHits = 0;
                var arc = Mathf.RoundToInt(Wear(EquipmentEffect.ArcDamage));
                Zap(target, 0, Mathf.RoundToInt(Wear(EquipmentEffect.ArcTargets)), arc, Wear(EquipmentEffect.ArcStunWeak));
                AddSparkHits(Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetArcSparkHits)));
                AddSparks(Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetArcSparks)));
            }
        }

        /// <summary>Hedefe damage Yıldırım hasarı, en yakın jumps düşmana jumpDamage (zayıflara stun sn sersemletme).</summary>
        private void Zap(Health target, int damage, int jumps, int jumpDamage, float stunWeak)
        {
            if (target != null && !target.IsDead && damage > 0)
                Lightning(target, damage, stunWeak);
            if (jumps <= 0 || jumpDamage <= 0 || target == null)
                return;
            jumpTargets.Clear();
            var origin = (Vector2)target.transform.position;
            var count = Physics2D.OverlapCircleNonAlloc(origin, JumpRadius, JumpHits);
            for (var i = 0; i < count; i++)
            {
                var other = JumpHits[i].GetComponentInParent<Health>();
                if (other != null && other != target && !other.IsDead && other.Faction == Faction.Enemy && !jumpTargets.Contains(other))
                    jumpTargets.Add(other);
            }
            jumpTargets.Sort((a, b) => ((Vector2)a.transform.position - origin).sqrMagnitude
                .CompareTo(((Vector2)b.transform.position - origin).sqrMagnitude));
            for (var i = 0; i < jumpTargets.Count && i < jumps; i++)
                Lightning(jumpTargets[i], jumpDamage, stunWeak);
        }

        private void Lightning(Health target, int damage, float stunWeak)
        {
            target.TakeDamage(new DamageInfo(damage, (Vector2)(target.transform.position - transform.position), 0f, gameObject,
                false, DamageKind.Lightning));
            if (stunWeak > 0f && DamageResistances.Of(target, DamageType.Lightning) < 0f)
                Stun(target, stunWeak);
        }

        private void TickRing()
        {
            var every = Wear(EquipmentEffect.StaticEveryUnits);
            Vector2 position = transform.position;
            if (!hasLastPosition || every <= 0f)
            {
                lastPosition = position;
                hasLastPosition = true;
                return;
            }
            var step = (position - lastPosition).magnitude;
            lastPosition = position;
            // Takla ve ışınlanma sayılmaz; yalnız yürüyüş.
            if (staticCharged || step > 1f || (dodge != null && dodge.IsDodging))
                return;
            walked += step;
            if (walked < every)
                return;
            walked = 0f;
            staticCharged = true;
            AddSparks(Mathf.RoundToInt(WearSet(EquipmentEffect.WearSetStaticSparks)));
            var speed = WearSet(EquipmentEffect.WearSetStaticSpeed);
            if (speed > 0f)
                Timed("static-speed", StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed), StaticSpeedSeconds);
        }
    }
}
