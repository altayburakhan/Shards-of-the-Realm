using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamptaki saklanan eşyalar ve eritme (crafting 3. adım, SHA-97): [Eşyalar] düğmesi bir pencere açar; koşulardan
    /// gelen eşyalar tier renkli çerçevede ızgarada. Birine tıklanınca adı ve eritince ne vereceği yazar; [Erit] onu,
    /// [Hepsini Erit] hepsini malzemeye çevirir.
    /// </summary>
    public partial class CampScreen
    {
        private const float ItemCell = 56f;
        private GameObject itemsWindow;
        private RectTransform itemsContent;
        private Text itemsDetail;
        private Text itemsEmpty;
        private Button meltButton;
        private Button meltAllButton;
        private int selectedItem = -1;
        private readonly List<GameObject> itemViews = new List<GameObject>();

        public bool IsItemsOpen => itemsWindow != null && itemsWindow.activeSelf;
        public int StoredItemCount => data?.storedItems?.Count ?? 0;

        private void BuildItems(RectTransform root)
        {
            var open = MenuWidgets.FramedButton(root, "Items", Loc.Get("camp.items"), font, 16, frame, null, PixelScale,
                Vector2.one, new Vector2(-24f, -112f), new Vector2(150f, 36f));
            ((RectTransform)open.transform).pivot = Vector2.one;
            open.onClick.AddListener(OpenItems);

            var veil = HudFactory.Rect(root, "ItemsWindow", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(veil);
            itemsWindow = veil.gameObject;
            HudFactory.Fill(veil, "Veil", new Color(0f, 0f, 0f, 0.85f)).raycastTarget = true;
            var window = HudFactory.Rect(veil, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 560f));
            HudFactory.Fill(window, "Dim", new Color(0.04f, 0.03f, 0.06f, 0.95f), 2f);
            if (frame != null)
                HudFactory.Sliced(window, "Frame", frame, false, PixelScale);
            var title = HudFactory.Label(window, "Title", font, 24, TextAnchor.MiddleCenter, GoldText);
            title.text = Loc.Get("camp.items_title");
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(700f, 30f));
            var hint = HudFactory.Label(window, "Hint", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.8f, 0.78f, 0.74f));
            hint.text = Loc.Get("camp.items_hint");
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(880f, 20f));

            // Kaydırılabilir ızgara.
            var view = HudFactory.Rect(window, "View", new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(880f, 300f));
            view.pivot = new Vector2(0.5f, 1f);
            HudFactory.Fill(view, "Back", new Color(1f, 1f, 1f, 0.03f)).raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            itemsContent = HudFactory.Rect(view, "Content", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(880f, 0f));
            itemsContent.pivot = new Vector2(0.5f, 1f);
            var grid = itemsContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = Vector2.one * ItemCell;
            grid.spacing = new Vector2(8f, 8f);
            grid.padding = new RectOffset(10, 10, 10, 10);
            itemsContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = itemsContent;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            itemsEmpty = HudFactory.Label(view, "Empty", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.6f, 0.58f, 0.55f));
            itemsEmpty.text = Loc.Get("camp.items_empty");
            UiFactory.Stretch(itemsEmpty.rectTransform);

            itemsDetail = HudFactory.Label(window, "Detail", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.92f, 0.9f, 0.86f));
            itemsDetail.supportRichText = true;
            itemsDetail.lineSpacing = 1.4f;
            itemsDetail.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(itemsDetail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(880f, 50f));

            meltButton = MenuWidgets.FramedButton(window, "Melt", Loc.Get("camp.melt"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(-230f, 30f), new Vector2(200f, 40f));
            meltButton.onClick.AddListener(MeltSelected);
            meltAllButton = MenuWidgets.FramedButton(window, "MeltAll", Loc.Get("camp.melt_all"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(220f, 40f));
            meltAllButton.onClick.AddListener(MeltAll);
            var close = MenuWidgets.FramedButton(window, "Close", Loc.Get("common.back"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(230f, 30f), new Vector2(200f, 40f));
            close.onClick.AddListener(() => itemsWindow.SetActive(false));
            itemsWindow.SetActive(false);
        }

        public void OpenItems()
        {
            data ??= ProgressStore.LoadSettled();
            selectedItem = -1;
            RefreshItems();
            itemsWindow.SetActive(true);
        }

        private void RefreshItems()
        {
            foreach (var view in itemViews)
                Destroy(view);
            itemViews.Clear();
            var items = data?.storedItems ?? new List<StoredItem>();
            for (var i = 0; i < items.Count; i++)
                itemViews.Add(BuildItemView(i, items[i]));
            itemsEmpty.enabled = items.Count == 0;
            meltAllButton.interactable = items.Count > 0;
            if (selectedItem >= items.Count)
                selectedItem = -1;
            meltButton.interactable = selectedItem >= 0;
            itemsDetail.text = selectedItem >= 0 ? ItemDetail(items[selectedItem]) : Loc.Get("camp.items_pick");
        }

        private GameObject BuildItemView(int index, StoredItem stored)
        {
            var item = EquipmentIndex.Find(stored.id);
            var tier = (EquipmentTier)stored.tier;
            var cell = HudFactory.Rect(itemsContent, "Item" + index, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ItemCell);
            var back = HudFactory.Fill(cell, "Back", index == selectedItem ? new Color(1f, 0.85f, 0.4f, 0.35f) : new Color(0f, 0f, 0f, 0.4f));
            back.raycastTarget = true;
            var rim = HudFactory.Fill(cell, "Rim", item != null ? EquipmentTiers.ColorOf(item, tier) : Color.gray, 0f);
            rim.raycastTarget = false;
            rim.color = new Color(rim.color.r, rim.color.g, rim.color.b, 0.35f);
            HudFactory.Fill(cell, "Inner", new Color(0.05f, 0.04f, 0.07f, 0.95f), 3f).raycastTarget = false;
            var icon = HudFactory.Icon(cell, "Icon", item != null ? EquipmentPickup.IconOf(item) : null, Vector2.one * 40f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                selectedItem = index;
                RefreshItems();
            });
            return cell.gameObject;
        }

        /// <summary>Seçili eşyanın adı (tier renginde) ve eritince çıkanlar.</summary>
        public static string ItemDetail(StoredItem stored)
        {
            var item = EquipmentIndex.Find(stored.id);
            if (item == null)
                return stored.id;
            var tier = (EquipmentTier)stored.tier;
            var name = EquipmentTiers.Colored(item.Name, item.hasTiers ? tier : EquipmentTier.Orange);
            return name + "\n" + Loc.Format("camp.melt_gives", YieldText(ItemStash.MeltYield(item, tier, stored.level)));
        }

        public static string YieldText(IReadOnlyList<MaterialDrop> drops)
        {
            var text = new StringBuilder();
            foreach (var drop in drops)
            {
                if (text.Length > 0)
                    text.Append(", ");
                text.Append(drop.Count).Append(' ').Append(CraftMaterials.ColoredName(drop.Material, drop.Tier));
            }
            return text.Length > 0 ? text.ToString() : "-";
        }

        private void PlayBuy()
        {
            if (audioSource != null && buySound != null)
                audioSource.PlayOneShot(buySound, Core.Audio.AudioPrefs.Effects);
        }

        public void MeltSelected()
        {
            if (data == null || selectedItem < 0)
                return;
            var drops = ItemStash.Melt(data, selectedItem);
            ProgressStore.Save(data);
            selectedItem = -1;
            RefreshItems();
            itemsDetail.text = Loc.Format("camp.melted", YieldText(drops));
            PlayBuy();
        }

        public void MeltAll()
        {
            if (data?.storedItems == null || data.storedItems.Count == 0)
                return;
            var total = new Dictionary<(CraftMaterial, EquipmentTier), int>();
            while (data.storedItems.Count > 0)
                foreach (var drop in ItemStash.Melt(data, 0))
                    total[(drop.Material, drop.Tier)] = (total.TryGetValue((drop.Material, drop.Tier), out var n) ? n : 0) + drop.Count;
            ProgressStore.Save(data);
            selectedItem = -1;
            RefreshItems();
            var drops = new List<MaterialDrop>();
            foreach (var pair in total)
                drops.Add(new MaterialDrop(pair.Key.Item1, pair.Key.Item2, pair.Value));
            itemsDetail.text = Loc.Format("camp.melted", YieldText(drops));
            PlayBuy();
        }
    }
}
