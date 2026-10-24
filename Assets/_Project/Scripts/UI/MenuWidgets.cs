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
    }
}
