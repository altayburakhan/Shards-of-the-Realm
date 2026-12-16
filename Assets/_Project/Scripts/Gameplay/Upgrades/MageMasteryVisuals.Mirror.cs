using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Ayna Rünü: gövdenin arkasında, aynı karenin ayna gibi ters çevrilmiş soluk mor sileti. Yavaşça bir yandan öbür
    /// yana süzülür; ortadan geçerken (gövdenin tam arkasındayken) söner, yanlarda belirginleşir. Yankı hayaletinin habercisi.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const float MirrorSwayPixels = 7f;
        public const float MirrorSwaySeconds = 4f;
        private static readonly Color MirrorEchoColor = new Color(0.72f, 0.55f, 1f);
        private SpriteRenderer mirrorEcho;

        public SpriteRenderer MirrorEchoRenderer => mirrorEcho;

        private void RefreshMirror()
        {
            var on = Has(MasteryVisual.MirrorEcho);
            if (on && mirrorEcho == null)
                mirrorEcho = MasteryArt.CreateRenderer("MasteryMirrorEcho", body.transform.parent, body.transform.localPosition,
                    body.sprite, silhouetteMaterial != null ? silhouetteMaterial : glowMaterial);
            if (mirrorEcho != null)
                mirrorEcho.gameObject.SetActive(on);
        }

        private void TickMirror()
        {
            if (mirrorEcho == null || !mirrorEcho.gameObject.activeSelf)
                return;
            // Gövdenin o anki karesi, ters yönde.
            mirrorEcho.sprite = body.sprite;
            mirrorEcho.flipX = !body.flipX;
            var sway = Mathf.Sin(time * Mathf.PI * 2f / MirrorSwaySeconds);
            mirrorEcho.transform.localPosition = body.transform.localPosition + new Vector3(sway * MirrorSwayPixels, 1f, 0f) / pixelsPerUnit;
            mirrorEcho.transform.localScale = body.transform.localScale;
            mirrorEcho.color = WithAlpha(MirrorEchoColor, 0.16f * Mathf.Abs(sway));
            mirrorEcho.sortingLayerID = body.sortingLayerID;
            mirrorEcho.sortingOrder = Order - 1;
        }
    }
}
