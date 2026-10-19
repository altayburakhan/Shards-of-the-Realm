using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yuvarlanma: kısa, hızlı bir atılma; sürerken hasar alınmaz. Hareket ediliyorsa o yöne,
    /// duruluyorsa nişana (fareye) doğru. Bekleme süresi vardır. Karakter yuvarlanırken bir tur döner: sağa/sola
    /// giderken ekran düzleminde yan takla, yukarı/aşağı giderken o yöne öne takla (baş aşağı döner).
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
        private Vector2 spinDirection = Vector2.right;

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

        /// <summary>Kamera eğikliği: öne taklada kameradan uzaklaşan kısım ekranda bu oranda yukarı kayar.</summary>
        public const float CameraTilt = 0.5f;

        /// <summary>Dikey ağırlıklı yönlerde (yukarı/aşağı) yan takla yerine öne takla atılır.</summary>
        public static bool Somersaults(Vector2 direction) => Mathf.Abs(direction.y) > Mathf.Abs(direction.x);

        /// <summary>Yan taklanın t anındaki dönüşü (ekran düzleminde); öne taklada dönüş yok.</summary>
        public static Quaternion SpinRotation(float t, Vector2 direction) =>
            Somersaults(direction) ? Quaternion.identity : Quaternion.Euler(0f, 0f, SpinAngle(t, direction.x < -0.01f ? -1f : 1f));

        /// <summary>
        /// Öne taklanın t anında karakterin ekrandaki boy oranı (eksi = baş aşağı). Kamera dik bakmadığı için dönüş
        /// yönü görünür: yukarı takla atarken baş kameradan uzaklaşıp önce yükselir (karakter uzar), sonra devrilir;
        /// aşağı takla atarken baş kameraya gelir, karakter hemen basılarak devrilir.
        /// </summary>
        public static float SomersaultHeight(float t, Vector2 direction)
        {
            var angle = 2f * Mathf.PI * Mathf.Clamp01(t);
            return Mathf.Cos(angle) + (direction.y > 0f ? 1f : -1f) * CameraTilt * Mathf.Sin(angle);
        }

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
            spinDirection = direction;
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
            var rolling = t < 1f;
            sprite.transform.localRotation = rolling ? SpinRotation(t, spinDirection) : Quaternion.identity;
            var height = rolling && Somersaults(spinDirection) ? SomersaultHeight(t, spinDirection) : 1f;
            sprite.transform.localScale = new Vector3(1f, height, 1f);
        }

        private void OnDisable()
        {
            startedAt = float.NegativeInfinity;
            if (movement != null && movement.Sprite != null)
            {
                movement.Sprite.transform.localRotation = Quaternion.identity;
                movement.Sprite.transform.localScale = Vector3.one;
            }
        }
    }
}
