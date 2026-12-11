using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Top-down 8 yönlü hareket. Girişi kimin verdiğini bilmez;
    /// SetMoveInput ile klavye, gamepad veya testler besleyebilir.
    /// Karakter yürüdüğü yöne (WASD) bakar (FacingDirection); saldırı/kalkan sırasında kısa süre fareye döner.
    /// diagonalFacing kapatılırsa yalnızca 4 ana yön kullanılır (çaprazda yan görünüş).
    /// Yürürken her StepDistance yolda bir ayak sesi; yürümeye başlayınca ilk adım yarım yolda gelir.
    /// Yön resimleri ayrı çizildiği için hareket sprite'ı aynalamaz (yukarı/aşağıda ellerin yerini EquipmentRig aynalar).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        /// <summary>İki ayak sesi arası yol (birim).</summary>
        public const float StepDistance = 0.85f;

        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Açıksa 8 yöne bakar; kapalıysa yalnızca aşağı/sol/yukarı/sağ (çaprazda yan görünüş).")]
        [SerializeField] private bool diagonalFacing = true;
        [Tooltip("Durmaktan tam hıza çıkma süresi (sn). 0: anında.")]
        [SerializeField] private float accelerationSeconds = 0.07f;
        [Tooltip("Tam hızdan durma süresi (sn); takladan çıkış da bu oranla yavaşlar. 0: anında.")]
        [SerializeField] private float decelerationSeconds = 0.09f;

        private Rigidbody2D body;
        private Stagger stagger;
        private Vector2 moveInput;
        private float speedMultiplier = 1f;
        private Vector2 dashVelocity;
        private float dashUntil = float.NegativeInfinity;
        private float faceOverrideUntil = float.NegativeInfinity;
        private int faceOverride = Facing8.South;
        private int walkFacing = Facing8.South;
        private float stepTravel = StepDistance * 0.5f;

        public Vector2 Facing { get; private set; } = Vector2.down;

        /// <summary>Son verilen yürüme girişi (durunca sıfır).</summary>
        public Vector2 MoveInput => moveInput;

        /// <summary>Gösterilecek yön (Facing8): geçici dönüş sürüyorsa o, değilse son yürüme yönü.</summary>
        public int FacingDirection => Time.time < faceOverrideUntil ? faceOverride : walkFacing;
        public bool IsDashing => Time.time < dashUntil;
        public bool DiagonalFacing
        {
            get => diagonalFacing;
            set => diagonalFacing = value;
        }
        public SpriteRenderer Sprite => spriteRenderer;

        /// <summary>seconds boyunca girişten bağımsız olarak velocity hızıyla gider (yuvarlanma).</summary>
        public void Dash(Vector2 velocity, float seconds)
        {
            dashVelocity = velocity;
            dashUntil = Time.time + Mathf.Max(0f, seconds);
        }

        public float MoveSpeed
        {
            get => moveSpeed;
            set => moveSpeed = Mathf.Max(0f, value);
        }

        /// <summary>Örn. bloklarken yavaşlamak için (1 = normal hız).</summary>
        public float SpeedMultiplier
        {
            get => speedMultiplier;
            set => speedMultiplier = Mathf.Max(0f, value);
        }

        public void SetMoveInput(Vector2 input)
        {
            moveInput = input;
            Facing = MovementMath.UpdateFacing(Facing, input);
            walkFacing = WalkFacing(walkFacing, input, diagonalFacing);
        }

        /// <summary>seconds boyunca yürüme yönünden bağımsız olarak verilen yöne bakar (ör. fareye doğru saldırı).</summary>
        public void FaceTemporarily(Vector2 direction, float seconds)
        {
            faceOverride = Facing8.FromVector(direction, diagonalFacing);
            faceOverrideUntil = Time.time + Mathf.Max(0f, seconds);
        }

        /// <summary>Giriş varsa o yöne döner (diagonals kapalıysa 4 ana yön); yoksa (dururken) son yönü korur.</summary>
        public static int WalkFacing(int current, Vector2 input, bool diagonals = true) =>
            input.magnitude > MovementMath.DefaultDeadZone ? Facing8.FromVector(input, diagonals) : current;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            stagger = GetComponent<Stagger>();
            // Ayak tozu (SHA-106): prefab'a dokunmadan çalışma anında.
            if (GetComponent<FootDust>() == null)
                gameObject.AddComponent<FootDust>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
                spriteRenderer.flipX = false;
        }

        private void OnDisable()
        {
            moveInput = Vector2.zero;
            dashUntil = float.NegativeInfinity;
            if (body != null)
                body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (IsDashing)
            {
                body.linearVelocity = dashVelocity;
                return;
            }

            if (stagger != null && stagger.IsStaggered)
                return;

            var speed = moveSpeed * speedMultiplier;
            var target = MovementMath.ComputeVelocity(moveInput, speed);
            // Telefonda daha keskin başlar, durur ve döner (SHA-164, SHA-199: joystick'le kayıyor gibiydi).
            var mobile = Core.MobileTuning.Active;
            body.linearVelocity = MovementMath.Approach(body.linearVelocity, target, speed,
                mobile ? Core.MobileTuning.MoveAccelerationSeconds : accelerationSeconds,
                mobile ? Core.MobileTuning.MoveDecelerationSeconds : decelerationSeconds, Time.fixedDeltaTime,
                snapTurn: mobile);
            if (Step(ref stepTravel, body.linearVelocity.magnitude * Time.fixedDeltaTime))
                SfxPlayer.Play(SfxId.Footstep);
        }

        /// <summary>
        /// Adım sayacı: yürünen yolu biriktirir, bir adım dolunca true. Durunca sayaç yarıya döner (yeniden yürüyünce
        /// ilk adım çabuk gelsin).
        /// </summary>
        public static bool Step(ref float travelled, float distance)
        {
            if (distance <= 0.0001f)
            {
                travelled = StepDistance * 0.5f;
                return false;
            }
            travelled += distance;
            if (travelled < StepDistance)
                return false;
            travelled -= StepDistance;
            return true;
        }
    }
}
