using System;
using ShardsOfTheRealm.Core.Analytics;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Veri paylaşımı onayı (SHA-128, KVKK / GDPR): telefonda ilk açılışta ana menünün üstünde, ayar penceresiyle aynı
    /// tombul tarz. Koyu levha, başlık levhası, kısa metin, altta mor "Reddet" ve altın "Kabul Et"; politika adresi varsa
    /// altın bağlantı. Cevap <see cref="Telemetry.Consented"/>'a yazılır, bir daha sorulmaz (Ayarlar'dan değişir).
    /// Kapatma düğmesi ve Geri yok: cevapsız geçilmez. Pencere 880 birimlik tasarımla kurulur, sonra ekran genişliğine ölçeklenir.
    /// </summary>
    public sealed class ConsentPrompt : MonoBehaviour
    {
        private const float ArtUnit = 4f;
        private const float WindowWidth = 880f;
        private const float Pad = 48f;
        private const float Top = 100f;
        private const float ButtonHeight = 88f;
        private const float ButtonGap = 24f;
        private const float LinkHeight = 52f;
        /// <summary>Pencerenin ekran genişliğindeki payı.</summary>
        private const float ScreenShare = 0.8f;
        private const int TitleSize = 38;
        private const int BodySize = 28;
        private const int ButtonSize = 30;

        private static ConsentPrompt open;

        public static bool IsOpen => open != null;

        /// <summary>Gerekiyorsa (telefon, henüz sorulmadı) pencereyi açar; açtıysa true. onDone cevaptan sonra çağrılır.</summary>
        public static bool ShowIfNeeded(RectTransform root, Font font, Action onDone)
        {
            if (!Telemetry.Collects || Telemetry.ConsentAsked || IsOpen)
                return false;
            Show(root, font, onDone);
            return true;
        }

        public static ConsentPrompt Show(RectTransform root, Font font, Action onDone)
        {
            var dim = HudFactory.Rect(root, "ConsentPrompt", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dim);
            dim.SetAsLastSibling();
            var prompt = dim.gameObject.AddComponent<ConsentPrompt>();
            prompt.Build(dim, font != null ? font : UiFactory.DefaultFont(), onDone);
            open = prompt;
            return prompt;
        }

        private void OnDestroy()
        {
            if (open == this)
                open = null;
        }

        private void Build(RectTransform dim, Font font, Action onDone)
        {
            HudFactory.Fill(dim, "Dim", new Color(0f, 0f, 0f, 0.7f)).raycastTarget = true;

            var width = WindowWidth - 2f * Pad;
            var body = Label(dim, "Body", font, BodySize, TextAnchor.UpperCenter, Color.white);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;
            LocalizedText.Set(body, "consent.body");
            body.rectTransform.sizeDelta = new Vector2(width, 0f);
            var bodyHeight = Mathf.Ceil(body.preferredHeight) + 8f;

            var hasLink = !string.IsNullOrEmpty(Telemetry.PrivacyPolicyUrl);
            var height = Top + bodyHeight + (hasLink ? LinkHeight + 12f : 0f) + Pad * 0.75f + ButtonHeight + Pad;
            var window = HudFactory.Rect(dim, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, height));
            // Menü tuvalinin genişliği ekran oranıyla değişir: pencere her telefonda ekranın ~%80'i.
            var fit = Mathf.Clamp(dim.rect.width * ScreenShare / WindowWidth, 0.5f, 1.1f);
            window.localScale = new Vector3(fit, fit, 1f);
            var plate = ChunkyArt.Plate(window, "Body", ArtUnit);
            UiFactory.Stretch(plate.rectTransform);
            plate.raycastTarget = true;

            var titlePlate = HudFactory.Rect(window, "TitlePlate", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            titlePlate.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Plate(titlePlate, "Body", ArtUnit);
            var title = Label(titlePlate, "Title", font, TitleSize, TextAnchor.MiddleCenter, Color.white, true);
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 4f);
            LocalizedText.Set(title, "consent.title");
            titlePlate.sizeDelta = new Vector2(Mathf.Max(280f, title.preferredWidth + 80f), TitleSize + 40f);

            body.rectTransform.SetParent(window, false);
            Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Top), new Vector2(width, bodyHeight));

            if (hasLink)
            {
                var link = HudFactory.Rect(window, "Policy", new Vector2(0.5f, 1f), new Vector2(0f, -Top - bodyHeight - 6f),
                    new Vector2(width, LinkHeight));
                link.pivot = new Vector2(0.5f, 1f);
                var hit = link.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                var linkText = Label(link, "Label", font, BodySize, TextAnchor.MiddleCenter, Color.white, true);
                UiFactory.Stretch(linkText.rectTransform);
                LocalizedText.Set(linkText, "consent.policy");
                var underline = HudFactory.Fill(link, "Underline", ChunkyArt.Gold.Body);
                Place(underline.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f),
                    new Vector2(linkText.preferredWidth, 3f));
                var linkButton = link.gameObject.AddComponent<Button>();
                linkButton.targetGraphic = hit;
                linkButton.onClick.AddListener(() => Application.OpenURL(Telemetry.PrivacyPolicyUrl));
            }

            var buttonWidth = (width - ButtonGap) * 0.5f;
            var buttonY = Pad + ButtonHeight * 0.5f;
            AnswerButton(window, font, "Decline", "consent.decline", ChunkyArt.Violet, Color.white,
                new Vector2(-(buttonWidth + ButtonGap) * 0.5f, buttonY), buttonWidth, false, onDone);
            AnswerButton(window, font, "Accept", "consent.accept", ChunkyArt.Gold, Color.white,
                new Vector2((buttonWidth + ButtonGap) * 0.5f, buttonY), buttonWidth, true, onDone);
        }

        private void AnswerButton(RectTransform window, Font font, string name, string key, ChunkyArt.Palette palette,
            Color color, Vector2 position, float buttonWidth, bool granted, Action onDone)
        {
            var button = ChunkyArt.MakeButton(window, name, new Vector2(0.5f, 0f), position,
                new Vector2(buttonWidth, ButtonHeight), palette, false, ArtUnit, out var face);
            var outline = palette.Key == ChunkyArt.Gold.Key ? ChunkyArt.GoldInk : (Color?)null;
            var text = HudFactory.Label(face, "Label", font, ButtonSize, TextAnchor.MiddleCenter, color);
            text.raycastTarget = false;
            ChunkyArt.StyleText(PixelTextEffect.Apply(text), ButtonSize, outline);
            UiFactory.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * ArtUnit);
            LocalizedText.Set(text, key);
            button.onClick.AddListener(() =>
            {
                Telemetry.Consented = granted;
                Destroy(gameObject);
                onDone?.Invoke();
            });
        }

        private static Text Label(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color,
            bool gold = false)
        {
            var text = HudFactory.Label(parent, name, font, size, anchor, color);
            text.raycastTarget = false;
            ChunkyArt.StyleText(gold ? PixelTextEffect.ApplyGold(text) : PixelTextEffect.Apply(text), size);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
