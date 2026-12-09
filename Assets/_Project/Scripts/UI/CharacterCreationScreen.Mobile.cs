using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Karakter yaratmanın mobil oyun parçaları (SHA-188): çizimler ve düğmeler ChunkyArt'tan (zindan HUD'uyla ortak);
    /// burada 800 birimlik düzenin ölçüsüyle (sanat pikseli 4 birim) sarılır.
    /// </summary>
    public partial class CharacterCreationScreen
    {
        /// <summary>Sanat pikseli başına birim (800 genişlikli düzen).</summary>
        private const float ArtUnit = 4f;
        private const int LipPixels = ChunkyArt.LipPixels;
        private static readonly ChunkyArt.Palette GoldButton = ChunkyArt.Gold;
        private static readonly ChunkyArt.Palette VioletButton = ChunkyArt.Violet;
        private static readonly Color GoldInk = ChunkyArt.GoldInk;

        private static Button ChunkyButton(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            ChunkyArt.Palette palette, bool round, out RectTransform face, float idlePulse = 0f) =>
            ChunkyArt.MakeButton(parent, name, anchor, position, size, palette, round, ArtUnit, out face, idlePulse);

        private static Button ChunkyArrow(RectTransform parent, string name, int dir, Vector2 position, float size,
            Vector2? anchor = null) =>
            ChunkyArt.Arrow(parent, name, dir, position, size, 20f, anchor);

        /// <summary>Başlık levhası (koyu hap, açık kenar) ve üstünde altın, kalın konturlu yazı.</summary>
        private Text HeaderPlate(RectTransform parent, string name, string key, float y, int size)
        {
            var plate = HudFactory.Rect(parent, name + "Plate", new Vector2(0.5f, 1f), new Vector2(0f, y), Vector2.zero);
            plate.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Plate(plate, "Body", ArtUnit);
            var text = HudFactory.Label(parent, name, font, size, TextAnchor.MiddleCenter, Color.white);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y + 2f), new Vector2(600f, size + 16f));
            ChunkyText(PixelTextEffect.ApplyGold(text), size);
            LocalizedText.Set(text, key);
            plate.sizeDelta = new Vector2(Mathf.Max(220f, text.preferredWidth + 72f), size + 30f);
            return text;
        }

        /// <summary>Çukur yuva (seçili saç stilinin adı içinde).</summary>
        private static RectTransform Field(RectTransform parent, string name, Vector2 position, Vector2 size)
        {
            var field = HudFactory.Rect(parent, name, new Vector2(0.5f, 1f), position, size);
            field.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Field(field, "Body", ArtUnit);
            return field;
        }

        private static void ChunkyText(PixelTextEffect effect, int size, Color? outline = null) =>
            ChunkyArt.StyleText(effect, size, outline);
    }
}
