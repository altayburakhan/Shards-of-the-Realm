using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Paslı takımı: Paslı Kılıç'ın her vuruşu çürüme bulaştırır (süre ve hasar tierle artar); maviden itibaren çürümüş düşman
    /// ölünce çürüme yakındaki bir (turuncuda her) düşmana geçer. Paslı Kalkan çürümüş düşmanlardan gelen hasarı azaltır;
    /// maviden itibaren çürümüş düşmanı öldürünce kısa süre bütün hasar azalır. Takımda çürümüşlerden gelen hasar daha da azalır.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Çürümenin ölen düşmandan atlayabildiği mesafe (birim).</summary>
        public const float RotSpreadRange = 3f;

        private float rotKillReductionUntil = float.NegativeInfinity;
        private float rotKillReduction;

        /// <summary>Çürümüş düşman öldürmenin hasar azaltması sürüyor mu?</summary>
        public bool HasRotKillReduction => Time.time < rotKillReductionUntil;

        private void RustOnHit(Health target) =>
            Rot.Infect(target, Equipment.Effect(EquipmentEffect.RotSeconds),
                Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.RotDamage)), gameObject);

        /// <summary>Bir düşman öldü: çürümüşse çürüme yakındakilere geçer. Bulaştığı düşman sayısını döner.</summary>
        public int SpreadRot(Health dead)
        {
            var count = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.RotSpreadTargets));
            if (count <= 0 || !Rot.IsRottingNow(dead))
                return 0;
            var at = (Vector2)dead.transform.position;
            MeleeHitScanner.FindTargets(at, Vector2.right, RotSpreadRange, 360f, Faction.Enemy, targets);
            targets.Remove(dead);
            targets.Sort((a, b) => Vector2.Distance(a.transform.position, at).CompareTo(Vector2.Distance(b.transform.position, at)));
            var infected = 0;
            foreach (var other in targets.ToArray())
            {
                if (infected >= count)
                    break;
                if (Rot.Infect(other, Equipment.Effect(EquipmentEffect.RotSeconds),
                        Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.RotDamage)), gameObject) != null)
                    infected++;
            }
            return infected;
        }

        /// <summary>Kılıç bir düşmanı öldürdü: çürümüşse Paslı Kalkan kısa süre hasar azaltması verir.</summary>
        public void RustOnKill(Health target)
        {
            var reduction = Equipment.Effect(EquipmentEffect.RotKillReduction);
            if (reduction <= 0f || !Rot.IsRottingNow(target))
                return;
            rotKillReduction = reduction;
            rotKillReductionUntil = Time.time + Equipment.Effect(EquipmentEffect.RotKillReductionSeconds);
        }

        private int RustFilter(DamageInfo hit, int amount)
        {
            if (HasRotKillReduction)
                amount = ReduceFraction(amount, rotKillReduction);
            if (hit.Source == null || !Rot.IsRottingNow(hit.Source.GetComponentInParent<Health>()))
                return amount;
            amount = ReduceFraction(amount, Equipment.Effect(EquipmentEffect.RotDamageReduction));
            return ReduceFraction(amount, Equipment.SetEffect(EquipmentEffect.SetRotDamageReduction));
        }
    }
}
