using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyun menüsünün sade görünüşü: zindanın sıcak, koyu kahve tonlarında düz paneller ve ince kenarlar; dolu
    /// kutularda soluk tier rengi, alttan yukarı sönen bir geçiş (kodla üretilen görsel, sahneye kaydedilmez).
    /// </summary>
    public static class InventoryStyle
    {
        public static readonly Color WindowEdge = new Color(0.03f, 0.022f, 0.02f, 1f);
        public static readonly Color WindowLine = new Color(0.4f, 0.3f, 0.2f, 1f);
        public static readonly Color WindowFill = new Color(0.085f, 0.068f, 0.058f, 0.98f);
        public static readonly Color PanelEdge = new Color(0.25f, 0.19f, 0.14f, 1f);
        public static readonly Color PanelFill = new Color(0.125f, 0.1f, 0.083f, 1f);
        public static readonly Color SlotEdge = new Color(0.3f, 0.23f, 0.17f, 1f);
        public static readonly Color SlotFill = new Color(0.065f, 0.052f, 0.046f, 1f);
        public static readonly Color LockedEdge = new Color(0.18f, 0.14f, 0.11f, 1f);
        public static readonly Color HoverEdge = new Color(0.62f, 0.49f, 0.32f, 1f);
        /// <summary>Seçili kutunun ve seçili sekmenin kenarı.</summary>
        public static readonly Color Gold = new Color(0.92f, 0.74f, 0.4f, 1f);
        public static readonly Color ButtonFill = new Color(0.24f, 0.13f, 0.09f, 1f);
        public static readonly Color ButtonEdge = new Color(0.5f, 0.32f, 0.2f, 1f);
        public static readonly Color Deny = new Color(1f, 0.3f, 0.22f, 1f);
        /// <summary>Tier'siz parçaların zemin rengi (bronz).</summary>
        public static readonly Color Neutral = new Color(0.75f, 0.58f, 0.36f, 1f);
        /// <summary>Kutunun alttan yükselen tier renginin en koyu yerindeki saydamlığı.</summary>
        public const float RarityAlpha = 0.2f;
        /// <summary>Tier renginin griye çekilme oranı (renkler soluk, göz yormasın).</summary>
        public const float RarityFade = 0.35f;
        /// <summary>Uzun parçaların (kılıç) simgesi bu kadar döner: kabza sol altta, uç sağ üstte.</summary>
        public const float WeaponTilt = -45f;
        private static readonly Color FadeGray = new Color(0.55f, 0.53f, 0.5f, 1f);

        private static Sprite gradient;

        /// <summary>Altta tam, yukarı doğru sönen beyaz (renk Image.color'dan gelir).</summary>
        public static Sprite Gradient => gradient != null ? gradient : gradient = MakeGradient(32);

        private static Sprite MakeGradient(int height)
        {
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[height];
            for (var y = 0; y < height; y++)
                pixels[y] = new Color(1f, 1f, 1f, Mathf.Pow(1f - (y + 0.5f) / height, 2.2f));
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>Parçanın kutu rengi: tier'liyse tier'in, değilse bronz; ikisi de griye çekilmiş (soluk).</summary>
        public static Color RarityOf(bool hasTiers, Color tierColor) => Color.Lerp(hasTiers ? tierColor : Neutral, FadeGray, RarityFade);

        /// <summary>Kutunun kenarı: tier rengiyle koyu kenarın karışımı (boşsa koyu kenar).</summary>
        public static Color EdgeFor(Color? rarity) => rarity.HasValue ? Color.Lerp(SlotEdge, rarity.Value, 0.35f) : SlotEdge;

        /// <summary>Simgesi çapraz durması gereken parça mı (kılıç gibi uzun silahlar)?</summary>
        public static bool IsTilted(Gameplay.Equipment.EquipmentDefinition item) =>
            item != null && item.slot == Gameplay.Equipment.EquipmentSlot.Weapon;

        /// <summary>Simgeyi parçasına göre çevirir (kılıç çapraz, diğerleri dik).</summary>
        public static void Tilt(Image icon, Gameplay.Equipment.EquipmentDefinition item) =>
            icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, IsTilted(item) ? WeaponTilt : 0f);

        /// <summary>Ebeveynini dolduran renk geçişi katmanı.</summary>
        public static Image Soft(Transform parent, string name, Color color, float inset = 0f)
        {
            var image = HudFactory.Fill(parent, name, color, inset);
            image.sprite = Gradient;
            image.type = Image.Type.Simple;
            return image;
        }

        // ---- Zindan dokusu: taş zemin, demir perçinler, kabartmalı kenarlar ----

        public static readonly Color Iron = new Color(0.34f, 0.31f, 0.29f, 1f);
        public static readonly Color IronLight = new Color(0.62f, 0.58f, 0.52f, 1f);
        public static readonly Color IronDark = new Color(0.1f, 0.085f, 0.08f, 1f);
        public static readonly Color BevelLight = new Color(1f, 0.85f, 0.65f, 0.1f);
        public static readonly Color BevelDark = new Color(0f, 0f, 0f, 0.35f);
        public static readonly Color ButtonLight = new Color(0.42f, 0.24f, 0.16f, 1f);
        public static readonly Color ButtonDark = new Color(0.12f, 0.06f, 0.04f, 1f);

        private static Sprite stone;
        private static Sprite grain;

        /// <summary>Taş duvar dokusu (64x64, döşenir): sıra sıra kaydırılmış taşlar, koyu harç, taş başına ve
        /// pikselde hafif ton farkı. Beyaza yakın: renk Image.color'dan gelir.</summary>
        public static Sprite Stone => stone != null ? stone : stone = MakeTile(64, (x, y, random) =>
        {
            const int rowHeight = 8;
            const int brick = 16;
            var row = y / rowHeight;
            var shifted = x + (row % 2) * (brick / 2);
            if (y % rowHeight == 0 || shifted % brick == 0)
                return 0.72f;
            var seed = new System.Random(row * 31 + shifted / brick * 7);
            var tone = 0.9f + (float)seed.NextDouble() * 0.1f;
            // Taşın üst kenarı biraz açık, alt kenarı biraz koyu (kabartma).
            if (y % rowHeight == rowHeight - 1)
                tone += 0.04f;
            else if (y % rowHeight == 1)
                tone -= 0.04f;
            return tone + ((float)random.NextDouble() - 0.5f) * 0.05f;
        });

        /// <summary>Hafif kumlu doku (64x64, döşenir): panellerin zemini düz durmasın.</summary>
        public static Sprite Grain => grain != null ? grain : grain = MakeTile(64, (x, y, random) =>
            0.94f + ((float)random.NextDouble() - 0.5f) * 0.08f + (((x / 2 + y / 2) % 7 == 0) ? -0.03f : 0f));

        private static Sprite MakeTile(int size, System.Func<int, int, System.Random, float> tone)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave,
            };
            var random = new System.Random(7);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var v = Mathf.Clamp01(tone(x, y, random));
                    pixels[y * size + x] = new Color(v, v, v, 1f);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>Ebeveynini dolduran döşenmiş doku (texel: dokunun bir pikseli kaç birim).</summary>
        public static Image Textured(Transform parent, string name, Sprite sprite, Color color, float inset, float texel)
        {
            var image = HudFactory.Fill(parent, name, color, inset);
            image.sprite = sprite;
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = 1f / texel;
            return image;
        }

        /// <summary>Kabartma: üst ve sol kenarda açık, alt ve sağ kenarda koyu ince çizgi (inset kadar içeride).</summary>
        public static void Bevel(RectTransform rect, float inset, float thickness, Color light, Color dark)
        {
            Strip(rect, "BevelTop", new Vector2(0f, 1f), new Vector2(1f, 1f), inset, thickness, light);
            Strip(rect, "BevelLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), inset, thickness, light);
            Strip(rect, "BevelBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), inset, thickness, dark);
            Strip(rect, "BevelRight", new Vector2(1f, 0f), new Vector2(1f, 1f), inset, thickness, dark);
        }

        private static void Strip(RectTransform rect, string name, Vector2 min, Vector2 max, float inset, float thickness, Color color)
        {
            var strip = HudFactory.Fill(rect, name, color).rectTransform;
            strip.anchorMin = min;
            strip.anchorMax = max;
            var horizontal = min.y == max.y;
            var sign = min.y > 0.5f || min.x > 0.5f ? -1f : 1f;
            if (horizontal)
            {
                var y = sign * inset;
                strip.offsetMin = new Vector2(inset, sign > 0f ? y : y - thickness);
                strip.offsetMax = new Vector2(-inset, sign > 0f ? y + thickness : y);
            }
            else
            {
                var x = sign * inset;
                strip.offsetMin = new Vector2(sign > 0f ? x : x - thickness, inset);
                strip.offsetMax = new Vector2(sign > 0f ? x + thickness : x, -inset);
            }
        }

        /// <summary>Demir perçin: koyu çerçeveli kare başlık, sol üstünde parlak bir piksel (size: kenar uzunluğu).</summary>
        public static void Rivet(RectTransform parent, Vector2 anchor, Vector2 offset, float size)
        {
            var rivet = HudFactory.Rect(parent, "Rivet", anchor, offset, Vector2.one * size);
            rivet.pivot = new Vector2(0.5f, 0.5f);
            rivet.anchoredPosition = offset;
            var unit = size / 4f;
            HudFactory.Fill(rivet, "Rim", IronDark);
            HudFactory.Fill(rivet, "Head", Iron, unit);
            var shine = HudFactory.Fill(rivet, "Shine", IronLight).rectTransform;
            shine.anchorMin = shine.anchorMax = new Vector2(0f, 1f);
            shine.pivot = new Vector2(0f, 1f);
            shine.anchoredPosition = new Vector2(unit, -unit);
            shine.sizeDelta = Vector2.one * unit;
        }

        /// <summary>Köşelerde demir plaka (L biçiminde, perçinli). length: kol boyu, width: kalınlık.</summary>
        public static void IronCorners(RectTransform parent, float length, float width)
        {
            for (var i = 0; i < 4; i++)
            {
                var anchor = new Vector2(i % 2, i / 2);
                var inward = new Vector2(anchor.x < 0.5f ? 1f : -1f, anchor.y < 0.5f ? 1f : -1f);
                foreach (var horizontal in new[] { true, false })
                {
                    var plate = HudFactory.Rect(parent, "Bracket", anchor, Vector2.zero,
                        horizontal ? new Vector2(length, width) : new Vector2(width, length));
                    plate.pivot = anchor;
                    plate.anchoredPosition = Vector2.zero;
                    HudFactory.Fill(plate, "Rim", IronDark);
                    HudFactory.Fill(plate, "Plate", Iron, 1f);
                    Bevel(plate, 1f, 1f, new Color(1f, 1f, 1f, 0.2f), new Color(0f, 0f, 0f, 0.35f));
                    // Kolun ucunda bir perçin.
                    var tip = horizontal ? new Vector2(inward.x * (length - width / 2f), inward.y * width / 2f)
                        : new Vector2(inward.x * width / 2f, inward.y * (length - width / 2f));
                    Rivet(parent, anchor, tip, width * 0.5f);
                }
                Rivet(parent, anchor, inward * (width / 2f), width * 0.6f);
            }
        }

        /// <summary>İçe gömük kabartma (kutular): üst ve sol kenarda koyu, alt ve sağ kenarda açık.</summary>
        public static void Inset(RectTransform rect, float inset, float thickness) =>
            Bevel(rect, inset, thickness, new Color(0f, 0f, 0f, 0.45f), new Color(1f, 0.85f, 0.65f, 0.07f));

        /// <summary>Panelin üst şeridi (başlığın arkası): koyu bant ve altında ince çizgi.</summary>
        public static void Header(RectTransform panel, float height)
        {
            var band = HudFactory.Fill(panel, "Header", new Color(0f, 0f, 0f, 0.28f), 3f).rectTransform;
            band.anchorMin = new Vector2(0f, 1f);
            band.offsetMin = new Vector2(3f, -height);
            var line = HudFactory.Fill(panel, "HeaderLine", PanelEdge).rectTransform;
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.offsetMin = new Vector2(3f, -height - 2f);
            line.offsetMax = new Vector2(-3f, -height);
        }

        /// <summary>Panel: koyu dış çizgi, kenar rengi, kumlu koyu zemin, kabartma ve köşelerde küçük perçinler.</summary>
        public static Image Panel(RectTransform rect, float edge = 2f)
        {
            HudFactory.Fill(rect, "Outline", WindowEdge);
            HudFactory.Fill(rect, "Border", PanelEdge, 1f);
            var background = Textured(rect, "Background", Grain, PanelFill, edge + 1f, 2f);
            Bevel(rect, edge + 1f, 2f, BevelLight, BevelDark);
            for (var i = 0; i < 4; i++)
            {
                var anchor = new Vector2(i % 2, i / 2);
                Rivet(rect, anchor, new Vector2(anchor.x < 0.5f ? 11f : -11f, anchor.y < 0.5f ? 11f : -11f), 10f);
            }
            return background;
        }

        /// <summary>Çerçeve pencere alanının bu kadar içinden başlar (alttaki HUD şeridine değmesin).</summary>
        public const float FrameMargin = 7f;

        /// <summary>
        /// Oyun menüsünün penceresi (640x360 birimi): gölge, koyu kenar, ince bronz çizgi, taş duvar zemini, kenarlara
        /// doğru kararma, kabartma ve köşelerde perçinli demir plakalar.
        /// </summary>
        public static void Window(RectTransform area)
        {
            var window = HudFactory.Rect(area, "Frame", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(window);
            window.offsetMin = Vector2.one * FrameMargin;
            window.offsetMax = -Vector2.one * FrameMargin;
            HudFactory.Fill(window, "Shadow", new Color(0f, 0f, 0f, 0.45f), -3f);
            HudFactory.Fill(window, "Edge", WindowEdge);
            HudFactory.Fill(window, "Line", WindowLine, 1f);
            HudFactory.Fill(window, "Inner", WindowEdge, 2f);
            Textured(window, "Stone", Stone, WindowStone, 3f, 1f);
            var top = Soft(window, "TopShade", new Color(0f, 0f, 0f, 0.5f), 3f);
            top.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            Soft(window, "BottomShade", new Color(0f, 0f, 0f, 0.55f), 3f);
            Bevel(window, 3f, 1f, BevelLight, BevelDark);
            IronCorners(window, 34f, 10f);
        }

        /// <summary>Taş zeminin rengi (dokunun beyazı bununla çarpılır).</summary>
        public static readonly Color WindowStone = new Color(0.17f, 0.14f, 0.125f, 1f);

        /// <summary>Üst kenarın ortasına oturan başlık levhası (yazı içine eklenir): koyu kırmızı, demir uçlu.</summary>
        public static RectTransform TitlePlaque(RectTransform window, Vector2 size)
        {
            var plaque = HudFactory.Rect(window, "TitlePlaque", new Vector2(0.5f, 1f), new Vector2(0f, -FrameMargin), size);
            plaque.pivot = new Vector2(0.5f, 0.5f);
            HudFactory.Fill(plaque, "Edge", WindowEdge);
            HudFactory.Fill(plaque, "Line", WindowLine, 1f);
            HudFactory.Fill(plaque, "Background", ButtonFill, 2f);
            Bevel(plaque, 2f, 1f, new Color(1f, 0.8f, 0.6f, 0.2f), new Color(0f, 0f, 0f, 0.4f));
            // İki ucunda demir kapak ve perçin.
            foreach (var x in new[] { 0f, 1f })
            {
                var cap = HudFactory.Rect(plaque, "Cap", new Vector2(x, 0.5f), Vector2.zero, new Vector2(10f, size.y + 4f));
                cap.pivot = new Vector2(0.5f, 0.5f);
                cap.anchoredPosition = Vector2.zero;
                HudFactory.Fill(cap, "Rim", IronDark);
                HudFactory.Fill(cap, "Plate", Iron, 1f);
                Bevel(cap, 1f, 1f, new Color(1f, 1f, 1f, 0.15f), new Color(0f, 0f, 0f, 0.3f));
                Rivet(cap, new Vector2(0.5f, 0.5f), Vector2.zero, 4f);
            }
            return plaque;
        }

        /// <summary>
        /// Kabartmalı düğme yüzü (Fine biriminde): koyu dış çizgi, bronz kenar, koyu kırmızı-kahve zemin, üstte açık
        /// altta koyu kabartma ve iki ucunda küçük perçin. Düğmenin rengini değiştireceği zemini döner.
        /// </summary>
        public static Image ButtonFace(RectTransform rect, Color fill, Color edge, bool rivets = true)
        {
            HudFactory.Fill(rect, "Outline", WindowEdge);
            var border = HudFactory.Fill(rect, "Edge", edge, 1f);
            border.name = "Edge";
            var background = Textured(rect, "Background", Grain, fill, 3f, 2f);
            background.raycastTarget = true;
            Bevel(rect, 3f, 2f, new Color(1f, 0.85f, 0.65f, 0.16f), new Color(0f, 0f, 0f, 0.4f));
            if (rivets)
            {
                Rivet(rect, new Vector2(0f, 0.5f), new Vector2(12f, 0f), 8f);
                Rivet(rect, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), 8f);
            }
            return background;
        }
    }
}
