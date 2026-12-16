using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>Kızıl Kor: ayakların çevresinden yükselen, sıcak beyazdan kızıla dönüp sönen küçük korlar.</summary>
    public partial class MageMasteryVisuals
    {
        private ParticleSystem embers;

        public ParticleSystem Embers => embers;

        private void RefreshEmber()
        {
            var on = Has(MasteryVisual.EmberRise);
            if (on && embers == null)
            {
                var colors = new Gradient();
                colors.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1f, 0.85f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.15f), 0.4f),
                        new GradientColorKey(new Color(0.75f, 0.12f, 0.08f), 1f),
                    },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
                embers = CreateRising("MasteryEmbers", -18f, 30f, new Vector2(1.1f, 1.7f), new Vector2(0.3f, 0.55f),
                    new Vector2(2f, 3f), colors, 12f, -0.03f);
            }
            if (embers != null)
                embers.gameObject.SetActive(on);
        }

        private void TickEmber()
        {
            if (embers != null && embers.gameObject.activeSelf)
                embers.GetComponent<ParticleSystemRenderer>().sortingOrder = Order + 1;
        }
    }
}
