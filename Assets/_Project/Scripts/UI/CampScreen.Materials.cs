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
    /// Kamptaki ortak envanter (crafting 2. adım): kasanın altındaki [Malzemeler] düğmesi bir pencere açar; 18 malzeme
    /// simgesi, adı ve tier renginde miktarları (■3 ■1). Hiç olmayan soluk.
    /// </summary>
    public partial class CampScreen
    {
        private GameObject materialsWindow;
        private readonly List<(CraftMaterial material, Image icon, Text name, Text counts)> materialCells =
            new List<(CraftMaterial, Image, Text, Text)>();

        public bool IsMaterialsOpen => materialsWindow != null && materialsWindow.activeSelf;

        private void BuildMaterials(RectTransform root)
        {
            var open = MenuWidgets.FramedButton(root, "Materials", Loc.Get("camp.materials"), font, 16, frame, null, PixelScale,
                Vector2.one, new Vector2(-24f, -68f), new Vector2(150f, 36f));
            ((RectTransform)open.transform).pivot = Vector2.one;
            open.onClick.AddListener(OpenMaterials);

            var veil = HudFactory.Rect(root, "MaterialsWindow", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(veil);
            materialsWindow = veil.gameObject;
            HudFactory.Fill(veil, "Veil", new Color(0f, 0f, 0f, 0.85f)).raycastTarget = true;
            var window = HudFactory.Rect(veil, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 560f));
            HudFactory.Fill(window, "Dim", new Color(0.04f, 0.03f, 0.06f, 0.95f), 2f);
            if (frame != null)
                HudFactory.Sliced(window, "Frame", frame, false, PixelScale);
            var title = HudFactory.Label(window, "Title", font, 24, TextAnchor.MiddleCenter, GoldText);
            title.text = Loc.Get("camp.materials_title");
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(700f, 30f));
            var hint = HudFactory.Label(window, "Hint", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.8f, 0.78f, 0.74f));
            hint.text = Loc.Get("camp.materials_hint");
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(880f, 20f));

            const int columns = 3;
            const float cellW = 300f, cellH = 66f, top = -84f;
            for (var i = 0; i < CraftMaterials.Count; i++)
            {
                var material = (CraftMaterial)i;
                var x = (i % columns - 1) * (cellW + 6f);
                var y = top - (i / columns) * cellH;
                var cell = HudFactory.Rect(window, "Cell_" + CraftMaterials.Key(material), new Vector2(0.5f, 1f),
                    new Vector2(x, y), new Vector2(cellW, cellH - 6f));
                cell.pivot = new Vector2(0.5f, 1f);
                HudFactory.Fill(cell, "Back", new Color(1f, 1f, 1f, 0.04f));
                var icon = HudFactory.Icon(cell, "Icon", CraftMaterials.Icon(material), new Vector2(48f, 48f));
                Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(48f, 48f));
                var name = HudFactory.Label(cell, "Name", font, DetailFontSize, TextAnchor.LowerLeft, new Color(0.92f, 0.9f, 0.86f));
                name.text = CraftMaterials.Name(material);
                Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(88f, 9f), new Vector2(206f, 20f));
                name.rectTransform.pivot = new Vector2(0f, 0.5f);
                var counts = HudFactory.Label(cell, "Counts", font, DetailFontSize, TextAnchor.UpperLeft, Color.white);
                counts.supportRichText = true;
                Place(counts.rectTransform, new Vector2(0f, 0.5f), new Vector2(88f, -11f), new Vector2(206f, 20f));
                counts.rectTransform.pivot = new Vector2(0f, 0.5f);
                materialCells.Add((material, icon, name, counts));
            }

            var close = MenuWidgets.FramedButton(window, "Close", Loc.Get("common.back"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(200f, 40f));
            close.onClick.AddListener(() => materialsWindow.SetActive(false));
            materialsWindow.SetActive(false);
        }

        public void OpenMaterials()
        {
            data ??= ProgressStore.LoadSettled();
            foreach (var (material, icon, name, counts) in materialCells)
            {
                var key = CraftMaterials.Key(material);
                counts.text = CountsText(data, key);
                var any = data.MaterialTotal(key) > 0;
                icon.color = any ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                name.color = any ? new Color(0.92f, 0.9f, 0.86f) : new Color(0.55f, 0.53f, 0.5f);
            }
            materialsWindow.SetActive(true);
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
