using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Saldırı yavaşlığı (Diken takımı): süre boyunca düşmanın saldırı hazırlığı ve toparlanması 1 / (1 - oran) kat uzar
    /// (%50'de iki kat). Yenisi birikmez: sürerken güçlü oran ve geç biten süre tutulur.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class AttackSlow : MonoBehaviour
    {
        public const float MaxFraction = 0.9f;

        private float fraction;
        private float until = float.NegativeInfinity;

        public bool IsSlowed => Time.time < until && fraction > 0f;
        public float Fraction => IsSlowed ? fraction : 0f;

        /// <summary>Canlının saldırısını seconds boyunca fraction oranında yavaşlatır (bileşeni yoksa ekler); ölüyse null.</summary>
        public static AttackSlow Apply(Health target, float fraction, float seconds)
        {
            if (target == null || target.IsDead || fraction <= 0f || seconds <= 0f)
                return null;
            var slow = target.TryGetComponent(out AttackSlow existing) ? existing : target.gameObject.AddComponent<AttackSlow>();
            slow.fraction = slow.IsSlowed ? Mathf.Max(slow.fraction, fraction) : fraction;
            slow.until = Mathf.Max(slow.until, Time.time + seconds);
            return slow;
        }

        public static bool IsSlowedNow(Component target) =>
            target != null && target.TryGetComponent(out AttackSlow slow) && slow.IsSlowed;

        /// <summary>Saldırı sürelerinin çarpanı (yavaş değilse 1).</summary>
        public static float TimeMultiplierOf(Component target) =>
            target != null && target.TryGetComponent(out AttackSlow slow) && slow.IsSlowed
                ? 1f / (1f - Mathf.Min(slow.fraction, MaxFraction))
                : 1f;
    }
}
