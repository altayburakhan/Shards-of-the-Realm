using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Oyun menüsünün görünüşü, HUD'la aynı dilde: koyu çivit taş, gümüş kabartma, mor kristal; seçim vurgusu altın.
    /// Yuvarlak yuvalar ve köşesi kesik hücreler; dolu kutularda soluk tier rengi alttan yukarı söner. Çizimler
    /// Resources/MenuArt'ta (Tools/ui_art/hud_shard_art.py): menü kendini koddan kurduğu için sahneye bağlanmaz.
    /// </summary>
    public static class InventoryStyle
    {
        public static readonly Color WindowEdge = new Color(0.04f, 0.027f, 0.07f, 1f);
        public static readonly Color PanelEdge = new Color(0.25f, 0.215f, 0.35f, 1f);
        public static readonly Color PanelFill = new Color(0.1f, 0.08f, 0.17f, 1f);
        /// <summary>Hücre ve yuva çerçevesinin boyası (çizim gümüş: bununla çarpılır).</summary>
        public static readonly Color SlotEdge = new Color(0.72f, 0.69f, 0.84f, 1f);
        public static readonly Color SlotFill = new Color(0.047f, 0.035f, 0.09f, 1f);
        public static readonly Color LockedEdge = new Color(0.4f, 0.37f, 0.5f, 1f);
        public static readonly Color HoverEdge = new Color(1f, 0.98f, 1f, 1f);
        /// <summary>Seçili kutunun ve seçili sekmenin kenarı.</summary>
        public static readonly Color Gold = new Color(0.96f, 0.8f, 0.42f, 1f);
        public static readonly Color ButtonFill = new Color(0.22f, 0.14f, 0.43f, 1f);
        public static readonly Color ButtonEdge = new Color(0.54f, 0.5f, 0.68f, 1f);
        public static readonly Color Deny = new Color(1f, 0.3f, 0.22f, 1f);
        /// <summary>Tier'siz (efsane) parçaların zemin rengi: efsane kızılı (beyaz tierle karışmasın).</summary>
        public static readonly Color Neutral = Gameplay.Equipment.EquipmentTiers.LegendaryColor;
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

        /// <summary>Parçanın kutu rengi: tier'liyse tier'in, değilse efsane kızılı; ikisi de griye çekilmiş (soluk).</summary>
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

        // ---- Çizimler ----

        /// <summary>Çizim pikseli bu kadar menü (Fine) birimi: 1080p'de 2 ekran pikseli, HUD'la aynı iri piksel.</summary>
        public const float ArtPixel = 4f / 3f;
        /// <summary>Pencere çerçevesi 640x360 tuvalde: çizim pikseli bu kadar birim.</summary>
        public const float WindowPixel = 2f / 3f;
        /// <summary>Pencerenin dilim ve köşe çiziminin ölçüsü (piksel).</summary>
        private const float CornerArtSize = 48f;
        /// <summary>Köşe süsü pencerenin köşesinden bu kadar dışa taşar (çizim pikseli).</summary>
        private const float CornerOverhang = 21f;
        private static readonly Vector4 WindowBorders = Vector4.one * 24f;

        /// <summary>Resources/MenuArt'taki çizim (kenarları importer'da ayarlı; yoksa null: düz renkli kutu).</summary>
        public static Sprite Art(string name) => Resources.Load<Sprite>("MenuArt/" + name);

        private static Image Shape(Transform parent, string name, string art, Color color, float inset, float pixel, bool tiled = false)
        {
            var image = HudFactory.Fill(parent, name, color, inset);
            HudFactory.SetSliced(image, Art(art), tiled, pixel);
            return image;
        }

        /// <summary>Kesik köşeli düz zemin (rengi color).</summary>
        public static Image Chamfer(Transform parent, string name, Color color, float inset = 0f) =>
            Shape(parent, name, "menu_chamfer", color, inset, ArtPixel);

        /// <summary>Yuvarlak yuva parçasının çizimi: büyük yuva _l, küçük takı yuvası _s.</summary>
        private static string Round(string part, float size) => part + (size < 48f ? "_s" : "_l");

        private static Image RoundPart(Transform parent, string name, string part, float size, Color color)
        {
            var image = HudFactory.Fill(parent, name, color);
            image.sprite = Art(Round(part, size));
            return image;
        }

        /// <summary>Kutunun koyu zemini.</summary>
        public static Image SlotBackground(Transform parent, bool round, float size) =>
            round ? RoundPart(parent, "Background", "inv_disc", size, SlotFill) : Chamfer(parent, "Background", SlotFill, 1f);

        /// <summary>Kutunun alttan yükselen tier rengi.</summary>
        public static Image SlotRarity(Transform parent, bool round, float size, Color color) =>
            round ? RoundPart(parent, "Rarity", "inv_glow", size, color) : Soft(parent, "Rarity", color, 4f);

        /// <summary>Kutunun gümüş çerçevesi (rengi kenar durumunu gösterir).</summary>
        public static Image SlotFrame(Transform parent, bool round, float size) =>
            round ? RoundPart(parent, "Frame", "inv_ring", size, SlotEdge) : Shape(parent, "Frame", "inv_cell_frame", SlotEdge, 0f, ArtPixel);

        /// <summary>Takınca ya da olmayınca bir an yanan katman.</summary>
        public static Image SlotFlash(Transform parent, bool round, float size)
        {
            var clear = new Color(1f, 1f, 1f, 0f);
            return round ? RoundPart(parent, "Flash", "inv_disc", size, clear) : Chamfer(parent, "Flash", clear, 1f);
        }

        /// <summary>Panelin üst şeridi (başlığın arkası): koyu bant ve altında ince çizgi.</summary>
        public static void Header(RectTransform panel, float height)
        {
            var band = HudFactory.Fill(panel, "Header", new Color(0f, 0f, 0f, 0.28f), 6f).rectTransform;
            band.anchorMin = new Vector2(0f, 1f);
            band.offsetMin = new Vector2(6f, -height);
            var line = HudFactory.Fill(panel, "HeaderLine", PanelEdge).rectTransform;
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.offsetMin = new Vector2(6f, -height - 2f);
            line.offsetMax = new Vector2(-6f, -height);
        }

        /// <summary>İçerik paneli: ince gümüş kenarlı, köşesi kesik koyu cam.</summary>
        public static Image Panel(RectTransform rect) => Shape(rect, "Background", "menu_panel", Color.white, 0f, ArtPixel, true);

        /// <summary>Çerçeve pencere alanının bu kadar içinden başlar.</summary>
        public const float FrameMargin = 7f;

        /// <summary>
        /// Oyun menüsünün penceresi (640x360 birimi): gölge, kalın gümüş kabartma ve faset taş zemin, kenarlara doğru
        /// kararma, köşelerde kristalli gümüş süsler.
        /// </summary>
        public static void Window(RectTransform area)
        {
            var window = HudFactory.Rect(area, "Frame", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(window);
            window.offsetMin = Vector2.one * FrameMargin;
            window.offsetMax = -Vector2.one * FrameMargin;
            HudFactory.Fill(window, "Shadow", new Color(0f, 0f, 0f, 0.45f), -3f);
            var art = Art("menu_window");
            if (art != null && art.border != WindowBorders)
                Debug.LogWarning("menu_window 9-dilim kenarı ayarlı değil.");
            Shape(window, "Stone", "menu_window", Color.white, 0f, WindowPixel, true);
            var top = Soft(window, "TopShade", new Color(0f, 0f, 0f, 0.45f), 6f);
            top.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            Soft(window, "BottomShade", new Color(0f, 0f, 0f, 0.5f), 6f);
            var size = Vector2.one * CornerArtSize * WindowPixel;
            var offset = (CornerArtSize / 2f - CornerOverhang) * WindowPixel;
            for (var i = 0; i < 4; i++)
            {
                var anchor = new Vector2(i % 2, i / 2);
                var corner = HudFactory.Rect(window, "Corner", anchor, Vector2.zero, size);
                corner.pivot = new Vector2(0.5f, 0.5f);
                // Çizim sol üst köşe içindir; diğerleri aynalanır.
                var left = anchor.x < 0.5f;
                var upper = anchor.y > 0.5f;
                corner.anchoredPosition = new Vector2(left ? offset : -offset, upper ? -offset : offset);
                corner.localScale = new Vector3(left ? 1f : -1f, upper ? 1f : -1f, 1f);
                HudFactory.Fill(corner, "Art", Color.white).sprite = Art("menu_corner");
            }
        }

        /// <summary>Üst kenarın ortasına oturan başlık levhası (yazı içine eklenir): HUD'un iki ucu taşlı levhası.</summary>
        public static RectTransform TitlePlaque(RectTransform window, Vector2 size)
        {
            var plaque = HudFactory.Rect(window, "TitlePlaque", new Vector2(0.5f, 1f), new Vector2(0f, -FrameMargin), size);
            plaque.pivot = new Vector2(0.5f, 0.5f);
            Shape(plaque, "Background", "menu_crest", Color.white, 0f, WindowPixel);
            return plaque;
        }

        /// <summary>
        /// Kabartmalı düğme yüzü (Fine biriminde): koyu dış çizgi, gümüş kenar, kesik köşeli zemin ve kabartma ışığı.
        /// Düğmenin rengini değiştireceği zemini döner.
        /// </summary>
        public static Image ButtonFace(RectTransform rect, Color fill, Color edge)
        {
            Chamfer(rect, "Outline", WindowEdge);
            Chamfer(rect, "Edge", edge, 1f);
            var background = Chamfer(rect, "Background", fill, 3f);
            background.raycastTarget = true;
            Shape(rect, "Gloss", "menu_gloss", Color.white, 3f, ArtPixel);
            return background;
        }
    }
}
