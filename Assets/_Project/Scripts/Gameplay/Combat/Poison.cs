using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Zehir: her tickSeconds'ta damagePerTick hasar verir. Yeni zehir birikmez, süreyi yeniler (hasarı güçlü olanı
    /// tutar). Zehirliyken sprite yeşilimsi görünür (HitFlash).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Poison : MonoBehaviour
    {
        private Health health;
        private HitFlash flash;
        private GameObject source;
        private float remaining;
        private float tickTimer;
        private float tickSeconds;

        public int DamagePerTick { get; private set; }
        public bool IsPoisoned => remaining > 0f && DamagePerTick > 0;

        /// <summary>Zehirler: süreyi seconds'a yeniler.</summary>
        public void Apply(float seconds, int damagePerTick, float interval, GameObject from)
        {
            if (seconds <= 0f || damagePerTick <= 0 || interval <= 0f)
                return;
            if (!IsPoisoned)
            {
                tickTimer = 0f;
                DamagePerTick = 0;
            }
            DamagePerTick = Mathf.Max(DamagePerTick, damagePerTick);
            tickSeconds = interval;
            remaining = seconds;
            source = from;
            SetTint(true);
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            if (!IsPoisoned)
                return;
            if (health == null)
                health = GetComponent<Health>();

            var step = Mathf.Min(deltaTime, remaining);
            tickTimer += step;
            remaining -= step;
            // Kayan nokta artığı son vuruşu kaçırmasın.
            while (tickTimer >= tickSeconds - 0.0001f && !health.IsDead)
            {
                tickTimer -= tickSeconds;
                health.TakeDamageOverTime(DamagePerTick, source);
            }
            if (remaining <= 0f || health.IsDead)
            {
                remaining = 0f;
                DamagePerTick = 0;
                SetTint(false);
            }
        }

        private void SetTint(bool on)
        {
            if (flash == null)
                flash = GetComponent<HitFlash>();
            if (flash != null)
                flash.SetPoisoned(on);
        }

        private void Awake() => health = GetComponent<Health>();

        private void Update() => Tick(Time.deltaTime);
    }
}
