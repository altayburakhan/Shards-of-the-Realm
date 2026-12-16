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
    /// Demirci'nin Malzeme Rafı istasyonu (ortak envanter, SHA-96/103). Arka plan rafa kayar; soldaki panelde 18 malzeme
    /// yuvası: simge, ad ve tier renginde miktarlar (■3 ■1). Hiç olmayan soluk.
    /// </summary>
    public partial class CampScreen
    {
        public const float ShelfPanelWidth = 860f;
        private const int ShelfColumns = 3;
        private const float ShelfCellHeight = 76f;

        private GameObject materialsPanel;
        private readonly List<(CraftMaterial material, Image icon, Text name, Text counts)> materialCells =
            new List<(CraftMaterial, Image, Text, Text)>();

        private void BuildMaterials(RectTransform parent)
        {
            var area = HudFactory.Rect(parent, "Shelf", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(area);
            materialsPanel = area.gameObject;
            var panel = SmithyPanel(area, "MaterialsPanel", new Vector2(0f, 0.5f), new Vector2(24f, PanelCenterOffset.y),
                new Vector2(ShelfPanelWidth, 532f));
            const float pad = 34f;
            var cellW = (ShelfPanelWidth - pad * 2f) / ShelfColumns;
            for (var i = 0; i < CraftMaterials.Count; i++)
            {
                var material = (CraftMaterial)i;
                var x = pad + (i % ShelfColumns) * cellW;
                var y = -pad - (i / ShelfColumns) * ShelfCellHeight;
                var cell = HudFactory.Rect(panel, "Cell_" + CraftMaterials.Key(material), new Vector2(0f, 1f),
                    new Vector2(x + 2f, y), new Vector2(cellW - 6f, ShelfCellHeight - 6f));
                cell.pivot = new Vector2(0f, 1f);
                MakeMaterialCellTappable(cell, HudFactory.Fill(cell, "Back", new Color(0f, 0f, 0f, 0.3f)), material);
                var slot = HudFactory.Rect(cell, "Slot", new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(54f, 54f));
                HudFactory.Fill(slot, "Back", new Color(0f, 0f, 0f, 0.55f));
                if (frame != null)
                    HudFactory.Sliced(slot, "Frame", frame, false, PixelScale);
                var icon = HudFactory.Icon(slot, "Icon", CraftMaterials.Icon(material), new Vector2(40f, 40f));
                var name = HudFactory.Label(cell, "Name", font, 16, TextAnchor.LowerLeft, SmithyInk);
                name.text = CraftMaterials.Name(material);
                Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(70f, 10f), new Vector2(cellW - 80f, 20f));
                name.rectTransform.pivot = new Vector2(0f, 0.5f);
                var counts = HudFactory.Label(cell, "Counts", font, 16, TextAnchor.UpperLeft, Color.white);
                counts.supportRichText = true;
                Place(counts.rectTransform, new Vector2(0f, 0.5f), new Vector2(70f, -10f), new Vector2(cellW - 80f, 20f));
                counts.rectTransform.pivot = new Vector2(0f, 0.5f);
                materialCells.Add((material, icon, name, counts));
            }
            // Adlar hep aynı boyda: hepsi 16'ya sığmıyorsa (Rünbilimci Nişanı) hepsi 12.
            var nameSize = 16;
            foreach (var cell in materialCells)
                if (cell.name.preferredWidth > cellW - 80f)
                    nameSize = 12;
            foreach (var cell in materialCells)
                cell.name.fontSize = nameSize;
            materialsPanel.SetActive(false);
        }

        public void OpenMaterials()
        {
            data ??= ProgressStore.LoadSettled();
            foreach (var (material, icon, name, counts) in materialCells)
            {
                var key = CraftMaterials.Key(material);
                var any = data.MaterialTotal(key) > 0;
                // Hiç yoksa soluk "0" (tire bir şey anlatmıyordu).
                counts.text = any ? CountsText(data, key) : "<color=#6b625a>0</color>";
                icon.color = any ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                name.color = any ? SmithyInk : SmithyMuted;
            }
        }

        /// <summary>Tier renginde miktarlar ("■3 ■1"); hiç yoksa "-".</summary>
        public static string CountsText(ProgressData progress, string key)
        {
            var text = new StringBuilder();
            for (var tier = 0; tier <= (int)EquipmentTier.Orange; tier++)
            {
                var n = progress != null ? progress.MaterialCount(key, tier) : 0;
                if (n <= 0)
                    continue;
                if (text.Length > 0)
                    text.Append("  ");
                text.Append(EquipmentTiers.Colored("■" + n, (EquipmentTier)tier));
            }
            return text.Length > 0 ? text.ToString() : "-";
        }
    }
}
