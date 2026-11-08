using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Gecikme rünü (Rünbilimci). Gecikmeli rün: ağır merminin değdiği yerde kalır, fitili bitince patlar. Tuzak: önüne
    /// bırakılır, ArmSeconds sonra kurulur, bir düşman TriggerRadius'a girince patlar (MineSeconds sonra söner). Bağlı
    /// tuzaklar (Gecikme 3) arasında yıldırım çizgisi: her LinkInterval'da çizgiden geçen düşmanlara vurur. Patlama
    /// MageCasting.RuneBlast. En çok MageCasting.MaxRunes rün; fazlası en eskisini siler.
    /// </summary>
    public class MageRune : MonoBehaviour
    {
        public const float ArmSeconds = 0.3f;
        public const float MineSeconds = 15f;
        public const float TriggerRadius = 0.6f;
        public const float LinkInterval = 0.5f;
        public const float LinkWidth = 0.35f;

        public static readonly List<MageRune> Active = new List<MageRune>();

        private MageCasting owner;
        private ElementSpell spell;
        private int damage;
        private bool critical;
        private bool mine;
        private float fuse;
        private float age;
        private float nextLink;
        private float linkDamage;
        private readonly List<MageRune> links = new List<MageRune>();
        private readonly List<Health> found = new List<Health>();
        private SpriteRenderer spriteRenderer;
        private static int spawned;
        private int order;

        public bool IsMine => mine;
        public bool IsArmed => !mine || age >= ArmSeconds;
        public IReadOnlyList<MageRune> Links => links;

        public static MageRune Spawn(MageCasting owner, ElementSpell spell, Vector2 at, int damage, bool critical, float fuse,
            bool mine, Material material, int sortingOrder)
        {
            while (Active.Count >= MageCasting.MaxRunes)
                Active[0].Remove();
            var go = new GameObject(mine ? "MageMine" : "MageRune");
            go.transform.position = at;
            var rune = go.AddComponent<MageRune>();
            rune.owner = owner;
            rune.spell = spell;
            rune.damage = damage;
            rune.critical = critical;
            rune.fuse = fuse;
            rune.mine = mine;
            rune.order = ++spawned;
            rune.spriteRenderer = go.AddComponent<SpriteRenderer>();
            rune.spriteRenderer.sprite = MageCasting.ElementIcon(spell.Dominant);
            // Yerde: karakterlerin altında.
            rune.spriteRenderer.sortingOrder = sortingOrder - 6;
            if (material != null)
                rune.spriteRenderer.sharedMaterial = material;
            go.transform.localScale = Vector3.one * 0.55f;
            Active.Add(rune);
            return rune;
        }

        /// <summary>Tuzakları birbirine bağlar (her çift); çizgi vuruşu büyü hasarının ratio'su.</summary>
        public static void Link(IReadOnlyList<MageRune> runes, float ratio)
        {
            foreach (var rune in runes)
            {
                rune.linkDamage = ratio;
                foreach (var other in runes)
                    if (other != rune && !rune.links.Contains(other))
                        rune.links.Add(other);
            }
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Zamanı ilerletir (testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            age += deltaTime;
            if (spriteRenderer != null)
            {
                var pulse = 0.75f + 0.25f * Mathf.Sin(age * (mine ? 5f : 14f));
                spriteRenderer.color = new Color(1f, 1f, 1f, IsArmed ? pulse : 0.4f);
            }
            if (!mine)
            {
                if (age >= fuse)
                    Explode();
                return;
            }
            if (age >= MineSeconds)
            {
                Remove();
                return;
            }
            if (!IsArmed)
                return;
            LinkTick();
            Vector2 at = transform.position;
            MeleeHitScanner.FindTargets(at, Vector2.zero, TriggerRadius, 360f, Faction.Enemy, found);
            foreach (var target in found)
            {
                if (target != null && !target.IsDead)
                {
                    Explode();
                    return;
                }
            }
        }

        /// <summary>Yıldırım çizgisi: bağlı her tuzağa (çift başına bir kez) çizgi ve geçen düşmanlara vuruş.</summary>
        private void LinkTick()
        {
            if (links.Count == 0 || age < nextLink || owner == null)
                return;
            nextLink = age + LinkInterval;
            Vector2 from = transform.position;
            var strike = Mathf.Max(1, Mathf.RoundToInt(damage * linkDamage));
            foreach (var other in links)
            {
                // Çifti bir kez işle: yalnızca önce kurulan çizer.
                if (other == null || !other.IsArmed || other.order < order)
                    continue;
                Vector2 to = other.transform.position;
                var delta = to - from;
                var center = (from + to) / 2f;
                var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                MeleeHitScanner.FindTargetsInBox(center, new Vector2(delta.magnitude, LinkWidth), angle, Faction.Enemy, found);
                foreach (var target in found.ToArray())
                    if (target != null && !target.IsDead)
                        owner.LinkStrike(target, strike, new Vector2(-delta.y, delta.x).normalized);
                if (Application.isPlaying)
                    owner.LinkVisual(from, to);
            }
        }

        public void Explode()
        {
            if (owner != null)
                owner.RuneBlast(spell, transform.position, damage, critical);
            Remove();
        }

        public void Remove()
        {
            Active.Remove(this);
            foreach (var other in links)
                if (other != null)
                    other.links.Remove(this);
            links.Clear();
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void OnDestroy() => Active.Remove(this);
    }
}
