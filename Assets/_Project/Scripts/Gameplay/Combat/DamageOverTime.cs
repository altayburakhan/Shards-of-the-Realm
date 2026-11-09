using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Süreli hasar (zehir, yanma): her tickSeconds'ta damagePerTick hasar verir. Yenisi birikmez, süreyi yeniler (hasarı
    /// güçlü olanı tutar). Etkiliyken sprite kendi renginde görünür (HitFlash). Hasar türü (Kind) hasar yazısına gider.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public abstract class DamageOverTime : MonoBehaviour
    {
        private Health health;
        private HitFlash flash;
        private GameObject source;
        private float remaining;
        private float tickTimer;
        private float tickSeconds;

        public int DamagePerTick { get; private set; }

        /// <summary>Etkiyi veren (oyuncu, eşya...).</summary>
        public GameObject Source => source;

        /// <summary>Tık hasarını doğrudan yükseltir (birikme: Kızıl Kor). Etkin değilse bir şey yapmaz.</summary>
        protected void RaiseDamagePerTick(int damagePerTick)
        {
            if (IsActive)
                DamagePerTick = Mathf.Max(DamagePerTick, damagePerTick);
        }
        public bool IsActive => remaining > 0f && DamagePerTick > 0;
        public float Remaining => IsActive ? remaining : 0f;

        protected abstract DamageKind Kind { get; }

        /// <summary>Sprite'ın rengini açar/kapatır.</summary>
        protected abstract void SetTint(HitFlash hitFlash, bool on);

        /// <summary>Etkiler: süreyi seconds'a yeniler.</summary>
        public void Apply(float seconds, int damagePerTick, float interval, GameObject from)
        {
            seconds *= StatusDuration.Scale(this, StatusKind.OverTime);
            if (seconds <= 0f || damagePerTick <= 0 || interval <= 0f)
                return;
            if (!IsActive)
            {
                tickTimer = 0f;
                DamagePerTick = 0;
            }
            DamagePerTick = Mathf.Max(DamagePerTick, damagePerTick);
            tickSeconds = interval;
            remaining = seconds;
            source = from;
            Tint(true);
        }

        /// <summary>Sürüyorsa süreye seconds ekler (hasarı güçlü olanı tutar); sürmüyorsa Apply gibi başlatır.</summary>
        public void Extend(float seconds, int damagePerTick, float interval, GameObject from)
        {
            if (!IsActive)
            {
                Apply(seconds, damagePerTick, interval, from);
                return;
            }
            seconds *= StatusDuration.Scale(this, StatusKind.OverTime);
            if (seconds <= 0f)
                return;
            remaining += seconds;
            DamagePerTick = Mathf.Max(DamagePerTick, damagePerTick);
            source = from;
        }

        /// <summary>Bir tıkın hasarı (türler ekleme yapabilir, ör. yanmada azami canın bir oranı).</summary>
        protected virtual int TickDamage(Health target) => DamagePerTick;

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive)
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
                health.TakeDamageOverTime(TickDamage(health), source, Kind);
            }
            if (remaining <= 0f || health.IsDead)
            {
                remaining = 0f;
                DamagePerTick = 0;
                Tint(false);
            }
        }

        private void Tint(bool on)
        {
            if (flash == null)
                flash = GetComponent<HitFlash>();
            if (flash != null)
                SetTint(flash, on);
        }

        private void Awake() => health = GetComponent<Health>();

        private void Update() => Tick(Time.deltaTime);
    }
}
