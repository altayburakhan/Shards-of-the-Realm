using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Fiziksel Direnç (tablet ödülü, sandık özelliği): gelen her vuruşun hasarı Fraction kadar azalır (en az 1); süreli
    /// hasara (zehir, yanma) dokunmaz. Kamp'ın Hasar Azaltma'sıyla (DamageReduction) çarpılarak birleşir.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class PhysicalResistance : MonoBehaviour, IArmorFilter
    {
        [SerializeField, Range(0f, 0.9f)] private float fraction;

        public float Fraction
        {
            get => fraction;
            set => fraction = Mathf.Clamp(value, 0f, 0.9f);
        }

        public DamageInfo Filter(DamageInfo hit) =>
            fraction > 0f ? hit.With(DamageReduction.Reduce(hit.Amount, fraction), hit.Knockback) : hit;
    }
}
