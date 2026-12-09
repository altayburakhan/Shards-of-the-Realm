using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonun harita, yetenek ve ayar sayfaları (SHA-195), envanterle aynı dilde: tombul levhalar, kalın konturlu iri
    /// yazılar, büyük dokunma alanları.
    /// Harita: kalın çerçeveli pano, parmakla kaydırılır, iki parmakla ya da +/− düğmeleriyle yakınlaşır; altta renkli
    /// açıklama çipleri. Yetenekler: üstte kategori rengi kenarlı yetenek kutuları (köşede kademe), altta seçilenin
    /// büyük yazılı kartı. Ayarlar: levha başlıklı bölümler, iri kaydırıcılar (altın dolgu, mor tutamaç).
    /// </summary>
    public partial class GameMenu
    {
        private const float PanelPad = 24f;
        private const float MapLegendHeight = 76f;
        private const float MapMarkerScale = 2.2f;
        private const float SkillTileGap = 16f;
        private const int SkillColumns = 5;
        /// <summary>Yetenek kartının yazılarının büyütmesi (ayrıntı kartıyla aynı içerik).</summary>
        private const float SkillDetailScale = 2f;
        private const int SettingsLabelSize = 30;

        private RectTransform mobileSkillsList;
        private RectTransform mobileSkillsContent;
        private RectTransform mobileSkillsDetail;
        private RectTransform mobileSkillsDetailScaled;
        private readonly List<(Image rim, Color color)> mobileSkillTiles = new List<(Image, Color)>();
        private Image mobileSpellbookRim;
        private int mobileSkillRows = 1;
        private Vector2? touchPanFrom;
        private float pinchFrom;

        /// <summary>Envanter sayfası gibi: bölgenin tam boyu, içerik genişliği.</summary>
        private RectTransform MobilePage(Tab tab)
        {
            var page = HudFactory.Rect(mobileRegion, "Page" + tab, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            page.anchorMin = new Vector2(0.5f, 0f);
            page.anchorMax = new Vector2(0.5f, 1f);
            page.sizeDelta = new Vector2(MobileContentWidth, 0f);
            return page;
        }

        /// <summary>Tombul koyu levha (kalın kontur, açık kenar) ebeveynini doldurur.</summary>
        private static Image MobilePanel(RectTransform rect)
        {
            var body = ChunkyArt.Plate(rect, "Body", MobileArtUnit);
            UiFactory.Stretch(body.rectTransform);
            body.rectTransform.SetAsFirstSibling();
            body.raycastTarget = true;
            return body;
        }

        /// <summary>Kalın konturlu yazı (beyaz ya da renkli).</summary>
        private Text ChunkyLabel(Transform parent, string name, int size, TextAnchor anchor, Color color, bool gold = false)
        {
            var text = HudFactory.Label(parent, name, font, size, anchor, color);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            ChunkyArt.StyleText(gold ? PixelTextEffect.ApplyGold(text) : PixelTextEffect.Apply(text), size);
            return text;
        }

        // ---- Harita ----

        private void BuildMobileMap(RectTransform page)
        {
            angelMarker = null;
            relicMarkers.Clear();
            var frame = HudFactory.Rect(page, "MapFrame", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(frame);
            frame.offsetMin = new Vector2(0f, MapLegendHeight + 20f);
            MobilePanel(frame);
            var area = HudFactory.Rect(frame, "MapArea", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(area);
            area.offsetMin = area.offsetMax = Vector2.zero;
            area.offsetMin = new Vector2(PanelPad * 0.75f, PanelPad * 0.75f);
            area.offsetMax = new Vector2(-PanelPad * 0.75f, -PanelPad * 0.75f);
            HudFactory.Fill(area, "Ground", new Color(0.03f, 0.02f, 0.05f, 1f)).raycastTarget = true;
            area.gameObject.AddComponent<RectMask2D>();

            var image = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(area, false);
            mapImage = image.GetComponent<RawImage>();
            mapImage.raycastTarget = false;
            var rect = mapImage.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            exitMarker = HudFactory.Fill(rect, "Exit", ExitColor);
            Place(exitMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            playerMarker = HudFactory.Fill(rect, "Player", PlayerColor);
            Place(playerMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            mapEmpty = ChunkyLabel(area, "Empty", 32, TextAnchor.MiddleCenter, DimText);
            LocalizedText.Set(mapEmpty, "gamemenu.no_map");
            UiFactory.Stretch(mapEmpty.rectTransform);

            // Yakınlaştırma: sağ altta yuvarlak +/−.
            var zoomSize = 96f;
            MapZoomButton(frame, "ZoomIn", ChunkyArt.PlusGlyph, new Vector2(-PanelPad - zoomSize * 0.5f, PanelPad + zoomSize * 1.5f + 16f),
                zoomSize, MapZoomStep);
            MapZoomButton(frame, "ZoomOut", ChunkyArt.MinusGlyph, new Vector2(-PanelPad - zoomSize * 0.5f, PanelPad + zoomSize * 0.5f),
                zoomSize, 1f / MapZoomStep);

            // Açıklama: dört renkli çip.
            var legend = HudFactory.Rect(page, "MapKey", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(MobileContentWidth, MapLegendHeight));
            legend.pivot = new Vector2(0.5f, 0f);
            var keys = new[] { "gamemenu.map.you", "gamemenu.map.exit", "gamemenu.map.relic", "gamemenu.map.angel" };
            var colors = new[] { PlayerColor, ExitColor, RelicColor, AngelColor };
            var gap = 10f;
            var chipWidth = (MobileContentWidth - gap * (keys.Length - 1)) / keys.Length;
            for (var i = 0; i < keys.Length; i++)
            {
                var chip = HudFactory.Rect(legend, "Key" + i, new Vector2(0f, 0.5f), new Vector2(i * (chipWidth + gap), 0f),
                    new Vector2(chipWidth, MapLegendHeight));
                chip.pivot = new Vector2(0f, 0.5f);
                ChunkyArt.Field(chip, "Body", MobileArtUnit);
                UiFactory.Stretch((RectTransform)chip.Find("Body"));
                var swatch = HudFactory.Fill(chip, "Swatch", colors[i]);
                Place(swatch.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 2f), new Vector2(22f, 22f));
                // Yadigâr baklava (haritadaki gibi).
                if (i == 2)
                    swatch.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var label = ChunkyLabel(chip, "Label", 24, TextAnchor.MiddleLeft, Color.white);
                LocalizedText.Set(label, keys[i]);
                UiFactory.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(60f, 2f);
                label.rectTransform.offsetMax = new Vector2(-10f, 0f);
                BestFit(label, 24);
            }
        }

        private void MapZoomButton(RectTransform parent, string name, Sprite glyph, Vector2 position, float size, float factor)
        {
            var button = ChunkyArt.MakeButton(parent, name, new Vector2(1f, 0f), position, Vector2.one * size, ChunkyArt.Violet, true,
                size / ChunkyArt.RoundPixels, out var face);
            var icon = HudFactory.Icon(face, "Glyph", glyph, ChunkyArt.GlyphPixels(glyph) * (size / ChunkyArt.RoundPixels) * 0.5f);
            icon.raycastTarget = false;
            icon.rectTransform.anchoredPosition = new Vector2(0f, size * 0.06f);
            button.onClick.AddListener(() =>
            {
                mapZoom = Mathf.Clamp(mapZoom * factor, MapMinZoom, MapMaxZoom);
                if (mapZoom <= MapMinZoom + 0.01f)
                    mapPan = Vector2.zero;
                SfxPlayer.Play(SfxId.UiClick);
            });
        }

        /// <summary>Dokunmatik harita: tek parmak kaydırır, iki parmak yakınlaştırır; işaretler iri.</summary>
        private void MobileMapInput()
        {
            if (mapImage == null)
                return;
            foreach (Transform marker in mapImage.transform)
            {
                if (marker.localScale.x != MapMarkerScale)
                    marker.localScale = Vector3.one * MapMarkerScale;
            }
            var screen = Touchscreen.current;
            if (screen == null)
                return;
            var area = (RectTransform)mapImage.transform.parent;
            var count = 0;
            Vector2 first = default, second = default;
            var began = false;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed)
                    continue;
                if (count == 0)
                {
                    first = touch.position.ReadValue();
                    began = touch.press.wasPressedThisFrame;
                }
                else if (count == 1)
                    second = touch.position.ReadValue();
                count++;
            }
            if (count >= 2)
            {
                touchPanFrom = null;
                var distance = Vector2.Distance(first, second);
                if (pinchFrom > 1f && distance > 1f)
                    mapZoom = Mathf.Clamp(mapZoom * distance / pinchFrom, MapMinZoom, MapMaxZoom);
                pinchFrom = distance;
            }
            else if (count == 1)
            {
                pinchFrom = 0f;
                var local = Local(area, first, null);
                if (!touchPanFrom.HasValue)
                {
                    if (began && RectTransformUtility.RectangleContainsScreenPoint(area, first, null))
                        touchPanFrom = local;
                }
                else if (mapScale > 0f)
                {
                    mapPan -= (local - touchPanFrom.Value) / mapScale;
                    touchPanFrom = local;
                }
            }
            else
            {
                touchPanFrom = null;
                pinchFrom = 0f;
            }
            if (mapZoom <= MapMinZoom + 0.01f)
                mapPan = Vector2.zero;
        }

        // ---- Yetenekler ----

        private void BuildMobileSkills(RectTransform page)
        {
            // Üstte yetenek kutuları (kaydırılır), altta seçilenin kartı.
            mobileSkillsList = HudFactory.Rect(page, "List", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            mobileSkillsList.anchorMin = new Vector2(0f, 0.58f);
            mobileSkillsList.anchorMax = Vector2.one;
            mobileSkillsList.offsetMin = new Vector2(0f, 12f);
            mobileSkillsList.offsetMax = Vector2.zero;
            MobilePanel(mobileSkillsList);
            var viewport = HudFactory.Rect(mobileSkillsList, "Viewport", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            viewport.offsetMin = new Vector2(PanelPad, PanelPad);
            viewport.offsetMax = new Vector2(-PanelPad, -PanelPad);
            viewport.gameObject.AddComponent<RectMask2D>();
            mobileSkillsContent = HudFactory.Rect(viewport, "Content", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            mobileSkillsContent.anchorMin = new Vector2(0f, 1f);
            mobileSkillsContent.anchorMax = new Vector2(1f, 1f);
            mobileSkillsContent.pivot = new Vector2(0.5f, 1f);
            var scroll = mobileSkillsList.gameObject.AddComponent<ScrollRect>();
            scroll.content = mobileSkillsContent;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            mobileSkillsDetail = HudFactory.Rect(page, "Detail", new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            mobileSkillsDetail.anchorMin = Vector2.zero;
            mobileSkillsDetail.anchorMax = new Vector2(1f, 0.58f);
            mobileSkillsDetail.offsetMin = Vector2.zero;
            mobileSkillsDetail.offsetMax = new Vector2(0f, -12f);
            MobilePanel(mobileSkillsDetail);
            // Kartın içeriği PC'deki ayrıntı kartıyla aynı (Header / Section / Bullet), SkillDetailScale kat büyük.
            mobileSkillsDetailScaled = HudFactory.Rect(mobileSkillsDetail, "Scaled", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mobileSkillsDetailScaled.localScale = Vector3.one * SkillDetailScale;
            skillDetail = BuildDetail(mobileSkillsDetailScaled, "Details", 0f, 0f, false);
            // PC listesi telefonda kullanılmaz; RefreshSkills'in yazdığı yer.
            var hidden = HudFactory.Rect(page, "HiddenList", Vector2.zero, Vector2.zero, Vector2.zero);
            hidden.gameObject.SetActive(false);
            skillList = BuildDetail(hidden, "List", 0f, 0f, false);

            skillsEmpty = ChunkyLabel(page, "Empty", 32, TextAnchor.MiddleCenter, DimText);
            LocalizedText.Set(skillsEmpty, "gamemenu.no_skills");
            UiFactory.Stretch(skillsEmpty.rectTransform);
            FitMobileSkills();
        }

        /// <summary>Kartın büyütülmüş içeriği kartı doldurur (ekran oranı değişince de).</summary>
        private void FitMobileSkills()
        {
            if (mobileSkillsDetailScaled == null)
                return;
            // Kutu paneli satır sayısı kadar (en çok sayfanın %42'si); kalan yer kartın: büyücüde tek kutu varken kitap
            // geniş okunur.
            var pageHeight = ((RectTransform)mobileSkillsList.parent).rect.height;
            if (pageHeight > 1f)
            {
                var tile = MobileSkillTile;
                var wanted = mobileSkillRows * (tile + SkillTileGap) - SkillTileGap + 2f * PanelPad;
                var listHeight = Mathf.Min(wanted, pageHeight * 0.42f);
                var gap = 24f;
                if (Mathf.Abs(mobileSkillsList.sizeDelta.y - listHeight) > 0.5f)
                {
                    mobileSkillsList.anchorMin = new Vector2(0f, 1f);
                    mobileSkillsList.anchorMax = Vector2.one;
                    mobileSkillsList.pivot = new Vector2(0.5f, 1f);
                    mobileSkillsList.offsetMin = new Vector2(0f, -listHeight);
                    mobileSkillsList.offsetMax = Vector2.zero;
                    mobileSkillsDetail.anchorMin = Vector2.zero;
                    mobileSkillsDetail.anchorMax = Vector2.one;
                    mobileSkillsDetail.offsetMin = Vector2.zero;
                    mobileSkillsDetail.offsetMax = new Vector2(0f, -listHeight - gap);
                }
            }
            var size = mobileSkillsDetail.rect.size;
            if (size.x <= 1f || size.y <= 1f)
                return;
            var target = (size - Vector2.one * 2f * PanelPad) / SkillDetailScale;
            if ((mobileSkillsDetailScaled.sizeDelta - target).sqrMagnitude > 0.01f)
                mobileSkillsDetailScaled.sizeDelta = target;
        }

        /// <summary>Yetenek kutuları: Büyü Kitabı (büyücüde) ve alınan yükseltmeler kategori sırasıyla.</summary>
        private void RefreshMobileSkills()
        {
            shownSkills.Clear();
            skillBackgrounds.Clear();
            mobileSkillTiles.Clear();
            mobileSpellbookRim = null;
            spellbookBackground = null;
            Clear(mobileSkillsContent);
            if (upgrades != null)
            {
                foreach (UpgradeCategory category in System.Enum.GetValues(typeof(UpgradeCategory)))
                {
                    foreach (var upgrade in upgrades.Owned)
                    {
                        if (upgrade != null && upgrade.category == category && !shownSkills.Contains(upgrade))
                            shownSkills.Add(upgrade);
                    }
                }
            }
            var spellbook = PlayerIsMage;
            var hasSkills = shownSkills.Count > 0;
            skillsEmpty.enabled = !hasSkills && !spellbook;
            mobileSkillsList.gameObject.SetActive(hasSkills || spellbook);
            mobileSkillsDetail.gameObject.SetActive(hasSkills || spellbook);
            FitMobileSkills();

            var tile = MobileSkillTile;
            var index = 0;
            if (spellbook)
            {
                mobileSpellbookRim = SkillTile(index++, tile, MageCasting.ElementIcon(MagicElement.Steam), SectionColor, null, ShowSpellbook);
            }
            var summary = new StringBuilder();
            for (var i = 0; i < shownSkills.Count; i++)
            {
                var upgrade = shownSkills[i];
                var skill = i;
                var level = upgrades.LevelOf(upgrade);
                var max = upgrade.MaxLevel;
                var color = UpgradeIcons.ColorFor(upgrade.category);
                var rim = SkillTile(index++, tile, upgrade.icon, color,
                    max > MaxPips ? "x" + level : $"{level}/{max}", () =>
                    {
                        SfxPlayer.Play(SfxId.UiClick);
                        SelectSkill(skill);
                    });
                mobileSkillTiles.Add((rim, color));
                summary.Append(upgrade.Name).Append(' ').Append(level).Append('/').Append(max).Append('\n');
            }
            var rows = Mathf.Max(1, (index + SkillColumns - 1) / SkillColumns);
            mobileSkillRows = rows;
            FitMobileSkills();
            mobileSkillsContent.sizeDelta = new Vector2(0f, rows * (tile + SkillTileGap));
            mobileSkillsContent.anchoredPosition = Vector2.zero;

            if (!hasSkills)
            {
                skillsSummary = spellbook ? Loc.Get("spellbook.title") : skillsEmpty.text;
                if (spellbook)
                    ShowSpellbook();
                return;
            }
            skillsSummary = summary.ToString().TrimEnd();
            SelectSkill(selectedSkill);
        }

        private static float MobileSkillTile =>
            Mathf.Floor((MobileContentWidth - 2f * PanelPad - (SkillColumns - 1) * SkillTileGap) / SkillColumns);

        /// <summary>
        /// Telefon kartının yazıları (yetenek ve Büyü Kitabı): hepsi kalın konturlu; başlık altyazıya binmez, satırlar ve
        /// bölümler arası ferah.
        /// </summary>
        private void StyleMobileDetail(RectTransform content)
        {
            if (content.TryGetComponent(out VerticalLayoutGroup layout))
            {
                layout.spacing = 9f;
                layout.padding = new RectOffset(2, 6, 0, 10);
            }
            foreach (var text in content.GetComponentsInChildren<Text>(true))
            {
                ChunkyArt.StyleText(PixelTextEffect.Apply(text), text.fontSize, null, 1.3f);
                text.lineSpacing = 1.15f;
            }
            foreach (Transform child in content)
            {
                if (child.name == "Header" && child.TryGetComponent(out LayoutElement header))
                {
                    var title = child.Find("Title") as RectTransform;
                    if (title != null)
                        Stretch(title, 70f, 0f, 30f);
                    // Altyazı sığmazsa alta sarılır; satır başı simgenin hizasında kalır, başlık uzar.
                    var height = 70f;
                    if (child.Find("Subtitle") is RectTransform sub && sub.TryGetComponent(out Text subText))
                    {
                        subText.horizontalOverflow = HorizontalWrapMode.Wrap;
                        subText.verticalOverflow = VerticalWrapMode.Overflow;
                        var width = content.rect.width - 70f - 8f;
                        var lines = width > 1f
                            ? subText.cachedTextGeneratorForLayout.GetPreferredHeight(subText.text,
                                subText.GetGenerationSettings(new Vector2(width, 0f))) / subText.pixelsPerUnit
                            : 16f;
                        Stretch(sub, 70f, -38f, Mathf.Max(16f, lines));
                        height = Mathf.Max(70f, 40f + lines);
                    }
                    header.minHeight = header.preferredHeight = height;
                }
                else if (child.name == "Section" && child.TryGetComponent(out LayoutElement section))
                    section.minHeight = section.preferredHeight = 30f;
            }
        }

        /// <summary>Yetenek kutusu: çukur zemin, kategori renginde kalın kenar (seçiliyken altın), simge, köşede kademe.</summary>
        private Image SkillTile(int index, float size, Sprite icon, Color color, string badge, UnityEngine.Events.UnityAction onClick)
        {
            var column = index % SkillColumns;
            var row = index / SkillColumns;
            var root = HudFactory.Rect(mobileSkillsContent, "Tile" + index, new Vector2(0f, 1f),
                new Vector2(column * (size + SkillTileGap), -row * (size + SkillTileGap)), Vector2.one * size);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var face = HudFactory.Rect(root, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
            ChunkyLayer(face, "Background", ChunkyArt.FieldShape, false, MobileArtUnit, Color.white);
            var glow = InventoryStyle.Soft(face, "Rarity", new Color(color.r, color.g, color.b, 0.3f), 3f * MobileArtUnit);
            glow.raycastTarget = false;
            var rim = ChunkyLayer(face, "Frame", ChunkyArt.SlotRim(false), false, MobileArtUnit, color);
            rim.raycastTarget = false;
            var image = HudFactory.Icon(face, "Icon", icon, Vector2.one * size * 0.66f);
            image.enabled = icon != null;
            image.raycastTarget = false;
            if (!string.IsNullOrEmpty(badge))
            {
                var text = ChunkyLabel(face, "Level", 24, TextAnchor.LowerRight, Color.white);
                text.text = badge;
                UiFactory.Stretch(text.rectTransform);
                text.rectTransform.offsetMin = new Vector2(6f, 8f);
                text.rectTransform.offsetMax = new Vector2(-10f, -4f);
            }
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            PressBounce.Add(root.gameObject, face, 6f);
            return rim;
        }

        /// <summary>Seçili kutunun kenarı altın (spellbook: Büyü Kitabı seçili).</summary>
        private void HighlightMobileSkills(int selected, bool spellbook)
        {
            for (var i = 0; i < mobileSkillTiles.Count; i++)
            {
                var (rim, color) = mobileSkillTiles[i];
                if (rim != null)
                    rim.color = !spellbook && i == selected ? InventoryStyle.Gold : color;
            }
            if (mobileSpellbookRim != null)
                mobileSpellbookRim.color = spellbook ? InventoryStyle.Gold : SectionColor;
        }

        // ---- Ayarlar ----

        private void BuildMobileSettings(RectTransform page)
        {
            const float rowHeight = 124f;
            const float headerHeight = 96f;
            var soundHeight = headerHeight + 4f * rowHeight + PanelPad;
            var displayHeight = headerHeight + rowHeight + PanelPad;
            var gap = 24f;
            var stack = HudFactory.Rect(page, "Stack", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(MobileContentWidth, soundHeight + gap + displayHeight));
            stack.gameObject.AddComponent<FitInParent>().Size = stack.sizeDelta;

            var sound = MobileSettingsPanel(stack, "Sound", "settings.section.sound", 0f, soundHeight);
            masterSlider = MobileSlider(sound, "Master", "settings.master", -headerHeight);
            effectsSlider = MobileSlider(sound, "Effects", "settings.effects", -headerHeight - rowHeight);
            enemiesSlider = MobileSlider(sound, "Enemies", "settings.enemies", -headerHeight - 2f * rowHeight);
            musicSlider = MobileSlider(sound, "Music", "settings.music", -headerHeight - 3f * rowHeight);
            Listen(masterSlider, v => AudioPrefs.Master = v);
            Listen(effectsSlider, v => AudioPrefs.Effects = v);
            Listen(enemiesSlider, v => AudioPrefs.Enemies = v);
            Listen(musicSlider, v => AudioPrefs.Music = v);

            var display = MobileSettingsPanel(stack, "Display", "settings.section.display", -(soundHeight + gap), displayHeight);
            hudScaleSlider = MobileSlider(display, "HudScale", "settings.hud_scale", -headerHeight);
            hudScaleSlider.onValueChanged.AddListener(v =>
            {
                DisplaySettings.HudScale = Mathf.Lerp(DisplaySettings.HudScaleMin, DisplaySettings.HudScaleMax, v);
                ShowHudScale();
            });
            stack.GetComponent<FitInParent>().Fit();
            RefreshDisplaySettings();
        }

        /// <summary>Bölüm: tombul levha, üstünde ortada altın yazılı başlık plakası.</summary>
        private RectTransform MobileSettingsPanel(RectTransform stack, string name, string key, float top, float height)
        {
            var panel = HudFactory.Rect(stack, name, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(MobileContentWidth, height));
            panel.pivot = new Vector2(0.5f, 1f);
            MobilePanel(panel);
            var plate = HudFactory.Rect(panel, name + "Plate", new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(260f, 70f));
            plate.pivot = new Vector2(0.5f, 0.5f);
            ChunkyArt.Plate(plate, "Body", MobileArtUnit);
            var title = ChunkyLabel(plate, "Title", 34, TextAnchor.MiddleCenter, Color.white, true);
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 4f);
            LocalizedText.Set(title, key);
            plate.sizeDelta = new Vector2(Mathf.Max(220f, title.preferredWidth + 80f), 70f);
            return panel;
        }

        /// <summary>
        /// Ayar satırı: solda adı, sağda yüzdesi ("Percent": MenuWidgets.ShowPercent bulur), altında iri kaydırıcı: çukur
        /// oluk, altın dolgu, yuvarlak mor tutamaç.
        /// </summary>
        private Slider MobileSlider(RectTransform panel, string name, string labelKey, float top)
        {
            var width = MobileContentWidth - 2f * (PanelPad + 16f);
            var row = HudFactory.Rect(panel, name, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(width, 112f));
            row.pivot = new Vector2(0.5f, 1f);
            var label = ChunkyLabel(row, "Label", SettingsLabelSize, TextAnchor.MiddleLeft, Color.white);
            LocalizedText.Set(label, labelKey);
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(width * 0.7f, 44f));
            var percent = ChunkyLabel(row, "Percent", SettingsLabelSize, TextAnchor.MiddleRight, TitleColor);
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
            // Yüzde satırın içinde: ShowPercent kaydırıcının ebeveyninde arar.
            percent.transform.SetParent(row, false);
            return slider;
        }
    }
}
