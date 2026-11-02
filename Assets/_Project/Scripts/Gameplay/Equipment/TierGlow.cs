using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşyanın tier efekti, piksel ölçekli (Shards/SpriteTierAura, Resources/TierAura): tier yükseldikçe katlanır.
    ///   Beyaz, yeşil, mavi: efekt yok (FirstGlowingTier).
    ///   Mor     : kenar + 2 piksel alev gibi titreyen parıltı + daha sık şerit + yükselen kıvılcımlar.
    ///   Turuncu : mordaki her şey daha yoğun, yıldız biçimli kıvılcımlar.
    /// Aura eşyanın hemen arkasında, şerit hemen önünde (aynı çizim sırası, derinlikle ayrılır; aradaki hiçbir şeyin
    /// üstüne binmez). Beyaz tierde ve tahta eşyalarda (EquipmentDefinition.tierGlow kapalı) yoktur. Hedef görseli
    /// (eldeki kılıç/kalkan, yerdeki eşya) her karede izler: aynı resim, aynalama, görünürlük, çizim sırası.
    /// </summary>
    public class TierGlow : MonoBehaviour
    {
        public const string MaterialResource = "TierAura";
        public const float PulseSpeed = 2.2f;
        public const float PulseAmount = 0.2f;
        /// <summary>Aura ve şeridin hedefe göre derinliği: aynı çizim sırasında arkasında / önünde çizilsin.</summary>
        public const float DepthOffset = 0.001f;
        /// <summary>Aura dörtgeninin büyütüldüğü piksel (en geniş parıltı 3 piksel).</summary>
        public const float AuraPad = 3f;

        /// <summary>Tierin efekti (beyazda hepsi kapalı).</summary>
        public struct Style
        {
            public float outlineAlpha;
            public int glowWidth;
            public float glowAlpha;
            public bool flicker;
            /// <summary>Işık şeridinin dönemi (sn; 0 = şerit yok).</summary>
            public float shinePeriod;
            public int sparkles;
            public bool starSparkles;
        }

        public static Style StyleOf(EquipmentTier tier)
        {
            switch (tier)
            {
                case EquipmentTier.Green:
                    return new Style { outlineAlpha = 0.85f };
                case EquipmentTier.Blue:
                    return new Style { outlineAlpha = 0.9f, glowWidth = 1, glowAlpha = 0.3f, shinePeriod = 4f };
                case EquipmentTier.Purple:
                    return new Style
                    {
                        outlineAlpha = 1f, glowWidth = 2, glowAlpha = 0.4f, flicker = true, shinePeriod = 3f, sparkles = 3,
                    };
                case EquipmentTier.Orange:
                    return new Style
                    {
                        outlineAlpha = 1f, glowWidth = 2, glowAlpha = 0.55f, flicker = true, shinePeriod = 2.2f, sparkles = 6,
                        starSparkles = true,
                    };
                default:
                    return default;
            }
        }

        /// <summary>Kıvılcımların ömrü (sn) ve yükselişi (birim).</summary>
        public const float SparkleSeconds = 0.9f;
        public const float SparkleRise = 0.35f;

        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Material material;
        [SerializeField] private Color color;
        [SerializeField] private bool shown;
        [SerializeField] private EquipmentTier tier;

        private SpriteRenderer aura;
        private SpriteRenderer shine;
        private MaterialPropertyBlock block;
        private readonly List<Sparkle> sparkles = new List<Sparkle>();
        private Transform sparkleRoot;
        private static Material sharedMaterial;
        private static readonly Dictionary<(float, bool), Sprite> SparkleSprites = new Dictionary<(float, bool), Sprite>();

        private class Sparkle
        {
            public SpriteRenderer renderer;
            public Vector3 start;
            public float age;
            public float life;
        }

        public bool IsShown => shown;
        public Color GlowColor => color;
        public EquipmentTier Tier => tier;
        /// <summary>Arkadaki aura ve öndeki şerit (testler için).</summary>
        public SpriteRenderer Aura => aura;
        public SpriteRenderer Shine => shine;
        public int SparkleCount => sparkles.Count;

        /// <summary>İlk efektli tier: altındakiler (beyaz, yeşil, mavi) parlamaz; renkleri adda ve açıklamada görünür.</summary>
        public const EquipmentTier FirstGlowingTier = EquipmentTier.Purple;

        /// <summary>Bu eşya bu tierde efekt taşır mı: mor ve turuncu, tahta eşyalar hariç.</summary>
        public static bool Shows(EquipmentDefinition item, EquipmentTier tier) =>
            item != null && item.tierGlow && tier >= FirstGlowingTier;

        /// <summary>Efektin malzemesi (Resources/TierAura; yoksa verilen yedek).</summary>
        public static Material LoadMaterial()
        {
            if (sharedMaterial == null)
                sharedMaterial = Resources.Load<Material>(MaterialResource);
            return sharedMaterial;
        }

        /// <summary>Hedef görselin efektini bulur, yoksa ekler. fallbackMaterial: TierAura bulunamazsa.</summary>
        public static TierGlow On(SpriteRenderer renderer, Material fallbackMaterial)
        {
            if (renderer == null)
                return null;
            if (!renderer.TryGetComponent(out TierGlow glow))
                glow = renderer.gameObject.AddComponent<TierGlow>();
            glow.target = renderer;
            var loaded = LoadMaterial();
            if (loaded != null)
                glow.material = loaded;
            else if (fallbackMaterial != null && glow.material == null)
                glow.material = fallbackMaterial;
            return glow;
        }

        /// <summary>Eşyaya ve tierine göre efekti açar (rengini, biçimini ayarlar) ya da kapatır.</summary>
        public void Show(EquipmentDefinition item, EquipmentTier equipmentTier)
        {
            shown = Shows(item, equipmentTier);
            tier = equipmentTier;
            color = EquipmentTiers.ColorOf(equipmentTier);
            ClearSparkles();
            Follow(0f);
        }

        private SpriteRenderer Layer(string name, float depth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, depth);
            var renderer = go.AddComponent<SpriteRenderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            return renderer;
        }

        private void EnsureLayers()
        {
            if (aura == null)
                aura = Layer("TierAura", DepthOffset);
            if (shine == null)
                shine = Layer("TierShine", -DepthOffset);
            if (block == null)
                block = new MaterialPropertyBlock();
        }

        private void LateUpdate() => Follow(Time.deltaTime);

        private void Follow(float deltaTime)
        {
            if (target == null)
                target = GetComponent<SpriteRenderer>();
            if (target == null)
                return;
            EnsureLayers();
            var visible = shown && target.enabled && target.gameObject.activeInHierarchy && target.sprite != null;
            var style = StyleOf(tier);
            var pulse = 1f - PulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed));
            var ppu = target.sprite != null ? target.sprite.pixelsPerUnit : 32f;

            Copy(aura, visible, 0f, ppu, style, new Color(color.r, color.g, color.b, pulse));
            Copy(shine, visible && style.shinePeriod > 0f, 1f, ppu, style, color);
            UpdateSparkles(visible ? style : default, ppu, deltaTime);
        }

        private void Copy(SpriteRenderer layer, bool visible, float mode, float ppu, Style style, Color tint)
        {
            layer.enabled = visible;
            if (!visible)
                return;
            layer.sprite = target.sprite;
            layer.flipX = target.flipX;
            layer.flipY = target.flipY;
            layer.sortingLayerID = target.sortingLayerID;
            layer.sortingOrder = target.sortingOrder;
            layer.color = tint;
            layer.GetPropertyBlock(block);
            block.SetFloat("_Mode", mode);
            block.SetFloat("_Pad", AuraPad);
            block.SetFloat("_PixelsPerUnit", ppu);
            block.SetFloat("_OutlineAlpha", style.outlineAlpha);
            block.SetFloat("_GlowWidth", style.glowWidth);
            block.SetFloat("_GlowAlpha", style.glowAlpha);
            block.SetFloat("_Flicker", style.flicker ? 1f : 0f);
            block.SetFloat("_ShinePeriod", style.shinePeriod);
            if (target.sprite != null)
                block.SetTexture("_MainTex", target.sprite.texture);
            layer.SetPropertyBlock(block);
        }

        // Kıvılcımlar dünyada durur (savrulan kılıçla dönmez): görselin sınırları içinde doğar, yükselip söner.
        private void UpdateSparkles(Style style, float ppu, float deltaTime)
        {
            var wanted = style.sparkles;
            if (wanted <= 0)
            {
                if (sparkles.Count > 0)
                    ClearSparkles();
                return;
            }
            if (sparkleRoot == null)
            {
                sparkleRoot = new GameObject("TierSparkles").transform;
                sparkleRoot.hideFlags = HideFlags.DontSave;
            }
            while (sparkles.Count < wanted)
            {
                var go = new GameObject("Sparkle");
                go.transform.SetParent(sparkleRoot, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                if (material != null)
                    renderer.sharedMaterial = material;
                var sparkle = new Sparkle { renderer = renderer };
                Respawn(sparkle, style, ppu);
                // Hepsi aynı anda doğmasın.
                sparkle.age = sparkle.life * sparkles.Count / wanted;
                sparkles.Add(sparkle);
            }
            var bounds = target.bounds;
            var step = 1f / Mathf.Max(1f, ppu);
            foreach (var sparkle in sparkles)
            {
                sparkle.age += deltaTime;
                if (sparkle.age >= sparkle.life)
                    Respawn(sparkle, style, ppu);
                var t = sparkle.age / sparkle.life;
                var position = sparkle.start + Vector3.up * (SparkleRise * t);
                // Piksel ızgarasına otursun (bulanık kaymasın).
                position.x = Mathf.Round(position.x / step) * step;
                position.y = Mathf.Round(position.y / step) * step;
                position.z = target.transform.position.z - 2f * DepthOffset;
                sparkle.renderer.transform.position = position;
                var fade = t < 0.2f ? t / 0.2f : 1f - (t - 0.2f) / 0.8f;
                var bright = Color.Lerp(color, Color.white, 0.5f);
                sparkle.renderer.color = new Color(bright.r, bright.g, bright.b, Mathf.Clamp01(fade));
                sparkle.renderer.sortingLayerID = target.sortingLayerID;
                sparkle.renderer.sortingOrder = target.sortingOrder;
                sparkle.renderer.enabled = bounds.size.sqrMagnitude > 0f;
            }
        }

        private void Respawn(Sparkle sparkle, Style style, float ppu)
        {
            var bounds = target.bounds;
            sparkle.start = new Vector3(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y), 0f);
            sparkle.age = 0f;
            sparkle.life = SparkleSeconds * Random.Range(0.7f, 1.3f);
            var star = style.starSparkles && Random.value < 0.5f;
            sparkle.renderer.sprite = SparkleSprite(ppu, star);
            var props = new MaterialPropertyBlock();
            props.SetFloat("_Mode", 2f);
            props.SetTexture("_MainTex", sparkle.renderer.sprite.texture);
            sparkle.renderer.SetPropertyBlock(props);
        }

        /// <summary>Kıvılcım görseli: tek piksel ya da 3x3 artı (yıldız); eşyayla aynı piksel boyunda.</summary>
        public static Sprite SparkleSprite(float ppu, bool star)
        {
            if (SparkleSprites.TryGetValue((ppu, star), out var cached) && cached != null)
                return cached;
            var size = star ? 3 : 1;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var clear = new Color(1f, 1f, 1f, 0f);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                texture.SetPixel(x, y, !star || x == 1 || y == 1 ? Color.white : clear);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, ppu);
            sprite.hideFlags = HideFlags.DontSave;
            SparkleSprites[(ppu, star)] = sprite;
            return sprite;
        }

        private void ClearSparkles()
        {
            sparkles.Clear();
            if (sparkleRoot != null)
                Remove(sparkleRoot.gameObject);
            sparkleRoot = null;
        }

        private void OnDisable()
        {
            ClearSparkles();
        }

        private void OnDestroy() => ClearSparkles();

        private static void Remove(GameObject go)
        {
            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
        }
    }
}
