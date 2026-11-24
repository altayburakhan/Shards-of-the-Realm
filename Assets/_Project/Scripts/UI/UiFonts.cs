using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyunun iki yazı fontu (ikisi de OFL, Resources/Fonts):
    /// Body: Tiny5, gövde ve düğme yazıları. Piksel ızgaralı; puntolar 4'ün katıyken her harf pikseli tam ekran pikseline oturur.
    /// Title: Jacquard 12, gotik pikselli başlık ve logo fontu. 16 puntoda tek, 32'de çift piksel.
    /// Dosyalar orijinalin büyütülmüş kopyası (unitsPerEm küçültüldü): Tiny5-UI 8 puntoda eski VT323-UI ile aynı boyda.
    /// Import ayarı Hinted Smooth (kenar yumuşatmalı) ve font dokusu çift doğrusal süzgeçli: ekran ölçeği tam kat olmadığında
    /// da harfler eşit kalınlıkta ve okunaklı (Hinted Raster + nokta süzgeç bazı piksel sıralarını çiftleyip yazıyı bozuyordu).
    /// </summary>
    public static class UiFonts
    {
        public const string BodyResource = "Fonts/Tiny5-UI";
        public const string TitleResource = "Fonts/Jacquard12-UI";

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
            Smooth(font);
            return font;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            Font.textureRebuilt -= Smooth;
            Font.textureRebuilt += Smooth;
            Smooth(Body);
            Smooth(Title);
        }

        /// <summary>
        /// Dinamik font dokusu her büyüdüğünde yeniden yaratılır; çift doğrusal süzgeci tekrar verir (kenar yumuşatmalı harfler
        /// ekran boyunda çizilir, nokta süzgeç yumuşak kenarı yeniden dişlendirirdi).
        /// </summary>
        private static void Smooth(Font font)
        {
            if (font == null || font.material == null || font.material.mainTexture == null)
                return;
            font.material.mainTexture.filterMode = FilterMode.Bilinear;
        }
    }
}
