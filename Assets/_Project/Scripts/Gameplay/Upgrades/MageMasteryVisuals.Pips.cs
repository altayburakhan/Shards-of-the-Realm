using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Geniş Çubuk: ayakların hemen önünde yan yana dört küçük element noktası (ateş, buz, fırtına, zehir): küçük bir
    /// element çubuğu. Sırayla dolar (her biri parlayıp büyür), dördü dolunca birlikte kısa parlar ve boşalır.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const int PipCount = 4;
        public const float PipSpacingPixels = 7f;
        /// <summary>Çubuğun gövde merkezine göre yüksekliği (piksel): ayakların hemen altı.</summary>
        public const float PipHeightPixels = -27f;
        public const float PipStepSeconds = 0.6f;
        private static readonly Color[] PipColors =
        {
            new Color(1f, 0.5f, 0.2f), new Color(0.55f, 0.85f, 1f), new Color(1f, 0.92f, 0.4f), new Color(0.5f, 1f, 0.4f),
        };
        private readonly SpriteRenderer[] pips = new SpriteRenderer[PipCount];
        private Transform pipRoot;

        public SpriteRenderer[] Pips => pips;

        private void RefreshPips()
        {
            var on = Has(MasteryVisual.ElementPips);
            if (on && pipRoot == null)
            {
                pipRoot = new GameObject("MasteryElementPips").transform;
                pipRoot.SetParent(transform, false);
                pipRoot.localPosition = Center + new Vector3(0f, PipHeightPixels / pixelsPerUnit, 0f);
                for (var i = 0; i < PipCount; i++)
                {
                    var position = new Vector3((i - (PipCount - 1) * 0.5f) * PipSpacingPixels, 0f, 0f) / pixelsPerUnit;
                    pips[i] = MasteryArt.CreateRenderer("Pip" + i, pipRoot, position, MasteryArt.Mote(pixelsPerUnit), glowMaterial);
                }
            }
            if (pipRoot != null)
                pipRoot.gameObject.SetActive(on);
        }

        private void TickPips()
        {
            if (pipRoot == null || !pipRoot.gameObject.activeSelf)
                return;
            // Döngü: 4 adım dolma + 1 adım hepsi dolu (parlama) + boşalma.
            var cycle = (PipCount + 1) * PipStepSeconds;
            var t = Mathf.Repeat(time, cycle);
            var filled = Mathf.FloorToInt(t / PipStepSeconds); // 0..4
            var stepK = t / PipStepSeconds - filled;
            for (var i = 0; i < PipCount; i++)
            {
                float alpha, scale;
                if (filled >= PipCount)
                {
                    // Hepsi dolu: birlikte parlar, adımın sonuna doğru söner.
                    var flash = 1f - stepK;
                    alpha = 0.35f + 0.6f * flash;
                    scale = 0.7f + 0.25f * flash;
                }
                else if (i < filled)
                {
                    alpha = 0.8f;
                    scale = 0.7f;
                }
                else if (i == filled)
                {
                    // Dolmakta: yeni dolan nokta kısa bir pırıltıyla belirir.
                    alpha = 0.3f + 0.5f * stepK;
                    scale = 0.55f + 0.15f * stepK;
                }
                else
                {
                    alpha = 0.3f;
                    scale = 0.55f;
                }
                pips[i].color = WithAlpha(PipColors[i], alpha);
                pips[i].transform.localScale = new Vector3(scale, scale, 1f);
                pips[i].sortingOrder = Order + 1;
            }
        }
    }
}
