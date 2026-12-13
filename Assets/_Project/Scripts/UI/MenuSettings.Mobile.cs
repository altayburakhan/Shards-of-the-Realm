using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ana menü ayarlarının telefon düzeni (SHA-203): PC'nin küçük çark simgesi ve ahşap penceresi yerine oyun menüsünün
    /// telefon Ayarlar sayfasıyla aynı tarz. Sağ üstte yuvarlak mor tombul çark düğmesi; pencere tombul koyu levha,
    /// üstte başlık levhası, köşede X, iri kaydırıcılar (çukur oluk, altın dolgu, mor tutamaç) ve Dil düğmesi. Tuşlar
    /// satırı telefonda yok. Ölçüler 800 genişlikli menü tuvalinin biriminde (sanat pikseli MobileArtUnit).
    /// </summary>
    public partial class MenuSettings
    {
        private const float MobileArtUnit = 4f;
        private const float MobileGearButton = 92f;
        private const float MobileGearIcon = 62f;
        private const float MobileMargin = 22f;
        private const float MobileWindowWidth = 700f;
        private const float MobilePad = 40f;
        private const float MobileTop = 96f;
        private const float MobileRowHeight = 112f;
        private const float MobileLanguageHeight = 80f;
        private const float MobileBottom = 44f;
        private const float MobileClose = 84f;
        private const int MobileTitleSize = 40;
        private const int MobileLabelSize = 30;

        private void BuildMobile()
        {
            if (panel == null || panel.name == "MobilePanel")
                return;
            var root = (RectTransform)transform;
            // PC parçaları kalkar; yerine telefon parçaları kurulur.
            if (gearButton != null)
                Destroy(gearButton.gameObject);
            Destroy(panel);
            keysButton = null;

            gearButton = ChunkyArt.MakeButton(root, "Settings", Vector2.one,
                new Vector2(-MobileMargin - MobileGearButton * 0.5f, -MobileMargin - MobileGearButton * 0.5f),
                Vector2.one * MobileGearButton, ChunkyArt.Violet, true, MobileGearButton / ChunkyArt.RoundPixels, out var gearFace);
            var gear = HudFactory.Icon(gearFace, "Gear", gearSprite, Vector2.one * MobileGearIcon);
            gear.raycastTarget = false;
            gear.rectTransform.anchoredPosition = new Vector2(0f, MobileGearButton * 0.06f);

            var dim = HudFactory.Rect(root, "MobilePanel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dim);
            panel = dim.gameObject;
            HudFactory.Fill(dim, "Dim", new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true;

            var height = MobileTop + 4f * MobileRowHeight + 2f * MobileLanguageHeight + MobilePad + MobileBottom;
            var window = HudFactory.Rect(dim, "Window", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(MobileWindowWidth, height));
            var body = ChunkyArt.Plate(window, "Body", MobileArtUnit);
            UiFactory.Stretch(body.rectTransform);
            body.raycastTarget = true;

            var plate = HudFactory.Rect(window, "TitlePlate", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            plate.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Plate(plate, "Body", MobileArtUnit);
            var title = MobileLabel(plate, "Title", MobileTitleSize, TextAnchor.MiddleCenter, Color.white, true);
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 4f);
            LocalizedText.Set(title, "settings.title");
            plate.sizeDelta = new Vector2(Mathf.Max(260f, title.preferredWidth + 96f), MobileTitleSize + 40f);

            var close = ChunkyArt.MakeButton(window, UiSfx.BackButtonName, Vector2.one, new Vector2(-MobileClose * 0.35f, -MobileClose * 0.35f),
                Vector2.one * MobileClose, ChunkyArt.Violet, true, MobileClose / ChunkyArt.RoundPixels, out var closeFace);
            var cross = HudFactory.Icon(closeFace, "Cross", ChunkyArt.CrossGlyph,
                ChunkyArt.CrossPixels * (MobileClose / ChunkyArt.RoundPixels) * 0.62f);
            cross.raycastTarget = false;
            cross.rectTransform.anchoredPosition = new Vector2(0f, MobileClose * 0.06f);
            var hit = HudFactory.Fill(close.transform, "Hit", Color.clear);
            hit.raycastTarget = true;
            UiFactory.Stretch(hit.rectTransform);
            hit.rectTransform.offsetMin = -Vector2.one * 20f;
            hit.rectTransform.offsetMax = Vector2.one * 20f;
            hit.transform.SetAsFirstSibling();
            backButton = close;

            var width = MobileWindowWidth - 2f * MobilePad;
            masterSlider = MobileSlider(window, "Master", "settings.master", -MobileTop, width);
            musicSlider = MobileSlider(window, "Music", "settings.music", -MobileTop - MobileRowHeight, width);
            effectsSlider = MobileSlider(window, "Effects", "settings.effects", -MobileTop - 2f * MobileRowHeight, width);
            enemiesSlider = MobileSlider(window, "Enemies", "settings.enemies", -MobileTop - 3f * MobileRowHeight, width);

            // Dil: solda adı, sağda dili sırayla değiştiren mor düğme (dilin adı üstünde).
            var languageTop = -MobileTop - 4f * MobileRowHeight - MobilePad * 0.5f;
            var row = HudFactory.Rect(window, "Language", new Vector2(0.5f, 1f), new Vector2(0f, languageTop),
                new Vector2(width, MobileLanguageHeight));
            row.pivot = new Vector2(0.5f, 1f);
            var label = MobileLabel(row, "Label", MobileLabelSize, TextAnchor.MiddleLeft, Color.white);
            LocalizedText.Set(label, "settings.language");
            Place(label.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(width * 0.45f, MobileLanguageHeight));
            var buttonWidth = width * 0.5f;
            languageButton = ChunkyArt.MakeButton(row, "LanguageButton", new Vector2(1f, 0.5f),
                new Vector2(-buttonWidth * 0.5f, 0f), new Vector2(buttonWidth, MobileLanguageHeight), ChunkyArt.Violet, false,
                MobileArtUnit, out var languageFace);
            var languageLabel = MobileLabel(languageFace, "Label", MobileLabelSize, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(languageLabel.rectTransform);
            languageLabel.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);

            // Veri paylaşımı (SHA-128): onay penceresindeki cevabı değiştirir; düğme Açık / Kapalı gösterir.
            analyticsButton = MobileToggleRow(window, "Analytics", "settings.analytics",
                languageTop - MobileLanguageHeight - MobilePad * 0.5f, width);
        }

        private Button MobileToggleRow(RectTransform window, string name, string labelKey, float top, float width)
        {
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, top),
                new Vector2(width, MobileLanguageHeight));
            row.pivot = new Vector2(0.5f, 1f);
            var label = MobileLabel(row, "Label", MobileLabelSize, TextAnchor.MiddleLeft, Color.white);
            LocalizedText.Set(label, labelKey);
            Place(label.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(width * 0.45f, MobileLanguageHeight));
            var buttonWidth = width * 0.5f;
            var button = ChunkyArt.MakeButton(row, name + "Button", new Vector2(1f, 0.5f),
                new Vector2(-buttonWidth * 0.5f, 0f), new Vector2(buttonWidth, MobileLanguageHeight), ChunkyArt.Violet, false,
                MobileArtUnit, out var face);
            var text = MobileLabel(face, "Label", MobileLabelSize, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);
            return button;
        }

        private void ShowAnalytics()
        {
            if (analyticsButton != null)
                analyticsButton.GetComponentInChildren<Text>(true).text =
                    Loc.Get(Core.Analytics.Telemetry.Consented ? "settings.on" : "settings.off");
        }

        private void ToggleAnalytics()
        {
            Core.Analytics.Telemetry.Consented = !Core.Analytics.Telemetry.Consented;
            ShowAnalytics();
        }

        private Text MobileLabel(Transform parent, string name, int size, TextAnchor anchor, Color color, bool gold = false)
        {
            var text = HudFactory.Label(parent, name, font, size, anchor, color);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            ChunkyArt.StyleText(gold ? PixelTextEffect.ApplyGold(text) : PixelTextEffect.Apply(text), size);
            return text;
        }

        /// <summary>
        /// Ayar satırı (oyun menüsünün telefon Ayarlar sayfasındakiyle aynı): solda adı, sağda yüzdesi ("Percent":
        /// MenuWidgets.ShowPercent bulur), altında iri kaydırıcı.
        /// </summary>
        private Slider MobileSlider(RectTransform window, string name, string labelKey, float top, float width)
        {
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(width, MobileRowHeight));
            row.pivot = new Vector2(0.5f, 1f);
            var label = MobileLabel(row, "Label", MobileLabelSize, TextAnchor.MiddleLeft, Color.white);
            LocalizedText.Set(label, labelKey);
            Place(label.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(width * 0.7f, 44f));
            var percent = MobileLabel(row, "Percent", MobileLabelSize, TextAnchor.MiddleRight, TitleColor);
            Place(percent.rectTransform, new Vector2(1f, 1f), Vector2.zero, new Vector2(width * 0.3f, 44f));

            var bar = HudFactory.Rect(row, "Slider", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(width, 52f));
            bar.pivot = new Vector2(0.5f, 0f);
            var track = ChunkyArt.Field(bar, "Track", MobileArtUnit);
            UiFactory.Stretch(track.rectTransform);
            track.raycastTarget = true;
            var fillArea = HudFactory.Rect(bar, "FillArea", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(fillArea);
            fillArea.offsetMin = new Vector2(10f, 10f);
            fillArea.offsetMax = new Vector2(-10f, -10f);
            var fill = HudFactory.Sliced(fillArea, "Fill", ChunkyArt.Pill(ChunkyArt.Gold), false, 2f);
            fill.raycastTarget = false;
            var handleArea = HudFactory.Rect(bar, "HandleArea", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(handleArea);
            handleArea.offsetMin = new Vector2(30f, 0f);
            handleArea.offsetMax = new Vector2(-30f, 0f);
            var handle = HudFactory.Icon(handleArea, "Handle", ChunkyArt.Round(ChunkyArt.Violet), new Vector2(76f, 24f));
            handle.preserveAspect = true;
            handle.raycastTarget = true;

            var slider = bar.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
