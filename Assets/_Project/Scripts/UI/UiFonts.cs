using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyunun iki yazı fontu (ikisi de OFL, Resources/Fonts):
    /// Body: Pixelify Sans, gövde ve düğme yazıları. Piksel ruhlu ama ince ayrıntılı, küçük boyda da okunaklı.
    /// Title: Jacquard 12, gotik pikselli başlık ve logo fontu. 16 puntoda tek, 32'de çift piksel.
    /// Dosyalar orijinalin büyütülmüş kopyası (unitsPerEm küçültüldü, satır yüksekliği daraltıldı): PixelifySans-UI'nin
    /// küçük harfleri eski Tiny5-UI ile aynı boyda, bu yüzden puntolar değişmeden kullanılır.
    /// Body: Hinted Smooth (kenar yumuşatmalı), doku çift doğrusal süzgeçli; küçük boyda da düzgün ve okunaklı.
    /// Title: Hinted Raster, doku nokta süzgeçli; gotik harfler keskin pikselli kalır (yumuşatınca bulanık ve dişli duruyordu).
    /// </summary>
    public static class UiFonts
    {
        public const string BodyResource = "Fonts/PixelifySans-UI";
        public const string TitleResource = "Fonts/Jacquard12-UI";
        private const string TitleFontName = "Jacquard12-UI";

        private static Font body;
        private static Font title;

        public static Font Body
        {
            get
            {
                if (body == null)
                    body = Load(BodyResource);
                return body;
            }
        }

        public static Font Title
        {
            get
            {
                if (title == null)
                    title = Load(TitleResource);
                return title;
            }
        }

        private static Font Load(string resource)
        {
            var font = Resources.Load<Font>(resource);
            if (font == null)
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ApplyFilter(font);
            return font;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            Font.textureRebuilt -= ApplyFilter;
            Font.textureRebuilt += ApplyFilter;
            ApplyFilter(Body);
            ApplyFilter(Title);
        }

        /// <summary>
        /// Dinamik font dokusu her büyüdüğünde yeniden yaratılır; süzgeci tekrar verir: başlık fontu nokta (keskin piksel),
        /// diğerleri çift doğrusal (kenar yumuşatmalı harfler ekran boyunda çizilir, nokta süzgeç onları dişlendirirdi).
        /// </summary>
        private static void ApplyFilter(Font font)
        {
            if (font == null || font.material == null || font.material.mainTexture == null)
                return;
            font.material.mainTexture.filterMode = font.name == TitleFontName ? FilterMode.Point : FilterMode.Bilinear;
        }
    }
}
