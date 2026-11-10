using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yörünge küresi (Rünbilimci): büyücünün (ya da hayaletin yerinin) çevresinde döner, değdiği düşmana büyünün vuruşunu
    /// ve etkilerini uygular (aynı düşmana HitInterval'da bir). Süresi bitince söner. En çok MageCasting.MaxOrbs küre;
    /// fazlası en eskisini siler.
    /// </summary>
    public class MageOrb : MonoBehaviour
    {
        public const float Radius = 1.3f;
        public const float DegreesPerSecond = 220f;
        public const float HitRadius = 0.45f;
        public const float HitInterval = 0.5f;

        public static readonly List<MageOrb> Active = new List<MageOrb>();

        private readonly Dictionary<Health, float> nextHit = new Dictionary<Health, float>();
        private readonly List<Health> touching = new List<Health>();
        private Vector2 anchor;
        private float angle;
        private float until;
        private float age;
        private SpriteRenderer spriteRenderer;

        public MageCasting Owner { get; private set; }
        public Transform Follow { get; private set; }
        public ElementSpell Spell { get; private set; }
        public int Damage { get; private set; }
        public bool Critical { get; private set; }

        public static MageOrb Spawn(MageCasting owner, ElementSpell spell, int damage, bool critical, Transform follow,
            Vector2 anchor, float startAngle, float seconds, Material material, int sortingOrder)
        {
            while (Active.Count >= MageCasting.MaxOrbs)
                Active[0].Remove();
            var go = new GameObject("MageOrb");
            var orb = go.AddComponent<MageOrb>();
            orb.Owner = owner;
            orb.Spell = spell;
            orb.Damage = damage;
            orb.Critical = critical;
            orb.Follow = follow;
            orb.anchor = anchor;
            orb.angle = startAngle;
            orb.until = seconds;
            orb.spriteRenderer = go.AddComponent<SpriteRenderer>();
            orb.spriteRenderer.sprite = MageCasting.ElementIcon(spell.Dominant);
            orb.spriteRenderer.sortingOrder = sortingOrder + 1;
            if (material != null)
                orb.spriteRenderer.sharedMaterial = material;
            go.transform.localScale = Vector3.one * 0.5f;
            orb.Place();
            Active.Add(orb);
            return orb;
        }

        public Vector2 Center => Follow != null ? (Vector2)Follow.position : anchor;

        private void Place() =>
            transform.position = Center + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right) * Radius;

        private void Update()
        {
            age += Time.deltaTime;
            angle += DegreesPerSecond * Time.deltaTime;
            Place();
            if (spriteRenderer != null)
                spriteRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01((until - age) / 0.3f));
            Touch();
            if (age >= until || Owner == null)
                Remove();
        }

        /// <summary>Değdiği düşmanlara vurur (duvar arkasındakilere değil).</summary>
        public void Touch()
        {
            if (Owner == null)
                return;
            Vector2 at = transform.position;
            MeleeHitScanner.FindTargets(at, Vector2.zero, HitRadius, 360f, Faction.Enemy, touching);
            var now = Time.time;
            foreach (var target in touching.ToArray())
            {
                if (target == null || target.IsDead)
                    continue;
                if (nextHit.TryGetValue(target, out var ready) && now < ready)
                    continue;
                if (!LineOfSight.IsClear(Center, target.transform.position, target.transform))
                    continue;
                nextHit[target] = now + HitInterval;
                Owner.OrbStrike(Spell, target, Damage, Critical, ((Vector2)target.transform.position - Center).normalized);
            }
        }

        public void Remove()
        {
            Active.Remove(this);
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void OnDestroy() => Active.Remove(this);
    }
}
