using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Demirci (SHA-100): ortak envanter (malzemeler), saklanan eşyalar (eritme) ve Atölye tek yerde; pencerelerin
    /// tepesindeki sekmelerle aralarında geçilir. Kampta sağ üstteki [Demirci] açar. Ana menüdeki [Demirci] Kamp sahnesini
    /// bu pencere açık yükler (OpenSmithyOnLoad); o zaman kapatınca ana menüye dönülür.
    /// </summary>
    public partial class CampScreen
    {
        public enum SmithyTab
        {
            Materials,
            Items,
            Workshop,
        }

        /// <summary>Ana menü bir sonraki Kamp açılışında Demirci'yi açtırır (bir kez okunur).</summary>
        public static bool OpenSmithyOnLoad { get; set; }

        private const float TabWidth = 200f;
        private const float TabHeight = 32f;
        private const float TabGap = 12f;
        private static readonly Color TabIdleText = new Color(0.62f, 0.6f, 0.57f);

        private bool closeSmithyToMenu;

        public bool IsSmithyOpen => IsMaterialsOpen || IsItemsOpen || IsWorkshopOpen;

        public SmithyTab? OpenSmithyTab =>
            IsMaterialsOpen ? SmithyTab.Materials : IsItemsOpen ? SmithyTab.Items : IsWorkshopOpen ? SmithyTab.Workshop : (SmithyTab?)null;

        private static string TabLabel(SmithyTab tab) => tab switch
        {
            SmithyTab.Materials => Loc.Get("camp.materials_title"),
            SmithyTab.Items => Loc.Get("camp.items"),
            _ => Loc.Get("camp.workshop"),
        };

        /// <summary>Kampta sağ üstte, kasanın altında tek [Demirci] düğmesi.</summary>
        private void BuildSmithyButton(RectTransform root)
        {
            var open = MenuWidgets.FramedButton(root, "Smithy", Loc.Get("camp.smithy"), font, 16, frame, null, PixelScale,
                Vector2.one, new Vector2(-24f, -68f), new Vector2(170f, 38f));
            ((RectTransform)open.transform).pivot = Vector2.one;
            open.onClick.AddListener(() => OpenSmithy(SmithyTab.Materials));
        }

        /// <summary>Pencerenin başlığının yerine üç sekme; bu pencerenin sekmesi altın yazılı, diğerleri soluk.</summary>
        private void BuildSmithyTabs(RectTransform window, Text title, SmithyTab current, float y)
        {
            if (title != null)
                title.gameObject.SetActive(false);
            var tabs = new[] { SmithyTab.Materials, SmithyTab.Items, SmithyTab.Workshop };
            for (var i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                var x = (i - 1) * (TabWidth + TabGap);
                var button = MenuWidgets.FramedButton(window, "Tab" + tab, TabLabel(tab), font, 16, frame, null, PixelScale,
                    new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(TabWidth, TabHeight));
                var label = button.GetComponentInChildren<Text>();
                if (tab == current)
                {
                    if (label != null)
                        label.color = GoldText;
                }
                else
                {
                    if (label != null)
                        label.color = TabIdleText;
                    button.onClick.AddListener(() => OpenSmithy(tab));
                }
            }
        }

        public void OpenSmithy(SmithyTab tab)
        {
            HideSmithyWindows();
            switch (tab)
            {
                case SmithyTab.Materials:
                    OpenMaterials();
                    break;
                case SmithyTab.Items:
                    OpenItems();
                    break;
                default:
                    OpenWorkshop();
                    break;
            }
        }

        /// <summary>Demirci'yi kapatır; ana menüden açıldıysa menüye döner.</summary>
        public void CloseSmithy()
        {
            HideSmithyWindows();
            if (closeSmithyToMenu)
                Back();
        }

        private void HideSmithyWindows()
        {
            foreach (var window in new List<GameObject> { materialsWindow, itemsWindow, workshopWindow })
            {
                if (window != null)
                    window.SetActive(false);
            }
        }

        /// <summary>Awake sonunda: ana menüden Demirci istendiyse açar.</summary>
        private void OpenSmithyIfRequested()
        {
            if (!OpenSmithyOnLoad)
                return;
            OpenSmithyOnLoad = false;
            closeSmithyToMenu = true;
            OpenSmithy(SmithyTab.Materials);
        }
    }
}
