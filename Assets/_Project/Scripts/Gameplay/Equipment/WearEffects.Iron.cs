using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Demir takımı (Göğüslük + Demir Eldiven + Demir Çizme).
    /// Göğüslük, Ön Levha: önden (baktığın yönden) gelen vuruşlar az hasar verir; mavi itibaren önden gelen oklar sekebilir
    /// (hasar yok), mordan itibaren seken ok atana çarpar; turuncuda önden bloklar fazla Gerilim. Takımda arka da korunur.
    /// Demir Eldiven, Demir Pençe: Kalkan Darbesi ek hasar ve sersemletme (sersemletme saldırı hazırlığını keser);
    /// turuncuda vurulan başına can. Takımda seken oklar Gerilim verir, sekme olasılığı artar.
    /// Demir Çizme, Demir Topuk: Kalkan Darbesi'nde ileri atılırsın; savrulma az; mordan itibaren yoldakileri itersin,
    /// turuncuda atılırken hasar almazsın. Takımda darbe sonrası Ön Levha arkayı da korur.
    /// </summary>
    public partial class WearEffects
    {
        /// <summary>Ön Levha'nın "önden" saydığı açı (derece).</summary>
        public const float FrontArc = 120f;
        public const float LungeSeconds = 0.15f;
        public const float LungePushRadius = 0.8f;

        private float guardBackUntil = float.NegativeInfinity;
        private float lungeUntil = float.NegativeInfinity;
        private readonly List<Health> lunged = new List<Health>();
        private static readonly Collider2D[] LungeHits = new Collider2D[16];

        private Vector2 Facing => combat != null ? combat.Aim : Vector2.down;

        private bool IsFrontal(DamageInfo hit) => MeleeMath.IsFrontal(Facing, hit.Direction, FrontArc);

        private int PlateFilter(DamageInfo hit, int amount)
        {
            var front = Wear(EquipmentEffect.FrontPlate);
            var back = WearSet(EquipmentEffect.WearSetBackPlate);
            if (amount <= 0 || (front <= 0f && back <= 0f))
                return amount;
            var frontal = IsFrontal(hit);
            if (front > 0f && frontal && hit.Source != null && !IsMelee(hit))
            {
                var chance = Wear(EquipmentEffect.ArrowDeflect) + WearSet(EquipmentEffect.WearSetDeflectChance);
                if (chance > 0f && Roll() < chance)
                {
                    Deflect(hit);
                    return 0;
                }
            }
            if (front > 0f && (frontal || Now < guardBackUntil))
                return EquipmentEffects.ReduceFraction(amount, front);
            return back > 0f && !frontal ? EquipmentEffects.ReduceFraction(amount, back) : amount;
        }

        /// <summary>Ok levhadan sekti: istenirse atana döner, takımda Gerilim verir.</summary>
        private void Deflect(DamageInfo hit)
        {
            var grit = Grit;
            var gain = WearSet(EquipmentEffect.WearSetDeflectGrit);
            if (grit != null && gain > 0f)
                grit.Add(gain);
            if (Wear(EquipmentEffect.ArrowReturn) <= 0f || hit.Source == null)
                return;
            var shooter = hit.Source.GetComponentInParent<Health>();
            if (shooter != null && !shooter.IsDead && shooter.Faction != Faction.Player)
                shooter.TakeDamage(new DamageInfo(hit.Amount, -hit.Direction, 0f, gameObject).WithType(hit.Type));
        }

        private void FrontBlockGritBonus(int prevented, bool perfect)
        {
            var bonus = Wear(EquipmentEffect.FrontBlockGrit);
            var grit = Grit;
            if (bonus > 0f && grit != null && prevented > 0)
                grit.Add(grit.GainFor(prevented, perfect) * bonus);
        }

        private void OnBashed(Vector2 direction)
        {
            var guard = WearSet(EquipmentEffect.WearSetBashGuardBack);
            if (guard > 0f)
                guardBackUntil = Now + guard;
            var lunge = Wear(EquipmentEffect.BashLunge);
            if (lunge <= 0f || !TryGetComponent(out PlayerMovement movement))
                return;
            movement.Dash(direction.normalized * (lunge / LungeSeconds), LungeSeconds);
            lungeUntil = Now + LungeSeconds;
            lunged.Clear();
            if (Wear(EquipmentEffect.BashLungeInvulnerable) > 0f && health != null)
                health.GrantInvulnerability(LungeSeconds);
        }

        private void OnBashHit(Health target, int dealt)
        {
            if (target == null)
                return;
            var extra = Mathf.RoundToInt(Wear(EquipmentEffect.IronBashDamage));
            if (extra > 0 && !target.IsDead)
                target.TakeDamage(new DamageInfo(extra, (Vector2)(target.transform.position - transform.position), 0f, gameObject));
            Stun(target, Wear(EquipmentEffect.IronBashStun));
            var heal = Mathf.RoundToInt(Wear(EquipmentEffect.IronBashHeal));
            if (heal > 0 && health != null && !health.IsDead)
                health.Heal(heal);
        }

        private void TickIron()
        {
            if (Now >= lungeUntil || Wear(EquipmentEffect.BashLungePush) <= 0f)
                return;
            Vector2 origin = transform.position;
            var count = Physics2D.OverlapCircleNonAlloc(origin, LungePushRadius, LungeHits);
            for (var i = 0; i < count; i++)
            {
                var target = LungeHits[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Faction != Faction.Enemy || lunged.Contains(target) ||
                    !target.TryGetComponent(out Stagger stagger))
                    continue;
                lunged.Add(target);
                var away = (Vector2)target.transform.position - origin;
                stagger.Apply((away.sqrMagnitude > 0.0001f ? away.normalized : Facing) * 6f, 0.2f);
            }
        }
    }
}
