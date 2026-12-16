using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonun envanter sayfası (SHA-195). Üstte kahraman paneli: ortada siluet, iki yanda üçer iri ekipman yuvası
    /// (solda kask, zırh, eldiven; sağda silah, kalkan / odak, ayakkabı), siluetin ayağında takı üçlüsü, altta can / hasar /
    /// kritik çipleri. Altta çanta: Çanta / Malzemeler / Parşömenler hap sekmeleri ve kaydırmasız kutu ızgarası. Yer
    /// yetmezse panel ve çanta birlikte küçülür; artarsa panel ortalanır.
    /// </summary>
    public partial class GameMenu
    {
        private static readonly DollSlot[] LeftColumn = { DollSlot.Head, DollSlot.Armor, DollSlot.Gloves };
        private static readonly DollSlot[] RightColumn = { DollSlot.Weapon, DollSlot.Shield, DollSlot.Boots };
        private static readonly DollSlot[] AccessoryRow = { DollSlot.RingLeft, DollSlot.Necklace, DollSlot.RingRight };
        private static readonly Color ChunkyEmptyRim = new Color(0.3f, 0.22f, 0.45f, 1f);
        private static readonly Color HeroGlow = new Color(0.55f, 0.38f, 1f, 0.22f);
        private static readonly Color HeroSilhouette = new Color(0.62f, 0.5f, 1f, 0.6f);
        private static readonly Color HeartTint = new Color(1f, 0.36f, 0.4f);
        private static readonly Color SwordTint = new Color(0.86f, 0.86f, 0.96f);
        private static readonly Color CritTint = new Color(1f, 0.82f, 0.36f);
        /// <summary>Tombul kutuda tier renginin zemindeki saydamlığı (soluk değil, okunur).</summary>
        private const float ChunkyRarityAlpha = 0.34f;
        private const int BagPageBag = 0;
        private const int BagPageMaterials = 1;
        private const int BagPageScrolls = 2;

        private RectTransform mobileHero;
        private RectTransform mobileBag;
        private float mobileBagHeight;
        private int mobileBagPage;
        private GameObject mobileScrollsView;
        private readonly List<Button> mobileBagTabs = new List<Button>();

        private static float MobileContentWidth => MobileWidth - 2f * ML.sideMargin;

        /// <summary>Çanta kutusunun boyu: sıradaki kutular içerik genişliğine yayılır.</summary>
        private static float MobileCellSize =>
            Mathf.Floor((MobileContentWidth - (ML.bagColumns - 1) * ML.cellGap) / ML.bagColumns);

        private void BuildMobileInventory(RectTransform page)
        {
            var layout = ML;
            var width = MobileContentWidth;
            mobileHero = HudFactory.Rect(page, "Hero", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width, layout.heroHeight));
            mobileHero.pivot = new Vector2(0.5f, 1f);
            BuildMobileHero(mobileHero, layout);

            var cell = MobileCellSize;
            var rows = Mathf.Min(EquipmentBag.VisibleRows, (EquipmentBag.Size + layout.bagColumns - 1) / layout.bagColumns);
            var gridTop = layout.bagTabHeight + 16f;
            mobileBagHeight = gridTop + rows * (cell + layout.cellGap) - layout.cellGap + 8f + EquipBestGap + EquipBestHeight;
            mobileBag = HudFactory.Rect(page, "Bag", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(width, mobileBagHeight));
            mobileBag.pivot = new Vector2(0.5f, 0f);
            BuildMobileBag(mobileBag, layout, width, cell, gridTop);
            FitMobileInventory();
        }

        private void BuildMobileHero(RectTransform hero, InventoryLayout layout)
        {
            var width = hero.sizeDelta.x;
            ChunkyArt.Plate(hero, "Body", MobileArtUnit).rectTransform.SetAsFirstSibling();
            UiFactory.Stretch((RectTransform)hero.Find("Body"));
            var glow = HudFactory.Icon(hero, "Glow", MainMenuScreen.SoftGlow, new Vector2(width * 0.75f, layout.heroHeight * 0.8f));
            glow.preserveAspect = false;
            glow.raycastTarget = false;
            glow.color = HeroGlow;
            glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            glow.rectTransform.anchoredPosition = new Vector2(0f, -layout.heroHeight * 0.4f);

            var figureSize = new Vector2(96f, 128f) * layout.silhouettePixel;
            var figure = HudFactory.Icon(hero, "Silhouette", silhouette, figureSize);
            figure.enabled = silhouette != null;
            figure.color = HeroSilhouette;
            figure.raycastTarget = false;
            Place(figure.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -28f), figureSize);

            var size = layout.slotSize;
            var columnX = width * 0.5f - 28f - size * 0.5f;
            for (var row = 0; row < 3; row++)
            {
                var y = -36f - size * 0.5f - row * (size + layout.slotGap);
                MobileDollSlot(hero, LeftColumn[row], new Vector2(-columnX, y), size);
                MobileDollSlot(hero, RightColumn[row], new Vector2(columnX, y), size);
            }
            // Takılar siluetin ayağında, son yuva sırasının hizasında.
            var accessoryY = -36f - size * 0.5f - 2f * (size + layout.slotGap);
            var spacing = layout.accessorySize + 18f;
            for (var i = 0; i < AccessoryRow.Length; i++)
                MobileDollSlot(hero, AccessoryRow[i], new Vector2((i - 1) * spacing, accessoryY + size * 0.5f - layout.accessorySize * 0.5f),
                    layout.accessorySize);

            // Can / hasar / kritik: simgeli çipler, en altta yan yana.
            var glyphs = new[] { ChunkyArt.HeartGlyph, ChunkyArt.SwordGlyph, ChunkyArt.CritGlyph };
            var tints = new[] { HeartTint, SwordTint, CritTint };
            var chipGap = 14f;
            var chipWidth = (width - 2f * 22f - 2f * chipGap) / StatNames.Length;
            var chipY = -layout.heroHeight + 22f + layout.statHeight * 0.5f;
            for (var i = 0; i < StatNames.Length; i++)
            {
                var x = -width * 0.5f + 22f + chipWidth * 0.5f + i * (chipWidth + chipGap);
                var chip = HudFactory.Rect(hero, "Stat" + i, new Vector2(0.5f, 1f), new Vector2(x, chipY),
                    new Vector2(chipWidth, layout.statHeight));
                chip.pivot = new Vector2(0.5f, 0.5f);
                ChunkyArt.Field(chip, "Body", MobileArtUnit);
                UiFactory.Stretch((RectTransform)chip.Find("Body"));
                var glyphUnit = (layout.statHeight - 24f) / 9f;
                var glyph = HudFactory.Icon(chip, "Icon", glyphs[i], ChunkyArt.GlyphPixels(glyphs[i]) * glyphUnit);
                glyph.color = tints[i];
                glyph.raycastTarget = false;
                Place(glyph.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f),
                    glyph.rectTransform.sizeDelta);
                var value = HudFactory.Label(chip, "Value", font, layout.statTextSize, TextAnchor.MiddleCenter, Color.white);
                value.raycastTarget = false;
                BestFit(value, layout.statTextSize);
                UiFactory.Stretch(value.rectTransform);
                value.rectTransform.offsetMin = new Vector2(glyph.rectTransform.sizeDelta.x + 30f, 2f);
                value.rectTransform.offsetMax = new Vector2(-8f, 0f);
                ChunkyArt.StyleText(PixelTextEffect.Apply(value), layout.statTextSize);
                statValues[i] = value;
            }
        }

        private void MobileDollSlot(RectTransform hero, DollSlot slot, Vector2 position, float size)
        {
            var accessory = IsAccessory(slot);
            var view = CreateSlot(hero, slot.ToString(), (int)slot, new Vector2(0.5f, 1f), position, size,
                accessory ? null : DollNames[(int)slot], accessory,
                accessory ? InventoryStyle.Art(slot == DollSlot.Necklace ? "inv_glyph_necklace" : "inv_glyph_ring") : null);
            view.Rect.pivot = new Vector2(0.5f, 0.5f);
            dollSlots[(int)slot] = view;
        }

        /// <summary>Telefonda çanta ızgarasının altındaki "En İyisini Giy" düğmesi (SHA-251).</summary>
        private const float EquipBestHeight = 64f;
        private const float EquipBestGap = 12f;

        private void BuildMobileEquipBest(RectTransform bagArea, InventoryLayout layout, float width)
        {
            var button = ChunkyArt.MakeButton(bagArea, "EquipBest", new Vector2(0.5f, 0f), new Vector2(0f, EquipBestHeight * 0.5f),
                new Vector2(width, EquipBestHeight), ChunkyArt.Gold, false, MobileArtUnit, out var face);
            var label = HudFactory.Label(face, "Label", font, layout.bagTabTextSize, TextAnchor.MiddleCenter, Color.white);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            UiFactory.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);
            ChunkyArt.StyleText(PixelTextEffect.Apply(label), layout.bagTabTextSize, ChunkyArt.GoldInk);
            LocalizedText.Set(label, "gamemenu.equip_best");
            UiFactory.ShrinkToFit(label, layout.bagTabTextSize / 2);
            button.onClick.AddListener(EquipBest);
        }

        private void BuildMobileBag(RectTransform bag, InventoryLayout layout, float width, float cell, float gridTop)
        {
            // Hap sekmeler: Çanta (yanında doluluk), Malzemeler, Parşömenler.
            mobileBagTabs.Clear();
            var keys = new[] { "gamemenu.section.bag", "gamemenu.section.materials", "gamemenu.section.scrolls" };
            var tabGap = 12f;
            var tabWidth = (width - (keys.Length - 1) * tabGap) / keys.Length;
            for (var i = 0; i < keys.Length; i++)
            {
                var index = i;
                var button = ChunkyArt.MakeButton(bag, "BagTab" + i, new Vector2(0.5f, 1f),
                    new Vector2(-width * 0.5f + tabWidth * 0.5f + i * (tabWidth + tabGap), -layout.bagTabHeight * 0.5f),
                    new Vector2(tabWidth, layout.bagTabHeight), ChunkyArt.Violet, false, MobileArtUnit, out var face);
                var label = HudFactory.Label(face, "Label", font, layout.bagTabTextSize, TextAnchor.MiddleCenter, Color.white);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
                UiFactory.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit);
                ChunkyArt.StyleText(PixelTextEffect.Apply(label), layout.bagTabTextSize);
                LocalizedText.Set(label, keys[i]);
                if (i == BagPageBag)
                {
                    // Doluluk adın sağında, düğmenin içinde.
                    label.alignment = TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new Vector2(16f, ChunkyArt.LipPixels * MobileArtUnit);
                    label.rectTransform.offsetMax = new Vector2(-tabWidth * 0.42f, 0f);
                    bagCount = HudFactory.Label(face, "Count", font, layout.countTextSize, TextAnchor.MiddleRight, TitleColor);
                    bagCount.horizontalOverflow = HorizontalWrapMode.Overflow;
                    bagCount.raycastTarget = false;
                    UiFactory.Stretch(bagCount.rectTransform);
                    bagCount.rectTransform.offsetMin = new Vector2(tabWidth * 0.58f, ChunkyArt.LipPixels * MobileArtUnit);
                    bagCount.rectTransform.offsetMax = new Vector2(-14f, 0f);
                    BestFit(bagCount, layout.countTextSize);
                    ChunkyArt.StyleText(PixelTextEffect.Apply(bagCount), layout.countTextSize);
                }
                UiFactory.ShrinkToFit(label, layout.bagTabTextSize / 2);
                button.onClick.AddListener(() =>
                {
                    if (mobileBagPage != index)
                        SfxPlayer.Play(SfxId.UiClick);
                    ShowMobileBagPage(index);
                });
                mobileBagTabs.Add(button);
            }

            var bagArea = HudFactory.Rect(bag, "BagView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(bagArea);
            bagView = bagArea.gameObject;
            var allRows = (EquipmentBag.Size + layout.bagColumns - 1) / layout.bagColumns;
            var shownRows = Mathf.Min(EquipmentBag.VisibleRows, allRows);
            var step = cell + layout.cellGap;
            var bagGrid = BagScroll(bagArea, new Vector2(0f, -gridTop), width, shownRows * step - layout.cellGap + 8f,
                allRows * step - layout.cellGap + 8f);
            for (var i = 0; i < EquipmentBag.Size; i++)
            {
                var column = i % layout.bagColumns;
                var row = i / layout.bagColumns;
                bagSlots[i] = CreateSlot(bagGrid, "Cell" + i, BagId(i), new Vector2(0f, 1f),
                    new Vector2(column * step, -row * step), cell, null);
            }
            BuildMobileEquipBest(bagArea, layout, width);

            // Parşömenler: aynı ızgarada (RefreshScrolls doldurur).
            var scrolls = HudFactory.Rect(bag, "ScrollsView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(scrolls);
            mobileScrollsView = scrolls.gameObject;
            scrollRow = HudFactory.Rect(scrolls, "Scrolls", new Vector2(0f, 1f), new Vector2(0f, -gridTop), new Vector2(width, cell));
            scrollRow.pivot = new Vector2(0f, 1f);
            scrollEmpty = HudFactory.Label(scrolls, "NoScrolls", font, BodySize, TextAnchor.UpperLeft, DimText);
            scrollEmpty.enabled = false;

            // Malzemeler: eski görünüm aynı kutu boyuyla; ızgarası sekmelerin altından başlar, yazıları iri.
            var materials = HudFactory.Rect(bag, "MaterialsHolder", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(materials);
            materials.offsetMax = new Vector2(0f, -(gridTop - 40f));
            BuildMaterialsView(materials, width);
            foreach (var text in materialsView.GetComponentsInChildren<Text>(true))
                text.fontSize = Mathf.RoundToInt(text.fontSize * 2f);

            ShowMobileBagPage(BagPageBag);
        }

        /// <summary>Çanta bölümünde sayfa: 0 çanta, 1 malzemeler, 2 parşömenler (seçili sekme altın).</summary>
        public void ShowMobileBagPage(int page)
        {
            mobileBagPage = page;
            showingMaterials = page == BagPageMaterials;
            if (bagView != null)
                bagView.SetActive(page == BagPageBag);
            if (materialsView != null)
                materialsView.SetActive(page == BagPageMaterials);
            if (mobileScrollsView != null)
                mobileScrollsView.SetActive(page == BagPageScrolls);
            for (var i = 0; i < mobileBagTabs.Count; i++)
            {
                var body = mobileBagTabs[i].transform.Find("Face/Body")?.GetComponent<Image>();
                if (body != null)
                    body.sprite = ChunkyArt.Pill(i == page ? ChunkyArt.Gold : ChunkyArt.Violet);
            }
            if (page == BagPageMaterials)
                RefreshMaterials();
            ShowTip(-1);
        }

        /// <summary>Panel ve çanta sayfaya sığar (gerekirse birlikte küçülür); boş kalan yerde panel ortalanır.</summary>
        private void FitMobileInventory()
        {
            if (mobileHero == null || mobileBag == null)
                return;
            var page = (RectTransform)mobileHero.parent;
            var height = page.rect.height;
            if (height <= 1f)
                return;
            var layout = ML;
            var total = layout.heroHeight + layout.sectionGap + mobileBagHeight;
            var scale = Mathf.Min(1f, height / total);
            if (Mathf.Abs(mobileHero.localScale.x - scale) > 0.0001f)
                mobileHero.localScale = mobileBag.localScale = Vector3.one * scale;
            var free = height - total * scale;
            mobileHero.anchoredPosition = new Vector2(0f, -free * 0.5f);
            mobileBag.anchoredPosition = Vector2.zero;
        }

        /// <summary>Tombul kutu: çukur zemin, alttan yükselen tier rengi, tier renginde kalın kenar, yanan katman.</summary>
        private InventorySlot CreateChunkySlot(RectTransform parent, string name, int id, Vector2 anchor, Vector2 position, float size,
            string label, bool round, Sprite glyph)
        {
            var rect = HudFactory.Rect(parent, name, anchor, position, Vector2.one * size);
            var view = rect.gameObject.AddComponent<InventorySlot>();
            view.Owner = this;
            view.Id = id;
            view.Chunky = true;
            var unit = round ? size / 23f : MobileArtUnit;
            view.Background = ChunkyLayer(rect, "Background", round ? ChunkyArt.RoundField : ChunkyArt.FieldShape, round, unit, Color.white);
            view.Background.raycastTarget = true;
            view.Rarity = round
                ? InventoryStyle.SlotRarity(rect, true, size, Color.white)
                : InventoryStyle.Soft(rect, "Rarity", Color.white, 3f * MobileArtUnit);
            view.Rarity.raycastTarget = false;
            view.Rarity.enabled = false;
            view.EdgeColor = ChunkyEmptyRim;
            view.Frame = ChunkyLayer(rect, "Frame", ChunkyArt.SlotRim(round), round, unit, ChunkyEmptyRim);
            view.Frame.raycastTarget = true;
            if (label != null)
            {
                var size2 = ML.slotLabelSize;
                view.Label = HudFactory.Label(rect, "Label", font, size2, TextAnchor.MiddleCenter, SlotLabel);
                LocalizedText.Set(view.Label, label);
                view.Label.raycastTarget = false;
                Place(view.Label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 16f, size2 * 2f));
                UiFactory.ShrinkToFit(view.Label, Mathf.Max(10, size2 / 2));
            }
            if (glyph != null)
            {
                view.Glyph = HudFactory.Icon(rect, "Glyph", glyph, Vector2.one * size * 0.5f);
                view.Glyph.color = LockedLabel;
                view.Glyph.raycastTarget = false;
            }
            view.Icon = HudFactory.Icon(rect, "Icon", null, Vector2.one * size * IconScale);
            view.Icon.raycastTarget = false;
            view.Icon.enabled = false;
            view.Flash = ChunkyLayer(rect, "Flash", ChunkyArt.SlotMask(round), round, unit, new Color(1f, 1f, 1f, 0f));
            view.Flash.raycastTarget = false;
            view.Flash.enabled = false;
            view.Frame.color = view.CurrentEdge(0f);
            return view;
        }

        /// <summary>Değişen yazı (can, doluluk) kutusuna sığana dek küçülür.</summary>
        private static void BestFit(Text text, int size)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = Mathf.Max(10, size / 2);
        }

        private static Image ChunkyLayer(RectTransform parent, string name, Sprite sprite, bool round, float unit, Color color)
        {
            Image image;
            if (round)
            {
                image = HudFactory.Fill(parent, name, color);
                image.sprite = sprite;
                image.type = Image.Type.Simple;
            }
            else
            {
                image = HudFactory.Sliced(parent, name, sprite, false, unit);
                UiFactory.Stretch(image.rectTransform);
                image.color = color;
            }
            return image;
        }

        /// <summary>Tombul kutunun kenarı ve zemini: parçanın tier rengi güçlü (boşsa koyu mor kenar).</summary>
        private static void ColorChunky(InventorySlot view, EquipmentDefinition item, EquipmentTier tier)
        {
            if (item == null)
            {
                view.EdgeColor = ChunkyEmptyRim;
                view.Rarity.enabled = false;
            }
            else
            {
                var color = item.hasTiers ? EquipmentTiers.ColorOf(tier) : InventoryStyle.Neutral;
                view.EdgeColor = Color.Lerp(ChunkyEmptyRim, color, 0.9f);
                view.Rarity.enabled = true;
                view.Rarity.color = new Color(color.r, color.g, color.b, ChunkyRarityAlpha);
            }
            view.Frame.color = view.CurrentEdge(0f);
        }

        /// <summary>Parşömenler telefonda çanta ızgarasında: her tür bir kutu, birden fazlaysa köşede adet.</summary>
        private void RefreshMobileScrolls()
        {
            var layout = ML;
            var cell = MobileCellSize;
            for (var i = 0; i < shownScrolls.Count; i++)
            {
                var scroll = shownScrolls[i];
                var column = i % layout.bagColumns;
                var row = i / layout.bagColumns;
                var view = CreateSlot(scrollRow, "Scroll" + i, ScrollIdStart + i, new Vector2(0f, 1f),
                    new Vector2(column * (cell + layout.cellGap), -row * (cell + layout.cellGap)), cell, null);
                view.Icon.sprite = scroll.icon;
                view.Icon.enabled = scroll.icon != null;
                view.Icon.rectTransform.sizeDelta = Vector2.one * cell * IconScale;
                scrollViews.Add(view);
                var count = run.Inventory.CountOf(scroll.id);
                if (count > 1)
                {
                    var badge = HudFactory.Label(view.Rect, "Count", font, layout.countTextSize, TextAnchor.LowerRight, TitleColor);
                    badge.text = "x" + count;
                    badge.raycastTarget = false;
                    UiFactory.Stretch(badge.rectTransform);
                    badge.rectTransform.offsetMin = new Vector2(4f, 8f);
                    badge.rectTransform.offsetMax = new Vector2(-10f, -4f);
                    ChunkyArt.StyleText(PixelTextEffect.Apply(badge), layout.countTextSize);
                }
            }
            // Boş kutular ilk sırayı tamamlar (ızgara boş durmasın, yazı yok).
            var filled = shownScrolls.Count;
            var total = Mathf.Max(layout.bagColumns, (filled + layout.bagColumns - 1) / layout.bagColumns * layout.bagColumns);
            for (var i = filled; i < total; i++)
            {
                var column = i % layout.bagColumns;
                var row = i / layout.bagColumns;
                var empty = CreateSlot(scrollRow, "Empty" + i, -1, new Vector2(0f, 1f),
                    new Vector2(column * (cell + layout.cellGap), -row * (cell + layout.cellGap)), cell, null);
                empty.Frame.raycastTarget = empty.Background.raycastTarget = false;
            }
        }
    }
}
