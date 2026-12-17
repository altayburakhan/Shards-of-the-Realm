using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefon ana ekranında Bölge sayfası (SHA-269). Ana ekranın ortası iki sayfa: Bölge (açılışta) ve yana kaydırınca
    /// Sınıf. Bölgeler gökte süzülen diyar kırıkları gibi alt alta dizilir: ilk bölge en altta, sonraki üstünde; aşağı
    /// kaydırınca yukarıdaki bölge iner. Kilitli bölge sisli ve kristal mühürlüdür (çizimde), dokununca sarsılır. Açık bölgeye
    /// dokununca seçilir (Regions.Select) ve koşu o bölgede başlar. Sayfa değiştirmek için iki elmas işaret de dokunulabilir.
    /// Çizimler Resources/MainMenu/Home/region_&lt;id&gt;.png ve region_locked.png (160 piksel, PixelLab).
    /// </summary>
    public partial class MainMenuScreen
    {
        /// <summary>Ada çiziminin bir pikseli bu kadar tuval birimi (en çok; kısa ekranda küçülür).</summary>
        public const float RegionIslandScale = 2.5f;
        /// <summary>Bir bölgenin sayfadaki yüksekliği, sayfa yüksekliğinin bu oranı: üstteki bölgenin ucu görünür.</summary>
        private const float RegionCardShare = 0.8f;
        private const float PageSlideSpeed = 5f;
        /// <summary>Bırakılan liste bu hızın (tuval birimi/sn) altına inince en yakın bölgeye oturur (SHA-281).</summary>
        private const float RegionSnapVelocity = 600f;
        private const float RegionSnapSharpness = 10f;
        /// <summary>Ortadaki bölge dışındakiler bu ölçüye küçülür ve kararır: odaktaki ada belirgin.</summary>
        private const float RegionSideScale = 0.78f;
        private const float RegionSideDim = 0.5f;
        private static readonly Color RegionGlowColor = new Color(0.62f, 0.45f, 1f);
        private static readonly Color LockedIslandColor = new Color(0.75f, 0.72f, 0.82f, 1f);

        private sealed class RegionCard
        {
            public int Index;
            public bool Unlocked;
            public RectTransform Root;
            public RectTransform Island;
            public Image IslandImage;
            public Image Glow;
            public RectTransform Plate;
            public float Shake;
        }

        private RectTransform regionPage;
        private RectTransform regionContent;
        private ScrollRect regionScroll;
        private HomeSwipe regionSwipe;
        private int regionFocus = -1;
        private CanvasGroup regionGroup;
        private CanvasGroup classGroup;
        private Vector2 classPageRest;
        private readonly List<RegionCard> regionCards = new List<RegionCard>();
        private readonly Image[] pagePips = new Image[2];
        private int homePage;
        private float pagePos;
        private float regionLayoutHeight = -1f;

        /// <summary>0: Bölge sayfası, 1: Sınıf sayfası.</summary>
        public int HomePage => homePage;

        private void BuildRegionPage()
        {
            classPageRest = stageContent.anchoredPosition;
            classGroup = stageContent.gameObject.AddComponent<CanvasGroup>();

            regionPage = HudFactory.Rect(stage, "Regions", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(regionPage);
            regionGroup = regionPage.gameObject.AddComponent<CanvasGroup>();
            regionPage.gameObject.AddComponent<RectMask2D>();
            var touch = HudFactory.Fill(regionPage, "Touch", Color.clear);
            touch.raycastTarget = true;
            UiFactory.Stretch(touch.rectTransform);

            regionContent = HudFactory.Rect(regionPage, "Content", new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            regionContent.anchorMin = new Vector2(0f, 0f);
            regionContent.anchorMax = new Vector2(1f, 0f);
            regionContent.pivot = new Vector2(0.5f, 0f);
            regionScroll = regionPage.gameObject.AddComponent<ScrollRect>();
            regionScroll.content = regionContent;
            regionScroll.viewport = regionPage;
            regionScroll.horizontal = false;
            regionScroll.movementType = ScrollRect.MovementType.Elastic;
            regionScroll.scrollSensitivity = 30f;
            // Yatay kaydırma sayfayı değiştirir (ScrollRect yalnız dikeyi kullanır; ikisi aynı olayları alır).
            regionSwipe = regionPage.gameObject.AddComponent<HomeSwipe>();
            regionSwipe.Swiped = _ => ToggleHomePage();

            var data = ProgressStore.LoadSettled();
            // Bilinen bölgeler ve en üstte bir kilitli kırık: sırada hep bir keşfedilmemiş yer olsun.
            for (var i = 0; i <= Regions.All.Length; i++)
                regionCards.Add(BuildRegionCard(i, i < Regions.All.Length && Regions.IsUnlocked(data, i)));
            BuildPagePips();
            RefreshRegionSelection();
            homePage = 0;
            pagePos = 0f;
        }

        private RegionCard BuildRegionCard(int index, bool unlocked)
        {
            var card = new RegionCard { Index = index, Unlocked = unlocked };
            card.Root = HudFactory.Rect(regionContent, "Region_" + index, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            card.Glow = HudFactory.Icon(card.Root, "Glow", HomeGlow, Vector2.one * 300f);
            card.Glow.preserveAspect = false;
            card.Glow.raycastTarget = false;
            var art = unlocked ? HomeSprite("region_" + Regions.All[index].Id) : HomeSprite("region_locked");
            var island = HudFactory.Icon(card.Root, "Island", art, Vector2.one * 160f * RegionIslandScale);
            island.raycastTarget = true;
            island.color = unlocked ? Color.white : LockedIslandColor;
            card.Island = island.rectTransform;
            card.IslandImage = island;
            var button = island.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => OnRegionTapped(card));

            if (unlocked)
            {
                var plateSprite = HomeSprite("home_plate");
                var plateSize = plateSprite != null ? plateSprite.rect.size * KitScale : new Vector2(290f, 82f);
                var plate = HudFactory.Icon(card.Root, "Plate", plateSprite, plateSize);
                plate.raycastTarget = false;
                card.Plate = plate.rectTransform;
                var name = HudFactory.Label(card.Plate, "Name", font, 28, TextAnchor.MiddleCenter, Color.white);
                name.raycastTarget = false;
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiFactory.Stretch(name.rectTransform);
                name.rectTransform.offsetMin = new Vector2(0f, 4f);
                name.text = Regions.All[index].Name;
                PixelTextEffect.ApplyGold(name).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            }
            return card;
        }

        /// <summary>Sayfa işareti: sahnenin üstünde iki küçük elmas; dolu olan açık sayfa. Dokununca o sayfaya geçer.</summary>
        private void BuildPagePips()
        {
            for (var i = 0; i < pagePips.Length; i++)
            {
                var page = i;
                var hit = HudFactory.Rect(stage, "PagePip" + i, new Vector2(0.5f, 1f), new Vector2((i - 0.5f) * 44f, -6f),
                    Vector2.one * 40f);
                var area = HudFactory.Fill(hit, "Hit", Color.clear);
                area.raycastTarget = true;
                UiFactory.Stretch(area.rectTransform);
                var pip = HudFactory.Fill(hit, "Pip", Color.white);
                pip.raycastTarget = false;
                Center(pip.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 14f);
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var button = hit.gameObject.AddComponent<Button>();
                button.targetGraphic = area;
                button.onClick.AddListener(() => ShowHomePage(page));
                pagePips[i] = pip;
            }
        }

        private void ToggleHomePage() => ShowHomePage(1 - homePage);

        public void ShowHomePage(int page)
        {
            page = Mathf.Clamp(page, 0, 1);
            if (page == homePage)
                return;
            homePage = page;
            SfxPlayer.Play(SfxId.UiClick);
        }

        private void OnRegionTapped(RegionCard card)
        {
            if (!card.Unlocked)
            {
                card.Shake = 1f;
                SfxPlayer.Play(SfxId.UiError);
                return;
            }
            SfxPlayer.Play(SfxId.UiClick);
            Regions.Select(Regions.All[card.Index].Id);
            RefreshRegionSelection();
            // Dokunulan ada ortaya kayar.
            regionFocus = card.Index;
        }

        private void RefreshRegionSelection()
        {
            var selected = Regions.Selected;
            foreach (var card in regionCards)
            {
                var chosen = card.Unlocked && Regions.All[card.Index] == selected;
                card.Glow.color = WithAlpha(RegionGlowColor, chosen ? 0.5f : card.Unlocked ? 0.2f : 0.08f);
            }
        }

        /// <summary>Kartları sayfa yüksekliğine göre dizer (yükseklik değişince); seçili bölge görünür olsun diye kaydırır.</summary>
        private void LayoutRegions()
        {
            var height = regionPage.rect.height;
            if (height <= 1f || Mathf.Abs(height - regionLayoutHeight) < 0.5f)
                return;
            regionLayoutHeight = height;
            var cardHeight = height * RegionCardShare;
            var pad = (height - cardHeight) * 0.5f;
            var count = regionCards.Count;
            var contentHeight = count * cardHeight + pad * 2f;
            regionContent.sizeDelta = new Vector2(0f, contentHeight);
            var plateHeight = regionCards[0].Plate != null ? regionCards[0].Plate.sizeDelta.y : 0f;
            var islandSize = Mathf.Min(160f * RegionIslandScale, cardHeight - plateHeight);
            foreach (var card in regionCards)
            {
                card.Root.sizeDelta = new Vector2(regionPage.rect.width, cardHeight);
                card.Root.anchoredPosition = new Vector2(0f, pad + card.Index * cardHeight);
                card.Root.pivot = new Vector2(0.5f, 0f);
                card.Island.sizeDelta = Vector2.one * islandSize;
                card.Glow.rectTransform.sizeDelta = new Vector2(islandSize * 1.1f, islandSize * 0.9f);
                card.Glow.rectTransform.anchoredPosition = new Vector2(0f, plateHeight * 0.5f);
                if (card.Plate != null)
                    card.Plate.anchoredPosition = new Vector2(0f, -cardHeight * 0.5f + plateHeight * 0.5f);
            }
            var selected = Regions.IndexOf(Regions.Selected.Id);
            var scrollable = contentHeight - height;
            regionScroll.verticalNormalizedPosition = scrollable > 0f ? Mathf.Clamp01(selected * cardHeight / scrollable) : 0f;
        }

        /// <summary>Sayfalar kayar; adalar ayrı ritimlerle süzülür, kilitli ada dokununca sarsılır.</summary>
        private void UpdateRegions(float time)
        {
            if (regionPage == null)
                return;
            LayoutRegions();
            var delta = Time.unscaledDeltaTime;
            pagePos = Mathf.MoveTowards(pagePos, homePage, delta * PageSlideSpeed);
            var slide = Mathf.SmoothStep(0f, 1f, pagePos);
            var width = stage.rect.width;
            regionPage.offsetMin = new Vector2(-slide * width, regionPage.offsetMin.y);
            regionPage.offsetMax = new Vector2(-slide * width, regionPage.offsetMax.y);
            stageContent.anchoredPosition = classPageRest + new Vector2((1f - slide) * width, 0f);
            regionGroup.alpha = 1f - slide;
            regionGroup.blocksRaycasts = homePage == 0;
            classGroup.alpha = slide;
            classGroup.blocksRaycasts = homePage == 1;
            for (var i = 0; i < pagePips.Length; i++)
                pagePips[i].color = i == homePage ? PixelTextEffect.GoldTop : new Color(0.55f, 0.5f, 0.68f, 0.7f);

            var focus = SnapRegions(delta);
            var plateHeight = regionCards[0].Plate != null ? regionCards[0].Plate.sizeDelta.y : 0f;
            foreach (var card in regionCards)
            {
                card.Shake = Mathf.MoveTowards(card.Shake, 0f, delta * 2.5f);
                var bob = Mathf.Sin(time * 0.9f + card.Index * 1.7f) * 7f;
                var shake = Mathf.Sin(time * 60f) * 12f * card.Shake;
                card.Island.anchoredPosition = new Vector2(shake, plateHeight * 0.5f + bob);
                card.Glow.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(time * 0.7f + card.Index));
                // Odaktaki ada tam boy ve aydınlık; uzaklaştıkça küçülür ve kararır.
                var near = 1f - Mathf.Clamp01(Mathf.Abs(card.Index - focus));
                card.Root.localScale = Vector3.one * Mathf.Lerp(RegionSideScale, 1f, near);
                var light = Mathf.Lerp(RegionSideDim, 1f, near);
                var baseColor = card.Unlocked ? Color.white : LockedIslandColor;
                card.IslandImage.color = new Color(baseColor.r * light, baseColor.g * light, baseColor.b * light, 1f);
            }
        }

        /// <summary>
        /// Parmak bırakınca ve kayma yavaşlayınca liste en yakın bölgeye oturur; oturduğu açık bölge seçilir (SHA-281).
        /// Dönen değer: ortadaki konum (bölge sırası cinsinden, kesirli).
        /// </summary>
        private float SnapRegions(float delta)
        {
            var steps = regionCards.Count - 1;
            if (steps <= 0)
                return 0f;
            var position = regionScroll.verticalNormalizedPosition * steps;
            if (regionSwipe != null && regionSwipe.Dragging)
            {
                regionFocus = -1;
                return position;
            }
            if (regionFocus < 0)
            {
                if (Mathf.Abs(regionScroll.velocity.y) > RegionSnapVelocity)
                    return position;
                regionFocus = Mathf.Clamp(Mathf.RoundToInt(position), 0, steps);
            }
            regionScroll.velocity = Vector2.zero;
            var next = Mathf.Lerp(position, regionFocus, 1f - Mathf.Exp(-RegionSnapSharpness * delta));
            if (Mathf.Abs(next - regionFocus) < 0.002f)
                next = regionFocus;
            if (Mathf.Abs(next - position) > 0.0001f)
                regionScroll.verticalNormalizedPosition = next / steps;
            if (next == regionFocus)
                FocusRegion(regionFocus);
            return next;
        }

        /// <summary>Ortaya oturan açık bölge seçilir (zaten seçiliyse bir şey olmaz).</summary>
        private void FocusRegion(int index)
        {
            if (index < 0 || index >= regionCards.Count || !regionCards[index].Unlocked)
                return;
            var id = Regions.All[index].Id;
            if (Regions.Selected.Id == id)
                return;
            Regions.Select(id);
            RefreshRegionSelection();
            SfxPlayer.Play(SfxId.UiClick);
        }
    }
}
