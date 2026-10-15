using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss saldırı uyarıları için koddan üretilen beyaz şekiller (renk SpriteRenderer.color ile verilir).
    /// Hepsi 1 birim boyutundadır; ölçek ile büyütülür. Koni ve çizgi +x yönüne bakar, pivotları başlangıç noktasıdır.
    /// </summary>
    public static class TelegraphShapes
    {
        private const int Resolution = 64;

        private static Sprite circle;
        private static Sprite line;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> Cones =
            new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>Çapı 1 birim olan daire, merkez pivotlu.</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                    circle = Create("TelegraphCircle", Resolution, Resolution, new Vector2(0.5f, 0.5f),
                        (x, y) => new Vector2(x - 0.5f, y - 0.5f).magnitude <= 0.5f);
                return circle;
            }
        }

        /// <summary>1x1 birim dikdörtgen, sol-orta pivotlu (hücum çizgisi).</summary>
        public static Sprite Line
        {
            get
            {
                if (line == null)
                    line = Create("TelegraphLine", 4, 4, new Vector2(0f, 0.5f), (x, y) => true);
                return line;
            }
        }

        /// <summary>Yarıçapı 1 birim, verilen açıda koni; tepesi (pivot) sol-orta noktada, +x yönüne bakar.</summary>
        public static Sprite Cone(float arcDegrees)
        {
            var key = Mathf.RoundToInt(arcDegrees);
            if (Cones.TryGetValue(key, out var sprite) && sprite != null)
                return sprite;

            var half = arcDegrees * 0.5f;
            // Doku 1 birim genişliğinde, 2 birim yüksekliğinde; tepe sol kenarın ortasında.
            sprite = Create("TelegraphCone" + key, Resolution, Resolution * 2, new Vector2(0f, 0.5f), (x, y) =>
            {
                var point = new Vector2(x, (y - 0.5f) * 2f);
                return point.magnitude <= 1f && Vector2.Angle(Vector2.right, point) <= half;
            }, pixelsPerUnit: Resolution);
            Cones[key] = sprite;
            return sprite;
        }

        private static Sprite Create(string name, int width, int height, Vector2 pivot,
            System.Func<float, float, bool> inside, float pixelsPerUnit = -1f)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var u = (x + 0.5f) / width;
                    var v = (y + 0.5f) / height;
                    pixels[y * width + x] = inside(u, v) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            var ppu = pixelsPerUnit > 0f ? pixelsPerUnit : width;
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, ppu);
            sprite.name = name;
            return sprite;
        }
    }
}
