using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Hayalet Yansımalar'ın bir hayaleti (Lanetli Şövalye): oyuncunun çevresinde yarı saydam mor bir şövalye belirir,
    /// önünde oyuncunun olduğu noktadan geçen bir çizgi uyarısı çizilir. Uyarı bitince çizgi boyunca atılır, değdiği
    /// oyuncuya bir kez vurur ve solar. Duvarlardan geçer (ruh).
    /// </summary>
    public class PhantomKnight : MonoBehaviour
    {
        public static readonly Color GhostColor = new Color(0.7f, 0.45f, 1f, 0.6f);
        /// <summary>Hayaletin parlak siluet katmanı (zırhın altında) ve onun üstündeki yarı saydam zırh.</summary>
        public static readonly Color GlowColor = new Color(0.78f, 0.6f, 1f, 0.55f);
        public static readonly Color ArmorOverGlow = new Color(0.85f, 0.75f, 1f, 0.45f);
        public const float HitRadius = 0.5f;
        public const float LineWidth = 0.3f;
        private const float FadeSeconds = 0.3f;

        private readonly List<Health> hits = new List<Health>();
        private SpriteRenderer body;
        private SpriteRenderer line;
        private SpriteRenderer glow;
        private Vector2 start;
        private Vector2 end;
        private float telegraph;
        private float dashSeconds;
        private int damage;
        private float knockback;
        private GameObject source;
        private float elapsed;
        private bool hit;
        private bool dashed;
        private KnightVfx vfx;

        public Vector2 From => start;
        public Vector2 To => end;
        public bool IsDashing => elapsed >= telegraph && elapsed < telegraph + dashSeconds;
        public bool IsDone => elapsed >= telegraph + dashSeconds;

        /// <summary>
        /// Hayalet start'ta belirir, telegraph sn sonra end'e dashSeconds'ta atılır. pose: yönüne bakan şövalye karesi
        /// (yoksa mor daire).
        /// </summary>
        public static PhantomKnight Create(Vector2 start, Vector2 end, float telegraph, float dashSeconds, int damage,
            float knockback, Sprite pose, bool flipX, GameObject source, KnightVfx vfx = null)
        {
            var go = new GameObject("PhantomKnight");
            go.transform.position = start;
            var phantom = go.AddComponent<PhantomKnight>();
            phantom.start = start;
            phantom.end = end;
            phantom.telegraph = Mathf.Max(0.05f, telegraph);
            phantom.dashSeconds = Mathf.Max(0.05f, dashSeconds);
            phantom.damage = damage;
            phantom.knockback = knockback;
            phantom.source = source;
            phantom.vfx = vfx;

            var lineGo = new GameObject("PhantomLine");
            var path = end - start;
            lineGo.transform.position = start;
            lineGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
            lineGo.transform.localScale = new Vector3(path.magnitude, LineWidth, 1f);
            lineGo.transform.SetParent(go.transform, true);
            phantom.line = lineGo.AddComponent<SpriteRenderer>();
            phantom.line.sprite = TelegraphShapes.Line;
            phantom.line.sortingOrder = 2;
            phantom.line.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.1f);

            var bodyGo = new GameObject("Ghost");
            bodyGo.transform.SetParent(go.transform, false);
            phantom.body = bodyGo.AddComponent<SpriteRenderer>();
            phantom.body.sprite = pose != null ? pose : TelegraphShapes.Circle;
            phantom.body.flipX = flipX;
            phantom.body.sortingOrder = 6;
            if (pose == null)
                bodyGo.transform.localScale = Vector3.one * HitRadius * 2f;
            phantom.body.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0f);
            if (vfx != null)
            {
                if (vfx.material != null)
                    phantom.body.sharedMaterial = vfx.material;
                if (vfx.silhouette != null && pose != null)
                {
                    var glowGo = new GameObject("GhostGlow");
                    glowGo.transform.SetParent(bodyGo.transform, false);
                    phantom.glow = glowGo.AddComponent<SpriteRenderer>();
                    phantom.glow.sprite = pose;
                    phantom.glow.flipX = flipX;
                    phantom.glow.sharedMaterial = vfx.silhouette;
                    phantom.glow.sortingOrder = phantom.body.sortingOrder - 1;
                    phantom.glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0f);
                }
                vfx.Play(vfx.phantomPoof, start, 0f, KnightVfx.PoofFps, Vector2.one);
            }
            return phantom;
        }

        /// <summary>Hayaletin çevreye dizilişi: oyuncunun çevresinde eşit aralıklı count nokta (angleOffset derece döndürülmüş).</summary>
        public static Vector2[] Ring(Vector2 center, int count, float distance, float angleOffset)
        {
            var points = new Vector2[Mathf.Max(1, count)];
            for (var i = 0; i < points.Length; i++)
            {
                var angle = (angleOffset + 360f * i / points.Length) * Mathf.Deg2Rad;
                points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }
            return points;
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            if (elapsed < telegraph)
            {
                var t = elapsed / telegraph;
                SetVisibility(Mathf.Clamp01(t * 3f));
                line.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, Mathf.Lerp(0.08f, 0.32f, t));
                return;
            }
            if (!dashed)
            {
                dashed = true;
                PlayDash();
            }
            var dash = Mathf.Clamp01((elapsed - telegraph) / dashSeconds);
            var position = Vector2.Lerp(start, end, dash);
            transform.position = position;
            line.transform.position = start;
            // Geçiş boyunca (son karede de) değdiği oyuncuya bir kez vurur.
            if (elapsed - deltaTime < telegraph + dashSeconds)
                TryHit(position);
            if (elapsed < telegraph + dashSeconds)
            {
                // Atılırken uyarı çizgisi söner, iz (PixelLab) öne çıkar.
                line.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.25f * (1f - dash));
                SetVisibility(1f);
                return;
            }
            if (pendingPoof != null)
            {
                pendingPoof.gameObject.SetActive(true);
                pendingPoof = null;
            }
            var fade = 1f - (elapsed - telegraph - dashSeconds) / FadeSeconds;
            SetVisibility(Mathf.Clamp01(fade));
            line.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0f);
            if (fade <= 0f)
                Remove();
        }

        /// <summary>Atılırken çizgi boyunca hayalet izi (PixelLab), sonunda duman.</summary>
        private void PlayDash()
        {
            if (vfx == null)
                return;
            if (KnightVfx.Has(vfx.phantomDash))
            {
                var path = end - start;
                var ppu = vfx.phantomDash[0].pixelsPerUnit;
                var stretch = path.magnitude / (KnightVfx.DashLengthPixels / ppu);
                vfx.Play(vfx.phantomDash, (start + end) * 0.5f,
                    Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg - KnightVfx.DashTiltDegrees, KnightVfx.DashFps,
                    new Vector2(stretch, 1f));
            }
            var poof = vfx.Play(vfx.phantomPoof, end, 0f, KnightVfx.PoofFps, Vector2.one);
            // Duman hayalet varınca çıksın.
            if (poof != null)
                poof.gameObject.SetActive(false);
            pendingPoof = poof;
        }

        private Equipment.EffectFlipbook pendingPoof;

        /// <summary>Hayaletin görünürlüğü (0-1): siluet varsa parlak siluet + yarı saydam zırh, yoksa mor zırh.</summary>
        private void SetVisibility(float amount)
        {
            if (glow != null)
            {
                glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, GlowColor.a * amount);
                body.color = new Color(ArmorOverGlow.r, ArmorOverGlow.g, ArmorOverGlow.b, ArmorOverGlow.a * amount);
            }
            else
                body.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, GhostColor.a * amount);
        }

        private void TryHit(Vector2 position)
        {
            if (hit)
                return;
            foreach (var collider in Physics2D.OverlapCircleAll(position, HitRadius))
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target.Faction != Faction.Player || target.IsDead)
                    continue;
                hit = true;
                target.TakeDamage(new DamageInfo(damage, (end - start).normalized, knockback, source));
                SfxPlayer.Play(SfxId.KnightPhantom, position);
                return;
            }
        }

        private void Remove()
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
