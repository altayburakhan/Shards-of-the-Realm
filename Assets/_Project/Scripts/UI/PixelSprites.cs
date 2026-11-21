using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kodla çizilen piksel üslubunda yardımcı görseller (Demirci, ana menü): basamaklı yuvarlak parıltı ve ince halka.
    /// Beyaz çizilir, Image.color ile boyanır. Bir kez üretilip paylaşılır.
    /// </summary>
    public static class PixelSprites
    {
        private static Sprite glow;
        private static Sprite ring;

        /// <summary>Merkezde dolu, dışa doğru beş basamakta sönen yuvarlak parıltı.</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow != null)
                    return glow;
                const int size = 48;
                var texture = NewTexture(size);
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size * 0.5f);
                        var step = Mathf.Floor((1f - Mathf.Clamp01(d)) * 5f) / 5f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, step * step * 0.8f));
                    }
                }
                texture.Apply();
                return glow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            }
        }

        /// <summary>3 piksel kalın halka (seviye atlama dalgası).</summary>
        public static Sprite Ring
        {
            get
            {
                if (ring != null)
                    return ring;
                const int size = 48;
                var texture = NewTexture(size);
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                        var on = d <= size * 0.5f - 1f && d >= size * 0.5f - 4f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, on ? 1f : 0f));
                    }
                }
                texture.Apply();
                return ring = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            }
        }

        private static Texture2D NewTexture(int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
    }
}
