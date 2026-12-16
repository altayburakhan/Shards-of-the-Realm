using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Bataklık Ruhu: ayakların altında yavaşça kıpırdayan (genişleyip daralan) soluk yeşil zehir birikintisi; ondan
    /// kısa yükselip sönen küçük kabarcıklar.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const float SwampFeetPixels = -19f;
        private static readonly Color SwampColor = new Color(0.45f, 0.95f, 0.35f);
        private SpriteRenderer swampPool;
        private ParticleSystem swampBubbles;

        public SpriteRenderer SwampPoolRenderer => swampPool;
        public ParticleSystem SwampBubbles => swampBubbles;

        private void RefreshSwamp()
        {
            var on = Has(MasteryVisual.SwampPool);
            if (on && swampPool == null)
            {
                swampPool = MasteryArt.CreateRenderer("MasterySwampPool", transform,
                    Center + new Vector3(0f, SwampFeetPixels / pixelsPerUnit, 0f), MasteryArt.FloorGlow(pixelsPerUnit), glowMaterial);
                var colors = new Gradient();
                colors.SetKeys(
                    new[] { new GradientColorKey(new Color(0.7f, 1f, 0.55f), 0f), new GradientColorKey(SwampColor, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.2f), new GradientAlphaKey(0f, 1f) });
                swampBubbles = CreateRising("MasterySwampBubbles", SwampFeetPixels, 26f, new Vector2(0.4f, 0.8f),
                    new Vector2(0.12f, 0.25f), new Vector2(1.5f, 2.5f), colors, 10f, 0f);
            }
            if (swampPool != null)
            {
                swampPool.gameObject.SetActive(on);
                swampBubbles.gameObject.SetActive(on);
            }
        }

        private void TickSwamp()
        {
            if (swampPool == null || !swampPool.gameObject.activeSelf)
                return;
            // Birikinti nefes alır gibi: yatayda biraz genişler, dikeyde biraz daralır.
            var wobble = Mathf.Sin(time * 2.2f);
            swampPool.transform.localScale = new Vector3(1.05f + 0.06f * wobble, 0.9f - 0.05f * wobble, 1f);
            swampPool.color = WithAlpha(SwampColor, 0.32f + 0.06f * Mathf.Sin(time * 3.1f));
            swampPool.sortingOrder = Order - 3;
            swampBubbles.GetComponent<ParticleSystemRenderer>().sortingOrder = Order + 1;
        }
    }
}
