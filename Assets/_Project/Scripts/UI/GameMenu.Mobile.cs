using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefondaki (dik) oyun içi menü (SHA-195): pencere değil tam ekran. Üstte altın başlık levhası ve tombul kapatma
    /// düğmesi, altta başparmakla basılan iri sekme çubuğu (açık sekme altın, diğerleri mor). İçerik ikisinin arasında.
    /// Ölçüler InventoryLayout'ta. PC / yatay düzen değişmez.
    /// </summary>
    public partial class GameMenu
    {
        /// <summary>Sanat pikseli başına birim (800 genişlikli düzen; ChunkyArt düğmeleri).</summary>
        private const float MobileArtUnit = 4f;
        /// <summary>Dik düzenin genişliği (Fine birimi).</summary>
        private const float MobileWidth = 800f;
        private static readonly Color MobileBackdrop = new Color(0.035f, 0.024f, 0.06f, 0.94f);

        /// <summary>Menü telefon düzeninde mi kuruldu (kurulurken bakılır; ekran dönerse yeniden kurulur).</summary>
        private bool mobileShell;
        private int mobileLayoutVersion;
        private RectTransform mobileRegion;
        private RectTransform mobileTitlePlate;

        private static InventoryLayout ML => InventoryLayout.Current;

        /// <summary>Tam ekran iskelet: arka plan, başlık, kapatma, sekme çubuğu ve sayfalar (pages, tabButtons).</summary>
        private void BuildMobileShell(RectTransform dim)
        {
            mobileShell = true;
            mobileLayoutVersion = InventoryLayout.Version;
            var layout = ML;
            var backdrop = dim.Find("Dim")?.GetComponent<Image>();
            if (backdrop != null)
                backdrop.color = MobileBackdrop;

            window = HudFactory.Rect(dim, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(window);
            // Kendi dik düzeni var: PortraitCanvases küçültmesin (DoubleSizeArea ile birbirini büyütüyorlardı).
            window.gameObject.AddComponent<PortraitLayoutIgnore>();
            var vignette = HudFactory.Icon(window, "Vignette", MainMenuScreen.VignetteSprite, Vector2.zero);
            vignette.preserveAspect = false;
            vignette.raycastTarget = false;
            vignette.color = new Color(0.02f, 0.01f, 0.05f, 0.8f);
            UiFactory.Stretch(vignette.rectTransform);

            // İç düzen iki kat çözünürlükte (Fine): 800 birim genişlik, boy ekran oranına göre.
            inner = HudFactory.Rect(window, "Fine", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MobileWidth, MobileWidth * 2f));
            inner.localScale = Vector3.one / Fine;
            inner.gameObject.AddComponent<DoubleSizeArea>().Fit();

            var safeTop = MobileSafeInset(Screen.height - Screen.safeArea.yMax);
            var safeBottom = MobileSafeInset(Screen.safeArea.yMin);
            BuildMobileHeader(layout, safeTop);
            BuildMobileNav(layout, safeBottom);

            mobileRegion = HudFactory.Rect(inner, "Region", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mobileRegion.anchorMin = Vector2.zero;
            mobileRegion.anchorMax = Vector2.one;
            mobileRegion.offsetMin = new Vector2(0f, safeBottom + layout.navHeight);
            mobileRegion.offsetMax = new Vector2(0f, -(safeTop + layout.headerHeight));
            // Sekme çubuğu sayfaların önünde (yükselen altın düğme içeriğin kenarına binebilir).
            mobileRegion.SetSiblingIndex(inner.Find("Nav").GetSiblingIndex());

            // Her sayfa bölgenin tam boyunda, içerik genişliğinde; hepsi aynı mobil dilde.
            for (var i = 0; i < TabLabels.Length; i++)
                pages.Add(MobilePage((Tab)i).gameObject);
            BuildMobileInventory((RectTransform)pages[(int)Tab.Inventory].transform);
            BuildMobileMap((RectTransform)pages[(int)Tab.Map].transform);
            BuildMobileSkills((RectTransform)pages[(int)Tab.Skills].transform);
            BuildMobileSettings((RectTransform)pages[(int)Tab.Settings].transform);
        }

        /// <summary>Üst şerit: ortada altın yazılı koyu levha (açık sekmenin adı), sağda yuvarlak mor kapatma düğmesi.</summary>
        private void BuildMobileHeader(InventoryLayout layout, float safeTop)
        {
            var header = HudFactory.Rect(inner, "Header", new Vector2(0.5f, 1f), new Vector2(0f, -safeTop),
                new Vector2(MobileWidth, layout.headerHeight));
            header.pivot = new Vector2(0.5f, 1f);

            mobileTitlePlate = HudFactory.Rect(header, "TitlePlate", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(300f, layout.titleSize + 36f));
            ChunkyArt.Plate(mobileTitlePlate, "Body", MobileArtUnit);
            var title = HudFactory.Label(mobileTitlePlate, "Title", font, layout.titleSize, TextAnchor.MiddleCenter, Color.white);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.raycastTarget = false;
            UiFactory.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(0f, 4f);
            ChunkyArt.StyleText(PixelTextEffect.ApplyGold(title), layout.titleSize);
            LocalizedText.Set(title, TabLabels[0]);
            windowTitle = title;

            var size = layout.closeSize;
            var close = ChunkyArt.MakeButton(header, "Close", new Vector2(1f, 0.5f),
                new Vector2(-layout.sideMargin - size * 0.5f, 0f), Vector2.one * size, ChunkyArt.Violet, true,
                size / ChunkyArt.RoundPixels, out var face);
            var cross = HudFactory.Icon(face, "Cross", ChunkyArt.CrossGlyph, ChunkyArt.CrossPixels * (size / ChunkyArt.RoundPixels) * 0.62f);
            cross.raycastTarget = false;
            cross.rectTransform.anchoredPosition = new Vector2(0f, size * 0.06f);
            // Parmak için geniş dokunma alanı.
            var hit = HudFactory.Fill(close.transform, "Hit", Color.clear);
            hit.raycastTarget = true;
            UiFactory.Stretch(hit.rectTransform);
            hit.rectTransform.offsetMin = -Vector2.one * 24f;
            hit.rectTransform.offsetMax = Vector2.one * 24f;
            hit.transform.SetAsFirstSibling();
            close.onClick.AddListener(Close);

            // Solda simetrik kitap düğmesi: Canavar Ansiklopedisi (SHA-212).
            var book = ChunkyArt.MakeButton(header, "Bestiary", new Vector2(0f, 0.5f),
                new Vector2(layout.sideMargin + size * 0.5f, 0f), Vector2.one * size, ChunkyArt.Violet, true,
                size / ChunkyArt.RoundPixels, out var bookFace);
            var bookIcon = HudFactory.Icon(bookFace, "Icon", Resources.Load<Sprite>(MainMenuScreen.HomeArt + "home_tab_bestiary"),
                Vector2.one * size * 0.72f);
            bookIcon.raycastTarget = false;
            bookIcon.rectTransform.anchoredPosition = new Vector2(0f, size * 0.06f);
            var bookHit = HudFactory.Fill(book.transform, "Hit", Color.clear);
            bookHit.raycastTarget = true;
            UiFactory.Stretch(bookHit.rectTransform);
            bookHit.rectTransform.offsetMin = -Vector2.one * 24f;
            bookHit.rectTransform.offsetMax = Vector2.one * 24f;
            bookHit.transform.SetAsFirstSibling();
            book.onClick.AddListener(() => BestiaryScreen.Open());
        }

        /// <summary>Alt sekme çubuğu: ekranın altına yaslanan koyu levha, üstünde simgeli tombul düğmeler.</summary>
        private void BuildMobileNav(InventoryLayout layout, float safeBottom)
        {
            var nav = HudFactory.Rect(inner, "Nav", new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            nav.anchorMin = Vector2.zero;
            nav.anchorMax = new Vector2(1f, 0f);
            nav.pivot = new Vector2(0.5f, 0f);
            nav.offsetMin = new Vector2(-12f, -12f);
            nav.offsetMax = new Vector2(12f, safeBottom + layout.navHeight);
            ChunkyArt.Plate(nav, "Body", MobileArtUnit);

            var count = TabLabels.Length;
            var step = (MobileWidth - 2f * layout.sideMargin) / count;
            for (var i = 0; i < count; i++)
            {
                var tab = (Tab)i;
                var x = -MobileWidth * 0.5f + layout.sideMargin + step * (i + 0.5f);
                var button = ChunkyArt.MakeButton(nav, "Tab" + tab, new Vector2(0.5f, 0f),
                    new Vector2(x, 12f + safeBottom + layout.navHeight * 0.5f), layout.navButtonSize, ChunkyArt.Violet, false,
                    MobileArtUnit, out var face);
                if (i < barIcons.Length && barIcons[i] != null)
                {
                    var icon = HudFactory.Icon(face, "Icon", barIcons[i], Vector2.one * layout.navIconSize);
                    icon.raycastTarget = false;
                    icon.rectTransform.anchoredPosition = new Vector2(0f, ChunkyArt.LipPixels * MobileArtUnit * 0.5f);
                }
                button.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxId.UiClick);
                    // Açık sekmenin düğmesine tekrar basmak menüyü kapatır: tek elle çarpıya uzanmak gerekmesin.
                    if (CurrentTab == tab)
                        Close();
                    else
                        ShowTab(tab);
                });
                tabButtons.Add(button);
            }
        }

        /// <summary>Açık sekme altın ve yukarıda, diğerleri mor; başlık levhası adı kadar geniş.</summary>
        private void SyncMobileTabs(Tab tab)
        {
            var layout = ML;
            for (var i = 0; i < tabButtons.Count; i++)
            {
                var active = i == (int)tab;
                var root = (RectTransform)tabButtons[i].transform;
                var body = root.Find("Face/Body")?.GetComponent<Image>();
                if (body != null)
                    body.sprite = ChunkyArt.Pill(active ? ChunkyArt.Gold : ChunkyArt.Violet);
                var lift = active ? layout.activeLift : 0f;
                var baseY = 12f + MobileSafeInset(Screen.safeArea.yMin) + layout.navHeight * 0.5f;
                root.anchoredPosition = new Vector2(root.anchoredPosition.x, baseY + lift);
            }
            if (windowTitle != null)
            {
                LocalizedText.Set(windowTitle, TabLabels[(int)tab]);
                if (mobileTitlePlate != null)
                    mobileTitlePlate.sizeDelta = new Vector2(Mathf.Max(260f, windowTitle.preferredWidth + 96f),
                        mobileTitlePlate.sizeDelta.y);
            }
        }

        /// <summary>Inspector'da düzen değiştiyse (Play) menüyü yeniden kurar; açık sekme ve açıklık korunur.</summary>
        private void WatchMobileLayout()
        {
            if (!mobileShell || mobileLayoutVersion == InventoryLayout.Version || !Application.isPlaying)
                return;
            var wasOpen = IsOpen;
            var tab = CurrentTab;
            if (wasOpen)
                Close();
            panel = null;
            EnsureBuilt();
            panel.SetActive(false);
            if (wasOpen)
                Open(tab);
        }

        /// <summary>Ekran pikselini Fine düzen birimine çevirir (tuval ölçeği × iç düzenin yarım ölçeği).</summary>
        private float MobileSafeInset(float pixels)
        {
            var canvas = GetComponentInParent<Canvas>();
            canvas = canvas != null ? canvas.rootCanvas : null;
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            return Mathf.Max(0f, pixels) / scale * Fine;
        }
    }
}
