using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Fırtına Kalbi: gövdenin çevresinde ara ara (rastgele aralıkla, rastgele yerde) küçük bir şimşek çatırtısı çakar:
    /// bir an beyaz parlar, camgöbeğine dönerek söner. İki çatırtı birbirinden bağımsız.
    /// </summary>
    public partial class MageMasteryVisuals
    {
        public const int CrackleCount = 2;
        public const float CrackleSeconds = 0.16f;
        public static readonly Vector2 CrackleGap = new Vector2(0.5f, 1.4f);
        /// <summary>Çatırtıların çıkabileceği alan: gövde merkezine göre yarı genişlik / yarı yükseklik (piksel).</summary>
        public static readonly Vector2 CrackleArea = new Vector2(25f, 20f);
        private static readonly Color CrackleCore = new Color(0.95f, 1f, 1f);
        private static readonly Color CrackleEdge = new Color(0.45f, 0.85f, 1f);

        private readonly SpriteRenderer[] crackles = new SpriteRenderer[CrackleCount];
        private readonly float[] crackleAt = new float[CrackleCount];
        private Transform stormRoot;

        public SpriteRenderer[] Crackles => crackles;

        private void RefreshStorm()
        {
            var on = Has(MasteryVisual.StormCrackle);
            if (on && stormRoot == null)
            {
                stormRoot = new GameObject("MasteryStorm").transform;
                stormRoot.SetParent(transform, false);
                stormRoot.localPosition = Center;
                for (var i = 0; i < CrackleCount; i++)
                {
                    crackles[i] = MasteryArt.CreateRenderer("Crackle" + i, stormRoot, Vector3.zero, MasteryArt.Bolt(i, pixelsPerUnit),
                        glowMaterial);
                    crackleAt[i] = time + Random.Range(0f, CrackleGap.y);
                }
            }
            if (stormRoot != null)
                stormRoot.gameObject.SetActive(on);
        }

        private void TickStorm(float deltaTime)
        {
            if (stormRoot == null || !stormRoot.gameObject.activeSelf)
                return;
            for (var i = 0; i < CrackleCount; i++)
            {
                var crackle = crackles[i];
                var age = time - crackleAt[i];
                if (age >= CrackleSeconds)
                {
                    // Sıradaki çakış: yeni yer, yeni yön, yeni bekleme.
                    crackleAt[i] = time + Random.Range(CrackleGap.x, CrackleGap.y);
                    var side = Random.value < 0.5f ? -1f : 1f;
                    var x = side * Random.Range(CrackleArea.x * 0.7f, CrackleArea.x);
                    var y = Random.Range(-CrackleArea.y * 0.6f, CrackleArea.y);
                    crackle.transform.localPosition = new Vector3(x, y, 0f) / pixelsPerUnit;
                    crackle.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));
                    crackle.flipX = side < 0f;
                    crackle.enabled = false;
                    continue;
                }
                if (age < 0f)
                {
                    crackle.enabled = false;
                    continue;
                }
                var k = age / CrackleSeconds;
                crackle.enabled = true;
                crackle.sortingOrder = Order + 1;
                var color = Color.Lerp(CrackleCore, CrackleEdge, k * 1.5f);
                crackle.color = WithAlpha(color, k < 0.3f ? 1f : 1f - (k - 0.3f) / 0.7f);
            }
        }
    }

    public static partial class MasteryArt
    {
        private static readonly Sprite[] bolts = new Sprite[2];

        /// <summary>Küçük zikzak şimşek (iki biçim): parlak çekirdek, kenarında sönük piksel; beyaz, renk SpriteRenderer'dan.</summary>
        public static Sprite Bolt(int variant, float ppu)
        {
            variant = Mathf.Abs(variant) % bolts.Length;
            if (bolts[variant] != null)
                return bolts[variant];
            string[] rows = variant == 0
                ? new[]
                {
                    "....+#",
                    "...+#.",
                    "..+#..",
                    ".+###+",
                    "...+#.",
                    "..+#..",
                    ".+#...",
                    "+#....",
                }
                : new[]
                {
                    "#+....",
                    ".#+...",
                    "+##+..",
                    "...#+.",
                    "..+#..",
                    ".+#+..",
                    "...#+.",
                    "....#+",
                };
            bolts[variant] = Pattern(rows, ppu);
            return bolts[variant];
        }
    }
}
