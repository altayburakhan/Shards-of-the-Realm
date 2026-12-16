using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Dövüşçü güçlendirmelerinin 3. seviye görselleri (SHA-260). Kasırga: karakterin dört çaprazında küçük kılıç
    /// savurmaları sırayla (saat yönünde) parlayıp kısa bir yay çizerek söner. Ruh Kılıçları: karakterin etrafında
    /// yavaşça dönen üç küçük, soluk mavi hayalet kılıç; her biri hafifçe yükselip alçalır. Savaş Ritmi: ayakların
    /// altında sarı aura; her yükte biraz büyür ve parlar (yeni yükte kısa bir parlama), yükler dolunca nabız atar,
    /// boşalınca söner.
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

        public const int SpiritBladeCount = 3;
        private const float SpiritRadiusPixels = 24f;
        private const float SpiritTurns = 0.18f;
        private const float SpiritFlatten = 0.5f;
        private static readonly Color SpiritColor = new Color(0.62f, 0.9f, 1f);
        private readonly SpriteRenderer[] spirits = new SpriteRenderer[SpiritBladeCount];
        private Transform spiritRoot;

        public bool SpiritActive => spiritRoot != null && spiritRoot.gameObject.activeSelf;

        private const float RhythmFeetPixels = -21f;
        private static readonly Color RhythmColor = new Color(1f, 0.82f, 0.3f);
        private SpriteRenderer rhythmAura;
        private BattleRhythm rhythm;
        private int rhythmShown;
        private float rhythmFlash;
        private float rhythmLevel;

        public SpriteRenderer RhythmAura => rhythmAura;
        public System.Collections.Generic.IReadOnlyList<SpriteRenderer> Spirits => spirits;

        public bool WhirlActive => whirlRoot != null && whirlRoot.gameObject.activeSelf;
        public System.Collections.Generic.IReadOnlyList<SpriteRenderer> Whirl => whirl;

        private void RefreshFighter()
        {
            var whirling = Has(MasteryVisual.WhirlSlashes);
            if (whirling && whirlRoot == null)
                CreateWhirl();
            if (whirlRoot != null)
                whirlRoot.gameObject.SetActive(whirling);

            var haunted = Has(MasteryVisual.SpiritBlades);
            if (haunted && spiritRoot == null)
            {
                spiritRoot = new GameObject("MasterySpirits").transform;
                spiritRoot.SetParent(transform, false);
                spiritRoot.localPosition = Center;
                for (var i = 0; i < SpiritBladeCount; i++)
                    spirits[i] = CreateRenderer("Blade" + i, spiritRoot, Vector3.zero, MasteryArt.GhostBlade(pixelsPerUnit), glowMaterial);
            }
            if (spiritRoot != null)
                spiritRoot.gameObject.SetActive(haunted);

            var rhythmic = Has(MasteryVisual.RhythmAura);
            if (rhythmic && rhythmAura == null)
                rhythmAura = CreateRenderer("MasteryRhythm", transform, Center + new Vector3(0f, RhythmFeetPixels / pixelsPerUnit, 0f),
                    MasteryArt.FloorGlow(pixelsPerUnit), glowMaterial);
            if (rhythmAura != null)
                rhythmAura.gameObject.SetActive(rhythmic);
        }

        private void TickFighter(int order, float deltaTime)
        {
            if (WhirlActive)
                UpdateWhirl(order);
            if (SpiritActive)
                UpdateSpirits(order);
            if (rhythmAura != null && rhythmAura.gameObject.activeSelf)
                UpdateRhythm(order, deltaTime);
        }

        private void UpdateRhythm(int order, float deltaTime)
        {
            if (rhythm == null)
                rhythm = GetComponent<BattleRhythm>();
            var stacks = rhythm != null ? rhythm.Stacks : 0;
            var max = rhythm != null ? Mathf.Max(1, rhythm.MaxStacks) : 1;
            if (stacks > rhythmShown)
                rhythmFlash = 1f;
            rhythmShown = stacks;
            var target = stacks / (float)max;
            rhythmLevel = Mathf.MoveTowards(rhythmLevel, target, 4f * deltaTime);
            rhythmFlash = Mathf.Max(0f, rhythmFlash - 3f * deltaTime);
            var full = stacks > 0 && stacks >= max;
            var pulse = full ? 0.5f + 0.5f * Mathf.Sin(time * 8f) : 0f;
            var alpha = rhythmLevel <= 0.001f ? 0f : 0.3f + 0.45f * rhythmLevel + 0.25f * rhythmFlash + 0.15f * pulse;
            rhythmAura.color = WithAlpha(RhythmColor, Mathf.Clamp01(alpha));
            var size = 1.05f + 0.5f * rhythmLevel + 0.1f * rhythmFlash;
            rhythmAura.transform.localScale = new Vector3(size, size, 1f);
            rhythmAura.sortingOrder = order - 3;
        }

        // Kılıçlar ucu yukarıda, dik süzülür; basık bir halkada döner, arkadakiler gövdenin arkasında ve daha soluk.
        private void UpdateSpirits(int order)
        {
            for (var i = 0; i < SpiritBladeCount; i++)
            {
                var angle = (time * SpiritTurns * 360f + i * 360f / SpiritBladeCount) * Mathf.Deg2Rad;
                var bob = Mathf.Sin(time * 2.2f + i * 2.1f) * 1.5f;
                var blade = spirits[i];
                blade.transform.localPosition = new Vector3(Mathf.Round(Mathf.Cos(angle) * SpiritRadiusPixels),
                    Mathf.Round(Mathf.Sin(angle) * SpiritRadiusPixels * SpiritFlatten + 6f + bob), 0f) / pixelsPerUnit;
                var front = Mathf.Sin(angle) < 0f;
                blade.sortingOrder = front ? order + 3 : order - 1;
                blade.color = WithAlpha(SpiritColor, front ? 0.6f : 0.35f);
            }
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
        private static Sprite ghostBlade;
        private static Sprite floorGlow;

        /// <summary>Yerdeki basık ışık halkası (37×15): kenarı parlak, içi soluk, merkez boş değil (aura gibi).</summary>
        public static Sprite FloorGlow(float ppu)
        {
            if (floorGlow != null)
                return floorGlow;
            const int width = 37, height = 15;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var dx = (x + 0.5f - width * 0.5f) / (width * 0.5f);
                    var dy = (y + 0.5f - height * 0.5f) / (height * 0.5f);
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var a = d > 1f ? 0f : d > 0.82f ? 0.9f : d > 0.6f ? 0.45f : 0.22f;
                    if (a > 0f)
                        pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            floorGlow = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu);
            floorGlow.hideFlags = HideFlags.DontSave;
            return floorGlow;
        }

        /// <summary>Satırlarla çizilmiş küçük desen ('#' 1, '+' 0.6, '.' boş; ilk satır üstte); beyaz, renk SpriteRenderer'dan.</summary>
        public static Sprite Pattern(string[] rows, float ppu)
        {
            var height = rows.Length;
            var width = rows[0].Length;
            var pixels = new Color32[width * height];
            for (var row = 0; row < height; row++)
            {
                for (var x = 0; x < width; x++)
                {
                    var c = rows[row][x];
                    var a = c == '#' ? 1f : c == '+' ? 0.6f : 0f;
                    if (a > 0f)
                        pixels[(height - 1 - row) * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>Küçük hayalet kılıç: ucu yukarıda dik kılıç (9×17): parlak ağız, koyu çizgili orta, balçak ve kabza.</summary>
        public static Sprite GhostBlade(float ppu)
        {
            if (ghostBlade != null)
                return ghostBlade;
            // Satırlar yukarıdan aşağı; '#' parlak, '+' orta, '.' soluk.
            string[] rows =
            {
                "....+....",
                "...+#+...",
                "....+....",
                ".+#####+.",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "...+#+...",
                "....#....",
                "....#....",
                "....+....",
                ".........",
            };
            // Ucu yukarıda (haç gibi görünmesin): satırlar ters sırayla.
            System.Array.Reverse(rows);
            ghostBlade = Pattern(rows, ppu);
            return ghostBlade;
        }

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
