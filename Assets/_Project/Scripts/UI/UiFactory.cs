using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Koddan kurulan ekranlar (parşömen birleştirme, yükseltme seçimi) için ortak parçalar.
    /// Hepsi LayoutElement taşır; yükseklikler 360 piksellik referans ekrana göre verilir.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color ButtonColor = new Color(0.35f, 0.28f, 0.2f, 1f);

        public static Font DefaultFont() => UiFonts.Body;

        public static Text CreateText(Transform parent, string name, string content, Font font, int size, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = content;
            text.raycastTarget = false;
            // Sığmasa bile yazı kaybolmasın (Unity sığmayan satırı hiç çizmez).
            text.verticalOverflow = VerticalWrapMode.Overflow;
            PixelTextEffect.Apply(text);
            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.preferredWidth = width;
            return text;
        }

        public static RectTransform CreateRow(Transform parent, string name, float width, float height, float spacing = 10f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var row = go.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = spacing;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.preferredWidth = width;
            return (RectTransform)go.transform;
        }

        public static Button CreateButton(Transform parent, string name, Font font, int fontSize, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;
            var element = go.GetComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(go.transform, false);
            var rect = (RectTransform)label.transform;
            Stretch(rect);
            rect.offsetMin = new Vector2(6f, 4f);
            rect.offsetMax = new Vector2(-6f, -4f);
            var text = label.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            PixelTextEffect.Apply(text);

            return go.GetComponent<Button>();
        }

        /// <summary>Ekranı kaplayan, karartılmış, dikey dizilimli panel.</summary>
        public static GameObject CreatePanel(Transform parent, Color background, float spacing, RectOffset padding)
        {
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(parent, false);
            Stretch((RectTransform)panel.transform);
            panel.GetComponent<Image>().color = background;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return panel;
        }

        /// <summary>Panelin içeriğinin istediği toplam yükseklik (dolgu ve boşluklar dahil).</summary>
        public static float PreferredHeight(GameObject panel)
        {
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            var total = (float)layout.padding.vertical;
            var children = 0;
            foreach (Transform child in panel.transform)
            {
                total += child.GetComponent<LayoutElement>().preferredHeight;
                children++;
            }
            return total + layout.spacing * Mathf.Max(0, children - 1);
        }

        public static void SetLabel(Button button, string label) =>
            button.GetComponentInChildren<Text>(true).text = label;

        /// <summary>Tam ekran siyah kararma katmanı (başta görünmez, tıklamaları engellemez).</summary>
        public static CanvasGroup CreateFadeOverlay(Transform parent)
        {
            var go = new GameObject("Fade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            go.GetComponent<Image>().color = Color.black;
            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            return group;
        }

        /// <summary>
        /// CanvasGroup saydamlığını from'dan to'ya götürür. Oyun duraklatılmışken de çalışsın diye ölçeksiz zaman kullanır.
        /// Sürerken tıklamaları engeller.
        /// </summary>
        public static System.Collections.IEnumerator Fade(CanvasGroup group, float from, float to, float seconds)
        {
            group.blocksRaycasts = true;
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
            group.blocksRaycasts = to > 0f;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Tek satırlık yazı kutusunun genişliğine sığmazsa puntosu minSize'a dek küçülür (SHA-119: Pixelify Sans aynı
        /// puntoda eski fonttan geniş; dil değişince de kendiliğinden uyar). Kutunun boyu tek satırlık olmalı, yoksa
        /// küçülmek yerine alt satıra geçer.
        /// </summary>
        public static void ShrinkToFit(Text text, int minSize)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = Mathf.Min(minSize, text.fontSize);
            text.resizeTextForBestFit = true;
        }
    }
}
