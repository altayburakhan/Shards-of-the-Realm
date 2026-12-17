using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss'un yönlü karelerini sürer: animatöre baktığı yönü bildirir; uyarı başlayınca saldırının klibini nişan yönünde
    /// oynatır (uyarı boyunca silah kalkık bekler, vuruş karesi saldırı indiğinde görünür).
    /// Yere vuruşun kendi klibi yoksa savurma klibi oynar. Hücumun kendi klibi varsa uyarıda ilk karesinde (hücum duruşu)
    /// bekler, hücum boyunca döngüde koşar; yoksa hücumda koşu kareleri hızla oynar (SpriteFrameAnimator koşuyu gerçek
    /// hıza göre hızlandırır). Sersemleme klibi varsa sersemlediği sürece döngüde oynar (yoksa boss yana yatar).
    /// Yer sarsıntısında her dalga için yeniden yere vurur: ayak indikten kısa süre sonra tekrar kalkar, sıradaki
    /// dalga anında iner.
    /// </summary>
    [RequireComponent(typeof(BossController), typeof(SpriteFrameAnimator))]
    public class BossAnimationDriver : MonoBehaviour
    {
        /// <summary>Bir saldırının kendi klibi (ör. Hayalet Yansımalar'da büyü, Ruh Zinciri'nde fırlatma): uyarıda holdFrame'de bekler, strikeFrame'de iner.</summary>
        [Serializable]
        public class AttackClip
        {
            public BossAttack attack;
            [Tooltip("Facing8 sırasıyla yön başına eşit sayıda.")]
            public Sprite[] frames = new Sprite[0];
            public int holdFrame;
            public int strikeFrame = EnemyAnimationDriver.StrikeFrame;
            [NonSerialized] public Sprite[][] ByDirection;
        }

        public const float ChargeFps = 16f;
        public const float StunFps = 8f;
        public const float SpinFps = 16f;
        /// <summary>Sarsıntıda ayak yere indikten sonra yeniden kalkmadan önce yerde kaldığı süre.</summary>
        public const float StompImpactSeconds = 0.1f;

        [Tooltip("Savurma kareleri; Facing8 sırasıyla yön başına eşit sayıda.")]
        [SerializeField] private Sprite[] attack = new Sprite[0];
        [Tooltip("Uyarı boyunca beklenen kare (silah havada).")]
        [SerializeField] private int holdFrame;
        [Tooltip("Saldırının indiği kare; uyarı bitince görünür.")]
        [SerializeField] private int strikeFrame = EnemyAnimationDriver.StrikeFrame;
        [Tooltip("Savurmanın hızı (kare/sn).")]
        [SerializeField] private float attackFps = EnemyAnimationDriver.AttackFps;
        [Tooltip("Savurmanın kare süreleri (sn; boşsa hepsi 1/attackFps): kalkış, iniş anı, toparlanış ayrı hızda.")]
        [SerializeField] private float[] attackFrameSeconds = new float[0];

        [Tooltip("Yere vuruş kareleri (boşsa savurma kareleri).")]
        [SerializeField] private Sprite[] slam = new Sprite[0];
        [SerializeField] private int slamHoldFrame;
        [SerializeField] private int slamStrikeFrame = EnemyAnimationDriver.StrikeFrame;

        [Tooltip("Hücum koşusu (döngü; boşsa koşu kareleri).")]
        [SerializeField] private Sprite[] charge = new Sprite[0];

        [Tooltip("Sersemleme döngüsü (boşsa boss yana yatar).")]
        [SerializeField] private Sprite[] stun = new Sprite[0];

        [Tooltip("Dönme döngüsü (yönsüz: tek klip her yönde; boşsa dönerken koşu kareleri).")]
        [SerializeField] private Sprite[] spin = new Sprite[0];

        [Tooltip("Öteki saldırıların kendi klipleri (yoksa savurma kareleri).")]
        [SerializeField] private List<AttackClip> clips = new List<AttackClip>();

        private BossController boss;
        private SpriteFrameAnimator animator;
        private Sprite[][] attackByDirection;
        private Sprite[][] slamByDirection;
        private Sprite[][] chargeByDirection;
        private Sprite[][] stunByDirection;
        private bool charging;
        private bool stunned;
        private bool spinning;
        private float restompAt = -1f;
        private float nextStompStrikeAt;

        public void Configure(Sprite[] attackFrames) => Configure(attackFrames, 0, EnemyAnimationDriver.StrikeFrame);

        /// <summary>holdFrame: uyarıda beklenen kare; strikeFrame: saldırının indiği kare (ör. 8 karelik savurma: 3 ve 4).</summary>
        public void Configure(Sprite[] attackFrames, int hold, int strike) =>
            Configure(attackFrames, hold, strike, EnemyAnimationDriver.AttackFps);

        /// <summary>fps: savurmanın hızı (kare/sn; ör. ağır balta vuruşu çabuk insin diye daha hızlı).</summary>
        public void Configure(Sprite[] attackFrames, int hold, int strike, float fps)
        {
            attackFps = Mathf.Max(1f, fps);
            attack = attackFrames ?? new Sprite[0];
            attackByDirection = null;
            holdFrame = Mathf.Max(0, hold);
            strikeFrame = Mathf.Max(holdFrame, strike);
        }

        /// <summary>Savurmanın kare süreleri (sn): her kare kendi süresinde görünür.</summary>
        public void ConfigureAttackTiming(float[] frameSeconds) => attackFrameSeconds = frameSeconds ?? new float[0];

        /// <summary>Yere vuruşun kendi klibi (bekleme ve iniş kareleriyle).</summary>
        public void ConfigureSlam(Sprite[] frames, int hold, int strike)
        {
            slam = frames ?? new Sprite[0];
            slamByDirection = null;
            slamHoldFrame = Mathf.Max(0, hold);
            slamStrikeFrame = Mathf.Max(slamHoldFrame, strike);
        }

        /// <summary>Hücum koşusunun kendi klibi.</summary>
        public void ConfigureCharge(Sprite[] frames)
        {
            charge = frames ?? new Sprite[0];
            chargeByDirection = null;
        }

        /// <summary>Sersemlemenin kendi klibi.</summary>
        public void ConfigureStun(Sprite[] frames)
        {
            stun = frames ?? new Sprite[0];
            stunByDirection = null;
        }

        /// <summary>Dönmenin kendi klibi (yönsüz; boss dönerken yön anlamsız).</summary>
        public void ConfigureSpin(Sprite[] frames) => spin = frames ?? new Sprite[0];

        /// <summary>Prefab kurulurken: bir saldırının kendi klibi (kare yoksa eklenmez).</summary>
        public void ConfigureClip(BossAttack attackKind, Sprite[] frames, int hold, int strike)
        {
            clips.RemoveAll(c => c.attack == attackKind);
            if (frames != null && frames.Length > 0)
                clips.Add(new AttackClip { attack = attackKind, frames = frames, holdFrame = hold, strikeFrame = strike });
        }

        public bool HasClip(BossAttack attackKind) => clips.Exists(c => c.attack == attackKind && c.frames.Length > 0);

        public int HoldFrame => holdFrame;
        public int StrikeFrame => strikeFrame;
        public float AttackFps => attackFps;
        public float[] AttackFrameSeconds => attackFrameSeconds;
        public int SlamHoldFrame => slamHoldFrame;
        public int SlamStrikeFrame => slamStrikeFrame;
        public bool HasSlam => slam.Length > 0;
        public bool HasCharge => charge.Length > 0;
        public bool HasStun => stun.Length > 0;
        public bool HasSpin => spin.Length > 0;

        private void Awake()
        {
            boss = GetComponent<BossController>();
            animator = GetComponent<SpriteFrameAnimator>();
            if (HasStun)
                boss.TiltWhenStunned = false;
        }

        private void OnEnable()
        {
            var controller = GetComponent<BossController>();
            controller.TelegraphStarted += OnTelegraphStarted;
            controller.AttackPerformed += OnAttackPerformed;
            controller.Pulsed += OnPulsed;
        }

        private void OnDisable()
        {
            var controller = GetComponent<BossController>();
            controller.TelegraphStarted -= OnTelegraphStarted;
            controller.AttackPerformed -= OnAttackPerformed;
            controller.Pulsed -= OnPulsed;
        }

        private void Update()
        {
            // Hücum bitti (duvara çarptı ya da süresi doldu): hücum duruşu bırakılır.
            if (charging && boss.State != BossState.Telegraph && boss.State != BossState.Charging)
            {
                charging = false;
                animator.StopHold();
            }
            if (HasStun && !stunned && boss.State == BossState.Stunned)
            {
                // Sersemledi (ör. hücum bitti): sersemleme döngüsü oynar.
                charging = false;
                stunned = true;
                animator.Hold(Frames(stun, ref stunByDirection, Facing8.FromVector(boss.Aim)), StunFps);
            }
            else if (stunned && boss.State != BossState.Stunned)
            {
                stunned = false;
                animator.StopHold();
            }
            if (spinning && boss.State != BossState.Telegraph && boss.State != BossState.Spinning)
            {
                spinning = false;
                animator.StopHold();
            }
            UpdateRestomp(Time.time);
            if (!animator.IsPlayingClip)
                animator.Direction = Facing8.FromVector(boss.Facing);
        }

        /// <summary>Sarsıntının bir dalgası indi: sonuncusu değilse ayak yeniden kalkacak, sıradaki dalgada inecek.</summary>
        public void OnPulsed(BossAttack attackKind, int index)
        {
            if (attackKind != BossAttack.Stomp || slam.Length == 0 || index >= boss.Tuning.stompWaves - 1)
                return;
            restompAt = Time.time + StompImpactSeconds;
            nextStompStrikeAt = Time.time + boss.Tuning.stompWaveSeconds;
        }

        /// <summary>Sıradaki dalga için yere vuruş klibini, iniş karesi tam dalga anında görünecek şekilde başlatır.</summary>
        public void UpdateRestomp(float now)
        {
            if (restompAt < 0f || now < restompAt)
                return;
            restompAt = -1f;
            if (boss.State != BossState.Stomping)
                return;
            var facing = Facing8.FromVector(boss.Aim);
            animator.Direction = facing;
            animator.PlayOnce(Frames(slam, ref slamByDirection, facing), EnemyAnimationDriver.AttackFps,
                EnemyAnimationDriver.HoldSeconds(nextStompStrikeAt - now, slamStrikeFrame), slamHoldFrame);
        }

        /// <summary>Uyarı başladı: saldırının klibini nişan yönünde başlatır.</summary>
        public void OnTelegraphStarted(BossAttack attackKind) =>
            PlayClip(attackKind, boss.Pattern != null ? boss.Pattern.CurrentTelegraphSeconds : 0f);

        /// <summary>Saldırının klibini nişan yönünde, vuruş karesi seconds sonra görünecek şekilde başlatır.</summary>
        public void PlayClip(BossAttack attackKind, float seconds)
        {
            var facing = Facing8.FromVector(boss.Aim);

            if (attackKind == BossAttack.Charge)
            {
                if (charge.Length == 0)
                    return;
                // Uyarı boyunca hücum duruşunda (ilk kare) bekler.
                animator.Direction = facing;
                charging = true;
                animator.Hold(new[] { Frames(charge, ref chargeByDirection, facing)[0] }, ChargeFps);
                return;
            }

            // Dönme: uyarı boyunca ilk karesinde (balta açılmış) bekler, dönerken döngüde oynar.
            if (attackKind == BossAttack.Spin)
            {
                if (spin.Length == 0)
                    return;
                spinning = true;
                animator.Hold(new[] { spin[0] }, SpinFps);
                return;
            }

            var clip = clips.Find(c => c.attack == attackKind && c.frames.Length > 0);
            if (clip != null)
            {
                animator.Direction = facing;
                animator.PlayOnce(Frames(clip.frames, ref clip.ByDirection, facing), EnemyAnimationDriver.AttackFps,
                    EnemyAnimationDriver.HoldSeconds(seconds, clip.strikeFrame), clip.holdFrame);
                return;
            }

            // Ayağıyla yere vuruş: yere vuruş klibi, yoksa savurma.
            if ((attackKind == BossAttack.Slam || attackKind == BossAttack.Stomp) && slam.Length > 0)
            {
                animator.Direction = facing;
                animator.PlayOnce(Frames(slam, ref slamByDirection, facing), EnemyAnimationDriver.AttackFps,
                    EnemyAnimationDriver.HoldSeconds(seconds, slamStrikeFrame), slamHoldFrame);
                return;
            }

            if (attack.Length == 0)
                return;
            animator.Direction = facing;
            // Vuruş karesi tam uyarı bitince görünsün: bekleme, kalkış ve inişe kadar geçen sürenin kalanı.
            var untilStrike = SpriteFrameAnimator.SecondsUntilFrame(strikeFrame, attackFps, attackFrameSeconds);
            animator.PlayOnce(Frames(attack, ref attackByDirection, facing), attackFps, attackFrameSeconds,
                Mathf.Max(0f, seconds - untilStrike), holdFrame);
        }

        /// <summary>Hücum başladı: hücum koşusu döngüde oynar.</summary>
        public void OnAttackPerformed(BossAttack attackKind)
        {
            if (attackKind == BossAttack.Spin && spin.Length > 0)
            {
                spinning = true;
                animator.Hold(spin, SpinFps);
                return;
            }
            if (attackKind != BossAttack.Charge || charge.Length == 0)
                return;
            charging = true;
            animator.Hold(Frames(charge, ref chargeByDirection, Facing8.FromVector(boss.Aim)), ChargeFps);
        }

        /// <summary>
        /// Bu yöne bakan atılma duruşu (hayalet yansımaların görseli): hücum karelerinin ortası, yoksa savurmanın vuruş
        /// karesi; kare yoksa null.
        /// </summary>
        public Sprite PoseFacing(Vector2 direction)
        {
            var facing = Facing8.FromVector(direction);
            if (charge.Length > 0)
            {
                var frames = Frames(charge, ref chargeByDirection, facing);
                return frames.Length > 0 ? frames[frames.Length / 2] : null;
            }
            if (attack.Length > 0)
            {
                var frames = Frames(attack, ref attackByDirection, facing);
                return frames.Length > 0 ? frames[Mathf.Clamp(strikeFrame, 0, frames.Length - 1)] : null;
            }
            return null;
        }

        private static Sprite[] Frames(Sprite[] all, ref Sprite[][] byDirection, int facing)
        {
            if (all.Length < Facing8.Count)
                return all;
            byDirection ??= Facing8.SliceAll(all);
            return byDirection[facing];
        }
    }
}
