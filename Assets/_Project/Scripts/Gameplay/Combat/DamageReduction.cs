using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Kalıcı hasar azaltma (Kamp, Hasar Azaltma): gelen her vuruşun hasarı Fraction kadar azalır (en az 1; hasarsız vuruş
    /// hasarsız kalır). Süreli hasara (zehir, yanma) dokunmaz.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DamageReduction : MonoBehaviour, IIncomingDamageFilter
    {
        [SerializeField, Range(0f, 0.9f)] private float fraction;

        public float Fraction
        {
            get => fraction;
            set => fraction = Mathf.Clamp(value, 0f, 0.9f);
        }

        public static int Reduce(int amount, float fraction) =>
            amount <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(amount * (1f - Mathf.Clamp(fraction, 0f, 0.9f))));

        public DamageInfo Filter(DamageInfo hit) => fraction > 0f ? hit.With(Reduce(hit.Amount, fraction), hit.Knockback) : hit;
    }
}
