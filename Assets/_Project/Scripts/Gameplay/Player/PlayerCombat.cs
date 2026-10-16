using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Warrior savaşı: kılıç saldırısı, kalkanla blok ve Kalkan Darbesi.
    /// Saldırılar nişan yönüne yapılır. Kılıç vuruşu, görünen kılıcın namlusunun savrulurken süpürdüğü alana iner
    /// (anında koni değil); Kalkan Darbesi önündeki koniye anında iner.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerCombat : MonoBehaviour, IIncomingDamageFilter
    {
        [Header("Kılıç")]
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float attackCooldown = 0.35f;
        [SerializeField] private float attackRange = 1.1f;
        [SerializeField] private float attackArc = 120f;
        [Tooltip("Kılıç namlusunun vuruş kutusu genişliği (birim).")]
        [SerializeField] private float bladeWidth = 0.45f;
        [Tooltip("Namlunun oyuncuya en yakın noktası (birim); uç attackRange'dedir.")]
        [SerializeField] private float bladeHilt = 0.1f;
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
        [SerializeField] private float swingVisualSeconds = 0.15f;
        [SerializeField] private float swingRadius = 0.6f;
        [SerializeField] private float bashVisualSeconds = 0.2f;

        private readonly List<Health> hits = new List<Health>();
        private readonly List<Health> swingHits = new List<Health>();
        private readonly List<Health> bladeHits = new List<Health>();
        private readonly List<float> sweepSamples = new List<float>();
        private bool swingActive;
        private float swingSweptT;
        private int swingDamage;
        private bool swingCritical;
        private PlayerMovement movement;
        private Cooldown attackTimer;
        private Cooldown bashTimer;
        private float swingStartedAt = float.NegativeInfinity;
        private float swingAimAngle;
        private float bashVisualUntil = float.NegativeInfinity;
        private Vector2 aim;
        private bool hasAim;

        // Yükseltmelerle değişen değerler (temel değerler yukarıdaki serileştirilmiş alanlarda kalır).
        private float effectiveDamage = -1f;
        private float effectiveBlockReduction = -1f;
        private float critChance;

        /// <summary>Kritik vuruşta hasar çarpanı.</summary>
        public const float CritMultiplier = 2f;

        public bool IsBlocking { get; private set; }

        /// <summary>Önden gelen bir vuruş bloklandı (Karşı Saldırı dinler).</summary>
        public event System.Action Blocked;
        /// <summary>Oyuncunun vuruşu bir düşmanı öldürdü (Kana Kana dinler).</summary>
        public event System.Action<Health> Killed;

        /// <summary>Sonraki kılıç vuruşunun hasar çarpanı; vuruşta tüketilir (1 = normal).</summary>
        public float PendingAttackMultiplier { get; set; } = 1f;

        /// <summary>Saldırı, Kalkan Darbesi ve blok yönü: fare/sağ çubuk; hiç verilmediyse yürüme yönü.</summary>
        public Vector2 Aim => hasAim ? aim : movement.Facing;

        public bool IsSwinging => Time.time < swingStartedAt + swingVisualSeconds;
        public bool IsShowingBash => Time.time < bashVisualUntil;
        public float SwingVisualSeconds => swingVisualSeconds;
        public float SwingArc => attackArc;

        public int BaseAttackDamage => attackDamage;
        public float BaseBlockReduction => blockReduction;
        public float BaseBashCooldown => bashCooldown;
        public float AttackDamage => effectiveDamage >= 0f ? effectiveDamage : attackDamage;
        public float BlockReduction => effectiveBlockReduction >= 0f ? effectiveBlockReduction : blockReduction;
        public float CritChance => critChance;
        public float AttackCooldownSeconds => AttackTimer.Duration;
        public float BashCooldownSeconds => BashTimer.Duration;
        public bool LastHitWasCritical { get; private set; }

        /// <summary>Yükseltmelerden gelen değerleri uygular (PlayerUpgrades çağırır).</summary>
        public void ApplyStats(float damage, float attackSpeed, float crit, float block, float bashCooldownSeconds)
        {
            effectiveDamage = Mathf.Max(0f, damage);
            effectiveBlockReduction = Mathf.Clamp01(block);
            critChance = Mathf.Clamp01(crit);
            attackTimer = new Cooldown(attackCooldown / Mathf.Max(0.1f, attackSpeed));
            bashTimer = new Cooldown(bashCooldownSeconds);
        }
        public int LastHitCount { get; private set; }
        public float BashCooldownRemaining => BashTimer.Remaining(Time.time);
        public float AttackCooldownRemaining => AttackTimer.Remaining(Time.time);

        private Cooldown AttackTimer => attackTimer ??= new Cooldown(attackCooldown);
        private Cooldown BashTimer => bashTimer ??= new Cooldown(bashCooldown);

        public void SetVisuals(SpriteRenderer swing, SpriteRenderer shield)
        {
            swingVisual = swing;
            shieldVisual = shield;
        }

        /// <summary>Nişan yönünü ayarlar (sıfır yön yok sayılır). Karakter de bu yöne bakar.</summary>
        public void SetAim(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;

            aim = direction.normalized;
            hasAim = true;
            movement.SetLook(aim);
        }

        /// <summary>Saldırı yapıldıysa true (bekleme süresindeyse veya bloklarken false).</summary>
        public bool TryAttack()
        {
            if (IsBlocking || !AttackTimer.TryUse(Time.time))
                return false;

            ShowSwing();
            LastHitWasCritical = critChance > 0f && Random.value < critChance;
            swingDamage = Mathf.RoundToInt(AttackDamage * PendingAttackMultiplier * (LastHitWasCritical ? CritMultiplier : 1f));
            swingCritical = LastHitWasCritical;
            PendingAttackMultiplier = 1f;

            // Vuruşlar savurma boyunca, namlu düşmanın üstünden geçtiği anda iner.
            swingActive = true;
            swingSweptT = 0f;
            swingHits.Clear();
            LastHitCount = 0;
            HitBladeAt(0f);
            return true;
        }

        /// <summary>Kalkan Darbesi yalnızca kalkan tutulurken yapılır (sağ tık basılıyken sol tık).</summary>
        public bool CanShieldBash => IsBlocking && BashTimer.IsReady(Time.time);

        public bool TryShieldBash()
        {
            if (!IsBlocking || !BashTimer.TryUse(Time.time))
                return false;

            bashVisualUntil = Time.time + bashVisualSeconds;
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
            if (!IsBlocking || !MeleeMath.IsFrontal(Aim, hit.Direction, blockArc))
                return hit;

            Blocked?.Invoke();
            return MeleeMath.ApplyBlock(hit, Aim, BlockReduction, blockArc);
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            if (swingVisual != null)
                swingVisual.enabled = false;
        }

        private void OnDisable()
        {
            swingActive = false;
            if (movement != null)
                SetBlocking(false);
            if (swingVisual != null)
                swingVisual.enabled = false;
            if (shieldVisual != null)
                shieldVisual.enabled = false;
        }

        private void Update()
        {
            UpdateSwingVisual();
            UpdateSwingHits();

            if (shieldVisual != null)
            {
                // Blokta kalkan önde durur; Kalkan Darbesi'nde ileri itilir.
                var bashing = IsShowingBash;
                shieldVisual.enabled = IsBlocking || bashing;
                shieldVisual.transform.localPosition = Aim * (bashing ? 0.7f : 0.35f);
            }
        }

        private void UpdateSwingVisual()
        {
            if (swingVisual == null)
                return;

            if (!IsSwinging)
            {
                swingVisual.enabled = false;
                return;
            }

            var t = (Time.time - swingStartedAt) / swingVisualSeconds;
            var angle = AimMath.SwingAngle(swingAimAngle, attackArc, t);
            swingVisual.transform.localPosition = AimMath.FromAngle(angle) * swingRadius;
            // Kılıç sprite'ı yukarıyı gösterir; dışa bakması için açıdan 90 derece çıkarılır.
            swingVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            swingVisual.enabled = true;
        }

        private void UpdateSwingHits()
        {
            if (!swingActive)
                return;

            var t = Mathf.Clamp01((Time.time - swingStartedAt) / swingVisualSeconds);
            AimMath.SweepSamples(swingSweptT, t, attackArc, 10f, sweepSamples);
            foreach (var sample in sweepSamples)
                HitBladeAt(sample);
            swingSweptT = t;
            if (t >= 1f)
                swingActive = false;
        }

        /// <summary>Savurmanın t anındaki namlu kutusuna değen ve bu savurmada henüz vurulmamış düşmanlara vurur.</summary>
        private void HitBladeAt(float t)
        {
            var origin = (Vector2)transform.position;
            var angle = AimMath.SwingAngle(swingAimAngle, attackArc, t);
            var direction = AimMath.FromAngle(angle);
            var length = Mathf.Max(0.05f, attackRange - bladeHilt);
            var center = origin + direction * (bladeHilt + length * 0.5f);

            bladeHits.Clear();
            MeleeHitScanner.FindTargetsInBox(center, new Vector2(length, bladeWidth), angle, Faction.Enemy, bladeHits);
            foreach (var target in bladeHits)
            {
                if (swingHits.Contains(target))
                    continue;
                swingHits.Add(target);
                ApplyHit(target, origin, swingDamage, attackKnockback, 0f, swingCritical);
                LastHitCount++;
            }
        }

        private int Strike(int damage, float range, float arc, float knockback, float stunSeconds, bool critical = false)
        {
            var origin = (Vector2)transform.position;
            MeleeHitScanner.FindTargets(origin, Aim, range, arc, Faction.Enemy, hits);

            foreach (var target in hits)
                ApplyHit(target, origin, damage, knockback, stunSeconds, critical);

            return hits.Count;
        }

        private void ApplyHit(Health target, Vector2 origin, int damage, float knockback, float stunSeconds, bool critical)
        {
            var direction = (Vector2)target.transform.position - origin;
            var wasAlive = !target.IsDead;
            target.TakeDamage(new DamageInfo(damage, direction, knockback, gameObject, critical));
            if (wasAlive && target.IsDead)
                Killed?.Invoke(target);

            if (stunSeconds > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(direction.normalized * knockback, 0.15f, stunSeconds);
        }

        private void ShowSwing()
        {
            swingStartedAt = Time.time;
            swingAimAngle = AimMath.Angle(Aim);
            UpdateSwingVisual();
        }

        private void OnDrawGizmosSelected()
        {
            // Savurmanın başı, ortası ve sonundaki namlu kutuları.
            Gizmos.color = Color.red;
            var aimAngle = AimMath.Angle(movement != null ? Aim : Vector2.right);
            var length = attackRange - bladeHilt;
            foreach (var t in new[] { 0f, 0.5f, 1f })
            {
                var angle = AimMath.SwingAngle(aimAngle, attackArc, t);
                var center = (Vector2)transform.position + AimMath.FromAngle(angle) * (bladeHilt + length * 0.5f);
                Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(length, bladeWidth, 0f));
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
