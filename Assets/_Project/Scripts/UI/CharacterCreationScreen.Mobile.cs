using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Karakter yaratmanın mobil oyun parçaları (SHA-188): kalın konturlu, altında basılma payı (dudak) olan tombul
    /// piksel düğmeler, başlık levhası, çukur yuva, kalın ok işareti ve kalın konturlu yazı. Çizimler kodda üretilir
    /// (sanat pikseli 4 birim, 800 birimlik düzende); renkler oyunun mor / altın paletinden, ölçülü.
    /// </summary>
    public partial class CharacterCreationScreen
    {
        /// <summary>Sanat pikseli başına birim (sprite PPU 25, tuval referansı 100).</summary>
        private const float ArtUnit = 4f;
        private const float ArtPpu = 100f / ArtUnit;

        private readonly struct Chunky
        {
            public readonly Color Outline;
            public readonly Color Light;
            public readonly Color Body;
            public readonly Color Lip;
            public readonly string Key;

            public Chunky(string key, Color outline, Color light, Color body, Color lip)
            {
                Key = key;
                Outline = outline;
                Light = light;
                Body = body;
                Lip = lip;
            }
        }

        private static readonly Chunky GoldButton = new Chunky("gold", new Color(0.24f, 0.09f, 0.04f),
            new Color(1f, 0.9f, 0.5f), new Color(0.98f, 0.7f, 0.2f), new Color(0.7f, 0.36f, 0.09f));
        private static readonly Chunky VioletButton = new Chunky("violet", new Color(0.07f, 0.04f, 0.11f),
            new Color(0.66f, 0.52f, 0.95f), new Color(0.44f, 0.3f, 0.76f), new Color(0.25f, 0.15f, 0.47f));
        private static readonly Color GoldInk = new Color(0.32f, 0.12f, 0.03f, 1f);
        private static readonly Color PlateBody = new Color(0.12f, 0.08f, 0.2f, 1f);
        private static readonly Color PlateEdge = new Color(0.42f, 0.32f, 0.6f, 1f);
        private static readonly Color FieldBody = new Color(0.07f, 0.045f, 0.12f, 1f);
        private static readonly Color FieldShade = new Color(0.035f, 0.02f, 0.06f, 1f);
        private static readonly Color FieldRim = new Color(0.3f, 0.22f, 0.45f, 1f);

        /// <summary>Hap düğmenin dudak payı (sanat pikseli): basılınca görsel bu kadar iner.</summary>
        private const int LipPixels = 4;

        private static readonly Dictionary<string, Sprite> ChunkySprites = new Dictionary<string, Sprite>();

        // ---- Parçalar ----

        /// <summary>
        /// Tombul düğme: kök (dokunma alanı + Button), içinde görsel (Face, PressBounce bunu oynatır). Face'in içine yazı
        /// / simge konur.
        /// </summary>
        private static Button ChunkyButton(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            Chunky palette, bool round, out RectTransform face, float idlePulse = 0f)
        {
            var root = HudFactory.Rect(parent, name, anchor, position, size);
            root.pivot = new Vector2(0.5f, 0.5f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            face = HudFactory.Rect(root, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var image = HudFactory.Icon(face, "Body", round ? RoundSprite(palette) : PillSprite(palette), size);
            image.raycastTarget = false;
            if (!round)
            {
                image.preserveAspect = false;
                HudFactory.SetSliced(image, image.sprite, false, ArtUnit);
            }
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            PressBounce.Add(root.gameObject, face, LipPixels * ArtUnit * 0.5f, idlePulse);
            return button;
        }

        /// <summary>Yuvarlak mor düğmede kalın ok (dir -1 sol, +1 sağ); parmak için geniş dokunma alanı.</summary>
        private static Button ChunkyArrow(RectTransform parent, string name, int dir, Vector2 position, float size,
            Vector2? anchor = null)
        {
            var button = ChunkyButton(parent, name, anchor ?? new Vector2(0.5f, 0f), position, Vector2.one * size,
                VioletButton, true, out var face);
            var glyph = HudFactory.Icon(face, "Chevron", ChevronSprite,
                new Vector2(ChevronPattern[0].Length, ChevronPattern.Length) * (size / 15f));
            glyph.raycastTarget = false;
            // Ok dudağın üstündeki yüzün ortasında, yönüne doğru bir tık kaymış.
            glyph.rectTransform.anchoredPosition = new Vector2(dir * size * 0.03f, size * 0.07f);
            glyph.rectTransform.localScale = new Vector3(dir > 0 ? -1f : 1f, 1f, 1f);
            var hitRect = (RectTransform)button.transform;
            var pad = HudFactory.Fill(hitRect, "Hit", Color.clear);
            pad.raycastTarget = true;
            UiFactory.Stretch(pad.rectTransform);
            pad.rectTransform.offsetMin = new Vector2(-20f, -20f);
            pad.rectTransform.offsetMax = new Vector2(20f, 20f);
            pad.transform.SetAsFirstSibling();
            return button;
        }

        /// <summary>Başlık levhası (koyu hap, açık kenar) ve üstünde altın, kalın konturlu yazı.</summary>
        private Text HeaderPlate(RectTransform parent, string name, string key, float y, int size)
        {
            var plate = HudFactory.Rect(parent, name + "Plate", new Vector2(0.5f, 1f), new Vector2(0f, y), Vector2.zero);
            plate.pivot = new Vector2(0.5f, 0.5f);
            var image = HudFactory.Sliced(plate, "Body", PlateSprite, false, ArtUnit);
            image.raycastTarget = false;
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
            HudFactory.Sliced(field, "Body", FieldSprite, false, ArtUnit).raycastTarget = false;
            return field;
        }

        /// <summary>Kalın kontur ve altında düşen gölge: yazı boyuna göre (sanat pikselinin ~1/7'si).</summary>
        private static void ChunkyText(PixelTextEffect effect, int size, Color? outline = null)
        {
            effect.OutlineThickness = Mathf.Max(3f, size / 7f);
            effect.Shadow = true;
            if (outline.HasValue)
                effect.OutlineColor = outline.Value;
        }

        // ---- Çizimler ----

        /// <summary>Köşeleri yuvarlatılmış dikdörtgen maskesi (piksel ortasından).</summary>
        private static bool InRoundRect(int x, int y, int w, int h, float r)
        {
            var px = x + 0.5f;
            var py = y + 0.5f;
            var cx = Mathf.Clamp(px, r, w - r);
            var cy = Mathf.Clamp(py, r, h - r);
            var dx = px - cx;
            var dy = py - cy;
            return dx * dx + dy * dy <= r * r;
        }

        /// <summary>
        /// Maske + satıra göre renk: kontur (maskenin kenarı), üstte iki satır açık, altta dudak, arası gövde; sol üstte
        /// parıltı. Kalıp düğme, levha ve yuva için ortak.
        /// </summary>
        private static Texture2D Shape(int w, int h, float r, System.Func<int, int, Color> fill, string name)
        {
            var texture = NewTexture(w, h, name);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (!InRoundRect(x, y, w, h, r))
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    var edge = !InRoundRect(x - 1, y, w, h, r) || !InRoundRect(x + 1, y, w, h, r)
                        || !InRoundRect(x, y - 1, w, h, r) || !InRoundRect(x, y + 1, w, h, r);
                    // fill: (x, satır üstten); kenar için satır -1.
                    texture.SetPixel(x, y, edge ? fill(x, -1) : fill(x, h - 1 - y));
                }
            }
            texture.Apply();
            return texture;
        }

        private static Sprite PillSprite(Chunky c)
        {
            var key = "pill_" + c.Key;
            if (ChunkySprites.TryGetValue(key, out var cached) && cached != null)
                return cached;
            const int w = 20, h = 20;
            var texture = Shape(w, h, 5f, (x, row) =>
            {
                if (row < 0)
                    return c.Outline;
                if (row >= h - 1 - LipPixels)
                    return c.Lip;
                if (row <= 2)
                    return row == 1 && x >= 4 && x <= 6 ? Color.Lerp(c.Light, Color.white, 0.6f) : c.Light;
                return c.Body;
            }, key);
            var border = new Vector4(7f, LipPixels + 3f, 7f, 6f);
            return ChunkySprites[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ArtPpu, 0,
                SpriteMeshType.FullRect, border);
        }

        private static Sprite RoundSprite(Chunky c)
        {
            var key = "round_" + c.Key;
            if (ChunkySprites.TryGetValue(key, out var cached) && cached != null)
                return cached;
            const int d = 15;
            var texture = Shape(d, d, d * 0.5f, (x, row) =>
            {
                if (row < 0)
                    return c.Outline;
                if (row >= d - 1 - 3)
                    return c.Lip;
                if (row <= 3)
                    return row == 2 && x >= 4 && x <= 5 ? Color.Lerp(c.Light, Color.white, 0.6f) : c.Light;
                return c.Body;
            }, key);
            return ChunkySprites[key] = ToSprite(texture);
        }

        private static Sprite PlateSprite
        {
            get
            {
                const string key = "plate";
                if (ChunkySprites.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                const int w = 18, h = 14;
                var texture = Shape(w, h, 5f, (x, row) =>
                    row < 0 ? Outline : row == 0 ? PlateEdge : row == h - 2 ? Color.Lerp(PlateBody, Outline, 0.5f)
                        : x == 1 || x == w - 2 ? Color.Lerp(PlateEdge, PlateBody, 0.5f) : PlateBody, key);
                return ChunkySprites[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ArtPpu,
                    0, SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            }
        }

        private static Sprite FieldSprite
        {
            get
            {
                const string key = "field";
                if (ChunkySprites.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                const int w = 18, h = 16;
                var texture = Shape(w, h, 5f, (x, row) =>
                    row < 0 ? Outline : row <= 1 ? FieldShade : row == h - 2 ? FieldRim : FieldBody, key);
                return ChunkySprites[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ArtPpu,
                    0, SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            }
        }

        // Sola bakan kalın ok: O kontur, W beyaz, S gölgeli alt kenar.
        private static readonly string[] ChevronPattern =
        {
            "....OOO",
            "...OWWO",
            "..OWWO.",
            ".OWWO..",
            "OWWO...",
            ".OSWO..",
            "..OSWO.",
            "...OSWO",
            "....OOO",
        };

        private static Sprite ChevronSprite
        {
            get
            {
                const string key = "chevron";
                if (ChunkySprites.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                var h = ChevronPattern.Length;
                var w = ChevronPattern[0].Length;
                var texture = NewTexture(w, h, key);
                for (var row = 0; row < h; row++)
                {
                    for (var x = 0; x < w; x++)
                    {
                        var ch = ChevronPattern[row][x];
                        texture.SetPixel(x, h - 1 - row, ch == 'O' ? Outline : ch == 'W' ? Color.white
                            : ch == 'S' ? new Color(0.82f, 0.78f, 0.92f) : Color.clear);
                    }
                }
                texture.Apply();
                return ChunkySprites[key] = ToSprite(texture);
            }
        }
    }
}
