using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD parçaları (çerçeve, ikon, yazı, dolum, dilimli çizim). Piksel tarzı: koyu yarı saydam zemin, 1 piksellik
    /// kahverengi kenar. Boyutlar 640x360 referans ekrana göredir; dilimli çizimlerde 1 piksel = 1 birim.
    /// </summary>
    public static class HudFactory
    {
        public static readonly Color Border = new Color(0.42f, 0.32f, 0.24f, 1f);
        public static readonly Color Panel = new Color(0.07f, 0.05f, 0.08f, 0.82f);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color KeyText = new Color(0.85f, 0.78f, 0.62f);
        /// <summary>Canvas'ın birim başına piksel değeri (Unity varsayılanı).</summary>
        public const float ReferencePixelsPerUnit = 100f;

        /// <summary>Verilen köşeye/kenara sabitlenmiş boş bir dikdörtgen.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Ebeveynini dolduran (inset kadar içeride) düz renk kutu.</summary>
        public static Image Fill(Transform parent, string name, Color color, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Kenarlı panel: dışta kenar rengi, 1 birim içeride koyu zemin. Zemini döner.</summary>
        public static Image Frame(Transform parent)
        {
            Fill(parent, "Border", Border);
            return Fill(parent, "Background", Panel, 1f);
        }

        /// <summary>Ebeveynini dolduran 9-dilimli çizim (tiled: ortası ve kenarları uzamak yerine döşenir).</summary>
        public static Image Sliced(Transform parent, string name, Sprite sprite, bool tiled = false, float pixelScale = 1f)
        {
            var image = Fill(parent, name, Color.white);
            SetSliced(image, sprite, tiled, pixelScale);
            return image;
        }

        /// <summary>
        /// Görüntüyü dilimli çizime çevirir: sprite'ın 1 pikseli = pixelScale HUD birimi (640x360 tuvalde 1, 1280x720
        /// tuvalde 2: çerçeve ekranda aynı kalınlıkta kalır).
        /// </summary>
        public static void SetSliced(Image image, Sprite sprite, bool tiled = false, float pixelScale = 1f)
        {
            image.sprite = sprite;
            image.type = tiled ? Image.Type.Tiled : Image.Type.Sliced;
            if (sprite != null)
                image.pixelsPerUnitMultiplier = ReferencePixelsPerUnit / sprite.pixelsPerUnit / Mathf.Max(0.01f, pixelScale);
        }

        /// <summary>Ebeveynini dolduran, şekilli maskeyle (sprite) dolan görsel: dikey alttan ya da yatay soldan.</summary>
        public static Image ShapedFill(Transform parent, string name, Sprite mask, Color color, bool vertical)
        {
            var image = Fill(parent, name, color);
            image.sprite = mask;
            image.type = Image.Type.Filled;
            image.fillMethod = vertical ? Image.FillMethod.Vertical : Image.FillMethod.Horizontal;
            image.fillOrigin = 0;
            image.fillAmount = 0f;
            return image;
        }

        /// <summary>Ebeveynini dolduran, yuvarlak maskede saat yönünde boşalan görsel (tepeden başlar): bekleme katmanı.</summary>
        public static Image RadialFill(Transform parent, string name, Sprite mask, Color color)
        {
            var image = Fill(parent, name, color);
            image.sprite = mask;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = false;
            image.fillAmount = 0f;
            return image;
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, string name, Font font, int size, TextAnchor alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            // Okunurluk için koyu gölge.
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(1f, -1f);
            return text;
        }

        /// <summary>
        /// Dolum çubuğu: soldan sağa (yatay) ya da alttan yukarı (dikey) fraction kadar. Görseli Filled türündeyse
        /// (altıgen, elmas gibi şekilli maske) şekil korunur, fillAmount değişir; değilse dikdörtgen çapalarla kesilir.
        /// </summary>
        public static void SetFill(RectTransform rect, float fraction, bool vertical)
        {
            fraction = Mathf.Clamp01(fraction);
            if (rect.TryGetComponent(out Image image) && image.type == Image.Type.Filled)
            {
                image.fillAmount = fraction;
                return;
            }
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = vertical ? new Vector2(1f, fraction) : new Vector2(fraction, 1f);
        }
    }
}
