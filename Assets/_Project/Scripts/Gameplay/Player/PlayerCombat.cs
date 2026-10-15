using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Warrior savaşı: kılıç saldırısı, kalkanla blok ve Kalkan Darbesi.
    /// Saldırılar oyuncunun baktığı yöne (son hareket yönü) yapılır.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerCombat : MonoBehaviour, IIncomingDamageFilter
    {
        [Header("Kılıç")]
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float attackCooldown = 0.35f;
        [SerializeField] private float attackRange = 1.1f;
        [SerializeField] private float attackArc = 120f;
        [SerializeField] private float attackKnockback = 6f;

        [Header("Kalkan")]
        [SerializeField, Range(0f, 1f)] private float blockReduction = 0.75f;
        [SerializeField] private float blockArc = 150f;
        [SerializeField] private float blockMoveMultiplier = 0.5f;

        [Header("Kalkan Darbesi")]
        [SerializeField] private int bashDamage = 5;
        [SerializeField] private float bashCooldown = 4f;
        [SerializeField] private float bashRange = 1.3f;
        [SerializeField] private float bashArc = 100f;
        [SerializeField] private float bashKnockback = 10f;
        [SerializeField] private float bashStun = 1f;

        [Header("Görseller (isteğe bağlı)")]
        [SerializeField] private SpriteRenderer swingVisual;
        [SerializeField] private SpriteRenderer shieldVisual;
        [SerializeField] private float swingVisualSeconds = 0.12f;

        private readonly List<Health> hits = new List<Health>();
        private PlayerMovement movement;
        private Cooldown attackTimer;
        private Cooldown bashTimer;
        private float hideSwingAt = float.NegativeInfinity;

        public bool IsBlocking { get; private set; }
        public int LastHitCount { get; private set; }
        public float BashCooldownRemaining => BashTimer.Remaining(Time.time);

        private Cooldown AttackTimer => attackTimer ??= new Cooldown(attackCooldown);
        private Cooldown BashTimer => bashTimer ??= new Cooldown(bashCooldown);

        public void SetVisuals(SpriteRenderer swing, SpriteRenderer shield)
        {
            swingVisual = swing;
            shieldVisual = shield;
        }

        /// <summary>Saldırı yapıldıysa true (bekleme süresindeyse veya bloklarken false).</summary>
        public bool TryAttack()
        {
            if (IsBlocking || !AttackTimer.TryUse(Time.time))
                return false;

            ShowSwing();
            LastHitCount = Strike(attackDamage, attackRange, attackArc, attackKnockback, 0f);
            return true;
        }

        public bool TryShieldBash()
        {
            if (!BashTimer.TryUse(Time.time))
                return false;

            LastHitCount = Strike(bashDamage, bashRange, bashArc, bashKnockback, bashStun);
            return true;
        }

        public void SetBlocking(bool blocking)
        {
            IsBlocking = blocking;
            movement.SpeedMultiplier = blocking ? blockMoveMultiplier : 1f;
        }

        public DamageInfo Filter(DamageInfo hit)
        {
            return IsBlocking ? MeleeMath.ApplyBlock(hit, movement.Facing, blockReduction, blockArc) : hit;
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            if (swingVisual != null)
                swingVisual.enabled = false;
        }

        private void OnDisable()
        {
            if (movement != null)
                SetBlocking(false);
            if (swingVisual != null)
                swingVisual.enabled = false;
            if (shieldVisual != null)
                shieldVisual.enabled = false;
        }

        private void Update()
        {
            if (swingVisual != null && swingVisual.enabled && Time.time >= hideSwingAt)
                swingVisual.enabled = false;

            if (shieldVisual != null)
            {
                shieldVisual.enabled = IsBlocking;
                shieldVisual.transform.localPosition = movement.Facing * 0.35f;
            }
        }

        private int Strike(int damage, float range, float arc, float knockback, float stunSeconds)
        {
            var origin = (Vector2)transform.position;
            MeleeHitScanner.FindTargets(origin, movement.Facing, range, arc, Faction.Enemy, hits);

            foreach (var target in hits)
            {
                var direction = (Vector2)target.transform.position - origin;
                target.TakeDamage(new DamageInfo(damage, direction, knockback, gameObject));

                if (stunSeconds > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                    stagger.Apply(direction.normalized * knockback, 0.15f, stunSeconds);
            }

            return hits.Count;
        }

        private void ShowSwing()
        {
            if (swingVisual == null)
                return;

            var facing = movement.Facing;
            swingVisual.transform.localPosition = facing * 0.6f;
            swingVisual.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg - 90f);
            swingVisual.enabled = true;
            hideSwingAt = Time.time + swingVisualSeconds;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
