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
        public float PreferredContentHeight => UiFactory.PreferredHeight(panel);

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
                UiFactory.SetLabel(slotButtons[i], filled ? selection.Items[i].displayName : EmptySlotLabel);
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
                    inventoryButtons.Add(UiFactory.CreateButton(inventoryRow, "Scroll", font, 12, 120f, 34f));

                var button = inventoryButtons[i];
                button.gameObject.SetActive(true);
                button.name = "Scroll_" + scroll.id;
                UiFactory.SetLabel(button, $"{scroll.displayName}\n×{selection.RemainingOf(scroll)}");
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

        // ---- Arayüz kurulumu (UiFactory ile; ölçüler 360 piksele sığacak şekilde) ----

        private void EnsureBuilt()
        {
            if (panel != null)
                return;

            if (font == null)
                font = UiFactory.DefaultFont();

            // Proje lineer renk uzayında: %90 siyah gözle çok açık görünür, bu yüzden %96.
            panel = UiFactory.CreatePanel(transform, new Color(0.05f, 0.04f, 0.06f, 0.96f), 6f, new RectOffset(16, 16, 8, 8));

            UiFactory.CreateText(panel.transform, "Title", "Parşömenleri Birleştir", font, 20, 560f, 26f);
            UiFactory.CreateText(panel.transform, "InventoryLabel", "Envanter", font, 12, 560f, 16f);
            inventoryRow = UiFactory.CreateRow(panel.transform, "Inventory", 560f, 36f);

            UiFactory.CreateText(panel.transform, "SlotsLabel", "Seçilenler (tıkla: geri çıkar)", font, 12, 560f, 16f);
            var slotRow = UiFactory.CreateRow(panel.transform, "Slots", 560f, 36f);
            slotButtons = new Button[ScrollInventory.MaxCombine];
            for (var i = 0; i < slotButtons.Length; i++)
                slotButtons[i] = UiFactory.CreateButton(slotRow, "Slot" + i, font, 12, 120f, 34f);

            previewText = UiFactory.CreateText(panel.transform, "Preview", HintNoSelection, font, 12, 560f, 132f);

            var buttonRow = UiFactory.CreateRow(panel.transform, "Buttons", 560f, 32f);
            combineButton = UiFactory.CreateButton(buttonRow, "Combine", font, 12, 200f, 30f);
            UiFactory.SetLabel(combineButton, CombineLabel);
            skipButton = UiFactory.CreateButton(buttonRow, "Skip", font, 12, 200f, 30f);
            UiFactory.SetLabel(skipButton, SkipLabel);
        }
    }
}
