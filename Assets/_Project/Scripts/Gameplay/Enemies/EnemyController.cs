using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// EnemyDefinition değerleriyle düşmanı çalıştırır: oyuncuyu kovalar, hazırlanır, vurur.
    /// Hazırlanırken sprite hafifçe büyür (oyuncuya uyarı). Yol bulma Faz 6'da eklenecek.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class EnemyController : MonoBehaviour
    {
        private const float WindupScale = 1.2f;
        private const float AttackReachBonus = 0.25f;
        private const float AttackArc = 100f;
        /// <summary>Oyuncuya bu kadar yakınken yol bulucu yerine dümdüz yaklaşır.</summary>
        public const float DirectApproachDistance = 1.2f;
        private const float StunWobbleDegrees = 12f;
        private const float StunWobbleSpeed = 18f;

        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float invulnerabilityAfterHit = 0.15f;

        private readonly List<Health> hits = new List<Health>();
        private Rigidbody2D body;
        private Health health;
        private Stagger stagger;
        private HitFlash flash;
        private bool showingStun;
        private EnemyStateMachine brain;
        private Vector2 attackDirection = Vector2.down;

        public EnemyDefinition Definition => definition;
        public EnemyState State => brain?.State ?? EnemyState.Idle;
        public Transform Target { get; set; }

        /// <summary>Varsa duvarları dolanarak oyuncuya gider; yoksa dümdüz yürür (ör. Sandbox).</summary>
        public INavigationProvider Navigation { get; set; }

        public bool IsStunned => stagger != null && stagger.IsStunned;

        /// <summary>Sersemken sprite'ın sağa sola sallanma açısı.</summary>
        public static float StunWobble(float time) => Mathf.Sin(time * StunWobbleSpeed) * StunWobbleDegrees;

        public void SetDefinition(EnemyDefinition newDefinition)
        {
            definition = newDefinition;
            if (body != null)
                Setup();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            health = GetComponent<Health>();
            stagger = GetComponent<Stagger>();
            flash = GetComponent<HitFlash>();
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (definition != null)
                Setup();
        }

        private void Setup()
        {
            definition.Validate();
            brain = new EnemyStateMachine(definition.aggroRange, definition.attackRange,
                definition.attackWindup, definition.attackRecovery, definition.attackCooldown);
            health.Configure(definition.maxHealth, Faction.Enemy, invulnerabilityAfterHit);
            if (spriteRenderer != null && definition.sprite != null)
                spriteRenderer.sprite = definition.sprite;
        }

        private void OnEnable() => GetComponent<Health>().Died += OnDied;

        private void OnDisable()
        {
            GetComponent<Health>().Died -= OnDied;
            if (body != null)
                body.linearVelocity = Vector2.zero;
            SetWindupVisual(false);
            ShowStun(false);
        }

        private void Start()
        {
            if (Target == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                    Target = player.transform;
            }
        }

        private void FixedUpdate()
        {
            if (brain == null || brain.State == EnemyState.Dead)
                return;

            if (stagger != null && stagger.IsStaggered)
            {
                brain.Interrupt(Time.time);
                SetWindupVisual(false);
                return;
            }

            var hasTarget = Target != null && !(Target.TryGetComponent(out Health targetHealth) && targetHealth.IsDead);
            var toTarget = hasTarget ? (Vector2)Target.position - body.position : Vector2.zero;

            var previous = brain.State;
            var attackLands = brain.Tick(Time.time, toTarget.magnitude, hasTarget);

            if (brain.State == EnemyState.Windup && previous != EnemyState.Windup && toTarget.sqrMagnitude > 0f)
                attackDirection = toTarget.normalized;

            body.linearVelocity = brain.WantsToMove && toTarget.sqrMagnitude > 0f
                ? ChaseDirection(toTarget) * definition.moveSpeed
                : Vector2.zero;

            if (attackLands)
                PerformAttack();

            SetWindupVisual(brain.State == EnemyState.Windup);
            if (spriteRenderer != null && Mathf.Abs(toTarget.x) > 0.05f)
                spriteRenderer.flipX = toTarget.x < 0f;
        }

        private void LateUpdate()
        {
            var stunned = IsStunned && brain != null && brain.State != EnemyState.Dead;
            if (stunned != showingStun)
                ShowStun(stunned);
            if (stunned && spriteRenderer != null)
                spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, StunWobble(Time.time));
        }

        /// <summary>Sersemlik görünümü: mavimsi renk ve sallanma; bitince düz durur.</summary>
        private void ShowStun(bool stunned)
        {
            showingStun = stunned;
            if (flash != null)
                flash.SetStunned(stunned);
            if (!stunned && spriteRenderer != null)
                spriteRenderer.transform.localRotation = Quaternion.identity;
        }

        private Vector2 ChaseDirection(Vector2 toTarget)
        {
            if (Navigation != null && toTarget.magnitude > DirectApproachDistance &&
                Navigation.TryGetDirection(body.position, out var direction))
                return direction;

            return toTarget.normalized;
        }

        private void PerformAttack()
        {
            MeleeHitScanner.FindTargets(body.position, attackDirection, definition.attackRange + AttackReachBonus,
                AttackArc, Faction.Player, hits);

            foreach (var target in hits)
                target.TakeDamage(new DamageInfo(definition.attackDamage, attackDirection, definition.attackKnockback, gameObject));
        }

        private void SetWindupVisual(bool active)
        {
            if (spriteRenderer != null)
                spriteRenderer.transform.localScale = Vector3.one * (active ? WindupScale : 1f);
        }

        private void OnDied()
        {
            brain?.Kill();
            body.linearVelocity = Vector2.zero;
            SetWindupVisual(false);
        }
    }
}
