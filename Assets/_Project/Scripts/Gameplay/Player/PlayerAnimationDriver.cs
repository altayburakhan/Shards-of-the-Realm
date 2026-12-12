using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Savaş animasyonlarını sprite animatörüne bağlar ve animatöre karakterin baktığı yönü (8 yön) bildirir.
    /// Saldırı fareye doğru oynar ve saldırı bekleme süresi kadar sürer: art arda tıklanınca saldırılar arada
    /// bekleme karesi görünmeden akar (kombo sayacı tutulur). Kalkan tutulurken karakter fareye bakar,
    /// kalkan kalkar ve son karede (kalkan önde) bekler. Kalkan vuruşu (ShieldBash) bir kez oynar, sonra kalkan duruşuna döner. Koşarken saldırı ve kalkanda bacaklar koşmaya devam eder (birleşik kareler).
    /// Yuvarlanırken (PlayerDodge) takla yuvarlanma yönünde ve süresince bir kez oynar; bu sırada saldırı/kalkan klibi başlamaz.
    /// Kareler Facing8 sırasıyla yön başına eşit sayıda dizilir; yönsüz (8'den az) kareler her yönde aynı kullanılır.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat), typeof(SpriteFrameAnimator))]
    public class PlayerAnimationDriver : MonoBehaviour
    {
        [SerializeField] private Sprite[] attack = new Sprite[0];
        [SerializeField] private Sprite[] block = new Sprite[0];
        [Tooltip("Kalkan vuruşu: yön başına 4 kare, ShieldBash süresine yayılır.")]
        [SerializeField] private Sprite[] bash = new Sprite[0];
        [Tooltip("Takla (yuvarlanma): yön başına kareler, yuvarlanma süresine yayılır.")]
        [SerializeField] private Sprite[] roll = new Sprite[0];
        [Tooltip("Koşarken saldırı: yön başına saldırı karesi x koşu karesi birleşik kareler (üst gövde saldırır, bacaklar koşar).")]
        [SerializeField] private Sprite[] runAttack = new Sprite[0];
        [Tooltip("Koşarken kalkan: yön başına kalkan karesi x koşu karesi birleşik kareler (üst gövde kalkanı tutar, bacaklar koşar).")]
        [SerializeField] private Sprite[] runBlock = new Sprite[0];
        [Tooltip("Saldırı animasyonunun en kısa / en uzun süresi (sn); arada saldırı bekleme süresine eşitlenir.")]
        [SerializeField] private float minAttackSeconds = 0.2f;
        [SerializeField] private float maxAttackSeconds = 0.45f;
        [Tooltip("Önceki saldırı bittikten sonra bu kadar içinde gelen saldırı komboyu sürdürür.")]
        [SerializeField] private float comboWindow = 0.25f;
        [SerializeField] private float blockFps = 12f;
        [Tooltip("Kalkan tutulurken fareye bakış her karede bu kadar uzatılır.")]
        [SerializeField] private float blockFaceSeconds = 0.1f;

        private PlayerCombat combat;
        private PlayerMovement movement;
        private SpriteFrameAnimator animator;
        private Sprite[][] attackByDirection;
        private Sprite[][] blockByDirection;
        private Sprite[][] bashByDirection;
        private Sprite[][] rollByDirection;
        private ShieldBash shieldBash;
        private PlayerDodge dodge;
        private Sprite[][] runAttackByDirection;
        private Sprite[][] runBlockByDirection;
        private bool wasSwinging;
        private int comboIndex;
        private float lastAttackEnd = float.NegativeInfinity;
        // Kalkan vuruşundan sonra kalkan duruşu kalkık kareden sürer (yeniden inip kalkmasın).
        private bool resumeRaised;

        public int ComboIndex => comboIndex;

        public void Configure(Sprite[] attackFrames, Sprite[] blockFrames)
        {
            attack = attackFrames ?? new Sprite[0];
            block = blockFrames ?? new Sprite[0];
            attackByDirection = null;
            blockByDirection = null;
        }

        /// <summary>Kalkan vuruşu kareleri (8 yön).</summary>
        public void SetBash(Sprite[] frames)
        {
            bash = frames ?? new Sprite[0];
            bashByDirection = null;
        }

        /// <summary>Kalkan vuruşunu nişan yönünde seconds sürede bir kez oynatır (ShieldBash.Bashed; testlerde elle çağrılabilir).</summary>
        public void PlayBash(Vector2 aim, float seconds)
        {
            if (animator == null)
                animator = GetComponent<SpriteFrameAnimator>();
            if (movement == null)
                movement = GetComponent<PlayerMovement>();
            EnsureSlices();
            Face(aim, seconds);
            var frames = FramesFor(bashByDirection, bash, CurrentDirection(aim));
            if (frames.Length > 0 && seconds > 0f)
            {
                animator.PlayOnce(frames, frames.Length / seconds);
                resumeRaised = true;
            }
        }

        /// <summary>Takla kareleri (8 yön).</summary>
        public void SetRoll(Sprite[] frames)
        {
            roll = frames ?? new Sprite[0];
            rollByDirection = null;
        }

        /// <summary>Taklayı yuvarlanma yönünde seconds sürede bir kez oynatır (PlayerDodge.Dodged; testlerde elle çağrılabilir).</summary>
        public void PlayRoll(Vector2 direction, float seconds)
        {
            // Işınlanmada (büyücü) ve telefondaki atılım anında (SHA-227) takla oynamaz.
            if (dodge != null && (dodge.Blinks || dodge.IsPulse))
                return;
            if (animator == null)
                animator = GetComponent<SpriteFrameAnimator>();
            if (movement == null)
                movement = GetComponent<PlayerMovement>();
            EnsureSlices();
            Face(direction, seconds);
            var frames = FramesFor(rollByDirection, roll, CurrentDirection(direction));
            if (frames.Length > 0 && seconds > 0f)
                animator.PlayOnce(frames, frames.Length / seconds);
        }

        /// <summary>Koşarken saldırı kareleri (bkz. SpriteFrameAnimator.PlayOnce movingFrames).</summary>
        public void SetRunningAttack(Sprite[] frames)
        {
            runAttack = frames ?? new Sprite[0];
            runAttackByDirection = null;
        }

        /// <summary>Koşarken kalkan kareleri (bkz. SpriteFrameAnimator.Hold movingFrames).</summary>
        public void SetRunningBlock(Sprite[] frames)
        {
            runBlock = frames ?? new Sprite[0];
            runBlockByDirection = null;
        }

        /// <summary>Yeni saldırı komboyu sürdürür mü (önceki bitişinden sonra pencere içinde mi)?</summary>
        public static bool ContinuesCombo(float now, float lastAttackEnd, float window) => now <= lastAttackEnd + window;

        /// <summary>Kareler 8 yönlüyse o yönün kareleri, değilse hepsi.</summary>
        public static Sprite[] FramesFor(Sprite[][] byDirection, Sprite[] all, int direction) =>
            byDirection != null ? byDirection[Mathf.Clamp(direction, 0, Facing8.Count - 1)] : all;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            movement = GetComponent<PlayerMovement>();
            animator = GetComponent<SpriteFrameAnimator>();
            shieldBash = GetComponent<ShieldBash>();
            dodge = GetComponent<PlayerDodge>();
        }

        private void OnEnable()
        {
            if (shieldBash == null)
                shieldBash = GetComponent<ShieldBash>();
            if (shieldBash != null)
                shieldBash.Bashed += OnBashed;
            if (dodge == null)
                dodge = GetComponent<PlayerDodge>();
            if (dodge != null)
                dodge.Dodged += PlayRoll;
        }

        private void OnDisable()
        {
            if (shieldBash != null)
                shieldBash.Bashed -= OnBashed;
            if (dodge != null)
                dodge.Dodged -= PlayRoll;
        }

        private void OnBashed(Vector2 aim) => PlayBash(aim, shieldBash.Duration);

        private void Update() =>
            Tick(combat.IsSwinging, combat.IsBlocking, Time.time, combat.AttackCooldownSeconds, combat.Aim);

        /// <summary>Savaş durumuna göre klip başlatır/durdurur (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(bool swinging, bool blocking, float now, float attackCooldown, Vector2 aim)
        {
            var attackSeconds = Mathf.Clamp(attackCooldown, minAttackSeconds, maxAttackSeconds);
            if (animator == null)
                animator = GetComponent<SpriteFrameAnimator>();
            if (movement == null)
                movement = GetComponent<PlayerMovement>();
            EnsureSlices();

            if (dodge != null && dodge.IsDodging)
            {
                // Takla sürerken başka klip başlamaz; takladan sonra başlayan saldırı yine oynar.
                animator.Direction = movement != null ? movement.FacingDirection : CurrentDirection(aim);
                return;
            }

            if (swinging && !wasSwinging)
            {
                resumeRaised = false;
                comboIndex = ContinuesCombo(now, lastAttackEnd, comboWindow) ? comboIndex + 1 : 0;
                Face(aim, attackSeconds);
                var direction = CurrentDirection(aim);
                var frames = FramesFor(attackByDirection, attack, direction);
                var moving = runAttackByDirection != null ? runAttackByDirection[direction] : null;
                // Kareler attackSeconds'a yayılır; son kare yarım kare fazladan kalır, sonraki saldırıyla arada boşluk olmaz.
                animator.PlayOnce(frames, frames.Length / attackSeconds, moving);
                lastAttackEnd = now + attackSeconds;
            }
            else if (blocking && (!animator.IsPlayingClip || animator.IsHolding))
            {
                Face(aim, blockFaceSeconds);
                var direction = CurrentDirection(aim);
                var frames = FramesFor(blockByDirection, block, direction);
                var moving = runBlockByDirection != null ? runBlockByDirection[direction] : null;
                if (animator.IsHolding)
                    animator.SetClipFrames(frames, moving);
                else
                    animator.Hold(frames, blockFps, freezeOnLast: true, movingFrames: moving, startOnLast: resumeRaised);
                resumeRaised = false;
            }
            else if (!blocking)
            {
                if (!animator.IsPlayingClip)
                    resumeRaised = false;
                animator.StopHold();
            }

            animator.Direction = movement != null ? movement.FacingDirection : CurrentDirection(aim);
            wasSwinging = swinging;
        }

        private int CurrentDirection(Vector2 aim) =>
            movement != null ? movement.FacingDirection : Facing8.FromVector(aim, false);

        /// <summary>Gövde nişan yönüne döner (saldırı ve kalkan).</summary>
        private void Face(Vector2 aim, float seconds)
        {
            if (movement != null && aim.sqrMagnitude > 0.0001f)
                movement.FaceTemporarily(aim, seconds);
        }

        private void EnsureSlices()
        {
            if (attackByDirection == null && attack.Length >= Facing8.Count && attack.Length % Facing8.Count == 0)
                attackByDirection = Facing8.SliceAll(attack);
            if (blockByDirection == null && block.Length >= Facing8.Count && block.Length % Facing8.Count == 0)
                blockByDirection = Facing8.SliceAll(block);
            if (bashByDirection == null && bash.Length >= Facing8.Count && bash.Length % Facing8.Count == 0)
                bashByDirection = Facing8.SliceAll(bash);
            if (runAttackByDirection == null && runAttack.Length >= Facing8.Count && runAttack.Length % Facing8.Count == 0)
                runAttackByDirection = Facing8.SliceAll(runAttack);
            if (rollByDirection == null && roll.Length >= Facing8.Count && roll.Length % Facing8.Count == 0)
                rollByDirection = Facing8.SliceAll(roll);
            if (runBlockByDirection == null && runBlock.Length >= Facing8.Count && runBlock.Length % Facing8.Count == 0)
                runBlockByDirection = Facing8.SliceAll(runBlock);
        }
    }
}
