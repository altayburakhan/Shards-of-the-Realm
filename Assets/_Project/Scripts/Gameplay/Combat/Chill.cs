using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Yavaşlama (Buz Kılıcı, Meteorit Kalkan duvarı): etkiliyken düşman yavaş yürür (SpeedFactor). Yenisi birikmez:
    /// güçlü olan oran ve geç biten süre tutulur. Yavaşken sprite buz mavisi görünür (HitFlash).
    /// Donma: düşman süre boyunca sersemler (Stagger; olmayan, ör. boss, donmaz); çözülürken çözülme hasarı alabilir.
    /// Buzlanma (Buz Kalkanı): her yük %20 yavaşlatır, 3 yük dondurur (donmayan boss onun yerine 2 sn %30 daha yavaşlar);
    /// yükler son yükten FrostStackSeconds sonra silinir.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Chill : MonoBehaviour
    {
        /// <summary>En fazla bu kadar yavaşlar (düşman hiç durmaz; durdurmak donmadır).</summary>
        public const float MaxSlow = 0.9f;

        public const int FrostStacksToFreeze = 3;
        public const float FrostSlowPerStack = 0.2f;
        public const float FrostStackSeconds = 4f;
        /// <summary>Donmayan (boss) 3. yükte bu kadar daha yavaşlar, bu kadar sürer.</summary>
        public const float ResistSlowBonus = 0.3f;
        public const float ResistSlowSeconds = 2f;

        private float slow;
        private float frozenUntil = float.NegativeInfinity;
        private bool frozen;
        private int thawDamage;
        private GameObject thawSource;
        private int frostStacks;
        private float frostUntil = float.NegativeInfinity;
        private float slowUntil = float.NegativeInfinity;
        private bool tinted;
        private HitFlash flash;

        public bool IsSlowed => slow > 0f && Time.time < slowUntil;

        /// <summary>Şu anki yavaşlama oranı (0.2 = %20 yavaş).</summary>
        public float Slow => IsSlowed ? slow : 0f;

        /// <summary>Hızın çarpanı: yavaşken 1 - oran, değilse 1.</summary>
        public float SpeedFactor => 1f - Slow;

        public bool IsFrozen => Time.time < frozenUntil;

        /// <summary>Şu anki buzlanma yükü (süresi geçtiyse 0).</summary>
        public int FrostStacks => Time.time < frostUntil ? frostStacks : 0;

        /// <summary>Canlının bileşeni (yoksa eklenir).</summary>
        public static Chill On(Health target)
        {
            if (target == null)
                return null;
            return target.TryGetComponent(out Chill chill) ? chill : target.gameObject.AddComponent<Chill>();
        }

        public static bool IsFrozenNow(Component target) =>
            target != null && target.TryGetComponent(out Chill chill) && chill.IsFrozen;

        /// <summary>Canlıyı seconds boyunca fraction oranında yavaşlatır (yoksa bileşeni ekler).</summary>
        public static Chill Apply(Health target, float fraction, float seconds)
        {
            if (target == null || target.IsDead || fraction <= 0f || seconds <= 0f)
                return null;
            if (!target.TryGetComponent(out Chill chill))
                chill = target.gameObject.AddComponent<Chill>();
            chill.Apply(fraction, seconds * StatusDuration.Scale(target, StatusKind.Slow));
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

        /// <summary>
        /// Dondurur: seconds boyunca sersemler; çözülünce thaw kadar hasar alır (en güçlüsü tutulur). Sersemlemeyen
        /// (Stagger'ı olmayan, ör. boss) donmaz: false.
        /// </summary>
        public bool Freeze(float seconds, int thaw = 0, GameObject source = null)
        {
            if (seconds <= 0f || !TryGetComponent(out Stagger stagger) || (TryGetComponent(out Health health) && health.IsDead))
                return false;
            stagger.Apply(Vector2.zero, 0f, seconds);
            frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
            frozen = true;
            if (thaw > thawDamage)
            {
                thawDamage = thaw;
                thawSource = source;
            }
            return true;
        }

        /// <summary>
        /// Bir buzlanma yükü ekler: yük başına yavaşlar, FrostStacksToFreeze'de yükler sıfırlanır ve donar (donmuyorsa
        /// ResistSlowSeconds boyunca ResistSlowBonus daha yavaşlar). Dondu ya da direndiyse true.
        /// </summary>
        public bool AddFrost(float freezeSeconds, int thaw = 0, GameObject source = null)
        {
            if (Time.time >= frostUntil)
                frostStacks = 0;
            frostStacks++;
            frostUntil = Time.time + FrostStackSeconds;
            if (frostStacks < FrostStacksToFreeze)
            {
                Apply(FrostSlowPerStack * frostStacks, FrostStackSeconds);
                return false;
            }
            frostStacks = 0;
            frostUntil = float.NegativeInfinity;
            if (!Freeze(freezeSeconds, thaw, source))
                Apply(FrostSlowPerStack * (FrostStacksToFreeze - 1) + ResistSlowBonus, ResistSlowSeconds);
            return true;
        }

        /// <summary>Zamanı ilerletir: donma bitince çözülme hasarı (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick()
        {
            if (tinted && !IsSlowed)
                Tint(false);
            if (!frozen || IsFrozen)
                return;
            frozen = false;
            var damage = thawDamage;
            thawDamage = 0;
            if (damage > 0 && TryGetComponent(out Health health) && !health.IsDead)
                health.TakeDamageOverTime(damage, thawSource);
        }

        /// <summary>Donmayı hemen bitirir (testler; çözülme hasarı sonraki Tick'te).</summary>
        public void EndFreezeNow() => frozenUntil = float.NegativeInfinity;

        private void Update() => Tick();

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
