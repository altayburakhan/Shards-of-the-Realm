using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Lanetli Kılıç Yağmuru (Lanetli Şövalye): count kez, interval arayla oyuncunun o anki yeri mor bir daireyle
    /// işaretlenir; her işaretin üstüne fallDelay sonra hayalet bir kılıç düşer. İçindeki oyuncu hasar alır ve
    /// lanetlenir (Hex: alınan hasar artar). Durmadan hareket eden kaçar. Boss ölünce yağmur durur (düşmekte olanlar düşer).
    /// </summary>
    public class BladeRain : MonoBehaviour
    {
        public static readonly Color MarkColor = new Color(0.62f, 0.25f, 0.95f, 1f);
        public static readonly Color BladeColor = new Color(0.85f, 0.7f, 1f, 0.9f);
        /// <summary>Kılıcın düştüğü yükseklik (birim) ve boyu.</summary>
        public const float DropHeight = 2.4f;
        public static readonly Vector2 BladeSize = new Vector2(0.14f, 0.9f);

        private class Blade
        {
            public Vector2 point;
            public float markedAt;
            public SpriteRenderer mark;
            public SpriteRenderer blade;
            public bool landed;
        }

        private readonly List<Blade> blades = new List<Blade>();
        private Transform target;
        private Health owner;
        private int count;
        private float interval;
        private float fallDelay;
        private float radius;
        private int damage;
        private float hexSeconds;
        private float hexBonus;
        private float elapsed;
        private int marked;
        private KnightVfx vfx;

        /// <summary>Kılıcın ucu ile pivotu arası (düz çizgide boyu, PixelLab kılıcında yarı boyu).</summary>
        private float bladeHeight = BladeSize.y;
        private float BladeHeight => bladeHeight;

        /// <summary>Mühür (PixelLab) varsa altındaki dairenin dolgusu soluk kalır.</summary>
        private float MarkFill => vfx != null && KnightVfx.Has(vfx.bladeSigil) ? 0.35f : 1f;

        public int Marked => marked;
        public int Landed { get; private set; }

        public static BladeRain Begin(Transform target, Health owner, int count, float interval, float fallDelay,
            float radius, int damage, float hexSeconds, float hexBonus, KnightVfx vfx = null)
        {
            var go = new GameObject("BladeRain");
            var rain = go.AddComponent<BladeRain>();
            rain.target = target;
            rain.owner = owner;
            rain.count = Mathf.Max(1, count);
            rain.interval = Mathf.Max(0.05f, interval);
            rain.fallDelay = Mathf.Max(0.1f, fallDelay);
            rain.radius = Mathf.Max(0.1f, radius);
            rain.damage = damage;
            rain.hexSeconds = hexSeconds;
            rain.hexBonus = hexBonus;
            rain.vfx = vfx;
            // İlk işaret hemen.
            rain.elapsed = 0f;
            rain.MarkNext();
            return rain;
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle).</summary>
        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            var ownerAlive = owner == null || !owner.IsDead;
            while (ownerAlive && marked < count && elapsed >= marked * interval)
                MarkNext();
            for (var i = blades.Count - 1; i >= 0; i--)
            {
                var blade = blades[i];
                var t = (elapsed - blade.markedAt) / fallDelay;
                if (!blade.landed)
                {
                    blade.mark.color = new Color(MarkColor.r, MarkColor.g, MarkColor.b,
                        Mathf.Lerp(0.15f, 0.55f, Mathf.Clamp01(t)) * MarkFill);
                    // Kılıç son üçte birde yukarıdan iner.
                    var fall = Mathf.Clamp01((t - 0.66f) / 0.34f);
                    blade.blade.enabled = fall > 0f;
                    blade.blade.transform.position = blade.point + Vector2.up * (DropHeight * (1f - fall) + BladeHeight);
                    if (t < 1f)
                        continue;
                    blade.landed = true;
                    Land(blade);
                }
                // İndikten sonra kısa süre saplı kalır, söner.
                var fade = 1f - (t - 1f) / 0.4f;
                blade.mark.color = new Color(MarkColor.r, MarkColor.g, MarkColor.b, 0.55f * MarkFill * Mathf.Clamp01(fade));
                var tint = vfx != null && vfx.ghostBlade != null ? Color.white : BladeColor;
                blade.blade.color = new Color(tint.r, tint.g, tint.b, tint.a * Mathf.Clamp01(fade));
                if (fade > 0f)
                    continue;
                Remove(blade.mark.gameObject);
                Remove(blade.blade.gameObject);
                blades.RemoveAt(i);
            }
            if (blades.Count == 0 && (marked >= count || !ownerAlive))
                Remove(gameObject);
        }

        private void MarkNext()
        {
            if (target == null)
            {
                marked = count;
                return;
            }
            var point = (Vector2)target.position;
            var blade = new Blade { point = point, markedAt = marked * interval };
            var markGo = new GameObject("BladeMark");
            markGo.transform.SetParent(transform, false);
            markGo.transform.position = point;
            markGo.transform.localScale = Vector3.one * radius * 2f;
            blade.mark = markGo.AddComponent<SpriteRenderer>();
            blade.mark.sprite = TelegraphShapes.Circle;
            blade.mark.sortingOrder = 2;
            blade.mark.color = new Color(MarkColor.r, MarkColor.g, MarkColor.b, 0.15f);
            // PixelLab mührü: dairenin üstünde döner (kılıç düşene kadar).
            if (vfx != null && KnightVfx.Has(vfx.bladeSigil))
            {
                var ppu = vfx.bladeSigil[0].pixelsPerUnit;
                vfx.Loop(vfx.bladeSigil, markGo.transform, Vector2.zero, KnightVfx.SigilFps, fallDelay + 0.1f, 3,
                    1f / (KnightVfx.SigilDiameterPixels / ppu) / markGo.transform.localScale.x * radius * 2f);
            }
            var bladeGo = new GameObject("Blade");
            bladeGo.transform.SetParent(transform, false);
            // Çizgi sol-orta pivotlu: boyu x'te; -90 derece dönünce pivottan aşağı uzanır (ucu yere).
            bladeGo.transform.localScale = new Vector3(BladeSize.y, BladeSize.x, 1f);
            blade.blade = bladeGo.AddComponent<SpriteRenderer>();
            if (vfx != null && vfx.ghostBlade != null)
            {
                // Hayalet kılıç (PixelLab): ortası pivotlu, ucu aşağıda.
                bladeGo.transform.localScale = Vector3.one;
                blade.blade.sprite = vfx.ghostBlade;
                if (vfx.material != null)
                    blade.blade.sharedMaterial = vfx.material;
                blade.blade.color = Color.white;
                bladeHeight = vfx.ghostBlade.bounds.extents.y;
            }
            else
            {
                blade.blade.sprite = TelegraphShapes.Line;
                bladeGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
                blade.blade.color = BladeColor;
            }
            blade.blade.sortingOrder = 7;
            blade.blade.enabled = false;
            blades.Add(blade);
            marked++;
        }

        private void Land(Blade blade)
        {
            foreach (var collider in Physics2D.OverlapCircleAll(blade.point, radius))
            {
                var hitTarget = collider.GetComponentInParent<Health>();
                if (hitTarget == null || hitTarget.Faction != Faction.Player || hitTarget.IsDead)
                    continue;
                hitTarget.TakeDamage(new DamageInfo(damage, (Vector2)hitTarget.transform.position - blade.point, 0f,
                    owner != null ? owner.gameObject : null));
                if (!hitTarget.IsDead && hexSeconds > 0f)
                    Hex.Apply(hitTarget.gameObject, hexSeconds, hexBonus, vfx?.hexSkulls, KnightVfx.SkullFps, vfx?.material);
                break;
            }
            Landed++;
            SfxPlayer.Play(SfxId.KnightBlade, blade.point, 0.8f);
            vfx?.Play(vfx.bladeImpact, blade.point, 0f, KnightVfx.ImpactFps, Vector2.one);
        }

        private static void Remove(GameObject go)
        {
            if (go == null)
                return;
            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
        }

        private void Update() => Tick(Time.deltaTime);
    }
}
