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
        private bool hasLook;
        private Vector2 dashVelocity;
        private float dashUntil = float.NegativeInfinity;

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

            // Nişan (fare) verildiyse karakter oraya bakar; yürüme yönü sprite'ı çevirmez.
            if (!hasLook && spriteRenderer != null && Mathf.Abs(input.x) > MovementMath.DefaultDeadZone)
                spriteRenderer.flipX = input.x < 0f;
        }

        /// <summary>Karakterin baktığı yön (fare/nişan). Sprite bu yöne çevrilir.</summary>
        public void SetLook(Vector2 direction)
        {
            hasLook = true;
            if (spriteRenderer != null && Mathf.Abs(direction.x) > MovementMath.DefaultDeadZone)
                spriteRenderer.flipX = direction.x < 0f;
        }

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
