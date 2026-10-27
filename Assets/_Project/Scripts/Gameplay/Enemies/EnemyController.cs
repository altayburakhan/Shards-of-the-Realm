using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// EnemyDefinition değerleriyle düşmanı çalıştırır: oyuncuyu kovalar, hazırlanır, vurur.
    /// Yönlü kareleri yoksa hazırlanırken sprite hafifçe büyür (oyuncuya uyarı) ve oyuncuya göre aynalanır; yönlü kareler
    /// varsa (SpriteFrameAnimator) uyarı saldırı animasyonudur (EnemyAnimationDriver, AttackStarted).
    /// Uzaktan saldıran tür (ranged) attackRange içine girince durur ve vuruş yerine ok atar; oyuncuyu görmüyorsa
    /// (duvar arkası) atmaz, yaklaşmaya devam eder.
    /// Oyuncuyu ancak görürse fark eder (LineOfSight); fark edince duvar arkasına geçse de kovalar. Vurulan düşman da fark eder.
    /// Bloklanmayan vuruşu (ok dahil) zehirler (tanımı zehirliyse) ve yakar (ateş elitiyse).
    /// Fark etmemişken boş durmaz, bulunduğu yerin çevresinde yavaşça dolaşır (EnemyWander); duvara, çukura, tuzağa yürümez.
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
        /// <summary>Uzaktan saldıran, menzilinin bu kadarından yakına gelmez (biraz pay: oyuncu kıpırdayınca hemen yürümesin).</summary>
        public const float RangedHoldFraction = 0.85f;
        /// <summary>Ok, gövdenin ortasından bu kadar önde doğar.</summary>
        private const float MuzzleDistance = 0.35f;

        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float invulnerabilityAfterHit = 0.15f;

        private readonly List<Health> hits = new List<Health>();
        private readonly RaycastHit2D[] wanderHits = new RaycastHit2D[8];
        private static readonly ContactFilter2D WanderFilter = new ContactFilter2D { useTriggers = true };
        private Rigidbody2D body;
        private Health health;
        private Stagger stagger;
        private HitFlash flash;
        private bool hunting;
        private bool showingStun;
        private EnemyStateMachine brain;
        private EnemyWander wander;
        private Vector2 attackDirection = Vector2.down;
        private Vector2 facing = Vector2.down;
        private bool seesTarget = true;
        private bool directional;

        /// <summary>Saldırı hazırlığı başladı: (saldırı yönü, hazırlık süresi sn).</summary>
        public event Action<Vector2, float> AttackStarted;

        public EnemyDefinition Definition => definition;
        public EnemyState State => brain?.State ?? EnemyState.Idle;
        public Transform Target { get; set; }

        /// <summary>Baktığı yön: saldırırken saldırı yönü, yürürken yürüdüğü yön, dururken oyuncuya doğru.</summary>
        public Vector2 Facing => facing;

        /// <summary>Varsa duvarları dolanarak oyuncuya gider; yoksa dümdüz yürür (ör. Sandbox).</summary>
        public INavigationProvider Navigation { get; set; }

        /// <summary>Uçan düşman çukurların üstünden geçer.</summary>
        public bool IsFlying => definition != null && definition.flying;

        public bool IsStunned => stagger != null && stagger.IsStunned;

        /// <summary>Yürüme hızı: tanımdaki hız, yavaşken (Chill) azalır.</summary>
        public float MoveSpeed => definition.moveSpeed * Chill.SpeedFactorOf(this) * Root.SpeedFactorOf(this);

        /// <summary>Oyuncunun yerini hep bilir ve onu her yerde kovalar (Tehlikeli Labirent).</summary>
        public bool IsHunting => hunting;

        public void Hunt()
        {
            hunting = true;
            if (brain != null)
                brain.Hunting = true;
        }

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
            directional = GetComponent<SpriteFrameAnimator>() != null;

            if (definition != null)
                Setup();
        }

        private void Setup()
        {
            definition.Validate();
            brain = new EnemyStateMachine(definition.aggroRange, definition.attackRange,
                definition.attackWindup, definition.attackRecovery, definition.attackCooldown) { Hunting = hunting };
            health.Configure(definition.maxHealth, Faction.Enemy, invulnerabilityAfterHit);
            health.SetVoice(definition.hurtSound, definition.deathSound);
            if (spriteRenderer != null && definition.sprite != null)
                spriteRenderer.sprite = definition.sprite;
        }

        private void OnEnable()
        {
            GetComponent<Health>().Died += OnDied;
            GetComponent<Health>().Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            GetComponent<Health>().Died -= OnDied;
            GetComponent<Health>().Damaged -= OnDamaged;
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
            wander = new EnemyWander(body.position, UnityEngine.Random.Range(0, int.MaxValue), Time.time);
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

            // Görüş yalnızca gerektiğinde sorulur: fark etmek için (beklerken) ve okçunun atışı için.
            var distance = toTarget.magnitude;
            var needsSight = hasTarget && distance <= definition.aggroRange * EnemyStateMachine.LeashMultiplier &&
                             (brain.State == EnemyState.Idle || definition.ranged);
            var canSee = !needsSight || CanSee(toTarget);
            seesTarget = canSee;

            var previous = brain.State;
            var attackLands = brain.Tick(Time.time, distance, hasTarget, canSee, !definition.ranged || canSee);

            if (brain.State == EnemyState.Windup && previous != EnemyState.Windup)
            {
                if (toTarget.sqrMagnitude > 0f)
                    attackDirection = toTarget.normalized;
                AttackStarted?.Invoke(attackDirection, definition.attackWindup);
            }

            if (brain.State == EnemyState.Idle && previous != EnemyState.Idle)
                wander?.Restart(body.position, Time.time);

            if (brain.WantsToMove)
                body.linearVelocity = toTarget.sqrMagnitude > 0f && !(seesTarget && HoldsPosition(distance))
                    ? ChaseDirection(toTarget) * MoveSpeed
                    : Vector2.zero;
            else if (brain.State == EnemyState.Idle && wander != null)
                body.linearVelocity = wander.Tick(Time.time, body.position, CanWander) *
                                      (MoveSpeed * EnemyWander.SpeedFraction);
            else
                body.linearVelocity = Vector2.zero;

            if (attackLands)
                PerformAttack();

            UpdateFacing(toTarget);
            SetWindupVisual(brain.State == EnemyState.Windup);
            // Dolaşırken yürüdüğü yöne, yoksa oyuncuya bakar.
            var look = brain.State == EnemyState.Idle ? body.linearVelocity : toTarget;
            if (!directional && spriteRenderer != null && Mathf.Abs(look.x) > 0.05f)
                spriteRenderer.flipX = look.x < 0f;
        }

        private void LateUpdate()
        {
            var stunned = IsStunned && brain != null && brain.State != EnemyState.Dead;
            if (stunned != showingStun)
                ShowStun(stunned);
            // Donan düşman sallanmaz, kaskatı durur.
            if (stunned && spriteRenderer != null && !Chill.IsFrozenNow(this))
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

        /// <summary>Dolaşırken buradan oraya gövdesiyle yürünür mü? (Arada duvar, çukur ya da tuzak yoksa.)</summary>
        private bool CanWander(Vector2 from, Vector2 to)
        {
            var path = to - from;
            var count = Physics2D.CircleCast(from, definition.colliderRadius, path.normalized, WanderFilter, wanderHits,
                path.magnitude);
            for (var i = 0; i < count; i++)
            {
                var other = wanderHits[i].collider;
                if (other.attachedRigidbody == body)
                    continue;
                if (LineOfSight.Blocks(other) || other.GetComponentInParent<IHazardZone>() != null)
                    return false;
            }
            return true;
        }

        /// <summary>Oyuncuyla arasında duvar yoksa true.</summary>
        private bool CanSee(Vector2 toTarget) => LineOfSight.IsClear(body.position, body.position + toTarget);

        /// <summary>Uzaktan saldıran, menzil içindeyken (ve oyuncuyu görürken) yerinde durup atış sırasını bekler.</summary>
        public bool HoldsPosition(float distanceToTarget) =>
            definition != null && definition.ranged && distanceToTarget <= definition.attackRange * RangedHoldFraction;

        private void UpdateFacing(Vector2 toTarget)
        {
            if (brain.State == EnemyState.Windup || brain.State == EnemyState.Recover)
                facing = attackDirection;
            else if (body.linearVelocity.sqrMagnitude > 0.01f)
                facing = body.linearVelocity.normalized;
            else if (toTarget.sqrMagnitude > 0.0001f && brain.State != EnemyState.Idle)
                facing = toTarget.normalized;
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
            if (definition.ranged)
            {
                Shoot();
                return;
            }

            SfxPlayer.Play(SfxId.EnemySwing, body.position);
            MeleeHitScanner.FindTargets(body.position, attackDirection, definition.attackRange + AttackReachBonus,
                AttackArc, Faction.Player, hits);

            foreach (var target in hits)
            {
                var blocked = target.TryGetComponent(out PlayerCombat guard) && guard.Blocks(attackDirection);
                var dealt = target.TakeDamage(new DamageInfo(definition.attackDamage, attackDirection, definition.attackKnockback, gameObject));
                if (dealt > 0 && !blocked)
                    ApplyHitEffects(target);
            }
        }

        /// <summary>Bloklanmayan bir vuruşun ardından: tanımı zehirliyse zehirler, ateş elitiyse yakar.</summary>
        public void ApplyHitEffects(Health target)
        {
            Poisons(target);
            Burns(target);
        }

        /// <summary>Ateş elitiyse vurulanı yakar (EnemyElite.Burn* değerleriyle).</summary>
        public void Burns(Health target)
        {
            if (target == null || target.IsDead || !TryGetComponent(out EnemyElite elite) || elite.Element != EliteElement.Fire)
                return;
            if (!target.TryGetComponent(out Burn burn))
                burn = target.gameObject.AddComponent<Burn>();
            burn.Apply(EnemyElite.BurnSeconds, EnemyElite.BurnDamage, EnemyElite.BurnTickSeconds, gameObject);
        }

        /// <summary>Tanımı zehirliyse vurulanı zehirler (ör. yarasa ısırığı).</summary>
        public void Poisons(Health target)
        {
            if (definition == null || definition.poisonSeconds <= 0f || target == null || target.IsDead)
                return;
            if (!target.TryGetComponent(out Poison poison))
                poison = target.gameObject.AddComponent<Poison>();
            poison.Apply(definition.poisonSeconds, definition.poisonDamage, definition.poisonTickSeconds, gameObject);
        }

        private void Shoot()
        {
            if (definition.projectile == null)
                return;
            var origin = body.position + attackDirection * MuzzleDistance;
            var arrow = Instantiate(definition.projectile, origin, Quaternion.identity);
            SfxPlayer.Play(SfxId.ArrowShoot, origin);
            if (!arrow.TryGetComponent(out Projectile projectile))
                return;
            var direction = attackDirection;
            projectile.Struck += (target, dealt) =>
            {
                // Ok inene kadar okçu ölmüş olabilir; kalkanla bloklanan ok yakmaz.
                if (this != null && dealt > 0 && !(target.TryGetComponent(out PlayerCombat guard) && guard.Blocks(direction)))
                    ApplyHitEffects(target);
            };
            projectile.Launch(attackDirection, definition.projectileSpeed, definition.attackDamage,
                definition.attackKnockback, Faction.Player, gameObject);
        }

        private void SetWindupVisual(bool active)
        {
            if (directional)
                return;
            if (spriteRenderer != null)
                spriteRenderer.transform.localScale = Vector3.one * (active ? WindupScale : 1f);
        }

        /// <summary>Vurulan düşman (görmese de) saldırganı fark eder.</summary>
        private void OnDamaged(DamageInfo hit, int dealt) => brain?.Alert(Time.time);

        private void OnDied()
        {
            brain?.Kill();
            body.linearVelocity = Vector2.zero;
            SetWindupVisual(false);
        }
    }
}
