using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Sekme: karakterin çevresinde, görünmez basık bir halkanın iç kenarına çarpa çarpa seken küçük altın kıvılcım
    /// (yıldız çokgeni çizer: her sekmede 144° ilerler). Arkasında sönen üç noktalı kısa iz; çarptığı anda kısa parlar.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const int RicochetTrailCount = 3;
        public const float RicochetRadiusPixels = 25f;
        public const float RicochetFlatten = 0.6f;
        public const float RicochetLegSeconds = 0.45f;
        public const float RicochetStepDegrees = 144f;
        public const float RicochetTrailLag = 0.035f;
        private static readonly Color RicochetColor = new Color(1f, 0.9f, 0.55f);
        private readonly SpriteRenderer[] ricochetDots = new SpriteRenderer[RicochetTrailCount + 1];
        private Transform ricochetRoot;

        public SpriteRenderer RicochetSparkRenderer => ricochetDots[0];

        private void RefreshRicochet()
        {
            var on = Has(MasteryVisual.RicochetSpark);
            if (on && ricochetRoot == null)
            {
                ricochetRoot = new GameObject("MasteryRicochet").transform;
                ricochetRoot.SetParent(transform, false);
                ricochetRoot.localPosition = Center;
                for (var i = 0; i < ricochetDots.Length; i++)
                    ricochetDots[i] = MasteryArt.CreateRenderer(i == 0 ? "Spark" : "Trail" + i, ricochetRoot, Vector3.zero,
                        MasteryArt.Mote(pixelsPerUnit), glowMaterial);
            }
            if (ricochetRoot != null)
                ricochetRoot.gameObject.SetActive(on);
        }

        /// <summary>Kıvılcımın t anındaki yeri (piksel, gövde merkezine göre): iki çarpma noktası arasında düz gider.</summary>
        public static Vector2 RicochetPoint(float t)
        {
            var leg = Mathf.Floor(t / RicochetLegSeconds);
            var k = t / RicochetLegSeconds - leg;
            return Vector2.Lerp(RicochetCorner(leg), RicochetCorner(leg + 1f), k);
        }

        private static Vector2 RicochetCorner(float index)
        {
            var angle = (90f + index * RicochetStepDegrees) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * RicochetFlatten) * RicochetRadiusPixels;
        }

        private void TickRicochet()
        {
            if (ricochetRoot == null || !ricochetRoot.gameObject.activeSelf)
                return;
            // Çarpma anında kısa parlama: bacağın başında en parlak.
            var sinceHit = Mathf.Repeat(time, RicochetLegSeconds);
            var hit = Mathf.Max(0f, 1f - sinceHit / 0.12f);
            for (var i = 0; i < ricochetDots.Length; i++)
            {
                var point = RicochetPoint(time - i * RicochetTrailLag);
                var dot = ricochetDots[i];
                dot.transform.localPosition = point / pixelsPerUnit;
                var scale = i == 0 ? 0.8f + 0.4f * hit : 0.7f - i * 0.12f;
                dot.transform.localScale = new Vector3(scale, scale, 1f);
                dot.color = WithAlpha(RicochetColor, i == 0 ? 0.9f : 0.55f - i * 0.15f);
                // Gövdenin altındaki yarıda önde, üstündeki yarıda arkada.
                dot.sortingOrder = point.y < 0f ? Order + 2 : Order - 2;
            }
        }
    }
}
