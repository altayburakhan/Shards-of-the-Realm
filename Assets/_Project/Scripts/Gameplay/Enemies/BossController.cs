using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss: BossPattern'in kararlarını sahnede uygular. Her saldırıdan önce yerde kırmızı bir uyarı
    /// (koni / daire / çizgi) dolarak belirir; uyarı bitince saldırı iner. Hücum duvara çarparsa boss sersemler.
    /// Can yarının altına inince öfkelenir (uyarılar ve toparlanma kısalır). Geri tepme ve sersemletme işlemez.
    /// Aynı beyin her boss'u sürer (Deli Asker, Dev Minotor); adı, canı ve saldırı değerleri prefab'da ayarlanır. Yönlü kareleri varsa
    /// (SpriteFrameAnimator) aynalanmaz; yönü ve saldırı animasyonunu BossAnimationDriver verir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class BossController : MonoBehaviour
    {
        public const string DisplayName = "Deli Asker";
        public const int DefaultMaxHealth = 500;
        private const float TelegraphMinAlpha = 0.15f;
        private const float TelegraphMaxAlpha = 0.55f;
        private const float StunTiltDegrees = 20f;

        [SerializeField] private string displayName = DisplayName;
        [SerializeField] private BossTuning tuning = new BossTuning();
        [SerializeField] private int maxHealth = DefaultMaxHealth;
        [SerializeField] private float moveSpeed = 1.6f;
        [SerializeField] private float chargeSpeed = 11f;
        [SerializeField] private int slashDamage = 20;
        [SerializeField] private int slamDamage = 25;
        [SerializeField] private int chargeDamage = 30;
        [SerializeField] private float slashArc = 120f;
        [SerializeField] private float knockback = 7f;
        [SerializeField] private float chargeTelegraphLength = 9f;
        [SerializeField] private float chargeTelegraphWidth = 1.4f;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.15f, 0.1f, 1f);
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteRenderer telegraph;

        private readonly List<Health> hits = new List<Health>();
        private Rigidbody2D body;
        private Health health;
        private Vector2 aim = Vector2.down;
        private float telegraphStartedAt;
        private bool chargeHitPlayer;
        private bool directional;

        public event Action<BossAttack> TelegraphStarted;
        public event Action<BossAttack> AttackPerformed;
        public event Action Enraged;
        /// <summary>Hücum bitti; true: duvara çarptı.</summary>
        public event Action<bool> ChargeEnded;

        public BossPattern Pattern { get; private set; }
        public BossTuning Tuning => tuning;
        /// <summary>Can çubuğunda yazan ad.</summary>
        public string Name => displayName;

        /// <summary>Baktığı yön: uyarı, hücum ve toparlanmada nişan yönü; kovalarken yürüdüğü yön.</summary>
        public Vector2 Facing
        {
            get
            {
                var walking = Pattern != null && Pattern.State == BossState.Chase && body != null &&
                              body.linearVelocity.sqrMagnitude > 0.01f;
                return walking ? body.linearVelocity.normalized : aim;
            }
        }
        public BossState State => Pattern?.State ?? BossState.Chase;
        public Transform Target { get; set; }
        public Health Health => health;
        public Vector2 Aim => aim;
        public bool IsTelegraphVisible => telegraph != null && telegraph.enabled;
        /// <summary>Sersemleyince yana yatar (kendi sersemleme animasyonu olan boss'ta kapalı).</summary>
        public bool TiltWhenStunned { get; set; } = true;
        public int SlashDamage => slashDamage;
        public int SlamDamage => slamDamage;
        public int ChargeDamage => chargeDamage;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            health = GetComponent<Health>();
            health.Configure(maxHealth, Faction.Enemy, 0.1f);
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            directional = GetComponent<SpriteFrameAnimator>() != null;
            EnsureTelegraph();
            Pattern = new BossPattern(tuning, Time.time);
        }

        private void OnEnable()
        {
            health.Died += OnDied;
            health.Changed += OnHealthChanged;
        }

        private void OnDisable()
        {
            health.Died -= OnDied;
            health.Changed -= OnHealthChanged;
            if (body != null)
                body.linearVelocity = Vector2.zero;
            HideTelegraph();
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
            if (Pattern.State == BossState.Dead)
                return;

            var hasTarget = Target != null && !(Target.TryGetComponent(out Health targetHealth) && targetHealth.IsDead);
            var toTarget = hasTarget ? (Vector2)Target.position - body.position : Vector2.zero;
            var wasCharging = Pattern.State == BossState.Charging;

            switch (Pattern.Tick(Time.time, toTarget.magnitude, hasTarget))
            {
                case BossEvent.TelegraphStarted:
                    if (toTarget.sqrMagnitude > 0.0001f)
                        aim = toTarget.normalized;
                    ShowTelegraph(Pattern.CurrentAttack);
                    TelegraphStarted?.Invoke(Pattern.CurrentAttack);
                    break;
                case BossEvent.Strike:
                    HideTelegraph();
                    Strike(Pattern.CurrentAttack);
                    break;
                case BossEvent.ChargeStarted:
                    HideTelegraph();
                    chargeHitPlayer = false;
                    AttackPerformed?.Invoke(BossAttack.Charge);
                    break;
            }
            // Süresi doldu (duvara çarpmadan bitti).
            if (wasCharging && Pattern.State != BossState.Charging && Pattern.State != BossState.Dead)
                ChargeEnded?.Invoke(false);

            body.linearVelocity = Pattern.State switch
            {
                BossState.Chase when toTarget.sqrMagnitude > 0.0001f => toTarget.normalized * moveSpeed,
                BossState.Charging => aim * chargeSpeed,
                _ => Vector2.zero,
            };

            UpdateVisuals(toTarget);
        }

        /// <summary>Prefab kurulurken: can çubuğundaki ad ve azami can.</summary>
        public void Configure(string bossName, int bossMaxHealth)
        {
            displayName = bossName;
            maxHealth = Mathf.Max(1, bossMaxHealth);
        }

        /// <summary>Prefab kurulurken: yürüme hızı ve saldırı hasarları.</summary>
        public void ConfigureCombat(float walkSpeed, int slash, int slam, int charge)
        {
            moveSpeed = Mathf.Max(0f, walkSpeed);
            slashDamage = Mathf.Max(0, slash);
            slamDamage = Mathf.Max(0, slam);
            chargeDamage = Mathf.Max(0, charge);
        }

        public float MoveSpeed => moveSpeed;

        /// <summary>Prefab kurulurken: menzil, uyarı süreleri, saldırı sırası.</summary>
        public void SetTuning(BossTuning newTuning)
        {
            tuning = newTuning ?? new BossTuning();
            Pattern = new BossPattern(tuning, Time.time);
        }

        private void Strike(BossAttack attack)
        {
            var origin = body.position;
            var reach = attack == BossAttack.Slash ? tuning.slashReach : tuning.slamReach;
            var arc = attack == BossAttack.Slash ? slashArc : 360f;
            var damage = attack == BossAttack.Slash ? slashDamage : slamDamage;

            MeleeHitScanner.FindTargets(origin, aim, reach, arc, Faction.Player, hits);
            foreach (var target in hits)
            {
                // Yere vuruşta itme yönü merkezden dışarı; kılıçta savurma yönü.
                var direction = attack == BossAttack.Slash ? aim : ((Vector2)target.transform.position - origin).normalized;
                target.TakeDamage(new DamageInfo(damage, direction, knockback, gameObject));
            }

            AttackPerformed?.Invoke(attack);
        }

        private void OnCollisionEnter2D(Collision2D collision) => HandleChargeContact(collision);

        private void OnCollisionStay2D(Collision2D collision) => HandleChargeContact(collision);

        private void HandleChargeContact(Collision2D collision)
        {
            if (Pattern == null || Pattern.State != BossState.Charging)
                return;

            var otherHealth = collision.collider.GetComponentInParent<Health>();
            if (otherHealth != null)
            {
                // Oyuncuya bir hücumda yalnızca bir kez vurur; düşman/diğer canlılar hücumu durdurmaz.
                if (otherHealth.Faction == Faction.Player && !chargeHitPlayer)
                {
                    chargeHitPlayer = true;
                    otherHealth.TakeDamage(new DamageInfo(chargeDamage, aim, knockback * 1.5f, gameObject));
                }
                return;
            }

            // Duvar (ya da sütun): yalnızca hücum yönünde önüne çıktıysa hücum biter ve boss sersemler.
            // (Arkasındaki duvardan uzaklaşırken sersemlemesin.)
            if (HitsHeadOn(collision, aim))
            {
                Pattern.EndCharge(Time.time, hitWall: true);
                body.linearVelocity = Vector2.zero;
                ChargeEnded?.Invoke(true);
            }
        }

        /// <summary>Temas normali hareket yönüne karşı mı (yüzeye önden çarpma)?</summary>
        public static bool IsHeadOn(Vector2 contactNormal, Vector2 moveDirection) =>
            Vector2.Dot(contactNormal, moveDirection.normalized) < -0.5f;

        private static bool HitsHeadOn(Collision2D collision, Vector2 direction)
        {
            for (var i = 0; i < collision.contactCount; i++)
            {
                if (IsHeadOn(collision.GetContact(i).normal, direction))
                    return true;
            }
            return false;
        }

        private void OnHealthChanged(int current, int max)
        {
            if (!Pattern.IsEnraged && current > 0 && current * 2 <= max)
            {
                Pattern.Enrage();
                Enraged?.Invoke();
            }
        }

        private void OnDied()
        {
            Pattern.Kill();
            body.linearVelocity = Vector2.zero;
            HideTelegraph();
        }

        private void EnsureTelegraph()
        {
            if (telegraph != null)
                return;

            var go = new GameObject("Telegraph");
            go.transform.SetParent(transform, false);
            telegraph = go.AddComponent<SpriteRenderer>();
            // Zeminin ve duvarın üstünde, karakterlerin altında.
            telegraph.sortingOrder = 2;
            telegraph.enabled = false;
        }

        private void ShowTelegraph(BossAttack attack)
        {
            telegraphStartedAt = Time.time;
            var t = telegraph.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);

            switch (attack)
            {
                case BossAttack.Slash:
                    telegraph.sprite = TelegraphShapes.Cone(slashArc);
                    t.localScale = Vector3.one * tuning.slashReach;
                    break;
                case BossAttack.Slam:
                    telegraph.sprite = TelegraphShapes.Circle;
                    t.localScale = Vector3.one * tuning.slamReach * 2f;
                    break;
                default:
                    telegraph.sprite = TelegraphShapes.Line;
                    t.localScale = new Vector3(chargeTelegraphLength, chargeTelegraphWidth, 1f);
                    break;
            }

            telegraph.color = WithAlpha(telegraphColor, TelegraphMinAlpha);
            telegraph.enabled = true;
        }

        private void HideTelegraph()
        {
            if (telegraph != null)
                telegraph.enabled = false;
        }

        private void UpdateVisuals(Vector2 toTarget)
        {
            if (telegraph.enabled)
            {
                var duration = Mathf.Max(0.01f, Pattern.CurrentTelegraphSeconds);
                var progress = Mathf.Clamp01((Time.time - telegraphStartedAt) / duration);
                telegraph.color = WithAlpha(telegraphColor, Mathf.Lerp(TelegraphMinAlpha, TelegraphMaxAlpha, progress));
            }

            if (spriteRenderer == null)
                return;

            spriteRenderer.transform.localRotation = Pattern.State == BossState.Stunned && TiltWhenStunned
                ? Quaternion.Euler(0f, 0f, StunTiltDegrees)
                : Quaternion.identity;
            if (!directional && Mathf.Abs(toTarget.x) > 0.05f && Pattern.State == BossState.Chase)
                spriteRenderer.flipX = toTarget.x < 0f;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
