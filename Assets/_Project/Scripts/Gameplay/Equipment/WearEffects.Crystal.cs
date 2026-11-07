using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kristal takımı.
    /// Kristal Zırh, Kristal Parçaları: parçalar vuruşun bir kısmını (turuncuda tamamını) emer ve kırılır; kırılan parça
    /// bir süre sonra yeniden büyür; mordan itibaren kırılan parça çevreye vurur (turuncuda yavaşlatır). Su direnci
    /// değerdedir. Takımda parça kırılınca kısa dokunulmazlık.
    /// Kristal Eldiven, Kristalleşme: her vuruş düşmana Kristal işler; Kristaller dolunca düşman Kırılır, sonraki vuruş
    /// ek hasar (turuncuda azami canın bir oranı). Takımda Kırılma parçaları büyütür.
    /// Kristal Çizme, Kristal Kayma: takla bittiği yerde kristal alan; içindekiler yavaşlar (turuncuda ilk girişte donar).
    /// Takımda alanın içindeyken parçalar hızlı büyür.
    /// </summary>
    public partial class WearEffects
    {
        public const float ShatterRadius = 1.5f;
        public const float ShatterSlowSeconds = 1f;
        public const float CrystallizeSlowSeconds = 0.5f;
        public const float BossMaxHealthScale = 1f / 3f;
        public const float FieldRadius = 1.2f;

        /// <summary>Düşmandaki Kristal sayısı ve Kırık durumu (Kristalleşme).</summary>
        public class Crystals : MonoBehaviour
        {
            public int count;
            public bool broken;
        }

        private readonly List<float> regrowAt = new List<float>();
        private float instantRegrowReadyAt = float.NegativeInfinity;
        private float fieldUntil = float.NegativeInfinity;
        private Vector2 fieldCenter;
        private readonly HashSet<Health> frozenByField = new HashSet<Health>();
        private static readonly Collider2D[] FieldHits = new Collider2D[24];

        /// <summary>Şu an sağlam parça sayısı.</summary>
        public int Shards => Mathf.Max(0, Mathf.RoundToInt(Wear(EquipmentEffect.ShardCount)) - regrowAt.Count);

        private bool InField => Now < fieldUntil && ((Vector2)transform.position - fieldCenter).sqrMagnitude <= FieldRadius * FieldRadius;

        private int ShardFilter(int amount)
        {
            if (amount <= 0 || Shards <= 0)
                return amount;
            var absorb = Mathf.Clamp01(Wear(EquipmentEffect.ShardAbsorb));
            regrowAt.Add(Now + Wear(EquipmentEffect.ShardRegrow));
            var shatter = Mathf.RoundToInt(Wear(EquipmentEffect.ShardShatterDamage));
            if (shatter > 0)
            {
                var slow = Wear(EquipmentEffect.ShardShatterSlow);
                var count = Physics2D.OverlapCircleNonAlloc(transform.position, ShatterRadius, FieldHits);
                var done = new List<Health>();
                for (var i = 0; i < count; i++)
                {
                    var other = FieldHits[i].GetComponentInParent<Health>();
                    if (other == null || other.IsDead || other.Faction != Faction.Enemy || done.Contains(other))
                        continue;
                    done.Add(other);
                    other.TakeDamage(new DamageInfo(shatter, (Vector2)(other.transform.position - transform.position), 0f, gameObject));
                    if (slow > 0f && !other.IsDead)
                        Chill.Apply(other, slow, ShatterSlowSeconds);
                }
            }
            var invulnerable = WearSet(EquipmentEffect.WearSetShardInvulnerable);
            if (invulnerable > 0f && health != null)
                health.GrantInvulnerability(invulnerable);
            return absorb >= 1f ? 0 : Mathf.Max(1, Mathf.RoundToInt(amount * (1f - absorb)));
        }

        /// <summary>Kırık parçalardan en yakın büyüyecek olanın süresini seconds kısaltır.</summary>
        private void ShortenRegrow(float seconds)
        {
            if (regrowAt.Count == 0 || seconds <= 0f)
                return;
            regrowAt.Sort();
            regrowAt[0] -= seconds;
        }

        private int Crystallize(Health target, int damage)
        {
            if (target == null || Wear(EquipmentEffect.CrystallizeHits) <= 0f || !target.TryGetComponent(out Crystals crystals) ||
                !crystals.broken)
                return damage;
            crystals.broken = false;
            var bonus = Wear(EquipmentEffect.CrystallizeDamage);
            var fraction = Wear(EquipmentEffect.CrystallizeMaxHealth);
            if (fraction > 0f)
                bonus += target.Max * fraction * (target.GetComponent<BossController>() != null ? BossMaxHealthScale : 1f);
            return damage + Mathf.RoundToInt(bonus);
        }

        private void CrystallizeOnHit(Health target)
        {
            var needed = Mathf.RoundToInt(Wear(EquipmentEffect.CrystallizeHits));
            if (needed <= 0 || target == null || target.IsDead)
                return;
            var crystals = target.TryGetComponent(out Crystals existing) ? existing : target.gameObject.AddComponent<Crystals>();
            if (crystals.broken)
                return;
            if (++crystals.count < needed)
                return;
            crystals.count = 0;
            crystals.broken = true;
            var slow = Wear(EquipmentEffect.CrystallizeSlow);
            if (slow > 0f)
                Chill.Apply(target, slow, CrystallizeSlowSeconds);
            ShortenRegrow(WearSet(EquipmentEffect.WearSetCrystallizeRegrow));
            var instant = WearSet(EquipmentEffect.WearSetCrystallizeInstant);
            if (instant > 0f && regrowAt.Count > 0 && Now >= instantRegrowReadyAt)
            {
                instantRegrowReadyAt = Now + instant;
                regrowAt.Sort();
                regrowAt.RemoveAt(0);
            }
        }

        private void OpenField()
        {
            var seconds = Wear(EquipmentEffect.CrystalFieldSeconds);
            if (seconds <= 0f)
                return;
            fieldCenter = transform.position;
            fieldUntil = Now + seconds;
            frozenByField.Clear();
        }

        private bool crystalWasDodging;

        private void TickCrystal(float deltaTime)
        {
            var dodging = dodge != null && dodge.IsDodging;
            if (crystalWasDodging && !dodging)
                OpenField();
            crystalWasDodging = dodging;

            // Parçaların büyümesi (alanın içindeyken takımda hızlı).
            if (regrowAt.Count > 0)
            {
                var speed = InField ? Mathf.Max(1f, WearSet(EquipmentEffect.WearSetFieldRegrow)) : 1f;
                if (speed > 1f)
                    for (var i = 0; i < regrowAt.Count; i++)
                        regrowAt[i] -= deltaTime * (speed - 1f);
                regrowAt.RemoveAll(t => Now >= t);
            }

            if (Now >= fieldUntil)
                return;
            var slow = Wear(EquipmentEffect.CrystalFieldSlow);
            var freeze = Wear(EquipmentEffect.CrystalFieldFreeze);
            var count = Physics2D.OverlapCircleNonAlloc(fieldCenter, FieldRadius, FieldHits);
            for (var i = 0; i < count; i++)
            {
                var other = FieldHits[i].GetComponentInParent<Health>();
                if (other == null || other.IsDead || other.Faction != Faction.Enemy)
                    continue;
                if (slow > 0f)
                    Chill.Apply(other, slow, 0.3f);
                if (freeze > 0f && frozenByField.Add(other))
                    Stun(other, freeze);
            }
        }
    }
}
