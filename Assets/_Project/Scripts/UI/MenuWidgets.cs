using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>Menü ekranlarının (ana menü, Kamp) ortak parçaları: çerçeveli, üstüne gelince canlanan düğme.</summary>
    public static class MenuWidgets
    {
        public static readonly Color ButtonText = new Color(0.88f, 0.82f, 0.7f);
        public const float MarkerSize = 22f;

        /// <summary>
        /// Çerçeveli düğme: koyu zemin, ortada (sığmazsa kırılan) yazı, solunda üstüne gelince parlayan işaret (MenuButton).
        /// pixelScale: tuvalin piksel ölçeği (1280x720 menülerde 2).
        /// </summary>
        public static Button FramedButton(RectTransform parent, string name, string label, Font font, int size, Sprite frame,
            Sprite marker, float pixelScale, Vector2 anchor, Vector2 position, Vector2 dimensions, bool showMarker = true)
        {
            var rect = HudFactory.Rect(parent, name, anchor, position, dimensions);
            var background = HudFactory.Fill(rect, "Background", new Color(0.06f, 0.04f, 0.09f, 0.82f), 2f);
            background.raycastTarget = true;
            if (frame != null)
                HudFactory.Sliced(rect, "Frame", frame, false, pixelScale);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.15f, 1.4f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.9f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.8f);
            button.colors = colors;

            var text = HudFactory.Label(rect, "Label", font, size, TextAnchor.MiddleCenter, ButtonText);
            text.text = label;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = 1.2f;
            UiFactory.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(10f, 6f);
            text.rectTransform.offsetMax = new Vector2(-10f, -6f);

            Graphic glow = null;
            if (marker != null && showMarker)
            {
                var gem = HudFactory.Icon(rect, "Marker", marker, Vector2.one * MarkerSize);
                var gemRect = gem.rectTransform;
                gemRect.anchorMin = gemRect.anchorMax = gemRect.pivot = new Vector2(0f, 0.5f);
                gemRect.anchoredPosition = new Vector2(-MarkerSize - 4f, 0f);
                gem.color = new Color(1f, 1f, 1f, 0f);
                glow = gem;
            }
            rect.gameObject.AddComponent<MenuButton>().Configure(text, glow);
            return button;
        }

        /// <summary>
        /// Ses ayarı satırı (Esc menüsü, ana menü): üstte ad ve yüzde, altında kaydırıcı (çubuk, altın dolgu, tutamak).
        /// scale: tuvalin piksel ölçeği (640x360'ta 1, 1280x720 menülerde 2). Yüzde yazısını ShowPercent günceller.
        /// </summary>
        public static Slider VolumeSlider(RectTransform window, string name, string label, Font font, float y, float scale = 1f)
        {
            var fontSize = Mathf.RoundToInt(8f * scale);
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(170f, 24f) * scale);
            var text = HudFactory.Label(row, "Label", font, fontSize, TextAnchor.MiddleLeft, new Color(0.9f, 0.88f, 0.84f));
            text.text = label;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(120f, 10f) * scale);
            var percent = HudFactory.Label(row, "Percent", font, fontSize, TextAnchor.MiddleRight, CampScreen.GoldText);
            Place(percent.rectTransform, new Vector2(1f, 1f), Vector2.zero, new Vector2(50f, 10f) * scale);

            var sliderRect = HudFactory.Rect(row, "Slider", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(170f, 10f) * scale);
            var track = HudFactory.Fill(sliderRect, "Track", new Color(0.12f, 0.09f, 0.1f, 1f));
            Place(track.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 4f) * scale);
            track.raycastTarget = true;

            var fillArea = HudFactory.Rect(sliderRect, "FillArea", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 4f) * scale);
            var fill = HudFactory.Fill(fillArea, "Fill", new Color(0.95f, 0.72f, 0.3f, 1f));
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = HudFactory.Rect(sliderRect, "HandleArea", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(164f, 10f) * scale);
            var handle = HudFactory.Fill(handleArea, "Handle", new Color(1f, 0.9f, 0.6f, 1f));
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(6f * scale, 0f);
            handle.raycastTarget = true;

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            // Kaydırıcı satırın içinde: Percent yazısını kardeşi olarak bulur (ShowPercent).
            sliderRect.SetParent(row, false);
            return slider;
        }

        /// <summary>
        /// Dil satırı (ayarlar penceresi): solda "Dil" yazısı, sağda seçili dilin adını gösteren küçük çerçeveli düğme
        /// (tıklayınca sıradaki dil). Düğmenin yazısını sahibi doldurur.
        /// </summary>
        public static Button LanguageRow(RectTransform window, Font font, float y, float scale, Sprite frame)
        {
            var fontSize = Mathf.RoundToInt(8f * scale);
            var row = HudFactory.Rect(window, "Language", new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(170f, 18f) * scale);
            var text = HudFactory.Label(row, "Label", font, fontSize, TextAnchor.MiddleLeft, new Color(0.9f, 0.88f, 0.84f));
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(70f, 10f) * scale);
            LocalizedText.Set(text, "settings.language");
            var button = FramedButton(row, "LanguageButton", string.Empty, font, fontSize, frame, null, scale,
                new Vector2(1f, 0.5f), Vector2.zero, new Vector2(96f, 18f) * scale, false);
            var label = button.GetComponentInChildren<Text>(true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.color = CampScreen.GoldText;
            return button;
        }

        /// <summary>
        /// Ayar satırı (dil satırı gibi): solda adı (tr.txt anahtarı), sağda değerini gösteren küçük çerçeveli düğme
        /// (tıklayınca değişir). Düğmenin yazısını sahibi doldurur.
        /// </summary>
        public static Button ButtonRow(RectTransform window, string name, string labelKey, Font font, float y, float scale,
            Sprite frame)
        {
            var fontSize = Mathf.RoundToInt(8f * scale);
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(170f, 18f) * scale);
            var text = HudFactory.Label(row, "Label", font, fontSize, TextAnchor.MiddleLeft, new Color(0.9f, 0.88f, 0.84f));
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(70f, 10f) * scale);
            LocalizedText.Set(text, labelKey);
            var button = FramedButton(row, name + "Button", string.Empty, font, fontSize, frame, null, scale,
                new Vector2(1f, 0.5f), Vector2.zero, new Vector2(96f, 18f) * scale, false);
            var label = button.GetComponentInChildren<Text>(true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.color = CampScreen.GoldText;
            return button;
        }

        /// <summary>VolumeSlider; adı tr.txt anahtarından (labelKey) ve dil değişince yenilenir.</summary>
        public static Slider LocalizedVolumeSlider(RectTransform window, string name, string labelKey, Font font, float y,
            float scale = 1f)
        {
            var slider = VolumeSlider(window, name, Core.Localization.Loc.Get(labelKey), font, y, scale);
            LocalizedText.Set(slider.transform.parent.Find("Label").GetComponent<Text>(), labelKey);
            return slider;
        }

        /// <summary>VolumeSlider satırının yüzde yazısını kaydırıcının değerine getirir.</summary>
        public static void ShowPercent(Slider slider)
        {
            var percent = slider.transform.parent.Find("Percent");
            if (percent != null && percent.TryGetComponent(out Text text))
                text.text = Core.Localization.Loc.PercentText(Mathf.Round(slider.value * 100f) / 100f);
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
