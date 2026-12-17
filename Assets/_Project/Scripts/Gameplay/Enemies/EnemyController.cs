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
    /// Düşmanlar oyuncuyla yoldaşlardan (Allies) kendilerine en yakın olana saldırır.
    /// Yoldaş (MakeAlly; ör. Kemik Kılıcı'nın iskeleti) oyuncunun tarafındadır: en yakın düşmana saldırır, düşman yoksa
    /// oyuncuyu izler; ondan çok uzaklaşırsa (ör. yeni bölüm) yanına ışınlanır.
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
        /// <summary>Hedef bu sıklıkla yeniden seçilir (sn).</summary>
        private const float RetargetSeconds = 0.25f;
        /// <summary>Yoldaş bu kadar birim içindeki düşmanı görür; oyuncuya bu kadar yaklaşınca durur; bundan uzaksa yanına ışınlanır.</summary>
        public const float AllyAggroRange = 8f;
        public const float AllyFollowDistance = 1.6f;
        public const float AllyLeashDistance = 12f;

        /// <summary>
        /// Korku (Kutsal Kılıç): düşman bu kaynaktan kaçması gereken yeri döner (yoksa null); kaçarken saldıramaz.
        /// Oyuncunun eşyası ayarlar.
        /// </summary>
        public static Func<EnemyController, Vector2?> FearSource;

        /// <summary>Ölümsüz mü (iskeletler)?</summary>
        public bool IsUndead => definition != null && definition.undead;

        /// <summary>Oyuncunun tarafındaki yoldaşlar (düşmanlar bunlara da saldırır).</summary>
        public static readonly List<EnemyController> Allies = new List<EnemyController>();

        /// <summary>Sahnede açık bütün düşman denetleyicileri (dost olanlar da; telefondaki otomatik nişan/blok tarar).</summary>
        public static readonly List<EnemyController> Active = new List<EnemyController>();

        /// <summary>Saldırı hazırlanıyorsa inmesine kalan süre (sn); hazırlanmıyorsa -1.</summary>
        public float WindupRemaining => brain != null ? brain.WindupRemaining(Time.time) : -1f;

        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float invulnerabilityAfterHit = 0.15f;

        private readonly List<Health> hits = new List<Health>();
        private readonly RaycastHit2D[] wanderHits = new RaycastHit2D[8];
        private static readonly ContactFilter2D WanderFilter = new ContactFilter2D { useTriggers = true };
        private Rigidbody2D body;
        private Health health;
        private Stagger stagger;
        private EnemyTechnique technique;
        private Vector3 liftBase;
        private bool liftStored;
        private HitFlash flash;
        private bool hunting;
        private bool showingStun;
        private EnemyStateMachine brain;
        private EnemyWander wander;
        private Vector2 attackDirection = Vector2.down;
        private Vector2 facing = Vector2.down;
        private bool seesTarget = true;
        private bool directional;
        private Faction hostile = Faction.Player;
        private Transform owner;
        private int damageOverride = -1;
        private float attackSpeed = 1f;
        private float nextRetarget;
        private float disarmedUntil = float.NegativeInfinity;
        private readonly List<Health> nearby = new List<Health>();

        /// <summary>Saldırı hazırlığı başladı: (saldırı yönü, hazırlık süresi sn).</summary>
        public event Action<Vector2, float> AttackStarted;

        public EnemyDefinition Definition => definition;

        /// <summary>Oyuncunun tarafında mı (yoldaş)?</summary>
        public bool IsAlly => hostile == Faction.Enemy;

        /// <summary>Saldırısının hasarı: yoldaşta verilen, düşmanda tanımdaki.</summary>
        public int AttackDamage => damageOverride >= 0 ? damageOverride : definition.attackDamage;

        /// <summary>Saldırı hızı çarpanı (yoldaşta; hazırlık, toparlanma ve bekleme bununla bölünür).</summary>
        public float AttackSpeed => attackSpeed;

        /// <summary>
        /// Yoldaş yapar: oyuncunun tarafına geçer (düşmanlar ona da saldırır, oyuncunun vuruşları ona değmez), owner'ı izler,
        /// en yakın düşmana saldırır. Can ve hasar verilir.
        /// </summary>
        public void MakeAlly(Transform ownerTransform, int maxHealth, int damage, float speed = 1f, Color? tint = null)
        {
            if (body == null)
                Awake();
            owner = ownerTransform;
            hostile = Faction.Enemy;
            damageOverride = Mathf.Max(0, damage);
            health.Configure(Mathf.Max(1, maxHealth), Faction.Player, invulnerabilityAfterHit);
            health.CountsAsKill = false;
            Hunt();
            SetAttackSpeed(speed);
            if (tint.HasValue)
            {
                if (spriteRenderer != null)
                    spriteRenderer.color = tint.Value;
                if (flash != null)
                    flash.SetBaseColor(tint.Value);
            }
            if (!Allies.Contains(this))
                Allies.Add(this);
        }

        /// <summary>Saldıramaz mı (Pirinç takımı; yürür ama vuruşu inmez)?</summary>
        public bool IsDisarmed => Time.time < disarmedUntil;

        /// <summary>seconds boyunca saldırıları inmez (geç biteni tutulur).</summary>
        public void Disarm(float seconds) => disarmedUntil = Mathf.Max(disarmedUntil, Time.time + Mathf.Max(0f, seconds));

        /// <summary>Saldırı hızını değiştirir (yoldaşın kalkanla artan hızı).</summary>
        public void SetAttackSpeed(float speed)
        {
            speed = Mathf.Max(0.1f, speed);
            if (Mathf.Approximately(speed, attackSpeed) && brain != null)
                return;
            attackSpeed = speed;
            if (definition == null)
                return;
            brain = new EnemyStateMachine(definition.aggroRange, definition.attackRange, WindupSeconds / speed,
                definition.attackRecovery / speed, definition.attackCooldown / speed)
                { Hunting = hunting, EngageDelay = Core.MobileTuning.EnemyEngageDelay };
        }
        public EnemyState State => brain?.State ?? EnemyState.Idle;

        /// <summary>Saldırı hazırlığı (sn): tanımdaki süre, telefonda uzar (MobileTuning; uyarı animasyonu da uzar).</summary>
        private float WindupSeconds => definition.attackWindup * Core.MobileTuning.EnemyWindup;
        public Transform Target { get; set; }

        /// <summary>Baktığı yön: saldırırken saldırı yönü, yürürken yürüdüğü yön, dururken oyuncuya doğru.</summary>
        public Vector2 Facing => facing;

        /// <summary>Varsa duvarları dolanarak oyuncuya gider; yoksa dümdüz yürür (ör. Sandbox).</summary>
        public INavigationProvider Navigation { get; set; }

        /// <summary>Uçan düşman çukurların üstünden geçer.</summary>
        public bool IsFlying => definition != null && definition.flying;

        public bool IsStunned => stagger != null && stagger.IsStunned;

        /// <summary>Bütün düşmanların hızına uygulanan çarpan (ör. Ametist Kılıç uçanları yavaşlatır); oyuncunun eşyası ayarlar.</summary>
        public static Func<EnemyController, float> SpeedModifier;

        /// <summary>Yürüme hızı: tanımdaki hız, yavaşken (Chill) azalır; telefonda düşmanlar biraz yavaş (MobileTuning).</summary>
        public float MoveSpeed => definition.moveSpeed * Chill.SpeedFactorOf(this) * Root.SpeedFactorOf(this) *
                                  (SpeedModifier != null ? SpeedModifier(this) : 1f) *
                                  (IsAlly ? 1f : Core.MobileTuning.EnemySpeed);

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

        /// <summary>
        /// Bölüm ilerledikçe güçlenen düşman: azami canı bu katına çıkar. Ortak tanım bozulmaz; düşman tanımın kendine özel
        /// bir kopyasını kullanır (elit olursa onun değerleri bu kopyanın üstüne işler).
        /// </summary>
        public void ScaleHealth(float multiplier)
        {
            if (definition == null || Mathf.Approximately(multiplier, 1f))
                return;
            var copy = Instantiate(definition);
            copy.maxHealth = Mathf.Max(1, Mathf.RoundToInt(definition.maxHealth * multiplier));
            DestroyScaled();
            scaledDefinition = copy;
            SetDefinition(copy);
        }

        /// <summary>
        /// Bölüm kuralı (Kan Ayı): saldırı hasarı ve yürüme hızı bu katlara çıkar. ScaleHealth gibi tanımın özel kopyasına işler.
        /// </summary>
        public void Empower(float damageMultiplier, float speedMultiplier)
        {
            if (definition == null || (Mathf.Approximately(damageMultiplier, 1f) && Mathf.Approximately(speedMultiplier, 1f)))
                return;
            var copy = Instantiate(definition);
            copy.attackDamage = Mathf.Max(1, Mathf.RoundToInt(definition.attackDamage * damageMultiplier));
            copy.techniqueDamage = Mathf.RoundToInt(definition.techniqueDamage * damageMultiplier);
            copy.moveSpeed = definition.moveSpeed * speedMultiplier;
            DestroyScaled();
            scaledDefinition = copy;
            SetDefinition(copy);
        }

        private EnemyDefinition scaledDefinition;

        private void DestroyScaled()
        {
            if (scaledDefinition == null)
                return;
            if (Application.isPlaying)
                Destroy(scaledDefinition);
            else
                DestroyImmediate(scaledDefinition);
            scaledDefinition = null;
        }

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
            technique = GetComponent<EnemyTechnique>();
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
                WindupSeconds, definition.attackRecovery, definition.attackCooldown)
                { Hunting = hunting, EngageDelay = Core.MobileTuning.EnemyEngageDelay };
            health.Configure(definition.maxHealth, Faction.Enemy, invulnerabilityAfterHit);
            health.SetVoice(definition.hurtSound, definition.deathSound);
            ApplyDamageTypes();
            if (spriteRenderer != null && definition.sprite != null)
                spriteRenderer.sprite = definition.sprite;
            // Aynı çizimi paylaşan türler (ör. bombacı goblin) gövde rengiyle ayrılır. Renk gövdeye de yazılır: HitFlash
            // bundan sonra uyanırsa dinlenme rengini gövdeden alır, önce uyandıysa SetBaseColor ile.
            if (spriteRenderer != null)
                spriteRenderer.color = definition.tint;
            if (flash != null)
                flash.SetBaseColor(definition.tint);
        }

        /// <summary>Saldırısının hasar tipi (EnemyDamageTable; tabloda yoksa fiziksel).</summary>
        public DamageType AttackType => definition != null ? EnemyDamageTable.AttackTypeOf(definition.id) : DamageType.Physical;

        /// <summary>Türün (ve elitse elementinin) dirençlerini yazar.</summary>
        public void ApplyDamageTypes()
        {
            if (definition == null)
                return;
            var elite = TryGetComponent(out EnemyElite eliteComponent) ? eliteComponent.Element : Core.EliteElement.None;
            EnemyDamageTable.ApplyTo(gameObject, definition.id, elite);
        }

        private void OnEnable()
        {
            Active.Add(this);
            GetComponent<Health>().Died += OnDied;
            GetComponent<Health>().Damaged += OnDamaged;
        }

        private void OnDestroy()
        {
            Allies.Remove(this);
            DestroyScaled();
        }

        private void OnDisable()
        {
            Active.Remove(this);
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
            advancing = false;
            if (brain == null || brain.State == EnemyState.Dead)
                return;

            if (stagger != null && stagger.IsStaggered)
            {
                brain.Interrupt(Time.time);
                if (technique != null && technique.Busy)
                    technique.Cancel();
                SetWindupVisual(false);
                return;
            }

            // Özel hamle sürüyor (SHA-282): hareketi o yönetir.
            if (technique != null && technique.Busy)
                return;

            if (Time.time >= nextRetarget)
            {
                nextRetarget = Time.time + RetargetSeconds;
                ChooseTarget();
            }
            if (IsAlly && FollowOwner())
                return;
            if (!IsAlly && Flee())
                return;

            var hasTarget = Target != null && !(Target.TryGetComponent(out Health targetHealth) && targetHealth.IsDead);
            var toTarget = hasTarget ? (Vector2)Target.position - body.position : Vector2.zero;

            // Görüş yalnızca gerektiğinde sorulur: fark etmek için (beklerken) ve okçunun atışı için.
            var distance = toTarget.magnitude;
            var needsSight = hasTarget && distance <= definition.aggroRange * EnemyStateMachine.LeashMultiplier &&
                             (brain.State == EnemyState.Idle || definition.ranged);
            var canSee = !needsSight || CanSee(toTarget);
            seesTarget = canSee;

            // Gizlenen hedef (Gölge takımı): beklerken daha geç fark edilir, okçu yeni ok atamaz.
            IStealth stealth = null;
            if (hasTarget)
                Target.TryGetComponent(out stealth);
            if (stealth != null && brain.State == EnemyState.Idle && stealth.AwarenessScale > 0f)
                distance /= stealth.AwarenessScale;
            var mayShoot = !definition.ranged || (canSee && (stealth == null || !stealth.HiddenFromRanged));

            var previous = brain.State;
            brain.TimeMultiplier = AttackSlow.TimeMultiplierOf(this);
            var attackLands = brain.Tick(Time.time, distance, hasTarget, canSee, mayShoot);

            if (brain.State == EnemyState.Windup && previous != EnemyState.Windup)
            {
                if (toTarget.sqrMagnitude > 0f)
                    attackDirection = toTarget.normalized;
                AttackStarted?.Invoke(attackDirection, WindupSeconds);
            }

            if (brain.State == EnemyState.Idle && previous != EnemyState.Idle)
                wander?.Restart(body.position, Time.time);

            // Kovalarken koşullar uyarsa özel hamle başlar (SHA-282).
            if (technique != null && !IsAlly && hasTarget && brain.State == EnemyState.Chase && !IsDisarmed &&
                technique.TryBegin(Target, toTarget, toTarget.magnitude))
            {
                body.linearVelocity = Vector2.zero;
                UpdateFacing(toTarget);
                return;
            }

            if (brain.WantsToMove)
            {
                advancing = toTarget.sqrMagnitude > 0f && !(seesTarget && HoldsPosition(distance));
                var direction = advancing ? ChaseDirection(toTarget) : Vector2.zero;
                body.linearVelocity = advancing ? QueueStep(direction) * MoveSpeed : Vector2.zero;
            }
            else if (brain.State == EnemyState.Idle && wander != null)
                body.linearVelocity = wander.Tick(Time.time, body.position, canWander ??= CanWander) *
                                      (MoveSpeed * EnemyWander.SpeedFraction);
            else
                body.linearVelocity = Vector2.zero;

            if (attackLands && !IsDisarmed)
                PerformAttack();

            UpdateFacing(toTarget);
            SetWindupVisual(brain.State == EnemyState.Windup);
            // Dolaşırken yürüdüğü yöne, yoksa oyuncuya bakar.
            var look = brain.State == EnemyState.Idle ? body.linearVelocity : toTarget;
            if (!directional && spriteRenderer != null && Mathf.Abs(look.x) > 0.05f)
                spriteRenderer.flipX = look.x < 0f;
        }

        /// <summary>
        /// Yoldaş: en yakın canlı düşman (AllyAggroRange içinde). Düşman: oyuncu ya da yoldaşlardan en yakını.
        /// </summary>
        public void ChooseTarget()
        {
            if (body == null)
                return;
            var position = body.position;
            if (IsAlly)
            {
                MeleeHitScanner.FindTargets(position, Vector2.right, AllyAggroRange, 360f, Faction.Enemy, nearby);
                Transform best = null;
                var bestDistance = float.MaxValue;
                foreach (var candidate in nearby)
                {
                    var distance = Vector2.Distance(candidate.transform.position, position);
                    if (!candidate.IsDead && distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = candidate.transform;
                    }
                }
                Target = best;
                return;
            }
            if (Allies.Count == 0)
                return;
            if (Target == null || !Target.CompareTag("Player"))
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                    Target = player.transform;
            }
            var chosen = Target;
            var chosenDistance = chosen != null ? Vector2.Distance(chosen.position, position) : float.MaxValue;
            foreach (var ally in Allies)
            {
                if (ally == null || ally.health == null || ally.health.IsDead)
                    continue;
                var distance = Vector2.Distance(ally.body.position, position);
                if (distance < chosenDistance)
                {
                    chosenDistance = distance;
                    chosen = ally.transform;
                }
            }
            Target = chosen;
        }

        /// <summary>Korkuyorsa (FearSource) kaynağın tersine kaçar, saldırmaz (true).</summary>
        public bool Flee()
        {
            var source = FearSource?.Invoke(this);
            if (!source.HasValue || body == null || brain == null)
                return false;
            var away = body.position - source.Value;
            if (away.sqrMagnitude < 0.0001f)
                away = Vector2.down;
            brain.Interrupt(Time.time);
            body.linearVelocity = away.normalized * MoveSpeed;
            UpdateFacing(away);
            SetWindupVisual(false);
            if (!directional && spriteRenderer != null && Mathf.Abs(away.x) > 0.05f)
                spriteRenderer.flipX = away.x < 0f;
            return true;
        }

        /// <summary>Yoldaşın hedefi yoksa sahibini izler (true); çok uzaklaşmışsa yanına ışınlanır.</summary>
        private bool FollowOwner()
        {
            if (Target != null || owner == null)
                return false;
            var toOwner = (Vector2)owner.position - body.position;
            if (toOwner.magnitude > AllyLeashDistance)
            {
                var near = (Vector2)owner.position + UnityEngine.Random.insideUnitCircle.normalized * 0.8f;
                body.position = near;
                transform.position = near;
                toOwner = (Vector2)owner.position - near;
            }
            brain.Interrupt(Time.time);
            body.linearVelocity = toOwner.magnitude > AllyFollowDistance ? toOwner.normalized * MoveSpeed : Vector2.zero;
            UpdateFacing(toOwner);
            SetWindupVisual(false);
            if (!directional && spriteRenderer != null && Mathf.Abs(body.linearVelocity.x) > 0.05f)
                spriteRenderer.flipX = body.linearVelocity.x < 0f;
            return true;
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
        /// <summary>CanWander'ın tek seferlik delegesi: yöntem adı her fizik adımında yeni delege (çöp) üretiyordu.</summary>
        private System.Func<Vector2, Vector2, bool> canWander;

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

        /// <summary>Kendisinden toTarget kadar ötedeki noktayla arasında duvar yok mu.</summary>
        public bool HasLineTo(Vector2 toTarget) => CanSee(toTarget);

        /// <summary>Saldırdığı taraf (oyuncu; yoldaşsa düşmanlar).</summary>
        public Faction HostileFaction => hostile;

        /// <summary>Özel hamlenin saldırı klibi (EnemyTechnique): o yöne bakar, klibi windup sürede oynatır.</summary>
        public void PlayAttack(Vector2 direction, float windupSeconds)
        {
            if (direction.sqrMagnitude > 0.0001f)
            {
                attackDirection = direction.normalized;
                facing = attackDirection;
            }
            AttackStarted?.Invoke(attackDirection, windupSeconds);
            if (!directional && spriteRenderer != null && Mathf.Abs(attackDirection.x) > 0.05f)
                spriteRenderer.flipX = attackDirection.x < 0f;
        }

        /// <summary>Gövde çizimini yerden kaldırır (sıçrama; birim). 0: yerinde.</summary>
        public void SetLift(float height)
        {
            if (spriteRenderer == null)
                return;
            var t = spriteRenderer.transform;
            if (t == transform)
                return;
            if (!liftStored)
            {
                liftBase = t.localPosition;
                liftStored = true;
            }
            t.localPosition = liftBase + Vector3.up * height;
        }

        /// <summary>Tanımının mermisini direction yönünde atar (hasar: saldırı hasarı × damageScale).</summary>
        public void ShootProjectile(Vector2 direction, float damageScale)
        {
            if (definition.projectile == null || direction.sqrMagnitude < 0.0001f)
                return;
            direction = direction.normalized;
            var origin = body.position + direction * MuzzleDistance;
            var arrow = Instantiate(definition.projectile, origin, Quaternion.identity);
            SfxPlayer.Play(SfxId.ArrowShoot, origin, 0.7f);
            if (!arrow.TryGetComponent(out Projectile projectile))
                return;
            projectile.Struck += (target, dealt) =>
            {
                if (this != null && dealt > 0 && !(target.TryGetComponent(out PlayerCombat guard) && guard.Blocks(direction)))
                    ApplyHitEffects(target);
            };
            projectile.Type = AttackType;
            projectile.Launch(direction, definition.projectileSpeed,
                Mathf.Max(1, Mathf.RoundToInt(AttackDamage * damageScale)), definition.attackKnockback, hostile, gameObject);
        }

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

        /// <summary>
        /// Yol bulucuyla mı gitmeli: uzaktaysa ya da yakın ama gövdesinin genişliğiyle düz yolu duvara takılıyorsa (dar tünel
        /// ağzında köşeye yüklenip sıkışmasın; SHA-6).
        /// </summary>
        public static bool ShouldNavigate(float distance, bool straightPathClear) =>
            distance > DirectApproachDistance || !straightPathClear;

        private Vector2 ChaseDirection(Vector2 toTarget)
        {
            var distance = toTarget.magnitude;
            if (Navigation != null &&
                ShouldNavigate(distance, distance > DirectApproachDistance ||
                                         LineOfSight.IsWideClear(body.position, body.position + toTarget, BodyRadius * 0.9f)) &&
                Navigation.TryGetDirection(body.position, out var direction))
                return direction;

            return toTarget.normalized;
        }

        /// <summary>Sıra beklerken önündeki yoldaşına bu kadar yakınsa durur (birim).</summary>
        private const float QueueProbe = 0.2f;
        /// <summary>Bu kadar sn bekleyip öndeki ilerlemezse (ör. tünele sığmayan iri düşman) kısa süre ittirir.</summary>
        public const float MaxQueueSeconds = 1f;
        private const float QueuePushSeconds = 0.5f;

        private static readonly RaycastHit2D[] QueueHits = new RaycastHit2D[8];
        private static readonly ContactFilter2D QueueFilter = new ContactFilter2D { useTriggers = false };
        private bool advancing;
        private static int queueCounter;
        /// <summary>Oyuncuya eşit uzaklıktaki iki düşmandan önce doğan önde sayılır (ikisi birden beklemesin).</summary>
        private readonly int queueOrder = ++queueCounter;
        private float queuedSince = -1f;
        private float queuePushUntil = float.NegativeInfinity;
        private CircleCollider2D bodyCircle;

        /// <summary>Önündeki yoldaşın yanından geçerken yürüdüğü yönden bu kadar derece sapar.</summary>
        private const float FlankAngle = 60f;
        /// <summary>Seçtiği yandan bu kadar sn döner (her karede yan değiştirip titremesin).</summary>
        private const float FlankCommitSeconds = 0.35f;
        private int flankSide = 1;
        private float flankUntil = float.NegativeInfinity;

        /// <summary>
        /// Bu karede yürüyeceği yön (SHA-6, SHA-117). Tam önünde oyuncuya ondan daha yakın bir yoldaşı varsa:
        /// yanında yer varsa yandan dolanır (açık alanda tek sıra "konga treni" olmasın, oyuncuyu sarsınlar); iki yanı da
        /// duvar ya da yoldaşla kapalıysa (dar tünel) öndeki ilerliyorsa sırasını bekler, duruyorsa ittirir.
        /// </summary>
        private Vector2 QueueStep(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return direction;
            direction.Normalize();
            if (Time.time < flankUntil && TryFlank(direction, flankSide, out var committed))
            {
                queuedSince = -1f;
                return committed;
            }
            var ahead = AllyAhead(direction);
            if (ahead == null)
            {
                queuedSince = -1f;
                return direction;
            }
            var preferred = PreferredFlankSide(direction, ahead);
            if (TryFlank(direction, preferred, out var flank) || TryFlank(direction, preferred = -preferred, out flank))
            {
                flankSide = preferred;
                flankUntil = Time.time + FlankCommitSeconds;
                queuedSince = -1f;
                return flank;
            }
            if (!ahead.advancing)
            {
                queuedSince = -1f;
                return direction;
            }
            return WaitsInLine() ? Vector2.zero : direction;
        }

        /// <summary>
        /// Sıra bekleme (SHA-6): iki düşman dar tünel ağzına aynı anda yüklenip birbirini duvar köşelerine sıkıştırıyor,
        /// ikisi de giremiyordu; arkadaki bekler. Öndeki 1 sn içinde ilerlemezse kısa süre ittirir (öndeki tünele sığmayan iri
        /// bir düşmansa sonsuza dek beklemesin).
        /// </summary>
        private bool WaitsInLine()
        {
            if (Time.time < queuePushUntil)
            {
                queuedSince = -1f;
                return false;
            }
            if (queuedSince < 0f)
                queuedSince = Time.time;
            else if (Time.time - queuedSince > MaxQueueSeconds)
            {
                queuedSince = -1f;
                queuePushUntil = Time.time + QueuePushSeconds;
                return false;
            }
            return true;
        }

        /// <summary>Yürüdüğü yönde, ona değecek kadar yakında ve oyuncuya ondan daha yakın yoldaşı (yoksa null).</summary>
        private EnemyController AllyAhead(Vector2 direction)
        {
            var count = Physics2D.CircleCast(BodyCenter, BodyRadius * 0.95f, direction, QueueFilter, QueueHits, QueueProbe);
            var myRank = float.NaN;
            for (var i = 0; i < count; i++)
            {
                var other = QueueHits[i].rigidbody != null ? QueueHits[i].rigidbody.GetComponent<EnemyController>() : null;
                if (other == null || other == this || other.hostile != hostile ||
                    other.brain == null || other.brain.State == EnemyState.Dead ||
                    Vector2.Dot(other.body.position - body.position, direction) <= 0f)
                    continue;
                if (float.IsNaN(myRank))
                    myRank = QueueRank(body.position);
                var theirRank = QueueRank(other.body.position);
                if (theirRank < myRank || (Mathf.Approximately(theirRank, myRank) && other.queueOrder < queueOrder))
                    return other;
            }
            return null;
        }

        /// <summary>Öndekinin boşta kalan yanı (+1 sağ, -1 sol); tam arkasındaysa doğuş sırasına göre (sıra iki yana açılır).</summary>
        private int PreferredFlankSide(Vector2 direction, EnemyController ahead)
        {
            var right = new Vector2(direction.y, -direction.x);
            var lateral = Vector2.Dot(ahead.body.position - body.position, right);
            if (Mathf.Abs(lateral) > 0.02f)
                return lateral > 0f ? -1 : 1;
            return (queueOrder & 1) == 0 ? 1 : -1;
        }

        /// <summary>Bu yandan (FlankAngle sapmayla) duvara ve başka bir yoldaşa takılmadan geçebilir mi?</summary>
        private bool TryFlank(Vector2 direction, int side, out Vector2 flank)
        {
            var right = new Vector2(direction.y, -direction.x);
            var angle = FlankAngle * Mathf.Deg2Rad;
            flank = (direction * Mathf.Cos(angle) + right * (side * Mathf.Sin(angle))).normalized;
            var from = BodyCenter;
            if (!LineOfSight.IsWideClear(from, from + flank * (BodyRadius * 2f + QueueProbe), BodyRadius * 0.95f))
                return false;
            var count = Physics2D.CircleCast(from, BodyRadius * 0.95f, flank, QueueFilter, QueueHits, QueueProbe);
            for (var i = 0; i < count; i++)
            {
                var other = QueueHits[i].rigidbody != null ? QueueHits[i].rigidbody.GetComponent<EnemyController>() : null;
                if (other != null && other != this && other.hostile == hostile &&
                    Vector2.Dot(other.body.position - body.position, flank) > 0f)
                    return false;
            }
            return true;
        }

        /// <summary>Sıradaki yeri: oyuncuya yürüme adımı (yol bulucu varsa), eşitse düz mesafe; küçük olan öndedir.</summary>
        private float QueueRank(Vector2 position)
        {
            var straight = Target != null ? Vector2.Distance(position, Target.position) : 0f;
            return Navigation != null && Navigation.TryGetSteps(position, out var steps)
                ? steps + Mathf.Min(straight, 999f) * 0.001f
                : straight;
        }

        /// <summary>Çarpışma çemberinin dünyadaki merkezi (kök konumdan biraz aşağıda olabilir).</summary>
        private Vector2 BodyCenter
        {
            get
            {
                if (bodyCircle == null && !TryGetComponent(out bodyCircle))
                    return body.position;
                return body.position + (Vector2)Vector3.Scale(bodyCircle.offset, transform.lossyScale);
            }
        }

        private float bodyRadius = -1f;

        /// <summary>Gövdenin dünya biriminde yarıçapı (çarpışma çemberi; yoksa küçük bir varsayılan).</summary>
        private float BodyRadius
        {
            get
            {
                if (bodyRadius < 0f)
                    bodyRadius = TryGetComponent(out CircleCollider2D circle) && !circle.isTrigger
                        ? circle.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y))
                        : 0.25f;
                return bodyRadius;
            }
        }

        private void PerformAttack()
        {
            // Bombacı: yakın dövüş yerine patlar.
            if (TryGetComponent(out EnemyBomb bomb))
            {
                bomb.Explode();
                return;
            }
            // Nekromant: vurmak yerine iskelet diriltir.
            if (TryGetComponent(out EnemyNecromancer necromancer))
            {
                necromancer.Summon();
                return;
            }
            if (definition.ranged)
            {
                Shoot();
                return;
            }

            SfxPlayer.Play(SfxId.EnemySwing, body.position);
            MeleeHitScanner.FindTargets(body.position, attackDirection, definition.attackRange + AttackReachBonus,
                AttackArc, hostile, hits);

            foreach (var target in hits)
            {
                var blocked = target.TryGetComponent(out PlayerCombat guard) && guard.Blocks(attackDirection);
                var dealt = target.TakeDamage(new DamageInfo(AttackDamage, attackDirection, definition.attackKnockback, gameObject)
                    .WithType(AttackType));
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
            projectile.Type = AttackType;
            projectile.Launch(attackDirection, definition.projectileSpeed, AttackDamage,
                definition.attackKnockback, hostile, gameObject);
        }

        private void SetWindupVisual(bool active)
        {
            if (directional)
                return;
            if (spriteRenderer != null)
                spriteRenderer.transform.localScale = Vector3.one * (active ? WindupScale : 1f);
        }

        /// <summary>
        /// Vurulan düşman (görmese de) saldırganı fark eder; oyuncu tarafından vurulduysa savaş gürültüsü çıkar:
        /// çevresindeki (EnemyBalance.noiseRadius) düşmanlar, duvar arkasında olsalar da gelip dövüşe katılır.
        /// </summary>
        private void OnDamaged(DamageInfo hit, int dealt)
        {
            brain?.Alert(Time.time);
            if (!IsAlly && hit.Source != null && hit.Source.GetComponentInParent<Health>() is Health attacker &&
                attacker.Faction == Faction.Player)
                MakeNoise(body != null ? body.position : (Vector2)transform.position, EnemyBalance.Current.noiseRadius,
                    EnemyBalance.Current.noiseAlertSeconds);
        }

        private static readonly List<Collider2D> NoiseHits = new List<Collider2D>();
        private static readonly ContactFilter2D NoiseFilter = new ContactFilter2D { useTriggers = true };

        /// <summary>Savaş gürültüsü: radius içindeki düşmanlar (yoldaşlar hariç) seconds boyunca oyuncuyu arar. Uyarılan sayısı.</summary>
        public static int MakeNoise(Vector2 position, float radius, float seconds)
        {
            if (radius <= 0f)
                return 0;
            NoiseHits.Clear();
            Physics2D.OverlapCircle(position, radius, NoiseFilter, NoiseHits);
            var alerted = 0;
            foreach (var collider in NoiseHits)
            {
                var enemy = collider.GetComponentInParent<EnemyController>();
                if (enemy == null || enemy.IsAlly || enemy.brain == null || enemy.State == EnemyState.Dead ||
                    enemy.alertedBy == noiseFrame)
                    continue;
                enemy.alertedBy = noiseFrame;
                enemy.brain.Alert(Time.time, seconds);
                alerted++;
            }
            noiseFrame++;
            return alerted;
        }

        private static int noiseFrame = 1;
        private int alertedBy;

        private void OnDied()
        {
            if (technique != null)
                technique.Cancel();
            brain?.Kill();
            body.linearVelocity = Vector2.zero;
            SetWindupVisual(false);
        }
    }
}
