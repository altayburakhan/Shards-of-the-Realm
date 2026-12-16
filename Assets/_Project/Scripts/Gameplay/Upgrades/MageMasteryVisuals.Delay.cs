using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Gecikme: ayakların altında, yere yatık (basık) saat rünü (ince halka, dört çentik, noktalı iç halka) yavaşça
    /// döner; saniyede bir saat tıkı gibi kısa parlar, arada sönükleşir.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const float DelayFeetPixels = -20f;
        public const float DelayFlatten = 0.4f;
        public const float DelayScale = 1f;
        /// <summary>Dönüş hızı (derece/sn): saat yönünde, ağır.</summary>
        public const float DelayTurnSpeed = -20f;
        private static readonly Color DelayColor = new Color(0.6f, 0.85f, 1f);
        private Transform delayRoot;
        private SpriteRenderer delayRune;

        public SpriteRenderer DelayRuneRenderer => delayRune;

        private void RefreshDelay()
        {
            var on = Has(MasteryVisual.DelayRune);
            if (on && delayRoot == null)
            {
                // Basıklık ebeveynde, dönüş çocukta: dönen çember yerde yatıyormuş gibi elips çizer.
                delayRoot = new GameObject("MasteryDelayRune").transform;
                delayRoot.SetParent(transform, false);
                delayRoot.localPosition = Center + new Vector3(0f, DelayFeetPixels / pixelsPerUnit, 0f);
                delayRoot.localScale = new Vector3(DelayScale, DelayScale * DelayFlatten, 1f);
                delayRune = MasteryArt.CreateRenderer("Rune", delayRoot, Vector3.zero, MasteryArt.ClockRune(pixelsPerUnit), glowMaterial);
            }
            if (delayRoot != null)
                delayRoot.gameObject.SetActive(on);
        }

        private void TickDelay()
        {
            if (delayRoot == null || !delayRoot.gameObject.activeSelf)
                return;
            delayRune.transform.localRotation = Quaternion.Euler(0f, 0f, time * DelayTurnSpeed);
            // Saniyede bir tık: hızla parlar, yavaşça söner.
            var tick = Mathf.Repeat(time, 1f);
            var flash = tick < 0.08f ? tick / 0.08f : Mathf.Max(0f, 1f - (tick - 0.08f) / 0.5f);
            delayRune.color = WithAlpha(DelayColor, 0.45f + 0.35f * flash);
            delayRune.sortingOrder = Order - 3;
        }
    }

    public static partial class MasteryArt
    {
        public const int ClockRuneRadius = 24;
        private static Sprite clockRune;

        /// <summary>Saat rünü: ince dış halka, dışa taşan dört çentik, araları dörder noktalı iç halka (beyaz).</summary>
        public static Sprite ClockRune(float ppu) => clockRune != null ? clockRune : clockRune = Draw(ClockRuneRadius * 2 + 6, ppu, (x, y) =>
        {
            var r = Mathf.Sqrt(x * x + y * y);
            var angle = Mathf.Repeat(Mathf.Atan2(y, x) * Mathf.Rad2Deg, 360f);
            var nearCardinal = Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Round(angle / 90f) * 90f));
            if (Mathf.Abs(r - ClockRuneRadius) <= 0.75f)
                return 1f;
            // Çentikler: halkadan dışa ve içe 3 piksel.
            if (nearCardinal * Mathf.Deg2Rad * r <= 0.8f && r > ClockRuneRadius - 4f && r < ClockRuneRadius + 3f)
                return 1f;
            // Noktalı iç halka: 22,5 derecede bir nokta.
            var nearDot = Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Round(angle / 22.5f) * 22.5f));
            if (Mathf.Abs(r - (ClockRuneRadius - 7f)) <= 0.8f && nearDot * Mathf.Deg2Rad * r <= 0.9f)
                return 0.6f;
            return 0f;
        });
    }
}
