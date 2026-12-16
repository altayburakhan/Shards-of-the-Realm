using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Parşömen birleştirme ekranının telefon (dik) düzeni (SHA-203): aynı ahşap çerçeveli parşömen, ama boylu boyunca ve
    /// yukarıdan aşağı: başlık tahtası, envanter kartları (4 sütun, adları altında), dokunulan parşömenin açıklaması,
    /// seçilen 3 yuva, etkiler; altta alt alta tombul düğmeler (Birleştir ve Devam altın, Parşömensiz Devam mor). Yazılar iri;
    /// talimat cümlesi yok. Dokunmatikte üstüne gelme olmadığından karta dokununca açıklaması da yazar.
    /// Ölçüler dik HUD tuvalinin (400 genişlik) biriminde.
    /// </summary>
    public partial class ScrollCombineScreen
    {
        private const string PortraitPanelName = "PortraitPanel";
        private const float PortraitWindowWidth = 384f;
        private const float PortraitMaxHeight = 820f;
        /// <summary>Dik HUD tuvalinin genişliği (PortraitCanvases: yükseklik ekran oranından).</summary>
        private const float PortraitCanvasWidth = 400f;
        private const float PortraitScreenMargin = 30f;
        private const float PortraitArtUnit = 2f;
        private const int PortraitInk = 12;
        private const int PortraitMinInk = 10;
        private const int PortraitTitle = 18;
        private const int PortraitHeading = 14;
        private const int PortraitCardName = 10;
        private const int PortraitColumns = 4;
        private const float PortraitCard = 60f;
        private const float PortraitIcon = 50f;
        private const float PortraitGap = 14f;
        private const float PortraitNameSpace = 24f;
        private const float PortraitSlot = 62f;
        private const float PortraitTextWidth = 292f;
        private const float PortraitDescription = 84f;
        private const float PortraitPlank = 22f;
        private const float PortraitButtonHeight = 48f;
        private const float PortraitSkipHeight = 42f;
        private const float PortraitButtonWidth = 296f;
        private const float PortraitButtonGap = 8f;
        private const int PortraitButtonText = 14;

        /// <summary>Telefon düzeni mi (Awake'te belirlenir).</summary>
        private bool portrait;
        private float portraitPreviewHeight;
        private ScrollRect previewScroll;

        /// <summary>Etkiler değişince kutu başa döner.</summary>
        private void ResetPreviewScroll()
        {
            if (previewScroll != null)
                previewScroll.verticalNormalizedPosition = 1f;
        }

        private int InkSize => portrait ? PortraitInk : FontSize;
        private int MinInkSize => portrait ? PortraitMinInk : MinFontSize;
        private float PreviewBox => portrait ? portraitPreviewHeight : PreviewHeight;
        private float DescriptionBox => portrait ? PortraitDescription : DescriptionHeight;

        private void BuildPortrait()
        {
            panel = new GameObject(PortraitPanelName, typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            UiFactory.Stretch((RectTransform)panel.transform);
            HudFactory.Fill(panel.transform, "Dim", Dim).raycastTarget = true;

            // Ekran oranına göre boy: dik tuvalin yüksekliği genişliğinden (400) ekran oranıyla çıkar.
            var canvasHeight = Screen.width > 0 ? PortraitCanvasWidth * Screen.height / Screen.width : 800f;
            var size = new Vector2(PortraitWindowWidth, Mathf.Min(PortraitMaxHeight, canvasHeight - 2f * PortraitScreenMargin));
            var window = HudFactory.Rect(panel.transform, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, size);
            window.gameObject.AddComponent<PortraitLayoutIgnore>();
            if (windowSprite != null)
                HudFactory.SetSliced(HudFactory.Fill(window, "Frame", Color.white), windowSprite);
            else
                HudFactory.Frame(window);
            var top = size.y * 0.5f;

            var title = HudFactory.Label(window, "Title", UiFonts.Title, PortraitTitle, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            Place(title.rectTransform, new Vector2(0f, top - PortraitPlank), new Vector2(size.x, 30f));
            LocalizedText.Set(title, "scrolls.title");

            // Envanter: 4 sütunlu kartlar, adları altında.
            var y = top - 58f;
            HeadingLabel(window, "InventoryLabel", "scrolls.inventory", y);
            y -= 14f + PortraitCard * 0.5f;
            var count = types.Count;
            cardButtons = new Button[count];
            cardIcons = new Image[count];
            cardCounts = new Text[count];
            cardNames = new Text[count];
            cardGroups = new CanvasGroup[count];
            var rows = Mathf.Max(1, (count + PortraitColumns - 1) / PortraitColumns);
            for (var i = 0; i < count; i++)
            {
                var column = i % PortraitColumns;
                var row = i / PortraitColumns;
                // Son satır eksikse ortalanır.
                var inRow = Mathf.Min(PortraitColumns, count - row * PortraitColumns);
                var center = new Vector2((column - (inRow - 1) * 0.5f) * (PortraitCard + PortraitGap),
                    y - row * (PortraitCard + PortraitNameSpace));
                var scroll = types[i];
                var card = CreateSlot(window, "Card_" + (scroll != null ? scroll.id : i.ToString()), center, PortraitCard);
                cardButtons[i] = card;
                cardGroups[i] = card.gameObject.AddComponent<CanvasGroup>();
                card.gameObject.AddComponent<HoverRelay>();
                cardIcons[i] = HudFactory.Icon(card.transform, "Icon", scroll != null ? scroll.icon : null, Vector2.one * PortraitIcon);
                cardIcons[i].enabled = cardIcons[i].sprite != null;
                cardCounts[i] = HudFactory.Label(card.transform, "Count", font, PortraitCardName, TextAnchor.LowerRight, Color.white);
                PixelTextEffect.Apply(cardCounts[i]);
                Place(cardCounts[i].rectTransform, new Vector2(-4f, 3f), Vector2.one * PortraitCard);
                cardNames[i] = Ink(window, "Name" + i, ShortName(scroll), InkColor, TextAnchor.MiddleCenter,
                    center + new Vector2(0f, -PortraitCard * 0.5f - 10f), new Vector2(PortraitCard + PortraitGap, 14f));
                cardNames[i].fontSize = PortraitCardName;
            }
            y -= (rows - 1) * (PortraitCard + PortraitNameSpace) + PortraitCard * 0.5f + PortraitNameSpace;

            // Dokunulan parşömenin açıklaması (ya da seçimdeki sinerjiler).
            descriptionText = Ink(window, "Description", HintHover, InkColor, TextAnchor.UpperLeft,
                new Vector2(0f, y - PortraitDescription * 0.5f), new Vector2(PortraitTextWidth, PortraitDescription));
            descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descriptionText.fontSize = PortraitInk;
            descriptionText.lineSpacing = LineSpacings[0];
            y -= PortraitDescription + 6f;
            var divider = HudFactory.Rect(window, "Divider", new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(PortraitTextWidth, 1f));
            HudFactory.Fill(divider, "Line", WithAlpha(InkColor, 0.25f));

            // Seçilenler: üç yuva.
            y -= 14f;
            HeadingLabel(window, "SlotsLabel", "scrolls.selected", y);
            y -= 14f + PortraitSlot * 0.5f;
            slotButtons = new Button[ScrollInventory.MaxCombine];
            slotIcons = new Image[slotButtons.Length];
            slotPlus = new Text[slotButtons.Length];
            for (var i = 0; i < slotButtons.Length; i++)
            {
                var center = new Vector2((i - (slotButtons.Length - 1) * 0.5f) * (PortraitSlot + 12f), y);
                slotButtons[i] = CreateSlot(window, "Slot" + i, center, PortraitSlot);
                slotIcons[i] = HudFactory.Icon(slotButtons[i].transform, "Icon", null, Vector2.one * (PortraitSlot - 12f));
                slotIcons[i].enabled = false;
                slotPlus[i] = HudFactory.Label(slotButtons[i].transform, "Plus", font, 24, TextAnchor.MiddleCenter,
                    WithAlpha(Gold, 0.35f));
                Place(slotPlus[i].rectTransform, Vector2.zero, Vector2.one * PortraitSlot);
                slotPlus[i].text = "+";
            }
            y -= PortraitSlot * 0.5f + 16f;

            // Etkiler: başlığın altından düğmelere kadar.
            HeadingLabel(window, "EffectsLabel", "scrolls.effects", y);
            y -= 12f;
            // Düğmeler alt alta, tam genişlik: üstte Birleştir (altın), altta Parşömensiz (mor).
            var skipY = -top + PortraitPlank + 12f + PortraitSkipHeight * 0.5f;
            var combineY = skipY + PortraitSkipHeight * 0.5f + PortraitButtonGap + PortraitButtonHeight * 0.5f;
            portraitPreviewHeight = Mathf.Max(48f, y - (combineY + PortraitButtonHeight * 0.5f + 8f));
            // Kaydırılır kutu: yazı önce küçülür (Fit), yine sığmazsa parmakla kaydırılır.
            var viewport = HudFactory.Rect(window, "PreviewView", new Vector2(0.5f, 0.5f),
                new Vector2(0f, y - portraitPreviewHeight * 0.5f), new Vector2(PortraitTextWidth, portraitPreviewHeight));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            previewText = Ink(viewport, "Preview", string.Empty, InkColor, TextAnchor.UpperLeft, Vector2.zero,
                new Vector2(PortraitTextWidth, portraitPreviewHeight));
            var content = previewText.rectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            previewText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            previewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            previewText.fontSize = PortraitInk;
            previewText.lineSpacing = LineSpacings[0];
            previewScroll = viewport.gameObject.AddComponent<ScrollRect>();
            previewScroll.content = content;
            previewScroll.viewport = viewport;
            previewScroll.horizontal = false;
            previewScroll.vertical = true;
            previewScroll.movementType = ScrollRect.MovementType.Clamped;
            previewScroll.scrollSensitivity = 20f;

            combineButton = PortraitButton(window, "Combine", "scrolls.combine", new Vector2(0f, combineY),
                PortraitButtonHeight, ChunkyArt.Gold);
            skipButton = PortraitButton(window, "Skip", "scrolls.skip", new Vector2(0f, skipY), PortraitSkipHeight, ChunkyArt.Violet);
        }

        private void HeadingLabel(RectTransform window, string name, string key, float y) =>
            InkKey(window, name, key, Heading, TextAnchor.MiddleCenter, new Vector2(0f, y), new Vector2(PortraitTextWidth, 16f))
                .fontSize = PortraitHeading;

        private Button PortraitButton(RectTransform window, string name, string key, Vector2 center, float height,
            ChunkyArt.Palette palette)
        {
            var button = ChunkyArt.MakeButton(window, name, new Vector2(0.5f, 0.5f), center,
                new Vector2(PortraitButtonWidth, height), palette, false, PortraitArtUnit, out var face);
            var label = HudFactory.Label(face, "Label", font, PortraitButtonText, TextAnchor.MiddleCenter, Color.white);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * PortraitArtUnit);
            ChunkyArt.StyleText(PixelTextEffect.Apply(label), PortraitButtonText,
                palette.Key == ChunkyArt.Gold.Key ? ChunkyArt.GoldInk : (Color?)null);
            LocalizedText.Set(label, key);
            return button;
        }

        /// <summary>Birleştir düğmesi seçim yetmezken soluk (yüzü ve yazısı).</summary>
        private void MobileCombineState(bool ready)
        {
            var group = combineButton.GetComponent<CanvasGroup>();
            if (group == null)
                group = combineButton.gameObject.AddComponent<CanvasGroup>();
            group.alpha = ready ? 1f : 0.45f;
        }
    }
}
