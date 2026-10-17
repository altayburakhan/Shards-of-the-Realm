using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Savaş animasyonlarını sprite animatörüne bağlar. Saldırı animasyonu saldırı bekleme süresi kadar sürer:
    /// art arda tıklanınca saldırılar arada bekleme karesi görünmeden akar ve sırayla 1-2-1-2 oynar (kombo);
    /// ara verilince yeniden 1. saldırıdan başlar. Kalkan tutulurken koruma animasyonu döner.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat), typeof(SpriteFrameAnimator))]
    public class PlayerAnimationDriver : MonoBehaviour
    {
        [SerializeField] private Sprite[] attackA = new Sprite[0];
        [SerializeField] private Sprite[] attackB = new Sprite[0];
        [SerializeField] private Sprite[] guard = new Sprite[0];
        [Tooltip("Koşarken saldırı: saldırı karesi x koşu karesi birleşik kareler (üst gövde saldırır, ayaklar koşar).")]
        [SerializeField] private Sprite[] runAttackA = new Sprite[0];
        [SerializeField] private Sprite[] runAttackB = new Sprite[0];
        [Tooltip("Saldırıların kılıç izi (gövdeden ayrı katman; fareye doğru döndürülür).")]
        [SerializeField] private Sprite[] slashA = new Sprite[0];
        [SerializeField] private Sprite[] slashB = new Sprite[0];
        [Tooltip("İz çizimlerinin kendi yönü (derece, 0 = sağ): döndürürken bu açı çıkarılır.")]
        [SerializeField] private float slashAngleA;
        [SerializeField] private float slashAngleB;
        [Tooltip("Saldırı animasyonunun en kısa / en uzun süresi (sn); arada saldırı bekleme süresine eşitlenir.")]
        [SerializeField] private float minAttackSeconds = 0.2f;
        [SerializeField] private float maxAttackSeconds = 0.45f;
        [Tooltip("Önceki saldırı bittikten sonra bu kadar içinde gelen saldırı komboyu sürdürür.")]
        [SerializeField] private float comboWindow = 0.25f;
        [SerializeField] private float guardFps = 10f;

        private PlayerCombat combat;
        private PlayerMovement movement;
        private SpriteFrameAnimator animator;
        private bool wasSwinging;
        private int comboIndex;
        private float lastAttackEnd = float.NegativeInfinity;

        public int ComboIndex => comboIndex;

        public void Configure(Sprite[] firstAttack, Sprite[] secondAttack, Sprite[] guardFrames,
            Sprite[] firstSlash = null, Sprite[] secondSlash = null, float firstSlashAngle = 0f, float secondSlashAngle = 0f)
        {
            slashAngleA = firstSlashAngle;
            slashAngleB = secondSlashAngle;
            attackA = firstAttack ?? new Sprite[0];
            attackB = secondAttack ?? new Sprite[0];
            guard = guardFrames ?? new Sprite[0];
            slashA = firstSlash ?? new Sprite[0];
            slashB = secondSlash ?? new Sprite[0];
        }

        /// <summary>Koşarken saldırı kareleri (bkz. SpriteFrameAnimator.PlayOnce movingFrames).</summary>
        public void SetRunningAttacks(Sprite[] firstAttack, Sprite[] secondAttack)
        {
            runAttackA = firstAttack ?? new Sprite[0];
            runAttackB = secondAttack ?? new Sprite[0];
        }

        /// <summary>
        /// İz çizimini nişan yönüne çevirir. artAngle çizimin kendi yönüdür (ör. sağ-aşağı -65°).
        /// Sola doğru vuruşlarda iz ters dönmesin diye dikeyde aynalanır; aynalanınca çizimin yönü -artAngle olur.
        /// </summary>
        public static (float angle, bool flipY) SlashRotation(Vector2 aim, float artAngle = 0f)
        {
            var aimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            var flipY = aim.x < 0f;
            return (aimAngle - (flipY ? -artAngle : artAngle), flipY);
        }

        /// <summary>Komboda n. savuruşta oynanacak klip: sırayla A, B, A, B...</summary>
        public static int AttackVariant(int swingIndex) => swingIndex % 2;

        /// <summary>Yeni saldırı komboyu sürdürür mü (önceki bitişinden sonra pencere içinde mi)?</summary>
        public static bool ContinuesCombo(float now, float lastAttackEnd, float window) => now <= lastAttackEnd + window;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            movement = GetComponent<PlayerMovement>();
            animator = GetComponent<SpriteFrameAnimator>();
        }

        private void Update() =>
            Tick(combat.IsSwinging, combat.IsBlocking, Time.time, combat.AttackCooldownSeconds, combat.Aim);

        /// <summary>Savaş durumuna göre klip başlatır/durdurur (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(bool swinging, bool blocking, float now, float attackCooldown, Vector2 aim)
        {
            var attackSeconds = Mathf.Clamp(attackCooldown, minAttackSeconds, maxAttackSeconds);
            if (animator == null)
                animator = GetComponent<SpriteFrameAnimator>();

            if (swinging && !wasSwinging)
            {
                comboIndex = ContinuesCombo(now, lastAttackEnd, comboWindow) ? comboIndex + 1 : 0;
                var first = AttackVariant(comboIndex) == 0;
                var frames = first ? attackA : attackB;
                AimAt(aim, attackSeconds, first ? slashAngleA : slashAngleB);
                animator.PlayOnce(frames, frames.Length / attackSeconds, first ? slashA : slashB, first ? runAttackA : runAttackB);
                lastAttackEnd = now + attackSeconds;
            }
            else if (blocking && !animator.IsPlayingClip)
            {
                animator.Hold(guard, guardFps);
            }
            else if (!blocking)
            {
                animator.StopHold();
            }

            wasSwinging = swinging;
        }

        /// <summary>Saldırı boyunca gövde fareye (sola/sağa) bakar, iz fareye doğru döner.</summary>
        private void AimAt(Vector2 aim, float seconds, float artAngle)
        {
            if (aim.sqrMagnitude < 0.0001f)
                return;
            if (movement != null)
                movement.FaceTemporarily(aim.x < 0f, seconds);

            var slash = animator.Overlay;
            if (slash == null)
                return;
            var (angle, flipY) = SlashRotation(aim, artAngle);
            slash.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            slash.flipY = flipY;
        }
    }
}
