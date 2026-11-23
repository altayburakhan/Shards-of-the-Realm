using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyunun iki yazı fontu (ikisi de OFL, Resources/Fonts):
    /// Body: Tiny5, gövde ve düğme yazıları. Piksel ızgaralı; puntolar 4'ün katıyken her harf pikseli tam ekran pikseline oturur.
    /// Title: Jacquard 12, gotik pikselli başlık ve logo fontu. 16 puntoda tek, 32'de çift piksel.
    /// Dosyalar orijinalin büyütülmüş kopyası (unitsPerEm küçültüldü): Tiny5-UI 8 puntoda eski VT323-UI ile aynı boyda.
    /// Import ayarı Hinted Raster (kenar yumuşatma yok) ve font dokusu nokta süzgeçli: yazı bulanık değil, keskin pikselli.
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
            Sharpen(font);
            return font;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            Font.textureRebuilt -= Sharpen;
            Font.textureRebuilt += Sharpen;
            Sharpen(Body);
            Sharpen(Title);
        }

        /// <summary>
        /// Dinamik font dokusu her büyüdüğünde yeniden yaratılır; nokta süzgecini tekrar verir (çift doğrusal süzgeç,
        /// piksele tam oturmayan harfleri bulanıklaştırıyordu).
        /// </summary>
        private static void Sharpen(Font font)
        {
            if (font == null || font.material == null || font.material.mainTexture == null)
                return;
            font.material.mainTexture.filterMode = FilterMode.Point;
        }
    }
}
