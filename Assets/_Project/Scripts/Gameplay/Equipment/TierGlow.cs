using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşyanın tier efekti, piksel ölçekli (Shards/SpriteTierAura, Resources/TierAura): tier yükseldikçe katlanır.
    ///   Yeşil   : 1 piksel net kenar, yavaş nabız.
    ///   Mavi    : kenar + 1 piksel soluk parıltı + arada bir üstünden geçen ışık şeridi.
    ///   Mor     : kenar + 2 piksel alev gibi titreyen parıltı + şerit + seyrek yıldız pırıltıları (PixelLab).
    ///   Turuncu : mordan güçlü parıltı, daha sık şerit + yavaşça yükselen seyrek ateş közleri (PixelLab; yıldız yok).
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
            /// <summary>Mavi: arada bir parlayan dört köşeli pırıltı (PixelLab).</summary>
            public bool glint;
            /// <summary>Yıldız pırıltısı katmanı sayısı (PixelLab; tier rengine boyanır); fazlası yoğunluk.</summary>
            public int sparkles;
            /// <summary>Turuncu: yükselen ateş közleri (PixelLab).</summary>
            public bool embers;
        }

        public static Style StyleOf(EquipmentTier tier)
        {
            switch (tier)
            {
                case EquipmentTier.Green:
                    return new Style { outlineAlpha = 0.85f };
                case EquipmentTier.Blue:
                    return new Style { outlineAlpha = 0.9f, glowWidth = 1, glowAlpha = 0.3f, shinePeriod = 4f, glint = true };
                case EquipmentTier.Purple:
                    return new Style
                    {
                        outlineAlpha = 0.95f, glowWidth = 2, glowAlpha = 0.35f, flicker = true, shinePeriod = 3.5f, sparkles = 1,
                    };
                case EquipmentTier.Orange:
                    return new Style
                    {
                        outlineAlpha = 1f, glowWidth = 2, glowAlpha = 0.6f, flicker = true, shinePeriod = 2f, embers = true,
                    };
                default:
                    return default;
            }
        }


        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Material material;
        [SerializeField] private Color color;
        [SerializeField] private bool shown;
        [SerializeField] private EquipmentTier tier;

        private SpriteRenderer aura;
        private SpriteRenderer shine;
        private MaterialPropertyBlock block;
        private readonly List<Overlay> overlays = new List<Overlay>();
        private Transform overlayRoot;
        private static Material sharedMaterial;

        /// <summary>Eşyanın üstünde dönen bir PixelLab döngüsü (dünyada durur, savrulan kılıçla dönmez).</summary>
        private class Overlay
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public Color tint;
            /// <summary>Eşyanın boyuna göre konum (sınırların yarı boyu çarpanı).</summary>
            public Vector2 offset;
            public float phase;
        }

        public bool IsShown => shown;
        public Color GlowColor => color;
        public EquipmentTier Tier => tier;
        /// <summary>Arkadaki aura ve öndeki şerit (testler için).</summary>
        public SpriteRenderer Aura => aura;
        public SpriteRenderer Shine => shine;
        /// <summary>Üstünde oynayan PixelLab döngüsü sayısı (pırıltı, yıldızlar, közler).</summary>
        public int SparkleCount => overlays.Count;

        /// <summary>İlk efektli tier: beyaz parlamaz; yeşilden itibaren her tierin kendi efekti var.</summary>
        public const EquipmentTier FirstGlowingTier = EquipmentTier.Green;

        /// <summary>Bu eşya bu tierde efekt taşır mı: yeşilden itibaren, tahta eşyalar hariç; efsane eşya hep parlar.</summary>
        public static bool Shows(EquipmentDefinition item, EquipmentTier tier) =>
            item != null && item.tierGlow && (tier >= FirstGlowingTier || !item.hasTiers);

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
            // Efsane eşya en gösterişli (turuncu) efekti kendi renginde taşır.
            tier = item != null && !item.hasTiers ? EquipmentTier.Orange : equipmentTier;
            color = EquipmentTiers.ColorOf(item, equipmentTier);
            ClearOverlays();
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
            UpdateOverlays(visible ? style : default);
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

        /// <summary>Morda ikinci yıldız katmanı yarım döngü kaydırılır ve aynalanır: daha yoğun, tekrar etmeyen.</summary>
        public const float SecondLayerPhase = 0.5f;
        /// <summary>Yıldızların saydamlığı (göz yormasın).</summary>
        public const float SparkleAlpha = 0.8f;

        // PixelLab döngüleri dünyada durur (savrulan kılıçla dönmez): eşyanın ortasında, tier rengine boyanmış.
        private void UpdateOverlays(Style style)
        {
            var effects = TierEffects.Current;
            var wanted = (style.glint ? 1 : 0) + style.sparkles + (style.embers ? 1 : 0);
            if (wanted == 0 || effects == null)
            {
                if (overlays.Count > 0)
                    ClearOverlays();
                return;
            }
            if (overlays.Count == 0)
                BuildOverlays(style, effects);
            var center = target.bounds.center;
            var extents = target.bounds.extents;
            foreach (var overlay in overlays)
            {
                if (overlay.frames == null || overlay.frames.Length == 0)
                    continue;
                var frame = Mathf.FloorToInt(Time.time * TierEffects.Fps + overlay.phase * overlay.frames.Length);
                overlay.renderer.sprite = overlay.frames[((frame % overlay.frames.Length) + overlay.frames.Length) % overlay.frames.Length];
                overlay.renderer.color = overlay.tint;
                overlay.renderer.sortingLayerID = target.sortingLayerID;
                overlay.renderer.sortingOrder = target.sortingOrder;
                overlay.renderer.transform.position = new Vector3(center.x + extents.x * overlay.offset.x,
                    center.y + extents.y * overlay.offset.y, target.transform.position.z - 2f * DepthOffset);
                overlay.renderer.enabled = true;
            }
        }

        private void BuildOverlays(Style style, TierEffects effects)
        {
            overlayRoot = new GameObject("TierEffects").transform;
            overlayRoot.hideFlags = HideFlags.DontSave;
            var bright = Color.Lerp(color, Color.white, 0.4f);
            if (style.glint)
                AddOverlay(effects.glint, Color.Lerp(color, Color.white, 0.6f), new Vector2(0.6f, 0.6f), 0f, false, effects.material);
            if (style.embers)
                AddOverlay(effects.embers, Color.white, new Vector2(0f, -0.2f), 0f, false, effects.material);
            // Yıldızlar tierin açık renginde, biraz soluk (gösterişsiz).
            for (var i = 0; i < style.sparkles; i++)
                AddOverlay(effects.sparkles, new Color(bright.r, bright.g, bright.b, SparkleAlpha), Vector2.zero,
                    i * SecondLayerPhase, i % 2 == 1, effects.material);
        }

        private void AddOverlay(Sprite[] frames, Color tint, Vector2 offset, float phase, bool flip, Material overlayMaterial)
        {
            if (frames == null || frames.Length == 0)
                return;
            var go = new GameObject("TierOverlay");
            go.transform.SetParent(overlayRoot, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.flipX = flip;
            if (overlayMaterial != null)
                renderer.sharedMaterial = overlayMaterial;
            overlays.Add(new Overlay { renderer = renderer, frames = frames, tint = tint, offset = offset, phase = phase });
        }

        private void ClearOverlays()
        {
            overlays.Clear();
            if (overlayRoot != null)
                Remove(overlayRoot.gameObject);
            overlayRoot = null;
        }

        private void OnDisable() => ClearOverlays();

        private void OnDestroy() => ClearOverlays();

        private static void Remove(GameObject go)
        {
            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
        }
    }
}
