using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Simya: başın üstünde süzülen küçük altın dönüşüm mührü (çember içinde üçgen; PixelLab görseli). Para gibi dikey
    /// ekseninde ağır ağır döner (genişliği daralıp açılır), hafifçe iner kalkar ve nefes alır gibi parlar.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const string AlchemySigilSpritePath = "Effects/mastery_alchemy_sigil";
        /// <summary>Mührün gövde merkezinin üstündeki yüksekliği (piksel).</summary>
        public const float AlchemyHeadPixels = 45f;
        public const float AlchemyTurnSeconds = 3.2f;
        private static readonly Color AlchemyColor = new Color(1f, 0.92f, 0.6f);
        private SpriteRenderer alchemySigil;

        public SpriteRenderer AlchemySigilRenderer => alchemySigil;

        private void RefreshAlchemy()
        {
            var on = Has(MasteryVisual.AlchemySigil);
            if (on && alchemySigil == null)
            {
                var sprite = Resources.Load<Sprite>(AlchemySigilSpritePath);
                if (sprite == null)
                    return;
                alchemySigil = MasteryArt.CreateRenderer("MasteryAlchemySigil", transform, Center, sprite, glowMaterial);
            }
            if (alchemySigil != null)
                alchemySigil.gameObject.SetActive(on);
        }

        private void TickAlchemy()
        {
            if (alchemySigil == null || !alchemySigil.gameObject.activeSelf)
                return;
            var bob = Mathf.Sin(time * 2f) * 1.5f;
            alchemySigil.transform.localPosition = Center + new Vector3(0f, (AlchemyHeadPixels + bob) / pixelsPerUnit, 0f);
            // Para gibi dönüş: genişlik cos ile daralır, hiç sıfıra inmez (ince çizgi olarak görünür kalsın).
            var turn = Mathf.Cos(time * Mathf.PI * 2f / AlchemyTurnSeconds);
            alchemySigil.transform.localScale = new Vector3(Mathf.Sign(turn) * Mathf.Max(0.15f, Mathf.Abs(turn)), 1f, 1f);
            alchemySigil.color = WithAlpha(AlchemyColor, 0.65f + 0.2f * Mathf.Sin(time * 2.6f));
            alchemySigil.sortingOrder = Order + 2;
        }
    }
}
