using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Dövüşçü güçlendirmelerinin 3. seviye görselleri (SHA-260). Kasırga: karakterin dört çaprazında küçük kılıç
    /// savurmaları sırayla (saat yönünde) parlayıp kısa bir yay çizerek söner.
    /// </summary>
    public partial class MasteryVisuals
    {
        public const int WhirlSlashCount = 4;
        /// <summary>Bir tur (dört savurma) süresi (sn) ve her savurmanın görünür kaldığı süre.</summary>
        public const float WhirlCycleSeconds = 1.6f;
        public const float WhirlFlashSeconds = 0.5f;
        /// <summary>Savurmaların merkeze uzaklığı (piksel) ve parlarken taradığı açı (derece).</summary>
        private const float WhirlRadiusPixels = 19f;
        private const float WhirlSweepDegrees = 50f;
        private const float WhirlAlpha = 0.75f;

        private static readonly Color WhirlColor = new Color(0.9f, 0.95f, 1f);
        private readonly SpriteRenderer[] whirl = new SpriteRenderer[WhirlSlashCount];
        private Transform whirlRoot;

        public bool WhirlActive => whirlRoot != null && whirlRoot.gameObject.activeSelf;
        public System.Collections.Generic.IReadOnlyList<SpriteRenderer> Whirl => whirl;

        private void RefreshFighter()
        {
            var whirling = Has(MasteryVisual.WhirlSlashes);
            if (whirling && whirlRoot == null)
                CreateWhirl();
            if (whirlRoot != null)
                whirlRoot.gameObject.SetActive(whirling);
        }

        private void TickFighter(int order)
        {
            if (WhirlActive)
                UpdateWhirl(order);
        }

        private void CreateWhirl()
        {
            whirlRoot = new GameObject("MasteryWhirl").transform;
            whirlRoot.SetParent(transform, false);
            whirlRoot.localPosition = Center;
            for (var i = 0; i < WhirlSlashCount; i++)
                whirl[i] = CreateRenderer("Slash" + i, whirlRoot, Vector3.zero, MasteryArt.Slash(pixelsPerUnit), glowMaterial);
        }

        // Çaprazlar saat yönünde: sağ üst, sağ alt, sol alt, sol üst. Her biri kendi sırasında parlar; parlarken yay
        // biraz döner (savurma hissi), sonra söner.
        private void UpdateWhirl(int order)
        {
            var phase = Mathf.Repeat(time, WhirlCycleSeconds);
            var slot = WhirlCycleSeconds / WhirlSlashCount;
            for (var i = 0; i < WhirlSlashCount; i++)
            {
                var diagonal = 45f - i * 90f;
                var local = phase - i * slot;
                var t = local >= 0f && local < WhirlFlashSeconds ? local / WhirlFlashSeconds : -1f;
                var slash = whirl[i];
                slash.enabled = t >= 0f;
                if (!slash.enabled)
                    continue;
                var rad = diagonal * Mathf.Deg2Rad;
                var pixels = WhirlRadiusPixels + 2f * t;
                slash.transform.localPosition = new Vector3(Mathf.Round(Mathf.Cos(rad) * pixels),
                    Mathf.Round(Mathf.Sin(rad) * pixels * 0.8f), 0f) / pixelsPerUnit;
                slash.transform.localRotation = Quaternion.Euler(0f, 0f, diagonal - WhirlSweepDegrees * (t - 0.5f));
                // Hızlı parlar, yavaş söner.
                var alpha = t < 0.25f ? t / 0.25f : 1f - (t - 0.25f) / 0.75f;
                slash.color = WithAlpha(WhirlColor, WhirlAlpha * alpha);
                // Üstteki çaprazlar gövdenin arkasında, alttakiler önünde.
                slash.sortingOrder = Mathf.Sin(rad) > 0f ? order - 1 : order + 3;
            }
        }
    }

    public static partial class MasteryArt
    {
        private static Sprite slash;

        /// <summary>
        /// Küçük kılıç savurması: dışa (+x) bakan hilal yay, ortası kalın ve parlak, uçları incelir ve söner (beyaz; renk
        /// SpriteRenderer'dan).
        /// </summary>
        public static Sprite Slash(float ppu) => slash != null ? slash : slash = Draw(29, ppu, (x, y) =>
        {
            var angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            if (angle < -62f || angle > 62f)
                return 0f;
            var s = 1f - Mathf.Abs(angle) / 62f;
            // Hilal: dış kenar tam çember, iç kenar merkezden kaymış çember (ortası kalın, uçlar sivri).
            var outer = Mathf.Sqrt(x * x + y * y);
            var inner = Mathf.Sqrt((x + 3.2f) * (x + 3.2f) + y * y);
            if (outer > 12.5f || inner < 12f)
                return 0f;
            var edge = outer > 11.2f ? 1f : 0.6f;
            return (s > 0.55f ? 0.95f : s > 0.25f ? 0.65f : 0.35f) * edge;
        });
    }
}
