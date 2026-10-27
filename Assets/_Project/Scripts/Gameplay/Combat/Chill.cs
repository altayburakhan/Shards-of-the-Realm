using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Yavaşlama (Buz Kılıcı, Meteorit Kalkan duvarı): etkiliyken düşman yavaş yürür (SpeedFactor). Yenisi birikmez:
    /// güçlü olan oran ve geç biten süre tutulur. Yavaşken sprite buz mavisi görünür (HitFlash).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Chill : MonoBehaviour
    {
        /// <summary>En fazla bu kadar yavaşlar (düşman hiç durmaz; durdurmak donmadır).</summary>
        public const float MaxSlow = 0.9f;

        private float slow;
        private float slowUntil = float.NegativeInfinity;
        private bool tinted;
        private HitFlash flash;

        public bool IsSlowed => slow > 0f && Time.time < slowUntil;

        /// <summary>Şu anki yavaşlama oranı (0.2 = %20 yavaş).</summary>
        public float Slow => IsSlowed ? slow : 0f;

        /// <summary>Hızın çarpanı: yavaşken 1 - oran, değilse 1.</summary>
        public float SpeedFactor => 1f - Slow;

        /// <summary>Canlıyı seconds boyunca fraction oranında yavaşlatır (yoksa bileşeni ekler).</summary>
        public static Chill Apply(Health target, float fraction, float seconds)
        {
            if (target == null || target.IsDead || fraction <= 0f || seconds <= 0f)
                return null;
            if (!target.TryGetComponent(out Chill chill))
                chill = target.gameObject.AddComponent<Chill>();
            chill.Apply(fraction, seconds);
            return chill;
        }

        /// <summary>Canlı şu an yavaş mı (bileşeni yoksa hayır)?</summary>
        public static bool IsSlowedNow(Component target) =>
            target != null && target.TryGetComponent(out Chill chill) && chill.IsSlowed;

        /// <summary>Hız çarpanı (bileşeni yoksa 1).</summary>
        public static float SpeedFactorOf(Component target) =>
            target != null && target.TryGetComponent(out Chill chill) ? chill.SpeedFactor : 1f;

        public void Apply(float fraction, float seconds)
        {
            if (fraction <= 0f || seconds <= 0f)
                return;
            if (!IsSlowed)
                slow = 0f;
            slow = Mathf.Max(slow, Mathf.Clamp(fraction, 0f, MaxSlow));
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
            Tint(true);
        }

        private void Update()
        {
            if (tinted && !IsSlowed)
                Tint(false);
        }

        private void OnDisable() => Tint(false);

        private void Tint(bool on)
        {
            tinted = on;
            if (flash == null)
                flash = GetComponent<HitFlash>();
            if (flash != null)
                flash.SetChilled(on);
        }
    }
}
