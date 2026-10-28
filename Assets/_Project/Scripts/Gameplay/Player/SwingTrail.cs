using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Kılıç savurma izi: vuruş alanının dış kenarında, kılıçla aynı yönde açılan ve geride kalan kısmı sönen
    /// hilal biçiminde piksel iz (4 kare). Açı ve menzil o anki değerlerden gelir (Geniş Yelpaze büyütür);
    /// kritik vuruşta altın sarısı, Kombo'da daha kalın; Ağır Darbe son tier'ında iç tarafı hafif kırmızı; Büyü Kılıcı'nda
    /// mor ve yer yer parıldayan bir büyü izi (bütün çevreyi saran daire).
    /// Karelere SwingTrailArt çizer, aynı boy için önbellekten gelir.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class SwingTrail : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer trail;
        [SerializeField] private float pixelsPerUnit = 52f;
        [Tooltip("Savurma bittikten sonra izin sönme süresi (sn).")]
        [SerializeField] private float fadeSeconds = 0.1f;
        [SerializeField] private int frontOrder = 8;
        [SerializeField] private int behindOrder = 3;

        private PlayerCombat combat;
        private Sprite[] frames;
        private float elapsed = -1f;
        private float duration;

        public SpriteRenderer Renderer => trail;
        public bool IsPlaying => elapsed >= 0f && elapsed < duration;
        public int CurrentFrame { get; private set; } = -1;
        /// <summary>İzin iç tarafı hafif kırmızı (Ağır Darbe son tier'ı, MasteryVisuals açar).</summary>
        public bool RedCore { get; set; }

        public void Configure(SpriteRenderer renderer, float ppu)
        {
            trail = renderer;
            pixelsPerUnit = ppu;
            if (trail != null)
                trail.enabled = false;
        }

        /// <summary>Saldırı yapıldı (PlayerCombat.Attacked; testlerde elle çağrılabilir).</summary>
        public void Play(int streak)
        {
            if (trail == null || combat == null)
                return;
            var style = new SwingTrailArt.Style(combat.SwingArc, combat.AttackRange, combat.LastHitWasCritical, PlayerCombat.IsCombo(streak),
                RedCore, combat.HitsAllAround);
            frames = SwingTrailArt.Frames(style, pixelsPerUnit);
            var aimAngle = AimMath.Angle(combat.Aim);
            trail.transform.localRotation = Quaternion.Euler(0f, 0f, aimAngle);
            // Kareler saat yönünde süpürmeyi çizer; ters yönde dikey aynalanır.
            trail.flipY = !combat.SwingClockwise;
            trail.sortingOrder = PlayerCombat.SwordSortingOrder(aimAngle, frontOrder, behindOrder);
            duration = combat.SwingVisualSeconds + fadeSeconds;
            elapsed = 0f;
            Show(0);
        }

        /// <summary>Zamanı ilerletir (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            if (elapsed < 0f)
                return;
            elapsed += deltaTime;
            if (elapsed >= duration)
            {
                elapsed = -1f;
                CurrentFrame = -1;
                trail.enabled = false;
                return;
            }
            Show(Mathf.Min(SwingTrailArt.FrameCount - 1, Mathf.FloorToInt(elapsed / duration * SwingTrailArt.FrameCount)));
        }

        private void Show(int frame)
        {
            CurrentFrame = frame;
            trail.sprite = frames[frame];
            trail.enabled = true;
        }

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            if (trail != null)
                trail.enabled = false;
        }

        private void OnEnable()
        {
            if (combat == null)
                combat = GetComponent<PlayerCombat>();
            combat.Attacked += Play;
        }

        private void OnDisable()
        {
            combat.Attacked -= Play;
            if (trail != null)
                trail.enabled = false;
            elapsed = -1f;
        }

        private void Update() => Tick(Time.deltaTime);
    }

    /// <summary>Savurma izinin kareleri: hilal biçimi, keskin piksel kenarlı, 3 ton renk; boyuna göre önbelleklenir.</summary>
    public static class SwingTrailArt
    {
        public const int FrameCount = 4;
        /// <summary>Her karede izin ucu (süpürmenin ilerlemesi), geride kalan sönen kısmın uzunluğu ve genel saydamlık.</summary>
        private static readonly float[] Heads = { 0.4f, 0.75f, 1f, 1f };
        private static readonly float[] Tails = { 0.6f, 0.7f, 0.8f, 0.55f };
        private static readonly float[] Opacity = { 1f, 1f, 0.9f, 0.55f };

        private static readonly Color[] Normal = { new Color(1f, 1f, 1f), new Color(0.80f, 0.90f, 1f), new Color(0.50f, 0.69f, 0.90f) };
        private static readonly Color[] Critical = { new Color(1f, 0.97f, 0.78f), new Color(1f, 0.84f, 0.35f), new Color(0.88f, 0.60f, 0.16f) };
        /// <summary>Büyü Kılıcı'nın izi: mor tonlar; kritikte pembeye çalar.</summary>
        private static readonly Color[] Arcane = { new Color(0.93f, 0.82f, 1f), new Color(0.72f, 0.45f, 0.98f), new Color(0.45f, 0.2f, 0.75f) };
        private static readonly Color[] ArcaneCritical = { new Color(1f, 0.85f, 0.97f), new Color(0.98f, 0.45f, 0.85f), new Color(0.7f, 0.2f, 0.62f) };
        private static readonly Color ArcaneSparkle = new Color(1f, 1f, 1f);

        /// <summary>Kırmızı izde iç ton (dış kenar değil, oyuncuya bakan taraf).</summary>
        private static readonly Color RedInner = new Color(0.93f, 0.38f, 0.36f);

        private static readonly Dictionary<Style, Sprite[]> Cache = new Dictionary<Style, Sprite[]>();

        public readonly struct Style : System.IEquatable<Style>
        {
            public readonly int Arc;
            public readonly int RangeCenti;
            public readonly bool Critical;
            public readonly bool Combo;
            public readonly bool RedCore;
            public readonly bool Arcane;

            public Style(float arcDegrees, float range, bool critical, bool combo, bool redCore = false, bool arcane = false)
            {
                Arcane = arcane;
                Arc = Mathf.Clamp(Mathf.RoundToInt(arcDegrees), 1, 360);
                RangeCenti = Mathf.Max(10, Mathf.RoundToInt(range * 100f));
                Critical = critical;
                Combo = combo;
                RedCore = redCore;
            }

            public float Range => RangeCenti / 100f;
            public bool Equals(Style other) => Arc == other.Arc && RangeCenti == other.RangeCenti && Critical == other.Critical && Combo == other.Combo &&
                RedCore == other.RedCore && Arcane == other.Arcane;
            public override bool Equals(object obj) => obj is Style other && Equals(other);
            public override int GetHashCode() =>
                ((Arc * 397) ^ RangeCenti) * 16 + (Arcane ? 8 : 0) + (RedCore ? 4 : 0) + (Critical ? 2 : 0) + (Combo ? 1 : 0);
        }

        /// <summary>İzin kalınlığı (birim): menzile göre, Kombo'da daha kalın.</summary>
        public static float Width(Style style) => Mathf.Clamp(style.Range * 0.32f, 0.18f, 0.9f) * (style.Combo ? 1.4f : 1f);

        public static Sprite[] Frames(Style style, float pixelsPerUnit)
        {
            if (Cache.TryGetValue(style, out var cached) && cached[0] != null)
                return cached;
            var frames = new Sprite[FrameCount];
            for (var i = 0; i < FrameCount; i++)
                frames[i] = Draw(style, pixelsPerUnit, Heads[i], Tails[i], Opacity[i]);
            Cache[style] = frames;
            return frames;
        }

        /// <summary>
        /// Nişan +x yönüne bakarken iz: kılıç +yarı açıdan −yarı açıya süpürür (AimMath.SwingAngle). s: süpürmedeki yer
        /// (0 başlangıç, 1 son); kalınlık sin(π·s) ile ortada en fazla, uçlarda sivri.
        /// </summary>
        private static Sprite Draw(Style style, float ppu, float head, float tail, float opacity)
        {
            var radius = style.Range;
            var width = Width(style);
            var half = style.Arc * 0.5f;
            var size = Mathf.CeilToInt(radius * ppu * 2f) + 2;
            var center = size * 0.5f;
            var palette = style.Arcane ? (style.Critical ? ArcaneCritical : Arcane) : style.Critical ? Critical : Normal;
            var pixels = new Color32[size * size];

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - center) / ppu;
                    var dy = (y + 0.5f - center) / ppu;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > radius || r < 0.0001f)
                        continue;
                    var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (angle > half || angle < -half)
                        continue;
                    var s = (half - angle) / style.Arc;
                    if (s > head)
                        continue;
                    // Geride kalan kısım saydamlaşmak yerine incelir: iz tek parça, kuyruğu sivri bir hilal kalır.
                    var fade = Mathf.Clamp01(1f - (head - s) / tail);
                    var w = width * Mathf.Sin(Mathf.PI * Mathf.Clamp01(s)) * Mathf.Sqrt(fade);
                    var depth = (radius - r) / Mathf.Max(0.0001f, w);
                    if (w <= 0f || depth > 1f)
                        continue;
                    var tone = depth < 0.3f ? 0 : depth < 0.65f ? 1 : 2;
                    var color = style.RedCore && tone == 2 ? RedInner : palette[tone];
                    // Büyü izi yer yer parıldar (sabit desen: kareler arasında titremez).
                    if (style.Arcane && tone > 0 && (x * 73 + y * 151) % 23 == 0)
                        color = ArcaneSparkle;
                    color.a = opacity * (tone == 2 ? 0.8f : 1f);
                    pixels[y * size + x] = color;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
