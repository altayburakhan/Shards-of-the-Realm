using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Çıkışta açılan parşömen birleştirme ekranı: ahşap çerçeveli bir parşömen pencere (PixelLab). Üst tahtada başlık,
    /// solda envanter (her tür bir kart: simgesi, adı, elde kaç tane; hiç yoksa soluk), sağda seçilen 2-3 parşömenin
    /// yuvaları ve birleşimin etkileri, alt tahtada "Birleştir ve Devam" / "Parşömensiz Devam".
    /// Kartın üstüne gelince parşömenin ne yaptığı yazar. Arayüzünü kendisi kurar (prefab gerekmez); buton ve fare
    /// geri çağrıları sahneye kaydedilmediği için her açılışta (Awake) yeniden bağlanır.
    /// </summary>
    public class ScrollCombineScreen : MonoBehaviour
    {
        // Piksel fontta büyük "İ" yok: başlıklar büyük-küçük harfle.
        public static string HintNoSelection =>
            Loc.Format("scrolls.hint_no_selection", Loc.Number(ScrollInventory.MinCombine), Loc.Number(ScrollInventory.MaxCombine));
        public static string HintOneMore => Loc.Get("scrolls.hint_one_more");
        public static string HintHover => Loc.Get("scrolls.hint_hover");
        public static string NoChange => Loc.Get("scrolls.no_change");
        /// <summary>Kanvasın referans yüksekliği (CanvasScaler 640x360); ekran buna sığmalı.</summary>
        public const float ReferenceHeight = 360f;
        public static readonly Vector2 WindowSize = new Vector2(600f, 340f);
        /// <summary>Pencere çiziminin 9-dilim kenarları (sol, alt, sağ, üst): ahşap çerçeve ve pirinç köşeler.</summary>
        public static readonly Vector4 WindowBorder = new Vector4(46f, 44f, 46f, 46f);

        private const int FontSize = 8;
        private const int TitleSize = 16;
        private const float CardSize = 72f;
        private const float IconSize = 64f;
        // 4'ten çok tür varsa küçük kartlar, 3 sütun, adlar gizli (üstüne gelince yazar); simge 1:1.
        private const int CompactAfter = 4;
        private const int CompactColumns = 3;
        private const float CompactCardSize = 48f;
        private const float CompactIconSize = 32f;
        private const float CompactTopY = 72f;
        private const float CompactRowStep = 56f;
        private const float Gap = 8f;
        private const float ColumnX = 130f;
        private const float ColumnWidth = 236f;
        private const float HeaderY = 116f;
        // Üst ve alt tahtanın ortası (çerçeve 9-dilimli: kalınlığı pencere boyundan bağımsız).
        private const float PlankY = 150f;
        private const float OwnedAlpha = 1f;
        private const float SpentAlpha = 0.55f;
        private const float MissingAlpha = 0.3f;

        // Metin kutusuna sığana kadar denenen satır aralıkları.
        private static readonly float[] LineSpacings = { 1.4f, 1.25f, 1.1f };
        private const float PreviewHeight = 132f;
        private const float DescriptionHeight = 42f;

        private static readonly Color InkColor = new Color(0.23f, 0.13f, 0.08f, 1f);
        private static readonly Color Heading = new Color(0.45f, 0.15f, 0.09f, 1f);
        private static readonly Color Gold = new Color(1f, 0.84f, 0.45f, 1f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.72f);
        private const string SynergyColor = "#8a4a00";
        private const string RuleColor = "#7a1a4a";
        private const string BeforeColor = "#7a6450";
        private const string AfterColor = "#1e5a1e";

        [SerializeField] private DungeonRun run;
        [SerializeField] private Font font;
        [SerializeField] private Sprite windowSprite;
        [SerializeField] private Sprite slotSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private List<ScrollDefinition> types = new List<ScrollDefinition>();
        [SerializeField] private GameObject panel;
        [SerializeField] private Button[] cardButtons = new Button[0];
        [SerializeField] private Image[] cardIcons = new Image[0];
        [SerializeField] private Text[] cardCounts = new Text[0];
        [SerializeField] private Text[] cardNames = new Text[0];
        [SerializeField] private CanvasGroup[] cardGroups = new CanvasGroup[0];
        [SerializeField] private Button[] slotButtons = new Button[0];
        [SerializeField] private Image[] slotIcons = new Image[0];
        [SerializeField] private Text[] slotPlus = new Text[0];
        [SerializeField] private Text previewText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Button combineButton;
        [SerializeField] private Button skipButton;

        private ScrollSelection selection;

        public bool IsShown => panel != null && panel.activeSelf;
        public ScrollSelection Selection => selection;
        public string PreviewText => previewText != null ? previewText.text : string.Empty;
        public string DescriptionText => descriptionText != null ? descriptionText.text : string.Empty;
        public bool CanCombine => combineButton != null && combineButton.interactable;

        /// <summary>Pencerenin yüksekliği: referans ekrana sığmalı.</summary>
        public float PreferredContentHeight => WindowSize.y;

        /// <summary>Envanterde en az bir tane bulunan türlerin kartları (tıklanabilir olanlar).</summary>
        public int InventoryButtonCount
        {
            get
            {
                var count = 0;
                if (run == null)
                    return 0;
                foreach (var type in types)
                {
                    if (type != null && run.Inventory.CountOf(type) > 0)
                        count++;
                }
                return count;
            }
        }

        /// <summary>Prefab/sahne kurulurken: pencere, kart/yuva ve düğme çizimleri (Bind'den önce).</summary>
        public void SetArt(Sprite window, Sprite slot, Sprite button)
        {
            windowSprite = window;
            slotSprite = slot;
            buttonSprite = button;
        }

        /// <summary>scrollTypes: kartları çıkacak türler, sırasıyla (boşsa envanterde bulunanlar).</summary>
        public void Bind(DungeonRun dungeonRun, Font labelFont = null, IEnumerable<ScrollDefinition> scrollTypes = null)
        {
            if (isActiveAndEnabled && run != null)
                run.ScrollChoiceRequested -= Show;

            run = dungeonRun;
            if (labelFont != null)
                font = labelFont;
            if (scrollTypes != null)
            {
                types = new List<ScrollDefinition>(scrollTypes);
                Rebuild();
            }

            EnsureBuilt();
            WireButtons();
            Hide();

            if (isActiveAndEnabled && run != null)
                run.ScrollChoiceRequested += Show;
        }

        public void Show()
        {
            if (run == null)
                return;

            EnsureTypes();
            EnsureBuilt();
            WireButtons();
            selection = new ScrollSelection(run.Inventory);
            panel.SetActive(true);
            ShowDescription(null);
            Refresh();
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        /// <summary>Envanterdeki bir türü yuvaya ekler (kartına tıklamak).</summary>
        public bool ClickInventory(string scrollId)
        {
            if (!IsShown)
                return false;

            var scroll = types.Find(s => s != null && s.id == scrollId);
            if (scroll == null || !selection.TryAdd(scroll))
                return false;

            Refresh();
            return true;
        }

        /// <summary>Yuvadaki parşömeni geri çıkarır (yuvaya tıklamak).</summary>
        public bool ClickSlot(int index)
        {
            if (!IsShown || !selection.RemoveAt(index))
                return false;

            Refresh();
            return true;
        }

        public bool ClickCombine()
        {
            if (!IsShown || !selection.CanSubmit || !run.SubmitScrolls(selection.Items))
                return false;

            Hide();
            return true;
        }

        public bool ClickSkip()
        {
            if (!IsShown || !run.SkipScrolls())
                return false;

            Hide();
            return true;
        }

        /// <summary>Kartın üstüne gelindi (null: ayrıldı): sol alttaki kutuda parşömenin ne yaptığı (adı kartın altında).</summary>
        public void ShowDescription(ScrollDefinition scroll)
        {
            if (descriptionText == null)
                return;
            // Küçük kartlarda ad kartın altında yazmaz: açıklamanın başında.
            descriptionText.text = scroll == null
                ? HintHover
                : types.Count > CompactAfter ? $"{scroll.Name}: {scroll.Description}" : scroll.Description;
            Fit(descriptionText, DescriptionHeight);
        }

        /// <summary>Metin kutusuna sığana kadar satır aralığını daraltır; sığarsa true.</summary>
        public static bool Fit(Text text, float maxHeight)
        {
            foreach (var spacing in LineSpacings)
            {
                text.lineSpacing = spacing;
                if (text.preferredHeight <= maxHeight)
                    return true;
            }
            return false;
        }

        /// <summary>"Savaş Parşömeni" -> "Savaş": kartın altına sığan kısa ad.</summary>
        public static string ShortName(ScrollDefinition scroll)
        {
            if (scroll == null)
                return string.Empty;
            var name = scroll.Name ?? string.Empty;
            var space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }

        /// <summary>
        /// Seçimin etkileri: önce sinerjiler, sonra her değişen ayar "Ad: önce » sonra" (renkli).
        /// compact: sinerjinin yalnızca adı, ayarın yalnızca yeni değeri (uzun seçimler kutuya sığsın diye).
        /// </summary>
        public static string DescribeEffects(GenerationSettings baseSettings, IReadOnlyList<ScrollDefinition> chosen,
            IReadOnlyList<ScrollSynergy> synergies, bool compact = false)
        {
            var text = new StringBuilder();
            // Önce bölümün kuralları: gözle görülür değişiklikler.
            foreach (var rule in RoomRules.Collect(chosen))
            {
                var line = compact ? Loc.Format("scrolls.rule_short", RoomRules.NameOf(rule))
                    : Loc.Format("scrolls.rule_line", RoomRules.NameOf(rule), RoomRules.DescriptionOf(rule));
                text.Append($"<color={RuleColor}>{line}</color>\n");
            }
            foreach (var synergy in ScrollCombiner.ActiveSynergies(chosen, synergies))
            {
                var line = compact ? Loc.Format("scrolls.synergy_short", synergy.Name) : ScrollPreview.SynergyLine(synergy);
                text.Append($"<color={SynergyColor}>{line}</color>\n");
            }
            foreach (var change in ScrollPreview.Changes(baseSettings, chosen, synergies))
            {
                text.Append(ScrollPreview.Label(change.Parameter)).Append(": ");
                if (!compact)
                    text.Append($"<color={BeforeColor}>{ScrollPreview.Format(change.Parameter, change.Before)}</color> » ");
                text.Append($"<color={AfterColor}>{ScrollPreview.Format(change.Parameter, change.After)}</color>\n");
            }
            return text.ToString().TrimEnd('\n');
        }

        private void Awake()
        {
            EnsureBuilt();
            WireButtons();
            // Sahnede kurulurken yazılan ipucu seçili dilde.
            if (descriptionText != null)
                descriptionText.text = HintHover;
            Hide();
        }

        private void OnEnable()
        {
            if (run != null)
                run.ScrollChoiceRequested += Show;
        }

        private void OnDisable()
        {
            if (run != null)
                run.ScrollChoiceRequested -= Show;
        }

        // Tür verilmediyse envanterde bulunanlar (ör. testler).
        private void EnsureTypes()
        {
            if (types.Count > 0 || run == null)
                return;
            foreach (var group in run.Inventory.Grouped())
                types.Add(group.scroll);
            Rebuild();
        }

        private void Refresh()
        {
            for (var i = 0; i < cardButtons.Length && i < types.Count; i++)
            {
                var scroll = types[i];
                var owned = run.Inventory.CountOf(scroll);
                var remaining = selection.RemainingOf(scroll);
                cardCounts[i].text = ScrollCounter.FormatCount(remaining);
                cardButtons[i].interactable = selection.CanAdd(scroll);
                cardGroups[i].alpha = owned == 0 ? MissingAlpha : remaining == 0 ? SpentAlpha : OwnedAlpha;
            }

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var filled = i < selection.Count;
                slotIcons[i].sprite = filled ? selection.Items[i].icon : null;
                slotIcons[i].enabled = filled && slotIcons[i].sprite != null;
                slotPlus[i].enabled = !filled;
                slotButtons[i].interactable = filled;
            }

            if (selection.Count == 0)
            {
                previewText.text = HintNoSelection;
            }
            else
            {
                previewText.text = Effects(compact: false);
                // Sığmazsa kısa biçim (sinerjinin adı, ayarın yeni değeri).
                if (!Fit(previewText, PreviewHeight))
                {
                    previewText.text = Effects(compact: true);
                    Fit(previewText, PreviewHeight);
                }
            }

            combineButton.interactable = selection.CanSubmit;
            combineButton.GetComponentInChildren<Text>().color = WithAlpha(Gold, selection.CanSubmit ? 1f : 0.4f);
        }

        private string Effects(bool compact)
        {
            var effects = DescribeEffects(run.BaseSettings, selection.Items, run.Synergies, compact);
            if (string.IsNullOrEmpty(effects))
                effects = NoChange;
            return selection.CanSubmit ? effects : effects + "\n\n" + HintOneMore;
        }

        private void WireButtons()
        {
            for (var i = 0; i < cardButtons.Length && i < types.Count; i++)
            {
                var scroll = types[i];
                Wire(cardButtons[i], () => ClickInventory(scroll.id));
                var hover = cardButtons[i].GetComponent<HoverRelay>();
                hover.Entered = () => ShowDescription(scroll);
                hover.Exited = () => ShowDescription(null);
            }
            for (var i = 0; i < slotButtons.Length; i++)
            {
                var index = i;
                Wire(slotButtons[i], () => ClickSlot(index));
            }
            Wire(combineButton, () => ClickCombine());
            Wire(skipButton, () => ClickSkip());
        }

        private static void Wire(Button button, UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        // ---- Arayüz kurulumu: 640x360 referans ekranda, pencerenin ortasına göre mutlak yerleşim ----

        private void Rebuild()
        {
            if (panel == null)
                return;
            if (Application.isPlaying)
                Destroy(panel);
            else
                DestroyImmediate(panel);
            panel = null;
        }

        private void EnsureBuilt()
        {
            if (panel != null)
                return;

            if (font == null)
                font = UiFactory.DefaultFont();

            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            UiFactory.Stretch((RectTransform)panel.transform);
            // Arkadaki oyunu karartır ve tıklamaları tutar.
            HudFactory.Fill(panel.transform, "Dim", Dim).raycastTarget = true;

            var window = HudFactory.Rect(panel.transform, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, WindowSize);
            if (windowSprite != null)
                HudFactory.SetSliced(HudFactory.Fill(window, "Frame", Color.white), windowSprite);
            else
                HudFactory.Frame(window);

            var title = HudFactory.Label(window, "Title", font, TitleSize, TextAnchor.MiddleCenter, Gold);
            Place(title.rectTransform, new Vector2(0f, PlankY), new Vector2(WindowSize.x, 24f));
            LocalizedText.Set(title, "scrolls.title");

            // Sütunları ayıran mürekkep çizgisi.
            var divider = HudFactory.Rect(window, "Divider", new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(1f, 232f));
            HudFactory.Fill(divider, "Line", WithAlpha(InkColor, 0.25f));

            BuildInventory(window);
            BuildSelection(window);

            combineButton = CreateButton(window, "Combine", "scrolls.combine", new Vector2(-92f, -PlankY));
            skipButton = CreateButton(window, "Skip", "scrolls.skip", new Vector2(92f, -PlankY));
        }

        private void BuildInventory(RectTransform window)
        {
            InkKey(window, "InventoryLabel", "scrolls.inventory", Heading, TextAnchor.MiddleCenter,
                new Vector2(-ColumnX, HeaderY), new Vector2(ColumnWidth, 10f));

            var count = types.Count;
            cardButtons = new Button[count];
            cardIcons = new Image[count];
            cardCounts = new Text[count];
            cardNames = new Text[count];
            cardGroups = new CanvasGroup[count];
            for (var i = 0; i < count; i++)
            {
                // 2x2 dizilim: her kartın altında adı. Çok türde küçük kartlarla 3 sütun.
                var compact = count > CompactAfter;
                var size = compact ? CompactCardSize : CardSize;
                Vector2 center;
                if (compact)
                {
                    var column = i % CompactColumns;
                    center = new Vector2(-ColumnX + (column - (CompactColumns - 1) * 0.5f) * (size + Gap),
                        CompactTopY - (i / CompactColumns) * CompactRowStep);
                }
                else
                {
                    var column = i % 2;
                    center = new Vector2(-ColumnX + (column == 0 ? -1f : 1f) * (CardSize + Gap) * 0.5f, 62f - (i / 2) * 94f);
                }
                var scroll = types[i];

                var card = CreateSlot(window, "Card_" + (scroll != null ? scroll.id : i.ToString()), center, size);
                cardButtons[i] = card;
                cardGroups[i] = card.gameObject.AddComponent<CanvasGroup>();
                card.gameObject.AddComponent<HoverRelay>();
                cardIcons[i] = HudFactory.Icon(card.transform, "Icon", scroll != null ? scroll.icon : null,
                    Vector2.one * (compact ? CompactIconSize : IconSize));
                cardIcons[i].enabled = cardIcons[i].sprite != null;

                cardCounts[i] = HudFactory.Label(card.transform, "Count", font, FontSize, TextAnchor.LowerRight, Color.white);
                Place(cardCounts[i].rectTransform, new Vector2(-4f, 3f), new Vector2(size, size));

                cardNames[i] = Ink(window, "Name" + i, compact ? string.Empty : ShortName(scroll), InkColor, TextAnchor.MiddleCenter,
                    center + new Vector2(0f, -size * 0.5f - 8f), new Vector2(size + Gap, 10f));
            }

            // Kartların adının altından alt tahtaya kadar.
            descriptionText = Ink(window, "Description", HintHover, InkColor, TextAnchor.UpperLeft,
                new Vector2(-ColumnX, -105f), new Vector2(ColumnWidth, DescriptionHeight));
            descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descriptionText.lineSpacing = LineSpacings[0];
        }

        private void BuildSelection(RectTransform window)
        {
            InkKey(window, "SlotsLabel", "scrolls.selected", Heading, TextAnchor.MiddleCenter,
                new Vector2(ColumnX, HeaderY), new Vector2(ColumnWidth, 10f));

            slotButtons = new Button[ScrollInventory.MaxCombine];
            slotIcons = new Image[slotButtons.Length];
            slotPlus = new Text[slotButtons.Length];
            for (var i = 0; i < slotButtons.Length; i++)
            {
                var center = new Vector2(ColumnX + (i - 1) * (CardSize + Gap), 62f);
                slotButtons[i] = CreateSlot(window, "Slot" + i, center);
                slotIcons[i] = HudFactory.Icon(slotButtons[i].transform, "Icon", null, Vector2.one * IconSize);
                slotIcons[i].enabled = false;
                slotPlus[i] = HudFactory.Label(slotButtons[i].transform, "Plus", font, TitleSize, TextAnchor.MiddleCenter,
                    WithAlpha(Gold, 0.35f));
                Place(slotPlus[i].rectTransform, Vector2.zero, Vector2.one * CardSize);
                slotPlus[i].text = "+";
            }

            InkKey(window, "EffectsLabel", "scrolls.effects", Heading, TextAnchor.MiddleCenter,
                new Vector2(ColumnX, 14f), new Vector2(ColumnWidth, 10f));
            // Başlığın altından alt tahtaya kadar.
            previewText = Ink(window, "Preview", HintNoSelection, InkColor, TextAnchor.UpperLeft,
                new Vector2(ColumnX, 6f - PreviewHeight * 0.5f), new Vector2(ColumnWidth, PreviewHeight));
            previewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            previewText.lineSpacing = LineSpacings[0];
        }

        /// <summary>Koyu, oyuk kare kutu (kart/yuva): tıklanır, üstüne gelince hafifçe aydınlanır.</summary>
        private Button CreateSlot(RectTransform window, string name, Vector2 center, float size = CardSize)
        {
            var rect = HudFactory.Rect(window, name, new Vector2(0.5f, 0.5f), center, Vector2.one * size);
            var image = rect.gameObject.AddComponent<Image>();
            if (slotSprite != null)
                HudFactory.SetSliced(image, slotSprite);
            else
                image.color = HudFactory.Panel;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.92f, 0.7f, 1f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.55f, 1f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            return button;
        }

        /// <summary>labelKey: tr.txt anahtarı.</summary>
        private Button CreateButton(RectTransform window, string name, string labelKey, Vector2 center)
        {
            var button = CreateSlot(window, name, center);
            ((RectTransform)button.transform).sizeDelta = new Vector2(164f, 24f);
            var text = HudFactory.Label(button.transform, "Label", font, FontSize, TextAnchor.MiddleCenter, Gold);
            Place(text.rectTransform, Vector2.zero, new Vector2(164f, 24f));
            LocalizedText.Set(text, labelKey);
            return button;
        }

        /// <summary>Parşömen üstüne mürekkeple yazı (gölgesiz).</summary>
        /// <summary>Sabit başlık: yazısı tr.txt'den (dil değişince yenilenir).</summary>
        private Text InkKey(RectTransform parent, string name, string key, Color color, TextAnchor alignment,
            Vector2 center, Vector2 size) =>
            LocalizedText.Set(Ink(parent, name, Loc.Get(key), color, alignment, center, size), key);

        private Text Ink(RectTransform parent, string name, string content, Color color, TextAnchor alignment,
            Vector2 center, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = FontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = content;
            Place(text.rectTransform, center, size);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
