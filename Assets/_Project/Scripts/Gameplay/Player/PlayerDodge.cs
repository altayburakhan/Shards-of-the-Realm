using System;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yuvarlanma: kısa, hızlı bir atılma; sürerken hasar alınmaz. Hareket ediliyorsa o yöne,
    /// duruluyorsa nişana (fareye) doğru. Bekleme süresi vardır. Yuvarlanırken takla animasyonu oynar
    /// (PlayerAnimationDriver, Dodged olayıyla); takla karelerinde kılıç ve kalkan görünmez (soketleri yok).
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

        /// <summary>Hasar Görmeme (Kamp): yuvarlanmanın dokunulmazlığına eklenen süre (sn).</summary>
        public float InvulnerableBonus { get; set; }

        /// <summary>Bir yuvarlanmanın toplam dokunulmazlık süresi.</summary>
        public float InvulnerableSeconds => invulnerableSeconds + Mathf.Max(0f, InvulnerableBonus);

        /// <summary>Yuvarlanmanın en kısa bekleme süresi (gelişimler bundan aşağı indiremez).</summary>
        public const float MinCooldown = 0.3f;

        /// <summary>Bekleme süresi (sn); değişince yeni süre bir sonraki yuvarlanmadan itibaren geçerli.</summary>
        public float CooldownSeconds
        {
            get => cooldown;
            set
            {
                var clamped = Mathf.Max(MinCooldown, value);
                if (Mathf.Approximately(clamped, cooldown))
                    return;
                cooldown = clamped;
                timer = null;
            }
        }
        public float CooldownRemaining => Timer.Remaining(Time.time);
        public bool IsDodging => Time.time < startedAt + duration;
        public float Duration => duration;

        /// <summary>Yuvarlanma başladı: yön ve süre (sn).</summary>
        public event Action<Vector2, float> Dodged;

        private Cooldown Timer => timer ??= new Cooldown(cooldown);

        /// <summary>Yuvarlanma yönü: hareket girişi varsa o, yoksa nişan.</summary>
        public static Vector2 ChooseDirection(Vector2 moveInput, Vector2 aim)
        {
            if (moveInput.sqrMagnitude > MovementMath.DefaultDeadZone * MovementMath.DefaultDeadZone)
                return moveInput.normalized;
            return aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
        }

        /// <summary>Bekleme süresi dolduysa yuvarlanır ve true döner.</summary>
        public bool TryDodge(Vector2 moveInput)
        {
            if (IsDodging || !Timer.TryUse(Time.time))
                return false;

            var aim = combat != null ? combat.Aim : movement.Facing;
            var direction = ChooseDirection(moveInput, aim);
            movement.Dash(direction * speed, duration);
            health.GrantInvulnerability(InvulnerableSeconds);
            if (combat != null)
                combat.SetBlocking(false);

            startedAt = Time.time;
            SfxPlayer.Play(SfxId.Dodge);
            Dodged?.Invoke(direction, duration);
            return true;
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
        }

        private void OnDisable() => startedAt = float.NegativeInfinity;
    }
}
