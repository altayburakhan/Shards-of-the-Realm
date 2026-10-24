using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana menünün ambiyansı: arka plan çok yavaş yakınlaşıp kayar (sinematik kamera), yukarı süzülüp dönen parlayan kristal
    /// kırıntıları, göz kırpan ateş böcekleri, yatayda akan soluk sis şeritleri ve kenarlarda kararma. Hepsi gerçek zamanla
    /// (oyun dursa da) ve kendi çizdiği küçük görsellerle çalışır.
    /// </summary>
    public class MenuAmbience : MonoBehaviour
    {
        public const int ShardCount = 9;
        public const int MoteCount = 26;
        public const int FogCount = 3;
        private const float DriftSeconds = 40f;
        private const float ZoomAmount = 0.05f;
        private const float PanAmount = 14f;

        private static readonly Color[] ShardColors =
        {
            new Color(0.75f, 0.55f, 1f), new Color(0.55f, 0.7f, 1f), new Color(0.95f, 0.6f, 1f),
        };

        [SerializeField] private RectTransform background;

        private readonly List<Particle> shards = new List<Particle>();
        private readonly List<Particle> motes = new List<Particle>();
        private readonly List<Particle> fog = new List<Particle>();
        private RectTransform area;
        private static Sprite shardSprite;
        private static Sprite dotSprite;
        private static Sprite fogSprite;

        private class Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Start;
            public Vector2 Velocity;
            public float Phase;
            public float Spin;
            public float Size;
            public Color Color;
        }

        public int ParticleCount => shards.Count + motes.Count + fog.Count;

        public void Bind(RectTransform backgroundRect) => background = backgroundRect;

        /// <summary>Arka planın t anındaki büyütmesi ve kayması (yavaş, döngülü).</summary>
        public static (float scale, Vector2 offset) Drift(float time)
        {
            var phase = time * Mathf.PI * 2f / DriftSeconds;
            var scale = 1f + ZoomAmount * (0.5f + 0.5f * Mathf.Sin(phase));
            var offset = new Vector2(Mathf.Sin(phase * 0.5f), Mathf.Cos(phase * 0.7f) * 0.4f) * PanAmount;
            return (scale, offset);
        }

        private void Awake()
        {
            area = (RectTransform)transform;
            for (var i = 0; i < FogCount; i++)
                fog.Add(Spawn("Fog" + i, FogSprite(), new Color(0.8f, 0.75f, 1f, 0.07f + 0.03f * i), 0f));
            for (var i = 0; i < MoteCount; i++)
                motes.Add(Spawn("Mote" + i, DotSprite(), new Color(1f, 0.9f, 0.55f, 0.8f), Random.Range(3f, 6f)));
            for (var i = 0; i < ShardCount; i++)
                shards.Add(Spawn("Shard" + i, ShardSprite(), ShardColors[i % ShardColors.Length], Random.Range(10f, 22f)));
            foreach (var particle in fog)
            {
                particle.Image.preserveAspect = false;
                particle.Rect.sizeDelta = new Vector2(900f, 140f);
                particle.Velocity = new Vector2(Random.Range(6f, 14f) * (Random.value < 0.5f ? 1f : -1f), 0f);
            }
            foreach (var particle in motes)
                particle.Velocity = new Vector2(Random.Range(-6f, 6f), Random.Range(4f, 12f));
            foreach (var particle in shards)
            {
                particle.Velocity = new Vector2(Random.Range(-4f, 4f), Random.Range(8f, 18f));
                particle.Spin = Random.Range(-25f, 25f);
            }
        }

        private Particle Spawn(string name, Sprite sprite, Color color, float size)
        {
            var image = HudFactory.Icon(transform, name, sprite, Vector2.one * size);
            var particle = new Particle
            {
                Rect = image.rectTransform,
                Image = image,
                Color = color,
                Size = size,
                Phase = Random.value * 10f,
            };
            particle.Rect.anchorMin = particle.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            Reset(particle, true);
            image.color = color;
            return particle;
        }

        /// <summary>Parçacığı alanın altına (ya da başta rastgele bir yere) koyar.</summary>
        private void Reset(Particle particle, bool anywhere)
        {
            var size = area.rect.size;
            if (size.x <= 0f)
                size = new Vector2(1280f, 720f);
            var x = Random.Range(-0.5f, 0.5f) * size.x;
            var y = anywhere ? Random.Range(-0.5f, 0.5f) * size.y : -size.y * 0.5f - 20f;
            particle.Start = new Vector2(x, y);
            particle.Rect.anchoredPosition = particle.Start;
        }

        private void Update()
        {
            var time = Time.unscaledTime;
            var delta = Time.unscaledDeltaTime;
            var size = area.rect.size;

            if (background != null)
            {
                var (scale, offset) = Drift(time);
                background.localScale = Vector3.one * scale;
                background.anchoredPosition = offset;
            }

            foreach (var particle in fog)
            {
                var position = particle.Rect.anchoredPosition + particle.Velocity * delta;
                if (Mathf.Abs(position.x) > size.x * 0.5f + 450f)
                    position.x = -Mathf.Sign(particle.Velocity.x) * (size.x * 0.5f + 440f);
                position.y = particle.Start.y * 0.5f - size.y * 0.15f + Mathf.Sin(time * 0.2f + particle.Phase) * 12f;
                particle.Rect.anchoredPosition = position;
            }

            foreach (var particle in motes)
            {
                Move(particle, delta, size, time, 10f);
                // Göz kırpma: arada bir parlayıp söner.
                var blink = Mathf.Clamp01(Mathf.Sin(time * 1.7f + particle.Phase * 3f) * 1.4f);
                particle.Image.color = new Color(particle.Color.r, particle.Color.g, particle.Color.b, particle.Color.a * blink);
            }

            foreach (var particle in shards)
            {
                Move(particle, delta, size, time, 18f);
                particle.Rect.localRotation = Quaternion.Euler(0f, 0f, time * particle.Spin + particle.Phase * 40f);
                var glow = 0.55f + 0.45f * Mathf.Sin(time * 1.3f + particle.Phase);
                particle.Image.color = new Color(particle.Color.r, particle.Color.g, particle.Color.b, glow);
            }
        }

        /// <summary>Yukarı süzülür, yana salınır; tepeden çıkınca alttan yeniden gelir.</summary>
        private void Move(Particle particle, float delta, Vector2 size, float time, float sway)
        {
            particle.Start += particle.Velocity * delta;
            if (particle.Start.y > size.y * 0.5f + 30f)
                Reset(particle, false);
            particle.Rect.anchoredPosition = particle.Start + new Vector2(Mathf.Sin(time * 0.8f + particle.Phase) * sway, 0f);
        }

        /// <summary>Uzun, sivri kristal kırıntısı: koyu kenar, açık yüz, ortada parlak çizgi (beyaz; renk Image'dan).</summary>
        private static Sprite ShardSprite()
        {
            if (shardSprite != null)
                return shardSprite;
            const int w = 7, h = 13;
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
            {
                var half = y < h / 2 ? y * 0.55f : (h - 1 - y) * 0.55f;
                for (var x = 0; x < w; x++)
                {
                    var d = Mathf.Abs(x - (w - 1) / 2f);
                    if (d > half + 0.3f)
                        continue;
                    var edge = d > half - 0.7f;
                    var shade = edge ? 0.55f : x < w / 2 ? 1f : 0.8f;
                    pixels[y * w + x] = new Color(shade, shade, shade, 1f);
                }
            }
            return shardSprite = Make(pixels, w, h, FilterMode.Point);
        }

        /// <summary>Kenara doğru sönen yumuşak ışık noktası.</summary>
        private static Sprite DotSprite()
        {
            if (dotSprite != null)
                return dotSprite;
            const int s = 16;
            var pixels = new Color[s * s];
            for (var y = 0; y < s; y++)
            for (var x = 0; x < s; x++)
            {
                var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                var a = Mathf.Clamp01(1f - d);
                pixels[y * s + x] = new Color(1f, 1f, 1f, a * a);
            }
            return dotSprite = Make(pixels, s, s, FilterMode.Bilinear);
        }

        /// <summary>Uçları ve üstü-altı sönen geniş sis şeridi.</summary>
        private static Sprite FogSprite()
        {
            if (fogSprite != null)
                return fogSprite;
            const int w = 64, h = 16;
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var u = Mathf.Sin(Mathf.PI * (x + 0.5f) / w);
                var v = Mathf.Sin(Mathf.PI * (y + 0.5f) / h);
                pixels[y * w + x] = new Color(1f, 1f, 1f, u * v * v);
            }
            return fogSprite = Make(pixels, w, h, FilterMode.Bilinear);
        }

        private static Sprite Make(Color[] pixels, int w, int h, FilterMode filter)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
