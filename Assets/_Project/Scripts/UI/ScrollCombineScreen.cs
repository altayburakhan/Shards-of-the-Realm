using System.Collections.Generic;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Çıkışta açılan parşömen birleştirme ekranı: envanterden 2-3 parşömen seçilir,
    /// etkisi önizlenir, "Birleştir ve Devam" ile sonraki bölüm bu tarifle kurulur.
    /// Arayüzünü kendisi kurar (prefab gerekmez). Buton tıklamaları sahneye kaydedilmediği
    /// için her açılışta (Awake) yeniden bağlanır.
    /// </summary>
    public class ScrollCombineScreen : MonoBehaviour
    {
        public const string CombineLabel = "Birleştir ve Devam";
        public const string SkipLabel = "Parşömensiz Devam";
        public const string EmptySlotLabel = "—";
        public const string HintNoSelection = "Birleştirmek için 2 veya 3 parşömen seç.";
        public const string HintOneMore = "En az bir parşömen daha seç.";
        /// <summary>Kanvasın referans yüksekliği (CanvasScaler 640x360); ekran buna sığmalı.</summary>
        public const float ReferenceHeight = 360f;

        [SerializeField] private DungeonRun run;
        [SerializeField] private Font font;
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform inventoryRow;
        [SerializeField] private Button[] slotButtons = new Button[0];
        [SerializeField] private Text previewText;
        [SerializeField] private Button combineButton;
        [SerializeField] private Button skipButton;

        private readonly List<Button> inventoryButtons = new List<Button>();
        private readonly List<ScrollDefinition> inventoryScrolls = new List<ScrollDefinition>();
        private ScrollSelection selection;

        public bool IsShown => panel != null && panel.activeSelf;
        public ScrollSelection Selection => selection;
        public string PreviewText => previewText != null ? previewText.text : string.Empty;
        public bool CanCombine => combineButton != null && combineButton.interactable;

        /// <summary>Panel içeriğinin istediği toplam yükseklik (dolgu ve boşluklar dahil).</summary>
        public float PreferredContentHeight
        {
            get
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
        }

        /// <summary>Görünür envanter butonları (tür başına bir tane).</summary>
        public int InventoryButtonCount
        {
            get
            {
                var count = 0;
                foreach (var button in inventoryButtons)
                {
                    if (button.gameObject.activeSelf)
                        count++;
                }
                return count;
            }
        }

        public void Bind(DungeonRun dungeonRun, Font labelFont = null)
        {
            if (isActiveAndEnabled && run != null)
                run.ScrollChoiceRequested -= Show;

            run = dungeonRun;
            if (labelFont != null)
                font = labelFont;

            EnsureBuilt();
            Hide();

            if (isActiveAndEnabled && run != null)
                run.ScrollChoiceRequested += Show;
        }

        public void Show()
        {
            if (run == null)
                return;

            EnsureBuilt();
            selection = new ScrollSelection(run.Inventory);
            panel.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        /// <summary>Envanterdeki bir türü yuvaya ekler (envanter butonuna tıklamak).</summary>
        public bool ClickInventory(string scrollId)
        {
            if (!IsShown)
                return false;

            var scroll = inventoryScrolls.Find(s => s.id == scrollId);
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

        private void Awake()
        {
            EnsureBuilt();
            WireStaticButtons();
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

        private void Refresh()
        {
            RefreshInventory();

            for (var i = 0; i < slotButtons.Length; i++)
            {
                var filled = i < selection.Count;
                SetLabel(slotButtons[i], filled ? selection.Items[i].displayName : EmptySlotLabel);
                slotButtons[i].interactable = filled;
            }

            if (selection.Count == 0)
            {
                previewText.text = HintNoSelection;
            }
            else
            {
                var description = ScrollPreview.Describe(run.BaseSettings, selection.Items, run.Synergies);
                if (string.IsNullOrEmpty(description))
                    description = "(ayarlarda değişiklik yok)";
                previewText.text = selection.CanSubmit ? description : description + "\n\n" + HintOneMore;
            }

            combineButton.interactable = selection.CanSubmit;
        }

        private void RefreshInventory()
        {
            inventoryScrolls.Clear();
            var groups = run.Inventory.Grouped();

            for (var i = 0; i < groups.Count; i++)
            {
                var scroll = groups[i].scroll;
                inventoryScrolls.Add(scroll);

                if (i >= inventoryButtons.Count)
                    inventoryButtons.Add(CreateButton(inventoryRow, "Scroll", 120f, 34f));

                var button = inventoryButtons[i];
                button.gameObject.SetActive(true);
                button.name = "Scroll_" + scroll.id;
                SetLabel(button, $"{scroll.displayName}\n×{selection.RemainingOf(scroll)}");
                button.interactable = selection.CanAdd(scroll);

                var id = scroll.id;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => ClickInventory(id));
            }

            for (var i = groups.Count; i < inventoryButtons.Count; i++)
                inventoryButtons[i].gameObject.SetActive(false);
        }

        private void WireStaticButtons()
        {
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

        // ---- Arayüz kurulumu ----

        private void EnsureBuilt()
        {
            if (panel != null)
                return;

            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(transform, false);
            Stretch((RectTransform)panel.transform);
            // Proje lineer renk uzayında: %90 siyah gözle çok açık görünür, bu yüzden %96.
            panel.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.06f, 0.96f);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            // Toplam yükseklik, 360 piksellik referans ekrana sığacak şekilde ayarlandı.
            layout.spacing = 6f;
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            CreateText(panel.transform, "Title", "Parşömenleri Birleştir", 20, 26f);
            CreateText(panel.transform, "InventoryLabel", "Envanter", 12, 16f);
            inventoryRow = CreateRow(panel.transform, "Inventory", 36f);

            CreateText(panel.transform, "SlotsLabel", "Seçilenler (tıkla: geri çıkar)", 12, 16f);
            var slotRow = CreateRow(panel.transform, "Slots", 36f);
            slotButtons = new Button[ScrollInventory.MaxCombine];
            for (var i = 0; i < slotButtons.Length; i++)
                slotButtons[i] = CreateButton(slotRow, "Slot" + i, 120f, 34f);

            previewText = CreateText(panel.transform, "Preview", HintNoSelection, 12, 132f);

            var buttonRow = CreateRow(panel.transform, "Buttons", 32f);
            combineButton = CreateButton(buttonRow, "Combine", 200f, 30f);
            SetLabel(combineButton, CombineLabel);
            skipButton = CreateButton(buttonRow, "Skip", 200f, 30f);
            SetLabel(skipButton, SkipLabel);
        }

        private Text CreateText(Transform parent, string name, string content, int size, float height)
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
            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.preferredWidth = 560f;
            return text;
        }

        private static RectTransform CreateRow(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var row = go.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 10f;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.preferredWidth = 560f;
            return (RectTransform)go.transform;
        }

        private Button CreateButton(Transform parent, string name, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.35f, 0.28f, 0.2f, 1f);
            var element = go.GetComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(go.transform, false);
            Stretch((RectTransform)label.transform);
            var text = label.GetComponent<Text>();
            text.font = font;
            text.fontSize = 12;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return go.GetComponent<Button>();
        }

        private static void SetLabel(Button button, string label) =>
            button.GetComponentInChildren<Text>(true).text = label;

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
