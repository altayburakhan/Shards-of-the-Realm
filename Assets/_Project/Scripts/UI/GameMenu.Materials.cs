using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Envanterin Çanta sütununda ikinci sekme: Malzemeler (SHA-118). Ortak kalıcı envanterdeki 18 malzeme çantayla aynı
    /// kutularda (6x3): simge, köşede toplam adet, bu koşuda toplanan yeşil "+2"; kutunun rengi elde olan en yüksek tier.
    /// Hiç olmayan soluk. Üstüne gelince ayrıntısı: ad, tier tier miktarlar, bu koşuda toplanan. Altta bu koşunun özeti.
    /// </summary>
    public partial class GameMenu
    {
        /// <summary>Malzeme kutularının kimlikleri buradan başlar (parşömenler ScrollIdStart..bunun altı).</summary>
        public const int MaterialIdStart = 300;
        private const float BagTabGap = 28f;

        private static readonly Color GainColor = new Color(0.55f, 0.9f, 0.45f);

        private GameObject bagView;
        private GameObject materialsView;
        private bool showingMaterials;
        private readonly List<(Text label, Image underline)> bagTabs = new List<(Text, Image)>();
        private readonly InventorySlot[] materialSlots = new InventorySlot[CraftMaterials.Count];
        private readonly Text[] materialCounts = new Text[CraftMaterials.Count];
        private readonly Text[] materialGains = new Text[CraftMaterials.Count];
        private Text runMaterials;
        private ProgressData materialData;
        /// <summary>Bu koşuda toplananlar; yeni koşuda sıfırlanır.</summary>
        private readonly Dictionary<CraftMaterial, int> gainedThisRun = new Dictionary<CraftMaterial, int>();
        private DungeonRun watchedRun;

        private static bool IsMaterial(int id) => id >= MaterialIdStart && id < MaterialIdStart + CraftMaterials.Count;

        /// <summary>Çanta sütununun başlığı: "Çanta  Malzemeler" sekmeleri (seçili olan altın, altı çizgili).</summary>
        private void BuildBagTabs(RectTransform column)
        {
            InventoryStyle.Header(column, 26f);
            var x = 16f;
            foreach (var key in new[] { "gamemenu.section.bag", "gamemenu.section.materials" })
            {
                var materials = bagTabs.Count == 1;
                var label = HudFactory.Label(column, materials ? "TabMaterials" : "TabBag", font, BodySize, TextAnchor.MiddleLeft,
                    SectionColor);
                LocalizedText.Set(label, key);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var width = Mathf.Ceil(label.preferredWidth) + 8f;
                Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(x, -12f), new Vector2(width, 22f));
                label.raycastTarget = true;
                var underline = HudFactory.Fill(label.rectTransform, "Underline", TitleColor);
                var line = underline.rectTransform;
                line.anchorMin = Vector2.zero;
                line.anchorMax = new Vector2(1f, 0f);
                line.offsetMin = new Vector2(0f, -2f);
                line.offsetMax = new Vector2(-8f, 0f);
                var button = label.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => ShowBagPage(materials));
                bagTabs.Add((label, underline));
                x += width + BagTabGap;
            }
        }

        /// <summary>Malzemeler görünümü: çanta ızgarasıyla aynı yerde 6x3 kutu, altında bu koşunun özeti ve not.</summary>
        private void BuildMaterialsView(RectTransform column, float width)
        {
            var view = HudFactory.Rect(column, "MaterialsView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(view);
            materialsView = view.gameObject;
            var columns = EquipmentBag.Columns;
            var gridWidth = columns * (CellSize + CellGap) - CellGap;
            var left = (width - gridWidth) / 2f;
            for (var i = 0; i < CraftMaterials.Count; i++)
            {
                var material = (CraftMaterial)i;
                var slot = CreateSlot(view, "Material_" + CraftMaterials.Key(material), MaterialIdStart + i, new Vector2(0f, 1f),
                    new Vector2(left + (i % columns) * (CellSize + CellGap), -40f - (i / columns) * (CellSize + CellGap)),
                    CellSize, null);
                slot.Icon.sprite = CraftMaterials.Icon(material);
                slot.Icon.enabled = slot.Icon.sprite != null;
                slot.Icon.rectTransform.sizeDelta = Vector2.one * CellSize * IconScale;
                materialSlots[i] = slot;
                materialCounts[i] = Badge(slot.Rect, "Count", TextAnchor.LowerRight, TitleColor);
                materialGains[i] = Badge(slot.Rect, "Gain", TextAnchor.UpperRight, GainColor);
            }

            var rows = (CraftMaterials.Count + columns - 1) / columns;
            var summaryTop = -40f - rows * (CellSize + CellGap) - 6f;
            ColumnTitle(view, "gamemenu.section.run_materials", summaryTop);
            runMaterials = HudFactory.Label(view, "RunMaterials", font, BodySize, TextAnchor.UpperLeft, BodyColor);
            runMaterials.supportRichText = true;
            Place(runMaterials.rectTransform, new Vector2(0f, 1f), new Vector2(left, summaryTop - 32f), new Vector2(gridWidth, 16f));

            var hint = HudFactory.Label(view, "Hint", font, BodySize, TextAnchor.LowerLeft, DimText);
            hint.lineSpacing = 1.4f;
            LocalizedText.Set(hint, "gamemenu.materials_hint");
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(left, 12f), new Vector2(gridWidth, 30f));
            materialsView.SetActive(false);
        }

        /// <summary>Kutunun köşesinde küçük sayı (parşömendeki "x2" gibi).</summary>
        private Text Badge(RectTransform slot, string name, TextAnchor anchor, Color color)
        {
            var badge = HudFactory.Label(slot, name, font, BodySize, anchor, color);
            badge.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiFactory.Stretch(badge.rectTransform);
            badge.rectTransform.offsetMin = new Vector2(5f, 4f);
            badge.rectTransform.offsetMax = new Vector2(-5f, -3f);
            return badge;
        }

        /// <summary>Çanta sütununda çantayı ya da malzemeleri gösterir.</summary>
        public void ShowBagPage(bool materials)
        {
            showingMaterials = materials;
            if (bagView != null)
                bagView.SetActive(!materials);
            if (materialsView != null)
                materialsView.SetActive(materials);
            if (bagCount != null)
                bagCount.enabled = !materials;
            for (var i = 0; i < bagTabs.Count; i++)
            {
                var active = (i == 1) == materials;
                bagTabs[i].label.color = active ? TitleColor : DimText;
                bagTabs[i].underline.enabled = active;
            }
            if (materials)
                RefreshMaterials();
            // Açık ayrıntı kutusu gizlenen sayfanın kutusuna aitti.
            ShowTip(-1);
        }

        /// <summary>Miktarları kayıttan okur (menü açıkken oyun durur; okuma sekme açılınca bir kez).</summary>
        private void RefreshMaterials()
        {
            if (!showingMaterials)
                return;
            materialData = ProgressStore.Load();
            for (var i = 0; i < CraftMaterials.Count; i++)
            {
                var material = (CraftMaterial)i;
                var slot = materialSlots[i];
                var total = materialData.MaterialTotal(CraftMaterials.Key(material));
                var best = HighestTier(material);
                Color? rarity = best.HasValue ? InventoryStyle.RarityOf(true, EquipmentTiers.ColorOf(best.Value)) : (Color?)null;
                slot.Rarity.enabled = rarity.HasValue;
                if (rarity.HasValue)
                    slot.Rarity.color = new Color(rarity.Value.r, rarity.Value.g, rarity.Value.b, InventoryStyle.RarityAlpha);
                slot.EdgeColor = InventoryStyle.EdgeFor(rarity);
                slot.Frame.color = slot.CurrentEdge(0f);
                slot.Icon.color = total > 0 ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                materialCounts[i].text = total > 0 ? Loc.Number(total) : string.Empty;
                var gained = GainedThisRun(material);
                materialGains[i].text = gained > 0 ? Loc.Format("gamemenu.material_gained", gained) : string.Empty;
            }
            var sum = 0;
            foreach (var pair in gainedThisRun)
                sum += pair.Value;
            runMaterials.text = sum > 0
                ? Loc.Format("gamemenu.run_materials", sum)
                : Colored(Loc.Get("gamemenu.run_materials_none"), DimText);
        }

        private int GainedThisRun(CraftMaterial material) => gainedThisRun.TryGetValue(material, out var n) ? n : 0;

        /// <summary>Elde olan en yüksek tier (hiç yoksa null).</summary>
        private EquipmentTier? HighestTier(CraftMaterial material)
        {
            var key = CraftMaterials.Key(material);
            for (var tier = (int)EquipmentTier.Orange; tier >= 0; tier--)
                if (materialData != null && materialData.MaterialCount(key, tier) > 0)
                    return (EquipmentTier)tier;
            return null;
        }

        private InventorySlot MaterialView(int id) => IsMaterial(id) ? materialSlots[id - MaterialIdStart] : null;

        /// <summary>Malzemenin ayrıntısı: ad (en yüksek tier renginde), toplam, tier tier miktarlar, bu koşuda toplanan.</summary>
        private bool FillMaterialTip(int id)
        {
            if (!IsMaterial(id) || !showingMaterials)
                return false;
            var material = (CraftMaterial)(id - MaterialIdStart);
            var key = CraftMaterials.Key(material);
            var total = materialData != null ? materialData.MaterialTotal(key) : 0;
            var best = HighestTier(material);
            Color? rarity = best.HasValue ? InventoryStyle.RarityOf(true, EquipmentTiers.ColorOf(best.Value)) : (Color?)null;
            TipHeader(CraftMaterials.Icon(material), null, rarity, CraftMaterials.Name(material),
                best.HasValue ? EquipmentTiers.ColorOf(best.Value) : TitleColor,
                Colored(Loc.Get("gamemenu.material"), DimText) + "  " + Colored(Loc.Format("gamemenu.material_total", total), TitleColor));
            if (total > 0)
            {
                for (var tier = 0; tier <= (int)EquipmentTier.Orange; tier++)
                {
                    var n = materialData.MaterialCount(key, tier);
                    if (n > 0)
                        Paragraph(tipBody, EquipmentTiers.Colored(
                            Loc.Format("gamemenu.material_tier", EquipmentTiers.NameOf((EquipmentTier)tier), n), (EquipmentTier)tier), BodyColor);
                }
            }
            else
                Paragraph(tipBody, Loc.Get("gamemenu.material_none"), DimText);
            var gained = GainedThisRun(material);
            if (gained > 0)
                Paragraph(tipBody, Colored(Loc.Format("gamemenu.material_run", gained), GainColor), GainColor);
            return true;
        }

        private void WatchMaterials()
        {
            MaterialCollector.Gained -= OnMaterialGained;
            MaterialCollector.Gained += OnMaterialGained;
            if (watchedRun == run)
                return;
            if (watchedRun != null)
                watchedRun.RoomStarted -= OnRunRoomStarted;
            watchedRun = run;
            if (watchedRun != null)
                watchedRun.RoomStarted += OnRunRoomStarted;
        }

        private void UnwatchMaterials()
        {
            MaterialCollector.Gained -= OnMaterialGained;
            if (watchedRun != null)
                watchedRun.RoomStarted -= OnRunRoomStarted;
            watchedRun = null;
        }

        private void OnMaterialGained(MaterialDrop drop) =>
            gainedThisRun[drop.Material] = GainedThisRun(drop.Material) + drop.Count;

        private void OnRunRoomStarted(int roomIndex, int totalRooms)
        {
            if (roomIndex == 0)
                gainedThisRun.Clear();
        }
    }
}
