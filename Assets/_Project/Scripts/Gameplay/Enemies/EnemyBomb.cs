using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Bombacı goblin: saldırısı patlamadır. Saldırı hazırlığı (fitil) boyunca yerde patlama alanı kırmızı bir daire olarak
    /// büyüyüp yanıp söner; hazırlık bitince Radius içindeki herkese (oyuncu, yoldaşlar ve öteki düşmanlar; düşmanlar
    /// yarı hasar) vurur, patlama efekti oynar ve kendisi ölür. Fitil yanmadan öldürülürse patlamaz.
    /// EnemyController saldırı anında yakın dövüş yerine Explode'u çağırır.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyBomb : MonoBehaviour
    {
        public const float Radius = 1.6f;
        /// <summary>Patlamanın öteki düşmanlara verdiği hasar oranı.</summary>
        public const float FriendlyDamageFraction = 0.5f;
        private const float BlastFps = 16f;
        private const float PulseSpeed = 14f;
        private static readonly Color FuseColor = new Color(1f, 0.2f, 0.1f, 1f);

        [SerializeField] private Sprite[] blastFrames = new Sprite[0];
        [SerializeField] private Material effectMaterial;

        private EnemyController controller;
        private Health health;
        private SpriteRenderer telegraph;
        private float fuseStart;
        private float fuseSeconds;
        private readonly HashSet<Health> struck = new HashSet<Health>();
        private static readonly Collider2D[] Hits = new Collider2D[32];

        /// <summary>Fitil yanıyor mu (patlamaya hazırlanıyor)?</summary>
        public bool IsLit { get; private set; }
        public bool HasExploded { get; private set; }

        private EnemyController Controller => controller != null ? controller : controller = GetComponent<EnemyController>();
        private Health OwnHealth => health != null ? health : health = GetComponent<Health>();

        public void Configure(Sprite[] blast, Material material)
        {
            blastFrames = blast ?? new Sprite[0];
            effectMaterial = material;
        }

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            controller.AttackStarted += OnFuseLit;
            if (health != null)
                health.Died += OnDied;
        }

        private void OnDisable()
        {
            controller.AttackStarted -= OnFuseLit;
            if (health != null)
                health.Died -= OnDied;
        }

        private void OnFuseLit(Vector2 direction, float windup)
        {
            IsLit = true;
            fuseStart = Time.time;
            fuseSeconds = Mathf.Max(0.05f, windup);
            EnsureTelegraph();
            telegraph.enabled = true;
        }

        private void Update()
        {
            if (!IsLit || telegraph == null)
                return;
            // Daire fitil boyunca büyür, giderek hızlanan bir nabızla yanıp söner.
            var t = Mathf.Clamp01((Time.time - fuseStart) / fuseSeconds);
            telegraph.transform.localScale = Vector3.one * (Radius * 2f * Mathf.Lerp(0.4f, 1f, t)) / transform.lossyScale.x;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed * (1f + t));
            var color = FuseColor;
            color.a = Mathf.Lerp(0.15f, 0.45f, pulse);
            telegraph.color = color;
        }

        /// <summary>Patlar: çevresindekilere vurur, efekt ve ses, kendisi ölür. Vurulanları döner.</summary>
        public IReadOnlyCollection<Health> Explode()
        {
            struck.Clear();
            if (HasExploded)
                return struck;
            HasExploded = true;
            IsLit = false;
            if (telegraph != null)
                telegraph.enabled = false;

            var center = (Vector2)transform.position;
            var count = Physics2D.OverlapCircleNonAlloc(center, Radius, Hits);
            var damage = Controller.AttackDamage;
            var knockback = Controller.Definition != null ? Controller.Definition.attackKnockback : 6f;
            for (var i = 0; i < count; i++)
            {
                var target = Hits[i] != null ? Hits[i].GetComponentInParent<Health>() : null;
                if (target == null || target == OwnHealth || target.IsDead || !struck.Add(target))
                    continue;
                var offset = (Vector2)target.transform.position - center;
                var direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector2.down;
                var amount = target.Faction == Faction.Enemy ? Mathf.RoundToInt(damage * FriendlyDamageFraction) : damage;
                target.TakeDamage(new DamageInfo(amount, direction, knockback, gameObject).WithType(DamageType.Fire));
            }

            SfxPlayer.Play(SfxId.PhoenixBlast, center);
            if (blastFrames.Length > 0)
            {
                var blast = EffectFlipbook.Play(blastFrames, center, 0f, BlastFps, effectMaterial, EquipmentVfx.SortingOrder);
                var size = blastFrames[0].bounds.size;
                if (blast != null && size.x > 0f)
                    blast.transform.localScale = Vector3.one * (Radius * 2f / Mathf.Max(size.x, size.y));
            }

            if (OwnHealth != null && !OwnHealth.IsDead)
                OwnHealth.TakeDamage(new DamageInfo(OwnHealth.Max * 10, Vector2.zero, 0f, gameObject, ignoresArmor: true));
            return struck;
        }

        private void OnDied()
        {
            IsLit = false;
            if (telegraph != null)
                telegraph.enabled = false;
        }

        private void EnsureTelegraph()
        {
            if (telegraph != null)
                return;
            telegraph = new GameObject("FuseCircle").AddComponent<SpriteRenderer>();
            telegraph.transform.SetParent(transform, false);
            telegraph.sprite = TelegraphShapes.Circle;
            // Zeminin ve duvarın üstünde, karakterlerin altında (boss uyarısı gibi).
            telegraph.sortingOrder = 2;
        }
    }
}
