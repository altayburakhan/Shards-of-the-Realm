using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefon arayüzünün mobil oyun parçaları (SHA-188, SHA-189): kalın konturlu, altında basılma payı (dudak) olan
    /// tombul piksel düğmeler, başlık levhası, çukur yuva, kalın ok ve kalın konturlu yazı. Çizimler kodda üretilir;
    /// "unit" bir sanat pikselinin o düzendeki birimi (800 genişlikli ekranlarda 4, 400 genişlikli HUD tuvalinde 2).
    /// Renkler oyunun mor / altın paletinden, ölçülü.
    /// </summary>
    public static class ChunkyArt
    {
        /// <summary>Sprite PPU'su (tuval referansı 100 ile bir sanat pikseli = SetSliced'a verilen birim).</summary>
        public const float Ppu = 25f;
        /// <summary>Hap düğmenin dudak payı (sanat pikseli): basılınca görsel yarısı kadar iner.</summary>
        public const int LipPixels = 4;
        /// <summary>Yuvarlak düğme çiziminin çapı (sanat pikseli).</summary>
        public const int RoundPixels = 15;

        public readonly struct Palette
        {
            public readonly string Key;
            public readonly Color Outline;
            public readonly Color Light;
            public readonly Color Body;
            public readonly Color Lip;

            public Palette(string key, Color outline, Color light, Color body, Color lip)
            {
                Key = key;
                Outline = outline;
                Light = light;
                Body = body;
                Lip = lip;
            }
        }

        public static readonly Color Outline = new Color(0.07f, 0.04f, 0.11f, 1f);
        public static readonly Palette Gold = new Palette("gold", new Color(0.24f, 0.09f, 0.04f),
            new Color(1f, 0.9f, 0.5f), new Color(0.98f, 0.7f, 0.2f), new Color(0.7f, 0.36f, 0.09f));
        public static readonly Palette Violet = new Palette("violet", Outline,
            new Color(0.66f, 0.52f, 0.95f), new Color(0.44f, 0.3f, 0.76f), new Color(0.25f, 0.15f, 0.47f));
        /// <summary>Altın düğmenin yazı konturu.</summary>
        public static readonly Color GoldInk = new Color(0.32f, 0.12f, 0.03f, 1f);
        private static readonly Color PlateBody = new Color(0.12f, 0.08f, 0.2f, 1f);
        private static readonly Color PlateEdge = new Color(0.42f, 0.32f, 0.6f, 1f);
        private static readonly Color FieldBody = new Color(0.07f, 0.045f, 0.12f, 1f);
        private static readonly Color FieldShade = new Color(0.035f, 0.02f, 0.06f, 1f);
        private static readonly Color FieldRim = new Color(0.3f, 0.22f, 0.45f, 1f);

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // ---- Parçalar ----

        /// <summary>
        /// Tombul düğme: kök (dokunma alanı + Button), içinde görsel (Face, PressBounce bunu oynatır). Face'in içine yazı
        /// / simge konur.
        /// </summary>
        public static Button MakeButton(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            Palette palette, bool round, float unit, out RectTransform face, float idlePulse = 0f)
        {
            var root = HudFactory.Rect(parent, name, anchor, position, size);
            root.pivot = new Vector2(0.5f, 0.5f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            face = Face(root, size, palette, round, unit);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            PressBounce.Add(root.gameObject, face, LipPixels * unit * 0.5f, idlePulse);
            return button;
        }

        /// <summary>Düğme görseli (Face) tek başına: dokunmayı başka bileşen tutuyorsa (ör. dokunmatik tuşlar).</summary>
        public static RectTransform Face(RectTransform parent, Vector2 size, Palette palette, bool round, float unit)
        {
            var face = HudFactory.Rect(parent, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var image = HudFactory.Icon(face, "Body", round ? Round(palette) : Pill(palette), size);
            image.raycastTarget = false;
            if (!round)
            {
                image.preserveAspect = false;
                HudFactory.SetSliced(image, image.sprite, false, unit);
            }
            return face;
        }

        /// <summary>Yuvarlak mor düğmede kalın ok (dir -1 sol, +1 sağ); parmak için geniş dokunma alanı (pad).</summary>
        public static Button Arrow(RectTransform parent, string name, int dir, Vector2 position, float size, float pad,
            Vector2? anchor = null)
        {
            var button = MakeButton(parent, name, anchor ?? new Vector2(0.5f, 0f), position, Vector2.one * size, Violet, true,
                size / RoundPixels, out var face);
            var glyph = HudFactory.Icon(face, "Chevron", Chevron, ChevronPixels * (size / RoundPixels));
            glyph.raycastTarget = false;
            // Ok dudağın üstündeki yüzün ortasında, yönüne doğru bir tık kaymış.
            glyph.rectTransform.anchoredPosition = new Vector2(dir * size * 0.03f, size * 0.07f);
            glyph.rectTransform.localScale = new Vector3(dir > 0 ? -1f : 1f, 1f, 1f);
            var hit = HudFactory.Fill(button.transform, "Hit", Color.clear);
            hit.raycastTarget = true;
            UiFactory.Stretch(hit.rectTransform);
            hit.rectTransform.offsetMin = -Vector2.one * pad;
            hit.rectTransform.offsetMax = Vector2.one * pad;
            hit.transform.SetAsFirstSibling();
            return button;
        }

        /// <summary>Koyu levha (açık kenarlı hap); boyu sonradan verilir.</summary>
        public static Image Plate(RectTransform parent, string name, float unit)
        {
            var image = HudFactory.Sliced(parent, name, PlateSprite, false, unit);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Çukur yuva (içi gölgeli, alt kenarı açık).</summary>
        public static Image Field(RectTransform parent, string name, float unit)
        {
            var image = HudFactory.Sliced(parent, name, FieldSprite, false, unit);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Kalın kontur ve altında düşen gölge: yazı boyuna göre (~1/7'si, en az minimum).</summary>
        public static PixelTextEffect StyleText(PixelTextEffect effect, int size, Color? outline = null, float minimum = 3f)
        {
            effect.OutlineThickness = Mathf.Max(minimum, size / 7f);
            effect.Shadow = true;
            if (outline.HasValue)
                effect.OutlineColor = outline.Value;
            return effect;
        }

        // ---- Çizimler ----

        public static Sprite Pill(Palette c)
        {
            var key = "pill_" + c.Key;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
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
            return Cache[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu, 0,
                SpriteMeshType.FullRect, new Vector4(7f, LipPixels + 3f, 7f, 6f));
        }

        public static Sprite Round(Palette c)
        {
            var key = "round_" + c.Key;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;
            const int d = RoundPixels;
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
            return Cache[key] = ToSprite(texture);
        }

        /// <summary>Yuvarlak çukur (yürüme çubuğunun yuvası): koyu kontur, açık mor kenar halkası, içi koyu ve üstü gölgeli.</summary>
        public static Sprite RoundField
        {
            get
            {
                const string key = "round_field";
                if (Cache.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                const int d = 23;
                var texture = NewTexture(d, d, key);
                var r = d * 0.5f;
                for (var y = 0; y < d; y++)
                {
                    for (var x = 0; x < d; x++)
                    {
                        var dx = x + 0.5f - r;
                        var dy = y + 0.5f - r;
                        var dist = Mathf.Sqrt(dx * dx + dy * dy);
                        Color color;
                        if (dist > r)
                            color = Color.clear;
                        else if (dist > r - 1.2f)
                            color = Outline;
                        else if (dist > r - 2.4f)
                            color = dy > 0f ? Color.Lerp(PlateEdge, FieldShade, 0.35f) : PlateEdge;
                        else if (dist > r - 4f && dy > 0f)
                            color = FieldShade;
                        else
                            color = FieldBody;
                        texture.SetPixel(x, y, color);
                    }
                }
                texture.Apply();
                return Cache[key] = ToSprite(texture);
            }
        }

        public static Sprite PlateSprite
        {
            get
            {
                const string key = "plate";
                if (Cache.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                const int w = 18, h = 14;
                var texture = Shape(w, h, 5f, (x, row) =>
                    row < 0 ? Outline : row == 0 ? PlateEdge : row == h - 2 ? Color.Lerp(PlateBody, Outline, 0.5f)
                        : x == 1 || x == w - 2 ? Color.Lerp(PlateEdge, PlateBody, 0.5f) : PlateBody, key);
                return Cache[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu, 0,
                    SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            }
        }

        /// <summary>Çukur yuvanın çizimi (envanter kutusunun zemini de; SHA-195).</summary>
        public static Sprite FieldShape => FieldSprite;

        /// <summary>
        /// Kutu kenarı (SHA-195): çukur yuvayla aynı biçimde, dış konturun hemen içinde 2 piksellik beyaz halka. Rengi
        /// Image.color'dan (tier rengi, seçili / sürüklenen hedefi). round: yuvarlak takı yuvası.
        /// </summary>
        public static Sprite SlotRim(bool round) => round ? RoundRing("round_rim", 23, 1.2f, 3.4f) : RectRing("slot_rim", 1, 3);

        /// <summary>Kutunun beyaz silueti (takınca / olmayınca yanan katman).</summary>
        public static Sprite SlotMask(bool round) => round ? RoundRing("round_mask", 23, 0f, 99f) : RectRing("slot_mask", 0, 99);

        private static Sprite RectRing(string key, int inner, int outer)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;
            const int w = 18, h = 16;
            const float r = 5f;
            var texture = NewTexture(w, h, key);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var depth = 0;
                    while (depth <= outer && InRoundRect(x - depth, y, w, h, r) && InRoundRect(x + depth, y, w, h, r)
                           && InRoundRect(x, y - depth, w, h, r) && InRoundRect(x, y + depth, w, h, r))
                        depth++;
                    // depth: kenara kaç piksel uzak (0 dışarı); inner..outer arası halka.
                    texture.SetPixel(x, y, depth > inner && depth <= outer && InRoundRect(x, y, w, h, r)
                        ? Color.white : Color.clear);
                }
            }
            texture.Apply();
            return Cache[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu, 0,
                SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
        }

        private static Sprite RoundRing(string key, int d, float inner, float outer)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;
            var texture = NewTexture(d, d, key);
            var r = d * 0.5f;
            for (var y = 0; y < d; y++)
            {
                for (var x = 0; x < d; x++)
                {
                    var dx = x + 0.5f - r;
                    var dy = y + 0.5f - r;
                    var fromEdge = r - Mathf.Sqrt(dx * dx + dy * dy);
                    texture.SetPixel(x, y, fromEdge >= 0f && fromEdge > inner && fromEdge <= outer ? Color.white : Color.clear);
                }
            }
            texture.Apply();
            return Cache[key] = ToSprite(texture);
        }

        // Stat simgeleri (SHA-195; rengi Image.color): kalp, kılıç, kritik yıldızı.
        private static readonly string[] HeartPattern =
        {
            ".OOO.OOO.",
            "OWWWOWWWO",
            "OWWWWWWWO",
            "OWWWWWWWO",
            ".OWWWWWO.",
            "..OSWWO..",
            "...OSO...",
            "....O....",
        };

        private static readonly string[] SwordPattern =
        {
            "......OOO",
            ".....OWWO",
            "....OWWWO",
            "...OWWWO.",
            "O.OWWWO..",
            "OWOWWO...",
            ".OSWO....",
            "OSOOSO...",
            "OO..OO...",
        };

        private static readonly string[] CritPattern =
        {
            "....O....",
            "...OWO...",
            "...OWO...",
            ".OOWWWOO.",
            "OWWWWWWWO",
            ".OOSWSOO.",
            "...OSO...",
            "...OSO...",
            "....O....",
        };

        public static Sprite HeartGlyph => Pattern("heart", HeartPattern, Outline);
        public static Sprite SwordGlyph => Pattern("sword", SwordPattern, Outline);
        public static Sprite CritGlyph => Pattern("crit", CritPattern, Outline);
        public static Vector2 GlyphPixels(Sprite glyph) => glyph != null ? glyph.rect.size : Vector2.one * 9f;

        private static Sprite FieldSprite
        {
            get
            {
                const string key = "field";
                if (Cache.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                const int w = 18, h = 16;
                var texture = Shape(w, h, 5f, (x, row) =>
                    row < 0 ? Outline : row <= 1 ? FieldShade : row == h - 2 ? FieldRim : FieldBody, key);
                return Cache[key] = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu, 0,
                    SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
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

        public static Vector2 ChevronPixels => new Vector2(ChevronPattern[0].Length, ChevronPattern.Length);

        public static Sprite Chevron => Pattern("chevron", ChevronPattern, Outline);

        // Duraklatma işareti: iki kalın çubuk.
        private static readonly string[] PausePattern =
        {
            "OOOO.OOOO",
            "OWWO.OWWO",
            "OWWO.OWWO",
            "OWWO.OWWO",
            "OWWO.OWWO",
            "OWWO.OWWO",
            "OSSO.OSSO",
            "OOOO.OOOO",
        };

        public static Vector2 PausePixels => new Vector2(PausePattern[0].Length, PausePattern.Length);

        public static Sprite PauseGlyph => Pattern("pause", PausePattern, Outline);

        // Kapatma işareti: kalın çarpı, alt kolları gölgeli.
        private static readonly string[] CrossPattern =
        {
            "OOO.....OOO",
            "OWWO...OWWO",
            "OWWWO.OWWWO",
            ".OWWWOWWWO.",
            "..OWWWWWO..",
            "...OWWWO...",
            "..OWWWWWO..",
            ".OWWWOWWWO.",
            "OWWSO.OWWSO",
            "OWSO...OWSO",
            "OOO.....OOO",
        };

        public static Vector2 CrossPixels => new Vector2(CrossPattern[0].Length, CrossPattern.Length);

        public static Sprite CrossGlyph => Pattern("cross", CrossPattern, Outline);

        // Yakınlaştırma işaretleri (harita, SHA-195): kalın artı ve eksi.
        private static readonly string[] PlusPattern =
        {
            "...OOOOO...",
            "...OWWWO...",
            "...OWWWO...",
            "OOOOWWWOOOO",
            "OWWWWWWWWWO",
            "OWWWWWWWWWO",
            "OSSSWWWSSSO",
            "OOOOWWWOOOO",
            "...OWWWO...",
            "...OSSSO...",
            "...OOOOO...",
        };

        private static readonly string[] MinusPattern =
        {
            "OOOOOOOOOOO",
            "OWWWWWWWWWO",
            "OWWWWWWWWWO",
            "OSSSSSSSSSO",
            "OOOOOOOOOOO",
        };

        public static Sprite PlusGlyph => Pattern("plus", PlusPattern, Outline);
        public static Sprite MinusGlyph => Pattern("minus", MinusPattern, Outline);

        // Yol gösteren el (SHA-207, hareket dersi): işaret parmağı yukarıda, altın kolluk. Parmak ucu dokunma noktası.
        private static readonly string[] PointerHandPattern =
        {
            "....OO.......",
            "...OWWO......",
            "...OWWO......",
            "...OWWO......",
            "...OWWOOO....",
            "...OWWOWWOO..",
            ".OOOWWOWWOWWO",
            "OWWOWWOWWOWWO",
            "OWWOWWWWWWWWO",
            "OWWWWWWWWWWWO",
            "OWWWWWWWWWWSO",
            ".OWWWWWWWWWSO",
            ".OWWWWWWWWSSO",
            "..OSWWWWWWSO.",
            "...OGGGGGGGO.",
            "...OHHHHHHHO.",
            "...OgggggggO.",
            "...OOOOOOOOO.",
        };

        public static Vector2 PointerHandPixels => new Vector2(PointerHandPattern[0].Length, PointerHandPattern.Length);

        /// <summary>Parmak ucunun sprite içindeki yeri (0..1; RectTransform pivotu için).</summary>
        public static Vector2 PointerHandTip => new Vector2(5f / 13f, 1f - 1.5f / 18f);

        /// <summary>Yol gösteren el: sıcak beyaz el, gri-mor gölge, altın kolluk (G gövde, H ışık, g dudak).</summary>
        public static Sprite PointerHand
        {
            get
            {
                const string key = "pointer_hand";
                if (Cache.TryGetValue(key, out var cached) && cached != null)
                    return cached;
                var pattern = PointerHandPattern;
                var h = pattern.Length;
                var w = pattern[0].Length;
                var texture = NewTexture(w, h, key);
                var skin = new Color(1f, 0.96f, 0.88f);
                var shade = new Color(0.82f, 0.74f, 0.84f);
                for (var row = 0; row < h; row++)
                {
                    for (var x = 0; x < w; x++)
                    {
                        var color = pattern[row][x] switch
                        {
                            'O' => Outline,
                            'W' => skin,
                            'S' => shade,
                            'G' => Gold.Body,
                            'H' => Gold.Light,
                            'g' => Gold.Lip,
                            _ => Color.clear,
                        };
                        texture.SetPixel(x, h - 1 - row, color);
                    }
                }
                texture.Apply();
                return Cache[key] = ToSprite(texture);
            }
        }

        /// <summary>Kalıptan sprite: O kontur, W beyaz, S açık gri-mor gölge, nokta saydam.</summary>
        private static Sprite Pattern(string key, string[] pattern, Color outline)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;
            var h = pattern.Length;
            var w = pattern[0].Length;
            var texture = NewTexture(w, h, key);
            for (var row = 0; row < h; row++)
            {
                for (var x = 0; x < w; x++)
                {
                    var ch = pattern[row][x];
                    texture.SetPixel(x, h - 1 - row, ch == 'O' ? outline : ch == 'W' ? Color.white
                        : ch == 'S' ? new Color(0.82f, 0.78f, 0.92f) : Color.clear);
                }
            }
            texture.Apply();
            return Cache[key] = ToSprite(texture);
        }

        /// <summary>Köşeleri yuvarlatılmış dikdörtgen maskesi (piksel ortasından).</summary>
        private static bool InRoundRect(int x, int y, int w, int h, float r)
        {
            var px = x + 0.5f;
            var py = y + 0.5f;
            var dx = px - Mathf.Clamp(px, r, w - r);
            var dy = py - Mathf.Clamp(py, r, h - r);
            return dx * dx + dy * dy <= r * r;
        }

        /// <summary>Maske + satıra göre renk (fill: x, üstten satır; kenar pikseli için satır -1).</summary>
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
                    texture.SetPixel(x, y, edge ? fill(x, -1) : fill(x, h - 1 - y));
                }
            }
            texture.Apply();
            return texture;
        }

        private static Texture2D NewTexture(int width, int height, string name) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };

        private static Sprite ToSprite(Texture2D texture) =>
            Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 16f, 0,
                SpriteMeshType.FullRect);
    }
}
