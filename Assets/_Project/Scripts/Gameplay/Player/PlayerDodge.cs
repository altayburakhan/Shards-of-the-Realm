using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yuvarlanma: kısa, hızlı bir atılma; sürerken hasar alınmaz. Hareket ediliyorsa o yöne,
    /// duruluyorsa nişana (fareye) doğru. Bekleme süresi vardır. Karakter yuvarlanırken bir tur döner.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement), typeof(Health))]
    public class PlayerDodge : MonoBehaviour
    {
        [SerializeField] private float speed = 11f;
        [SerializeField] private float duration = 0.2f;
        [Tooltip("Hasar almama süresi (yuvarlanmadan biraz uzun: çıkışta da korur).")]
        [SerializeField] private float invulnerableSeconds = 0.25f;
        [SerializeField] private float cooldown = 2f;

        private PlayerMovement movement;
        private PlayerCombat combat;
        private Health health;
        private Cooldown timer;
        private float startedAt = float.NegativeInfinity;
        private float spinSign = 1f;

        public float CooldownSeconds => cooldown;
        public float CooldownRemaining => Timer.Remaining(Time.time);
        public bool IsDodging => Time.time < startedAt + duration;

        private Cooldown Timer => timer ??= new Cooldown(cooldown);

        /// <summary>Yuvarlanma yönü: hareket girişi varsa o, yoksa nişan.</summary>
        public static Vector2 ChooseDirection(Vector2 moveInput, Vector2 aim)
        {
            if (moveInput.sqrMagnitude > MovementMath.DefaultDeadZone * MovementMath.DefaultDeadZone)
                return moveInput.normalized;
            return aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
        }

        /// <summary>Yuvarlanmanın t (0..1) anındaki dönüş açısı; sola giderken ters döner.</summary>
        public static float SpinAngle(float t, float sign) => -360f * Mathf.Clamp01(t) * sign;

        /// <summary>Bekleme süresi dolduysa yuvarlanır ve true döner.</summary>
        public bool TryDodge(Vector2 moveInput)
        {
            if (IsDodging || !Timer.TryUse(Time.time))
                return false;

            var aim = combat != null ? combat.Aim : movement.Facing;
            var direction = ChooseDirection(moveInput, aim);
            movement.Dash(direction * speed, duration);
            health.GrantInvulnerability(invulnerableSeconds);
            if (combat != null)
                combat.SetBlocking(false);

            startedAt = Time.time;
            spinSign = direction.x < -0.01f ? -1f : 1f;
            return true;
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
        }

        private void Update()
        {
            var sprite = movement.Sprite;
            if (sprite == null)
                return;

            var t = (Time.time - startedAt) / duration;
            sprite.transform.localRotation = t < 1f ? Quaternion.Euler(0f, 0f, SpinAngle(t, spinSign)) : Quaternion.identity;
        }

        private void OnDisable()
        {
            startedAt = float.NegativeInfinity;
            if (movement != null && movement.Sprite != null)
                movement.Sprite.transform.localRotation = Quaternion.identity;
        }
    }
}
