using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefon ana ekranının ışığı (SHA-184). Tek tip karartma perdesi yerine:
    /// - Kenar kararması: orta ve üst açık, kenarlar ve dock'un arkası koyu (göz ortaya gelir, yazılar okunur); kenara
    ///   seçili sınıfın rengi çok hafif sızar.
    /// - Gökteki kristal ışık kaynağı: perdenin önünde yavaş nabız atan yumuşak ışık ve çok yavaş dönen ince huzmeler.
    /// - Ufukta gün batımının sıcak ışığı (morla ölçülü karşıtlık).
    /// Işıkların ritimleri birbirinden ayrı; hepsi düşük yoğunlukta (renk cümbüşü yok).
    /// </summary>
    public partial class MainMenuScreen
    {
        public const int RayCount = 5;
        private static readonly Color VignetteColor = new Color(0.03f, 0.01f, 0.06f, 0.9f);
        private static readonly Color CrystalLightColor = new Color(0.72f, 0.48f, 1f);
        private static readonly Color HorizonColor = new Color(1f, 0.56f, 0.28f);
        private static readonly Color HubGold = new Color(1f, 0.82f, 0.45f);
        /// <summary>Kenara sızan sınıf renginin payı.</summary>
        private const float ClassTintShare = 0.22f;
        /// <summary>Ufuk ışığının manzaradaki yeri (gün batımı bandı).</summary>
        private static readonly Vector2 HorizonSpot = new Vector2(0.45f, 0.47f);

        private Image vignette;
        private Image crystalLight;
        private Image horizonLight;
        private RectTransform rayRoot;
        private readonly Image[] rays = new Image[RayCount];
        private Color vignetteTarget = VignetteColor;

        private static Sprite vignetteSprite;
        private static Sprite raySprite;
        private static Sprite softGlowSprite;

        /// <summary>Işık katmanlarını kurar: perdenin hemen önüne, sahnenin arkasına.</summary>
        private void BuildHomeLight(Image veil)
        {
            var index = veil.transform.GetSiblingIndex() + 1;

            // Ufuk ışığı manzarayla birlikte kayar (kristal parıltısı gibi manzaranın çocuğu).
            var background = crystalGlow != null ? crystalGlow.rectTransform.parent : null;
            if (background != null)
            {
                horizonLight = HudFactory.Icon(background, "HorizonLight", SoftGlow, new Vector2(1500f, 300f));
                horizonLight.preserveAspect = false;
                horizonLight.raycastTarget = false;
                horizonLight.rectTransform.anchorMin = horizonLight.rectTransform.anchorMax = HorizonSpot;
                horizonLight.rectTransform.anchoredPosition = Vector2.zero;
                horizonLight.color = WithAlpha(HorizonColor, 0.2f);
            }

            rayRoot = HudFactory.Rect(home, "CrystalRays", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rayRoot.SetSiblingIndex(index++);
            for (var i = 0; i < RayCount; i++)
            {
                rays[i] = HudFactory.Icon(rayRoot, "Ray" + i, RaySprite, new Vector2(70f + 30f * (i % 2), 900f));
                rays[i].preserveAspect = false;
                rays[i].raycastTarget = false;
                rays[i].rectTransform.pivot = new Vector2(0.5f, 0f);
                rays[i].rectTransform.anchoredPosition = Vector2.zero;
                rays[i].color = WithAlpha(CrystalLightColor, 0f);
            }

            crystalLight = HudFactory.Icon(home, "CrystalLight", SoftGlow, Vector2.one * 820f);
            crystalLight.preserveAspect = false;
            crystalLight.raycastTarget = false;
            crystalLight.rectTransform.SetSiblingIndex(index++);

            vignette = HudFactory.Icon(home, "Vignette", VignetteSprite, Vector2.zero);
            vignette.preserveAspect = false;
            vignette.raycastTarget = false;
            var rect = vignette.rectTransform;
            UiFactory.Stretch(rect);
            // Güvenli alanın dışını da örtsün.
            rect.offsetMin = new Vector2(0f, -400f);
            rect.offsetMax = new Vector2(0f, 400f);
            rect.SetSiblingIndex(index);
            vignette.color = VignetteColor;
        }

        /// <summary>Seçili sınıfın rengi kenar kararmasına hafifçe sızar (yumuşak geçiş UpdateHomeLight'ta).</summary>
        private void TintHomeLight(Color accent) =>
            vignetteTarget = WithAlpha(Color.Lerp(VignetteColor, accent * 0.35f, ClassTintShare), VignetteColor.a);

        private void UpdateHomeLight(float time)
        {
            if (vignette == null)
                return;
            vignette.color = Color.Lerp(vignette.color, vignetteTarget, Time.unscaledDeltaTime * 2.5f);

            // Kristalin ışığı ekrandaki yerini manzaradaki parıltıdan alır (manzara yavaşça kayar).
            if (crystalGlow != null)
            {
                crystalLight.rectTransform.position = crystalGlow.rectTransform.position;
                rayRoot.position = crystalGlow.rectTransform.position;
            }
            var breath = 0.5f + 0.5f * Mathf.Sin(time * 0.9f);
            crystalLight.color = WithAlpha(CrystalLightColor, 0.09f + 0.07f * breath);
            crystalLight.rectTransform.localScale = Vector3.one * (0.96f + 0.06f * breath);
            for (var i = 0; i < RayCount; i++)
            {
                var angle = i * (360f / RayCount) + time * (2.2f + 0.7f * i) * (i % 2 == 0 ? 1f : -1f);
                rays[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
                var flicker = 0.5f + 0.5f * Mathf.Sin(time * (0.45f + 0.13f * i) + i * 1.7f);
                rays[i].color = WithAlpha(CrystalLightColor, 0.035f + 0.06f * flicker);
            }
            if (horizonLight != null)
                horizonLight.color = WithAlpha(HorizonColor, 0.16f + 0.06f * Mathf.Sin(time * 0.35f + 1.3f));
        }

        /// <summary>Kenar kararması: ortası (biraz yukarıda) saydam, kenarlara ve alta doğru koyulaşır.</summary>
        public static Sprite VignetteSprite
        {
            get
            {
                if (vignetteSprite != null)
                    return vignetteSprite;
                const int width = 32, height = 64;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var u = (x + 0.5f) / width * 2f - 1f;
                        var v = (y + 0.5f) / height;
                        // Açık alanın ortası ekranın %60 yüksekliğinde; dock'un arkası koyu.
                        var dy = (v - 0.6f) / (v < 0.6f ? 0.55f : 0.6f);
                        var radial = Mathf.Clamp01(Mathf.Sqrt(u * u * 1.1f + dy * dy) - 0.25f) / 0.75f;
                        var bottom = Mathf.Clamp01((0.32f - v) / 0.32f);
                        var alpha = Mathf.Max(Mathf.SmoothStep(0f, 1f, radial), bottom * 0.85f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                texture.Apply();
                return vignetteSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 16f, 0,
                    SpriteMeshType.FullRect);
            }
        }

        /// <summary>Işık huzmesi: dipte dolu, uca ve kenarlara doğru söner.</summary>
        public static Sprite RaySprite
        {
            get
            {
                if (raySprite != null)
                    return raySprite;
                const int width = 16, height = 64;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (var y = 0; y < height; y++)
                {
                    var v = (y + 0.5f) / height;
                    var halfWidth = Mathf.Lerp(0.25f, 1f, v);
                    for (var x = 0; x < width; x++)
                    {
                        var u = Mathf.Abs((x + 0.5f) / width * 2f - 1f) / halfWidth;
                        var alpha = Mathf.Clamp01(1f - u) * Mathf.Pow(1f - v, 1.4f) * Mathf.Clamp01(v * 8f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                texture.Apply();
                return raySprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 16f, 0,
                    SpriteMeshType.FullRect);
            }
        }

        /// <summary>Yumuşak ışık lekesi (basamaksız): kristal ve ufuk ışığı.</summary>
        public static Sprite SoftGlow
        {
            get
            {
                if (softGlowSprite != null)
                    return softGlowSprite;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size * 0.5f);
                        var alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                texture.Apply();
                return softGlowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f, 0,
                    SpriteMeshType.FullRect);
            }
        }
    }
}
