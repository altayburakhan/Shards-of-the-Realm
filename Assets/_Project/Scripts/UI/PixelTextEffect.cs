using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Pikselli yazı süsü: harflerin çevresinde 8 yönlü, tam bir sanat pikseli kalınlığında koyu kontur, altında bir piksel
    /// aşağı düşen gölge ve isteğe bağlı dikey renk geçişi (her harfin üstü açık, altı koyu; başlıklarda altın).
    /// Kalınlık tuvalden hesaplanır: 640x360 tuvalde 1, 1280x720'de 2 birim; ölçeklenmiş pencerelerin içinde de aynı kalır.
    /// Unity'nin Outline'ı yalnız 4 çapraz kopya çizer, köşeler ve ince harfler dişli görünür; bu 8 yönlüdür.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class PixelTextEffect : BaseMeshEffect
    {
        /// <summary>Oyunun sanat pikseli: 640x360 referans ekranın bir pikseli.</summary>
        public const float ArtPixelHeight = 360f;

        public static readonly Color DefaultOutline = new Color(0.07f, 0.035f, 0.1f, 1f);
        public static readonly Color DefaultShadow = new Color(0.02f, 0.01f, 0.04f, 0.75f);
        public static readonly Color GoldTop = new Color(1f, 0.95f, 0.68f, 1f);
        public static readonly Color GoldBottom = new Color(0.88f, 0.55f, 0.2f, 1f);

        [SerializeField] private Color outlineColor = DefaultOutline;
        [SerializeField] private bool shadow = true;
        [SerializeField] private Color shadowColor = DefaultShadow;
        [Tooltip("Açıkken her harf üstte gradientTop, altta gradientBottom ile çarpılır.")]
        [SerializeField] private bool gradient;
        [SerializeField] private Color gradientTop = Color.white;
        [SerializeField] private Color gradientBottom = Color.white;
        [Tooltip("0: tuvalden hesapla (bir sanat pikseli). Değilse kontur kalınlığı, yazının kendi birimiyle.")]
        [SerializeField] private float thicknessOverride;

        private static readonly List<UIVertex> Stream = new List<UIVertex>();
        private static readonly List<UIVertex> Result = new List<UIVertex>();

        private static readonly Vector2[] OutlineDirections =
        {
            new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f),
            new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f),
        };

        // Gölge: konturun bir piksel aşağı düşmüş hali (alt kenar üç kopya yeter).
        private static readonly Vector2[] ShadowDirections =
        {
            new Vector2(-1f, -2f), new Vector2(0f, -2f), new Vector2(1f, -2f),
        };

        public Color OutlineColor
        {
            get => outlineColor;
            set { outlineColor = value; Refresh(); }
        }

        /// <summary>Kontur kalınlığı, yazının kendi birimiyle (0: tuvalden, bir sanat pikseli).</summary>
        public float OutlineThickness
        {
            get => thicknessOverride;
            set { thicknessOverride = value; Refresh(); }
        }

        public bool Shadow
        {
            get => shadow;
            set { shadow = value; Refresh(); }
        }

        /// <summary>Kontur alacak kadar açık renk mi (koyu mürekkep yazılar parşömende sade kalır).</summary>
        public static bool IsLight(Color color) => color.grayscale > 0.35f;

        /// <summary>Yazıya ekler (varsa olanı döner); Unity'nin Outline/Shadow'u varsa kaldırır, çift kontur olmasın.</summary>
        public static PixelTextEffect Apply(Text text)
        {
            foreach (var old in text.GetComponents<UnityEngine.UI.Shadow>())
            {
                if (Application.isPlaying)
                    Destroy(old);
                else
                    DestroyImmediate(old);
            }
            var effect = text.GetComponent<PixelTextEffect>();
            if (effect == null)
                effect = text.gameObject.AddComponent<PixelTextEffect>();
            return effect;
        }

        /// <summary>Altın renk geçişli başlık: yazı rengi beyaza çekilir, rengi geçiş verir.</summary>
        public static PixelTextEffect ApplyGold(Text text) => ApplyGradient(text, GoldTop, GoldBottom);

        public static PixelTextEffect ApplyGradient(Text text, Color top, Color bottom)
        {
            var effect = Apply(text);
            text.color = Color.white;
            effect.gradient = true;
            effect.gradientTop = top;
            effect.gradientBottom = bottom;
            effect.Refresh();
            return effect;
        }

        private void Refresh()
        {
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive())
                return;
            Stream.Clear();
            vh.GetUIVertexStream(Stream);
            if (Stream.Count == 0)
                return;

            if (gradient)
                Gild(Stream);

            var d = Thickness();
            Result.Clear();
            if (shadow)
                foreach (var direction in ShadowDirections)
                    AddCopy(direction * d, shadowColor);
            foreach (var direction in OutlineDirections)
                AddCopy(direction * d, outlineColor);
            Result.AddRange(Stream);

            vh.Clear();
            vh.AddUIVertexTriangleStream(Result);
        }

        private void AddCopy(Vector2 offset, Color color)
        {
            Color32 tint = color;
            for (var i = 0; i < Stream.Count; i++)
            {
                var vertex = Stream[i];
                var position = vertex.position;
                position.x += offset.x;
                position.y += offset.y;
                vertex.position = position;
                var alpha = vertex.color.a / 255f;
                vertex.color = new Color32(tint.r, tint.g, tint.b, (byte)(tint.a * alpha));
                Result.Add(vertex);
            }
        }

        // Akışta her harf iki üçgendir (6 köşe); harfin kendi üst ve altına göre boyanır.
        private void Gild(List<UIVertex> stream)
        {
            for (var start = 0; start + 6 <= stream.Count; start += 6)
            {
                float min = float.MaxValue, max = float.MinValue;
                for (var i = start; i < start + 6; i++)
                {
                    min = Mathf.Min(min, stream[i].position.y);
                    max = Mathf.Max(max, stream[i].position.y);
                }
                for (var i = start; i < start + 6; i++)
                {
                    var vertex = stream[i];
                    var t = max > min ? (vertex.position.y - min) / (max - min) : 1f;
                    vertex.color = (Color32)((Color)vertex.color * Color.Lerp(gradientBottom, gradientTop, t));
                    stream[i] = vertex;
                }
            }
        }

        /// <summary>Bir sanat pikseli, bu yazının yerel biriminde.</summary>
        private float Thickness()
        {
            if (thicknessOverride > 0f)
                return thicknessOverride;
            var canvas = graphic.canvas;
            if (canvas == null)
                return 1f;
            var root = canvas.rootCanvas;
            var scaler = root.GetComponent<CanvasScaler>();
            var unitsPerPixel = scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                ? scaler.referenceResolution.y / ArtPixelHeight
                : 1f;
            // Ölçeklenmiş alt pencerelerde (ör. oyun menüsü) yerel birim kökten farklı.
            var rootScale = root.transform.lossyScale.y;
            var localScale = transform.lossyScale.y;
            if (rootScale > 0f && localScale > 0f)
                unitsPerPixel *= rootScale / localScale;
            return Mathf.Max(0.5f, Mathf.Round(unitsPerPixel * 2f) / 2f);
        }
    }
}
