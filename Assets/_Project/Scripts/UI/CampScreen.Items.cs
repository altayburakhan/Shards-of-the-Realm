using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Demirci'nin Eritme Potası istasyonu (saklanan eşyalar ve eritme, SHA-97/103). Arka plan potaya kayar; sağdaki
    /// panelde koşulardan gelen eşyalar tier renkli yuvalarda. Seçilen eşya potanın üstünde süzülür, altında eritince ne
    /// vereceği yazar. [Erit]: eşya potaya düşer, köz saçılır, çıkan malzemeler potanın üstünde yükselir. [Hepsini Erit]
    /// hepsini birden.
    /// </summary>
    public partial class CampScreen
    {
        private const float ItemCell = 56f;
        public const float CruciblePanelWidth = 600f;
        private const float MeltDropSeconds = 0.4f;

        private GameObject itemsPanel;
        private RectTransform itemsContent;
        private Text itemsDetail;
        private Text itemsEmpty;
        private Button meltButton;
        private Button meltAllButton;
        private int selectedItem = -1;
        private readonly List<GameObject> itemViews = new List<GameObject>();
        private RectTransform crucibleItem;
        private Image crucibleIcon;
        private Image crucibleGlow;
        private Text crucibleYield;
        private float meltAt = -10f;
        private float yieldAt = -10f;
        private float crucibleBob;
        private CanvasGroup yieldFade;

        public int StoredItemCount => data?.storedItems?.Count ?? 0;

        private void BuildItems(RectTransform parent)
        {
            var area = HudFactory.Rect(parent, "Crucible", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(area);
            itemsPanel = area.gameObject;

            // Potanın üstündeki eşya ve eritince yükselen yazı (yeri arka planın kaymasına göre her karede).
            crucibleItem = HudFactory.Rect(area, "CrucibleItem", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
            crucibleGlow = HudFactory.Icon(crucibleItem, "Glow", glowSprite, new Vector2(200f, 200f));
            crucibleIcon = HudFactory.Icon(crucibleItem, "Icon", null, new Vector2(88f, 88f));
            crucibleYield = HudFactory.Label(area, "Yield", font, 14, TextAnchor.MiddleCenter, GoldText);
            crucibleYield.supportRichText = true;
            crucibleYield.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(crucibleYield.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 60f));
            crucibleYield.enabled = false;
            yieldFade = crucibleYield.gameObject.AddComponent<CanvasGroup>();
            yieldFade.blocksRaycasts = false;

            var panel = SmithyPanel(area, "ItemsPanel", new Vector2(1f, 0.5f), new Vector2(-24f, PanelCenterOffset.y),
                new Vector2(CruciblePanelWidth, 532f));
            const float pad = 34f;
            var width = CruciblePanelWidth - pad * 2f;

            // Kaydırılabilir ızgara.
            var view = HudFactory.Rect(panel, "View", new Vector2(0.5f, 1f), new Vector2(0f, -pad), new Vector2(width, 290f));
            view.pivot = new Vector2(0.5f, 1f);
            HudFactory.Fill(view, "Back", new Color(0f, 0f, 0f, 0.35f)).raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            itemsContent = HudFactory.Rect(view, "Content", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width, 0f));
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

            itemsEmpty = HudFactory.Label(view, "Empty", font, DetailFontSize, TextAnchor.MiddleCenter, SmithyMuted);
            itemsEmpty.text = Loc.Get("camp.items_empty");
            itemsEmpty.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.Stretch(itemsEmpty.rectTransform);

            itemsDetail = HudFactory.Label(panel, "Detail", font, 13, TextAnchor.MiddleCenter, SmithyInk);
            itemsDetail.supportRichText = true;
            itemsDetail.lineSpacing = 1.4f;
            itemsDetail.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(itemsDetail.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -pad - 300f), new Vector2(width, 64f));

            meltButton = MenuWidgets.FramedButton(panel, "Melt", Loc.Get("camp.melt"), font, 18, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(-125f, 64f), new Vector2(220f, 46f));
            meltButton.onClick.AddListener(MeltSelected);
            meltAllButton = MenuWidgets.FramedButton(panel, "MeltAll", Loc.Get("camp.melt_all"), font, 18, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(125f, 64f), new Vector2(220f, 46f));
            meltAllButton.onClick.AddListener(MeltAll);
            itemsPanel.SetActive(false);
        }

        public void OpenItems()
        {
            data ??= ProgressStore.LoadSettled();
            selectedItem = -1;
            RefreshItems();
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
            ShowOnCrucible(selectedItem >= 0 ? items[selectedItem] : null);
        }

        private void ShowOnCrucible(StoredItem stored)
        {
            var item = stored != null ? EquipmentIndex.Find(stored.id) : null;
            crucibleItem.gameObject.SetActive(item != null);
            if (item == null)
                return;
            crucibleIcon.sprite = EquipmentPickup.IconOf(item);
            var c = EquipmentTiers.ColorOf(item, (EquipmentTier)stored.tier);
            crucibleGlow.color = new Color(c.r, c.g, c.b, 0.6f);
            crucibleIcon.color = Color.white;
            meltAt = -10f;
        }

        private GameObject BuildItemView(int index, StoredItem stored)
        {
            var item = EquipmentIndex.Find(stored.id);
            var tier = (EquipmentTier)stored.tier;
            var cell = HudFactory.Rect(itemsContent, "Item" + index, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ItemCell);
            var back = HudFactory.Fill(cell, "Back", index == selectedItem ? new Color(1f, 0.62f, 0.25f, 0.45f) : new Color(0f, 0f, 0f, 0.4f));
            back.raycastTarget = true;
            var rim = HudFactory.Fill(cell, "Rim", item != null ? EquipmentTiers.ColorOf(item, tier) : Color.gray, 0f);
            rim.raycastTarget = false;
            rim.color = index == selectedItem ? GoldText : new Color(rim.color.r, rim.color.g, rim.color.b, 0.4f);
            HudFactory.Fill(cell, "Inner", new Color(0.06f, 0.04f, 0.04f, 0.95f), 3f).raycastTarget = false;
            var icon = HudFactory.Icon(cell, "Icon", item != null ? EquipmentPickup.IconOf(item) : null, Vector2.one * 40f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() =>
            {
                selectedItem = index;
                SfxPlayer.Play(SfxId.UiClick);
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
            var melting = crucibleItem.gameObject.activeSelf;
            RefreshItems();
            itemsDetail.text = Loc.Format("camp.melted", YieldText(drops));
            if (melting)
            {
                // Eşya ekranda kalsın ve potaya düşsün (RefreshItems gizledi).
                crucibleItem.gameObject.SetActive(true);
                meltAt = Time.unscaledTime;
            }
            else
            {
                MeltSplash();
            }
            ShowYield(drops);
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
            MeltSplash();
            Burst(BackdropPoint(CrucibleSpot), new Color(1f, 0.85f, 0.4f), 40, 460f);
            ShowYield(drops);
        }

        private void ShowYield(IReadOnlyList<MaterialDrop> drops)
        {
            var text = new StringBuilder();
            foreach (var drop in drops)
            {
                if (text.Length > 0)
                    text.Append("  ");
                text.Append('+').Append(drop.Count).Append(' ').Append(CraftMaterials.ColoredName(drop.Material, drop.Tier));
            }
            crucibleYield.text = text.ToString();
            yieldAt = Time.unscaledTime + (crucibleItem.gameObject.activeSelf ? MeltDropSeconds : 0f);
            crucibleYield.enabled = false;
        }

        private void MeltSplash()
        {
            var at = BackdropPoint(CrucibleSpot);
            Burst(at, EmberColor, 36, 380f);
            Shake();
            SfxPlayer.Play(SfxId.EmberBurst);
            PlayBuy();
        }

        /// <summary>Potanın üstündeki eşya süzülür; eritilince potaya düşüp küçülür, sonra köz saçılır ve kazanç yükselir.</summary>
        private void UpdateCrucibleShowcase()
        {
            if (crucibleItem == null || !itemsPanel.activeSelf)
                return;
            crucibleBob += Time.unscaledDeltaTime;
            var pot = BackdropPoint(CrucibleSpot) - ((RectTransform)itemsPanel.transform).anchoredPosition;
            var hover = pot + new Vector2(0f, 96f + Mathf.Sin(crucibleBob * 2f) * 4f);
            if (crucibleItem.gameObject.activeSelf)
            {
                var m = meltAt > 0f ? (Time.unscaledTime - meltAt) / MeltDropSeconds : -1f;
                if (m >= 1f)
                {
                    crucibleItem.gameObject.SetActive(false);
                    crucibleItem.localScale = Vector3.one;
                    meltAt = -10f;
                    MeltSplash();
                }
                else if (m >= 0f)
                {
                    crucibleItem.anchoredPosition = Vector2.Lerp(hover, pot, m * m);
                    crucibleItem.localScale = Vector3.one * (1f - 0.7f * m);
                    crucibleIcon.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.2f), m);
                }
                else
                {
                    crucibleItem.anchoredPosition = hover;
                    crucibleGlow.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(crucibleBob * 3f));
                }
            }

            var y = (Time.unscaledTime - yieldAt) / FloatTextSeconds;
            crucibleYield.enabled = yieldAt > 0f && y >= 0f && y < 1f;
            if (crucibleYield.enabled)
            {
                crucibleYield.rectTransform.anchoredPosition = pot + new Vector2(0f, 70f + y * 70f);
                yieldFade.alpha = y < 0.7f ? 1f : (1f - y) / 0.3f;
            }
        }
    }
}
