using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Atmosfer ve vuruş parçacıklarının ortak malzemeleri ve dokuları (kodda üretilir, bir kez).</summary>
    public static class AtmosphereArt
    {
        private static Material litMaterial;
        private static Material unlitMaterial;
        private static Texture2D pixelTexture;
        private static Texture2D fogTexture;

        public static Material Lit => litMaterial != null ? litMaterial
            : litMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")) { name = "AtmosphereLit" };

        public static Material Unlit => unlitMaterial != null ? unlitMaterial
            : unlitMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")) { name = "AtmosphereUnlit" };

        public static Texture2D Pixel
        {
            get
            {
                if (pixelTexture != null)
                    return pixelTexture;
                pixelTexture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "AtmospherePixel" };
                var pixels = new Color[16];
                for (var i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                pixelTexture.SetPixels(pixels);
                pixelTexture.Apply();
                return pixelTexture;
            }
        }

        /// <summary>Yumuşak yuvarlak bulut (kenara doğru söner).</summary>
        public static Texture2D Soft
        {
            get
            {
                if (fogTexture != null)
                    return fogTexture;
                const int size = 64;
                fogTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "AtmosphereFog" };
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center);
                        var alpha = 1f - Mathf.SmoothStep(0f, 1f, d);
                        fogTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                    }
                }
                fogTexture.Apply();
                return fogTexture;
            }
        }
    }
}
