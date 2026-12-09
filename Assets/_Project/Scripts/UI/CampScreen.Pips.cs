using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamp seviye taşları ve tamamlandı işareti (SHA-186): düz kare yerine piksel çizimi kristal kırıkları. Alınan seviye
    /// parlak altın taş, alınmamış koyu mor yuva; dolan gelişimin taşları açık altına döner. Dik ekranda taşlar yuvanın
    /// altında hafif bir yay çizer. Tamamlanan gelişimin Al düğmesinde yazı yerine yeşil onay işareti.
    /// </summary>
    public partial class CampScreen
    {
        /// <summary>Taş çizimi 9x9 piksel; dik ekranda 3 katı.</summary>
        public const float PipPixels = 9f;
        /// <summary>Yuvanın altındaki yayın derinliği (ortadaki taş uçtakilerden bu kadar aşağıda).</summary>
        private const float PipArc = 12f;

        // O: kontur, H: parlak kenar, G: gövde, D: gölge. Satırlar yukarıdan aşağı.
        private static readonly string[] PipPattern =
        {
            "....O....",
            "...OHO...",
            "..OHHGO..",
            ".OHGGGDO.",
            "OHGGGGGDO",
            ".OGGGGDO.",
            "..OGGDO..",
            "...ODO...",
            "....O....",
        };

        // O: kontur, L: açık yeşil, G: yeşil.
        private static readonly string[] CheckPattern =
        {
            ".........OO",
            "........OLO",
            ".......OLGO",
            "OO....OLGO.",
            "OLO..OLGO..",
            "OGLOOLGO...",
            ".OGGLGO....",
            "..OGGO.....",
            "...OO......",
        };

        private static readonly Color PipOutline = new Color(0.07f, 0.04f, 0.11f, 1f);
        private static Sprite pipFull;
        private static Sprite pipMaxed;
        private static Sprite pipEmpty;
        private static Sprite checkSprite;

        /// <summary>Alınmış seviye: altın kristal.</summary>
        public static Sprite PipFull => pipFull != null ? pipFull : pipFull = Draw(PipPattern, "camp_pip_full",
            ('O', PipOutline), ('H', new Color(1f, 0.96f, 0.7f)), ('G', new Color(1f, 0.78f, 0.28f)), ('D', new Color(0.78f, 0.47f, 0.12f)));

        /// <summary>Dolmuş gelişimin taşı: açık, beyaza çalan altın.</summary>
        public static Sprite PipMaxed => pipMaxed != null ? pipMaxed : pipMaxed = Draw(PipPattern, "camp_pip_maxed",
            ('O', PipOutline), ('H', Color.white), ('G', new Color(1f, 0.92f, 0.6f)), ('D', new Color(0.95f, 0.7f, 0.3f)));

        /// <summary>Alınmamış seviye: koyu mor boş yuva, ince açık kenarlı.</summary>
        public static Sprite PipEmptySprite => pipEmpty != null ? pipEmpty : pipEmpty = Draw(PipPattern, "camp_pip_empty",
            ('O', PipOutline), ('H', new Color(0.42f, 0.36f, 0.56f)), ('G', new Color(0.17f, 0.13f, 0.25f)), ('D', new Color(0.11f, 0.08f, 0.17f)));

        /// <summary>Tamamlandı: yeşil onay işareti.</summary>
        public static Sprite CheckSprite => checkSprite != null ? checkSprite : checkSprite = Draw(CheckPattern, "camp_check",
            ('O', PipOutline), ('L', new Color(0.62f, 1f, 0.52f)), ('G', new Color(0.27f, 0.78f, 0.3f)));

        private static Sprite PipSprite(int index, int level, int max) =>
            index >= level ? PipEmptySprite : level >= max ? PipMaxed : PipFull;

        /// <summary>Taşın görüntüsünü seviyeye göre verir (renk beyaz kalır; sisli sırada CampScreen.Reveal gizler).</summary>
        private static void SetPip(Image pip, int index, int level, int max)
        {
            pip.sprite = PipSprite(index, level, max);
            pip.color = Color.white;
        }

        /// <summary>Taş: düğümün altına (anchor alt orta), yay boyunca.</summary>
        private static Image MakePip(RectTransform parent, int index, int count, float size, float gap, float drop, float arc)
        {
            var pip = HudFactory.Icon(parent, "Pip" + index, PipEmptySprite, Vector2.one * size);
            pip.raycastTarget = false;
            var t = count > 1 ? index / (count - 1f) * 2f - 1f : 0f;
            Place(pip.rectTransform, new Vector2(0.5f, 0f),
                new Vector2((index - (count - 1) / 2f) * (size + gap), drop + arc * t * t), Vector2.one * size);
            pip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return pip;
        }

        private static Sprite Draw(string[] pattern, string name, params (char key, Color color)[] palette)
        {
            var height = pattern.Length;
            var width = pattern[0].Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            for (var row = 0; row < height; row++)
            {
                for (var x = 0; x < width; x++)
                {
                    var color = Color.clear;
                    foreach (var (key, value) in palette)
                        if (pattern[row][x] == key)
                            color = value;
                    texture.SetPixel(x, height - 1 - row, color);
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 16f, 0,
                SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }
    }
}
