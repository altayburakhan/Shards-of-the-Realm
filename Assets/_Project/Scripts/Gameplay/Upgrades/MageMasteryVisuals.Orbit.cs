using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Yörünge: bel hizasında basık (yere yatık) bir halkada eşit aralıkla dönen üç küçük mor küre. Önden geçen küre
    /// gövdenin önünde ve biraz büyük/parlak, arkadan geçen gövdenin arkasında ve sönük çizilir: derinlik hissi.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const int OrbitMoteCount = 3;
        public const float OrbitRadiusPixels = 26f;
        public const float OrbitFlatten = 0.38f;
        /// <summary>Halkanın gövde merkezine göre yüksekliği (piksel): bel hizası.</summary>
        public const float OrbitHeightPixels = -4f;
        public const float OrbitTurns = 0.3f;
        private static readonly Color OrbitColor = new Color(0.78f, 0.6f, 1f);
        private readonly SpriteRenderer[] orbitMotes = new SpriteRenderer[OrbitMoteCount];
        private Transform orbitRoot;

        public SpriteRenderer[] OrbitMotes => orbitMotes;

        private void RefreshOrbit()
        {
            var on = Has(MasteryVisual.OrbitMotes);
            if (on && orbitRoot == null)
            {
                orbitRoot = new GameObject("MasteryOrbit").transform;
                orbitRoot.SetParent(transform, false);
                orbitRoot.localPosition = Center + new Vector3(0f, OrbitHeightPixels / pixelsPerUnit, 0f);
                for (var i = 0; i < OrbitMoteCount; i++)
                    orbitMotes[i] = MasteryArt.CreateRenderer("Mote" + i, orbitRoot, Vector3.zero, MasteryArt.Mote(pixelsPerUnit), glowMaterial);
            }
            if (orbitRoot != null)
                orbitRoot.gameObject.SetActive(on);
        }

        private void TickOrbit()
        {
            if (orbitRoot == null || !orbitRoot.gameObject.activeSelf)
                return;
            for (var i = 0; i < OrbitMoteCount; i++)
            {
                var angle = (time * OrbitTurns + (float)i / OrbitMoteCount) * Mathf.PI * 2f;
                var depth = -Mathf.Sin(angle); // 1 = en önde (aşağıda), -1 = en arkada
                var position = new Vector3(Mathf.Cos(angle) * OrbitRadiusPixels, Mathf.Sin(angle) * OrbitRadiusPixels * OrbitFlatten, 0f);
                var mote = orbitMotes[i];
                mote.transform.localPosition = position / pixelsPerUnit;
                var scale = 0.85f + 0.15f * depth;
                mote.transform.localScale = new Vector3(scale, scale, 1f);
                mote.color = WithAlpha(OrbitColor, 0.75f + 0.25f * depth);
                mote.sortingOrder = depth >= 0f ? Order + 2 : Order - 2;
            }
        }
    }

    public static partial class MasteryArt
    {
        private static Sprite mote;

        /// <summary>Küçük ışık küresi: 3 piksellik parlak çekirdek, yarı saydam halka, sönük hale (beyaz).</summary>
        public static Sprite Mote(float ppu) => mote != null ? mote : mote = Draw(9, ppu, (x, y) =>
        {
            var d = Mathf.Sqrt(x * x + y * y);
            return d <= 1.6f ? 1f : d <= 2.8f ? 0.6f : d <= 4.2f ? 0.2f : 0f;
        });
    }
}
