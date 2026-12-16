using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Yansıtan Kalkan 3. seviye görseli (SHA-260): eldeki kalkan birkaç saniyede bir ayna gibi parlar: kalkanın siluetini
    /// gümüş-mavi bir ışık kısa süre kaplar ve köşesinde küçük dört kollu bir ışıltı yanıp söner. Kalkan elde
    /// görünmüyorsa (duvar olarak dikili, gizli kare) parlama da yok.
    /// </summary>
    public partial class SentinelMasteryVisuals
    {
        public const float MirrorPeriodSeconds = 2.4f;
        public const float MirrorFlashSeconds = 0.45f;
        private static readonly Color MirrorColor = new Color(0.78f, 0.95f, 1f);
        private SpriteRenderer mirrorSheen;
        private SpriteRenderer mirrorGlint;

        public SpriteRenderer MirrorSheen => mirrorSheen;

        private void RefreshMirror()
        {
            if (!Has(MasteryVisual.MirrorShine) || mirrorSheen != null || shield == null)
                return;
            // Kalkanın çocuğu: blok ve yürüme animasyonuyla birlikte hareket eder, aynalanır.
            mirrorSheen = MasteryArt.CreateRenderer("MirrorSheen", shield.transform, Vector3.zero, shield.sprite, silhouetteMaterial);
            mirrorGlint = MasteryArt.CreateRenderer("MirrorGlint", shield.transform, new Vector3(4f, 5f, 0f) / pixelsPerUnit,
                MasteryArt.Star(pixelsPerUnit), glowMaterial);
            mirrorGlint.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        }

        private void TickMirror()
        {
            if (mirrorSheen == null)
                return;
            var visible = Has(MasteryVisual.MirrorShine) && shield.enabled && shield.sprite != null;
            mirrorSheen.enabled = visible;
            mirrorGlint.enabled = visible;
            if (!visible)
                return;
            var phase = Mathf.Repeat(time, MirrorPeriodSeconds);
            var t = phase < MirrorFlashSeconds ? phase / MirrorFlashSeconds : 1f;
            // Hızlı parlar, yavaş söner; arada kapalı.
            var flash = t >= 1f ? 0f : t < 0.25f ? t / 0.25f : 1f - (t - 0.25f) / 0.75f;
            mirrorSheen.sprite = shield.sprite;
            mirrorSheen.flipX = shield.flipX;
            mirrorSheen.sortingLayerID = shield.sortingLayerID;
            mirrorSheen.sortingOrder = shield.sortingOrder + 1;
            mirrorSheen.color = new Color(MirrorColor.r, MirrorColor.g, MirrorColor.b, 0.5f * flash);
            mirrorGlint.sortingLayerID = shield.sortingLayerID;
            mirrorGlint.sortingOrder = shield.sortingOrder + 2;
            mirrorGlint.transform.localPosition = new Vector3(shield.flipX ? -4f : 4f, 5f, 0f) / pixelsPerUnit;
            mirrorGlint.transform.localRotation = Quaternion.Euler(0f, 0f, 45f * t);
            mirrorGlint.color = new Color(1f, 1f, 1f, 0.95f * flash);
        }
    }
}
