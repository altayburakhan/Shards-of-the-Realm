using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda run sonu penceresi (SHA-258): dik ekrana göre dar ve uzun, duraklatma penceresiyle aynı tombul levha.
    /// Üstte başlık levhası (Öldün / Zafer!), büyük bölüm yazısı, üç yuvada iri değerler (düşman, yükseltme, süre), ölüm
    /// sebebi, yükseltme simgeleri (sığmazsa alt satıra), altın dökümü, kasaya geçen ve en altta iri düğmeler: Tekrar Oyna
    /// (altın, tam genişlik), altında Kamp ve Ana Menü. Seed telefonda gösterilmez.
    /// </summary>
    public partial class RunEndScreen
    {
        private const float MobileArtUnit = 2f;
        private const float MobileWidth = 360f;
        private const float MobilePad = 22f;
        private const float MobileInner = MobileWidth - MobilePad * 2f;
        private const int MobileTitleSize = 16;
        private const int MobileProgressSize = 20;
        private const int MobileStatValueSize = 14;
        private const int MobileStatLabelSize = 9;
        private const int MobileTextSize = 10;
        private const int MobileButtonText = 13;
        private const float MobileBuildIcon = 20f;
        private const float MobileBuildHeight = 46f;
        private const float MobileRowStep = 18f;
        private const float MobileRowIcon = 16f;

        private bool mobileLayout;

        private void BuildMobileWindow()
        {
            mobileLayout = true;
            var root = (RectTransform)transform;
            var dimRect = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dimRect);
            panel = dimRect.gameObject;
            var dim = HudFactory.Fill(dimRect, "Dim", new Color(0f, 0f, 0f, 0.85f));
            dim.raycastTarget = true;

            var rowCount = GoldBreakdown.Rows.Length + 1;
            var y = 40f;
            var progressY = y; y += 26f;
            var statsY = y; y += 46f;
            var causeY = y; y += 18f;
            var buildY = y; y += MobileBuildHeight;
            var rowsY = y; y += rowCount * MobileRowStep;
            var lineY = y + 2f; y += 10f;
            var totalY = y; y += 22f;
            var bankY = y; y += 22f;
            var restartY = y; y += 52f;
            var lowerY = y; y += 42f + MobilePad;
            var height = y;

            var window = HudFactory.Rect(dimRect, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MobileWidth, height));
            var body = ChunkyArt.Plate(window, "Body", MobileArtUnit);
            UiFactory.Stretch(body.rectTransform);
            body.raycastTarget = true;

            // Başlık levhası pencerenin üst kenarına oturur.
            var plate = HudFactory.Rect(window, "TitlePlate", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(170f, MobileTitleSize + 22f));
            plate.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Plate(plate, "Body", MobileArtUnit);
            title = HudFactory.Label(plate, "Title", font, MobileTitleSize, TextAnchor.MiddleCenter, Color.white);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.raycastTarget = false;
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 2f);
            ChunkyArt.StyleText(PixelTextEffect.Apply(title), MobileTitleSize);
            title.text = RunSummary.DefeatTitle;

            progress = MobileLabel(window, "Progress", MobileProgressSize, TextAnchor.MiddleCenter, CampScreen.GoldText,
                progressY, MobileInner, 30f);

            // Üç yuva: üstte iri değer, altında soluk ad.
            var statWidth = (MobileInner - 12f) / 3f;
            killsValue = MobileStat(window, "Kills", "runend.stat.kills", -(statWidth + 6f), statsY, statWidth);
            upgradesValue = MobileStat(window, "Upgrades", "runend.stat.upgrades", 0f, statsY, statWidth);
            timeValue = MobileStat(window, "Time", "runend.stat.time", statWidth + 6f, statsY, statWidth);

            causeLabel = MobileLabel(window, "Cause", MobileTextSize, TextAnchor.MiddleCenter, Color.white, causeY, MobileInner, 20f);
            causeLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            buildRow = HudFactory.Rect(window, "Build", new Vector2(0.5f, 1f), new Vector2(0f, -buildY),
                new Vector2(MobileInner, MobileBuildHeight));

            // Seed telefonda yok (hata tekrarı için PC'de); alan boş kalsın diye görünmez yazı.
            seedLabel = HudFactory.Label(dimRect, "Seed", font, 8, TextAnchor.LowerLeft, Color.clear);
            seedLabel.gameObject.SetActive(false);

            rowObjects = new GameObject[rowCount];
            rowValues = new Text[rowCount];
            for (var i = 0; i < rowCount; i++)
            {
                var lost = i == GoldBreakdown.Rows.Length;
                var label = lost ? Loc.Key("runend.row.lost") : GoldBreakdown.Rows[i].label;
                var icon = lost ? lostIcon : i < sourceIcons.Length ? sourceIcons[i] : null;
                var color = lost ? new Color(1f, 0.42f, 0.36f) : CampScreen.GoldText;
                rowObjects[i] = MobileRow(window, "Row" + i, rowsY + i * MobileRowStep, icon, MobileRowIcon, label, MobileTextSize,
                    color, out rowValues[i]);
            }

            var line = HudFactory.Fill(window, "Line", new Color(0.85f, 0.65f, 0.3f, 0.7f));
            Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -lineY), new Vector2(MobileInner, 2f));

            totalRow = MobileRow(window, "Total", totalY, totalIcon, 20f, Loc.Key("runend.row.total"), 12, CampScreen.GoldText,
                out totalValue);
            totalValue.fontSize = 15;
            ChunkyArt.StyleText(PixelTextEffect.Apply(totalValue), 15);
            bankValue = MobileLabel(totalRow.transform as RectTransform, "Bank", MobileTextSize, TextAnchor.MiddleRight,
                new Color(0.85f, 0.82f, 0.9f), 0f, 200f, 16f);
            Place(bankValue.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, -(bankY - totalY)), new Vector2(200f, 16f));

            restartButton = MobileButton(window, "Restart", "runend.restart", true, restartY, MobileInner, 44f, 0f);
            var half = (MobileInner - 10f) / 2f;
            campButton = MobileButton(window, "Camp", "menu.camp", false, lowerY, half, 40f, -(half + 10f) / 2f);
            menuButton = MobileButton(window, "Menu", "runend.main_menu", false, lowerY, half, 40f, (half + 10f) / 2f);
        }

        private Text MobileLabel(RectTransform parent, string name, int size, TextAnchor anchor, Color color, float top,
            float width, float height)
        {
            var text = HudFactory.Label(parent, name, font, size, anchor, color);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            ChunkyArt.StyleText(PixelTextEffect.Apply(text), size);
            Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(width, height));
            return text;
        }

        private Text MobileStat(RectTransform window, string name, string labelKey, float x, float top, float width)
        {
            var box = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(x, -top), new Vector2(width, 40f));
            UiFactory.Stretch(ChunkyArt.Field(box, "Field", MobileArtUnit).rectTransform);
            var value = HudFactory.Label(box, "Value", font, MobileStatValueSize, TextAnchor.MiddleCenter, Color.white);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            ChunkyArt.StyleText(PixelTextEffect.Apply(value), MobileStatValueSize);
            Place(value.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(width, 18f));
            var label = HudFactory.Label(box, "Label", font, MobileStatLabelSize, TextAnchor.MiddleCenter, new Color(0.75f, 0.7f, 0.66f));
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            LocalizedText.Set(label, labelKey);
            Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(width, 11f));
            return value;
        }

        private GameObject MobileRow(RectTransform window, string name, float top, Sprite icon, float iconSize, string labelKey,
            int size, Color valueColor, out Text value)
        {
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, -top),
                new Vector2(MobileInner, MobileRowStep));
            if (icon != null)
            {
                var image = HudFactory.Icon(row, "Icon", icon, Vector2.one * iconSize);
                Place(image.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, Vector2.one * iconSize);
            }
            var text = HudFactory.Label(row, "Label", font, size, TextAnchor.MiddleLeft, new Color(0.9f, 0.88f, 0.84f));
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            LocalizedText.Set(text, labelKey);
            Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(iconSize + 8f, 0f), new Vector2(200f, MobileRowStep));
            value = HudFactory.Label(row, "Value", font, size + 1, TextAnchor.MiddleRight, valueColor);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            ChunkyArt.StyleText(PixelTextEffect.Apply(value), size + 1);
            Place(value.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(120f, MobileRowStep));
            return row.gameObject;
        }

        private Button MobileButton(RectTransform window, string name, string key, bool gold, float top, float width, float height, float x)
        {
            var button = ChunkyArt.MakeButton(window, name, new Vector2(0.5f, 1f), new Vector2(x, -top - height / 2f),
                new Vector2(width, height), gold ? ChunkyArt.Gold : ChunkyArt.Violet, false, MobileArtUnit, out var face);
            var label = HudFactory.Label(face, "Label", font, MobileButtonText, TextAnchor.MiddleCenter, Color.white);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);
            ChunkyArt.StyleText(PixelTextEffect.Apply(label), MobileButtonText, gold ? ChunkyArt.GoldInk : (Color?)null);
            LocalizedText.Set(label, key);
            return button;
        }
    }
}
