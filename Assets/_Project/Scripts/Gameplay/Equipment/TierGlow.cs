using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşyanın tierini gösteren hafif aura: eşyanın arkasında, tier renginde iki katman silüet (biri biraz büyük ve
    /// soluk), yavaşça nabız gibi atar. Beyaz tierde ve tahta eşyalarda (EquipmentDefinition.tierGlow kapalı) yoktur.
    /// Hedef görseli (eldeki kılıç/kalkan, yerdeki eşya) her karede izler: aynı resim, aynalama, görünürlük, hemen
    /// arkasındaki çizim sırası.
    /// </summary>
    public class TierGlow : MonoBehaviour
    {
        /// <summary>Katmanların boyu ve saydamlığı: içte belirgin, dışta soluk.</summary>
        public static readonly (float scale, float alpha)[] Layers = { (1.12f, 0.45f), (1.28f, 0.2f) };
        public const float PulseSpeed = 2.5f;
        public const float PulseAmount = 0.25f;

        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Material material;
        [SerializeField] private Color color;
        [SerializeField] private bool shown;

        private SpriteRenderer[] layers;

        public bool IsShown => shown;
        public Color GlowColor => color;

        /// <summary>Bu eşya bu tierde aura taşır mı: yeşilden itibaren, tahta eşyalar hariç.</summary>
        public static bool Shows(EquipmentDefinition item, EquipmentTier tier) =>
            item != null && item.tierGlow && tier != EquipmentTier.White;

        /// <summary>Hedef görselin aurasını bulur, yoksa ekler.</summary>
        public static TierGlow On(SpriteRenderer renderer, Material glowMaterial)
        {
            if (renderer == null)
                return null;
            if (!renderer.TryGetComponent(out TierGlow glow))
                glow = renderer.gameObject.AddComponent<TierGlow>();
            glow.target = renderer;
            if (glowMaterial != null)
                glow.material = glowMaterial;
            return glow;
        }

        /// <summary>Eşyaya ve tierine göre aurayı açar (rengini ayarlar) ya da kapatır.</summary>
        public void Show(EquipmentDefinition item, EquipmentTier tier)
        {
            shown = Shows(item, tier);
            color = EquipmentTiers.ColorOf(tier);
            Follow();
        }

        private void EnsureLayers()
        {
            if (layers != null)
                return;
            layers = new SpriteRenderer[Layers.Length];
            for (var i = 0; i < Layers.Length; i++)
            {
                var go = new GameObject("TierGlow" + i);
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * Layers[i].scale;
                var renderer = go.AddComponent<SpriteRenderer>();
                if (material != null)
                    renderer.sharedMaterial = material;
                layers[i] = renderer;
            }
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (target == null)
                target = GetComponent<SpriteRenderer>();
            if (target == null)
                return;
            EnsureLayers();
            var visible = shown && target.enabled && target.sprite != null;
            var pulse = 1f - PulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed));
            for (var i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                layer.enabled = visible;
                if (!visible)
                    continue;
                layer.sprite = target.sprite;
                layer.flipX = target.flipX;
                layer.flipY = target.flipY;
                layer.sortingLayerID = target.sortingLayerID;
                layer.sortingOrder = target.sortingOrder - 1;
                layer.color = new Color(color.r, color.g, color.b, Layers[i].alpha * pulse);
            }
        }
    }
}
