using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün yerde kalan alanı (Buhar bulutu, Magma'nın yanan zemini): süresince her TickSeconds'ta içindeki
    /// düşmanlara etkisini uygular (duvar arkasındakilere değil). Geçici görsel: elementin renginde yumuşak, nabız gibi
    /// atan bir daire; sonunda solar.
    /// </summary>
    public class MageZone : MonoBehaviour
    {
        public const float TickSeconds = 0.5f;
        private const int DiscPixels = 32;
        private static Sprite disc;

        private float radius;
        private float seconds;
        private float age;
        private float nextTick;
        private Action<Health> onTick;
        private SpriteRenderer spriteRenderer;
        private Color color;
        private readonly List<Health> inside = new List<Health>();

        public float Radius => radius;
        public float Seconds => seconds;

        private Sprite[] puffFrames;
        private float puffScale;
        private Color puffTint;
        private Material puffMaterial;

        /// <summary>Her tıkta alanın içinde rastgele bir yerde duman tüttürür (Buhar bulutu).</summary>
        public void SetPuffs(Sprite[] frames, float scale, Color tint, Material material)
        {
            puffFrames = frames;
            puffScale = scale;
            puffTint = tint;
            puffMaterial = material;
            Puff();
        }

        private void Puff()
        {
            if (puffFrames == null || puffFrames.Length == 0 || age >= seconds * 0.85f)
                return;
            var at = (Vector2)transform.position + UnityEngine.Random.insideUnitCircle * radius * 0.7f;
            var order = spriteRenderer != null ? spriteRenderer.sortingOrder + 9 : MageVfx.SortingOrder;
            MageVfx.Play(puffFrames, at, 0f, Vector2.one * puffScale, new Color(puffTint.r, puffTint.g, puffTint.b, 0.8f),
                0.6f, puffMaterial, order);
        }

        /// <summary>Alan kurar (oyunda; testlerde Tick elle çağrılır).</summary>
        public static MageZone Spawn(Vector2 center, float radius, float seconds, Color color, Material material,
            int sortingOrder, Action<Health> onTick)
        {
            var go = new GameObject("MageZone");
            go.transform.position = center;
            var zone = go.AddComponent<MageZone>();
            zone.radius = Mathf.Max(0.1f, radius);
            zone.seconds = Mathf.Max(0.1f, seconds);
            zone.onTick = onTick;
            zone.color = color;
            zone.spriteRenderer = go.AddComponent<SpriteRenderer>();
            zone.spriteRenderer.sprite = Disc();
            // Yerde: karakterlerin altında.
            zone.spriteRenderer.sortingOrder = sortingOrder - 8;
            if (material != null)
                zone.spriteRenderer.sharedMaterial = material;
            go.transform.localScale = Vector3.one * zone.radius;
            zone.Paint(0f);
            return zone;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= nextTick)
            {
                nextTick += TickSeconds;
                Tick();
                Puff();
            }
            Paint(Mathf.Clamp01(age / seconds));
            if (age >= seconds)
                Destroy(gameObject);
        }

        /// <summary>İçindeki düşmanlara etkiyi uygular.</summary>
        public void Tick()
        {
            if (onTick == null)
                return;
            Vector2 center = transform.position;
            MeleeHitScanner.FindTargets(center, Vector2.zero, radius, 360f, Faction.Enemy, inside);
            foreach (var target in inside)
                if (target != null && !target.IsDead && LineOfSight.IsClear(center, target.transform.position, target.transform))
                    onTick(target);
        }

        private void Paint(float t)
        {
            if (spriteRenderer == null)
                return;
            var pulse = 0.85f + 0.15f * Mathf.Sin(age * 6f);
            var fade = t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.2f;
            spriteRenderer.color = new Color(color.r, color.g, color.b, 0.4f * pulse * fade);
        }

        /// <summary>Yumuşak kenarlı beyaz daire (çapı 2 birim; ölçek = yarıçap).</summary>
        private static Sprite Disc()
        {
            if (disc != null)
                return disc;
            var texture = new Texture2D(DiscPixels, DiscPixels, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var c = (DiscPixels - 1) / 2f;
            for (var y = 0; y < DiscPixels; y++)
            {
                for (var x = 0; x < DiscPixels; x++)
                {
                    var d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / (DiscPixels / 2f);
                    var a = d > 1f ? 0f : d > 0.85f ? 1f : 0.55f + 0.3f * d;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            texture.Apply();
            disc = Sprite.Create(texture, new Rect(0, 0, DiscPixels, DiscPixels), new Vector2(0.5f, 0.5f), DiscPixels / 2f);
            disc.name = "MageZone";
            return disc;
        }
    }
}
