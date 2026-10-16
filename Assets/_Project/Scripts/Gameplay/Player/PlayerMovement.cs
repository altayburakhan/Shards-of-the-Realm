using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Top-down 8 yönlü hareket. Girişi kimin verdiğini bilmez;
    /// SetMoveInput ile klavye, gamepad veya testler besleyebilir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D body;
        private Stagger stagger;
        private Vector2 moveInput;
        private float speedMultiplier = 1f;
        private Vector2 dashVelocity;
        private float dashUntil = float.NegativeInfinity;
        private float faceOverrideUntil = float.NegativeInfinity;
        private bool faceOverrideLeft;

        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool IsDashing => Time.time < dashUntil;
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

            // Karakter yürüdüğü yöne (WASD) bakar; yalnızca saldırı sırasında kısa süre fareye döner.
            if (spriteRenderer != null)
                spriteRenderer.flipX = Time.time < faceOverrideUntil ? faceOverrideLeft : FacesLeft(spriteRenderer.flipX, input);
        }

        /// <summary>seconds boyunca yürüme yönünden bağımsız olarak sola/sağa bakar (ör. fareye doğru saldırı).</summary>
        public void FaceTemporarily(bool left, float seconds)
        {
            faceOverrideLeft = left;
            faceOverrideUntil = Time.time + Mathf.Max(0f, seconds);
            if (spriteRenderer != null)
                spriteRenderer.flipX = left;
        }

        /// <summary>Yatay giriş varsa o yöne döner; yoksa (dururken, dikey yürürken) son yönü korur.</summary>
        public static bool FacesLeft(bool currentlyLeft, Vector2 input) =>
            Mathf.Abs(input.x) > MovementMath.DefaultDeadZone ? input.x < 0f : currentlyLeft;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            stagger = GetComponent<Stagger>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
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

            body.linearVelocity = MovementMath.ComputeVelocity(moveInput, moveSpeed * speedMultiplier);
        }
    }
}
