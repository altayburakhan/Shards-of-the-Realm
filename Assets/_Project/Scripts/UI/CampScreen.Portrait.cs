using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda (dik ekran) Kamp: sade ve akıcı; ekranda yalnızca iki düğme (geri, Al). Yukarıdan aşağı:
    /// - Üst çubuk: geri oku, "Kamp · Sınıf", altın sayacı (sayarak azalır, alınca "-40" yükselir).
    /// - Altında sessiz satır: solda küçük kristal tableti amblemi, sağda soluk "Sıfırla" yazısı.
    /// - Ağaç: büyük yuvalar, açılışta alttan üste sırayla belirir. Alınabilenin köşesinde altın; seçili yuva altın.
    /// - Dokunmak satın almaz, seçer. Alttaki kart (yeni seçimde yumuşakça geçer, boyu kayarak değişir): simge, ad, seviye
    ///   kutucukları, etki (şimdi → sonra), kilit ya da eksik altın. Kartın alt kenarına oturan "Al [altın] fiyat";
    ///   kilitli, altın yetmez ya da son seviyedeyse kapalıdır. Başla yok: Kamp ana ekrandan açılır, geri dönünce orada.
    /// Çizimler ana ekranın diliyle (Kırık Hilal; Resources/CampMobile, sayaç ve oklar MainMenu/Home).
    /// </summary>
    public partial class CampScreen
    {
        public const string PortraitArt = "CampMobile/";
        private const string HomeArt = "MainMenu/Home/";
        private const float PortraitShade = 0.5f;
        /// <summary>
        /// Ağaç tek gövde (SHA-185): bir sırada en çok iki yuva, ortanın iki yanında PortraitPairOffset uzakta; yalnız
        /// aşağı-yukarı kaydırılır (SkillTreeView.ScrollMode). Sırada az yuva olduğu için yuvalar ve simgeler iri.
        /// </summary>
        private const float PortraitPairOffset = 150f;
        private const float PortraitRowStep = 250f;
        /// <summary>Yuva çizimi (34 piksel) 4 katı; simge 32 piksellik çizimin 3 katı.</summary>
        private const float SocketScale = 4f;
        private const float PortraitNodeSize = 136f;
        private const float PortraitIconSize = 96f;
        /// <summary>Seviye taşı: 9 piksellik çizimin 3 katı.</summary>
        private const float PortraitPip = PipPixels * 3f;
        private const float PortraitBadge = 40f;
        private const float CardScale = 3.5f;
        /// <summary>
        /// Kart çiziminin ortasındaki kafes deseni 22 pikselde bir tekrar eder: uzun açıklama ve kilit yazısı sığmazsa kart
        /// yukarı doğru bir ya da iki desen boyu uzar (döşenir). Üst kenar (mücevherli) 22, alt 20, yanlar 14 piksel.
        /// </summary>
        private const float CardTilePixels = 22f;
        private static readonly Vector4 CardBorder = new Vector4(14f, 20f, 14f, 22f);
        private const int CardMaxTiles = 2;
        /// <summary>Yazının altında, alt kenarın üstünde kalan pay.</summary>
        private const float CardBottomPad = 44f;
        private const float BuyScale = 2.5f;
        private const float KitScale = 2f;
        private const float BottomMargin = 40f;
        /// <summary>Al düğmesi kartın alt kenarına bu kadar biner (kartla tek parça görünür).</summary>
        private const float BuyOverlap = 30f;
        private const float TopReserve = 206f;
        // Akıcılık: kart geçişi, boy kayması, sayaç, açılışta yuvaların belirişi, "-fiyat" yazısı.
        private const float CardFadeSeconds = 0.2f;
        private const float CardSlide = 14f;
        private const float CardResizeSpeed = 16f;
        private const float BankCountSeconds = 0.45f;
        private const float IntroDelay = 0.25f;
        private const float IntroRowDelay = 0.09f;
        private const float IntroNodeSeconds = 0.32f;
        private const float SpendSeconds = 0.9f;
        private const float ToastSeconds = 3.5f;
        private static readonly Color CardText = new Color(0.9f, 0.88f, 0.96f);
        private static readonly Color PipEmpty = new Color(0.36f, 0.32f, 0.46f, 1f);

        private bool portrait;
        private Node selected;
        /// <summary>Kartın anlattığı tablet (yoksa boş: kart seçili gelişimi anlatır).</summary>
        private string shownTablet;
        private bool tabletShown => !string.IsNullOrEmpty(shownTablet);
        /// <summary>Dikey ekranda tablet yazısı yalnız sayı ("2/3"): ad karta dokununca görünür.</summary>
        private bool portraitTabletLabels;
        private Sprite socketSprite;
        private Sprite socketSelectedSprite;
        private RectTransform cardRect;
        private float cardBaseHeight;
        private Image cardIcon;
        private Text cardName;
        private RectTransform cardPips;
        private Text cardEffect;
        private Text cardState;
        private Button buyButton;
        private RectTransform buyRect;
        private Text buyWord;
        private Image buyCoin;
        /// <summary>Tamamlanan gelişimde yazı yerine yeşil onay (SHA-186).</summary>
        private Image buyCheck;
        private Text buyPrice;
        private RectTransform cardContent;
        private CanvasGroup cardGroup;
        private float cardTargetHeight;
        private float cardShownAt = -10f;
        private object cardSubject;
        private CanvasGroup treeGroup;
        private float introStart;
        private float shownBank = -1f;
        private float bankFrom;
        private float bankChangedAt = -10f;
        private int bankTarget;
        private Text spendLabel;
        private float spentAt = -10f;
        private CanvasGroup toastGroup;
        private string toastShown;
        private float toastUntil;

        public bool IsPortraitLayout => portrait;
        public MetaUpgradeDefinition SelectedUpgrade => selected?.Upgrade;
        public Button BuyButton => buyButton;
        public string CardTitle => cardName != null ? cardName.text : string.Empty;
        public string CardState => cardState != null ? cardState.text : string.Empty;

        private static Sprite Art(string path) => Resources.Load<Sprite>(path);

        private void BuildPortrait(RectTransform root)
        {
            socketSprite = Art(PortraitArt + "camp_socket");
            socketSelectedSprite = Art(PortraitArt + "camp_socket_selected");

            // Çentik ve alt çubuk payı.
            var area = HudFactory.Rect(root, "Portrait", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(area);
            var safe = Screen.safeArea;
            var canvas = root.GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            area.offsetMin = new Vector2(0f, safe.yMin / scale);
            area.offsetMax = new Vector2(0f, -(Screen.height - safe.yMax) / scale);

            BuildPortraitTopBar(area);
            var buyTop = BuildBuyButton(area, BottomMargin);
            var cardTop = BuildCard(area, buyTop - BuyOverlap);
            // Düğme kartın önünde.
            buyRect.SetAsLastSibling();
            BuildToast(area, cardTop);

            var viewport = HudFactory.Rect(area, "TreeView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            viewport.offsetMin = new Vector2(0f, cardTop + 40f);
            viewport.offsetMax = new Vector2(0f, -TopReserve);
            BuildTree(viewport);
            treeGroup = tree.gameObject.AddComponent<CanvasGroup>();
            treeGroup.alpha = 0f;
            introStart = Time.unscaledTime + IntroDelay;
            // Kart, düğme ve toast ağacın önünde.
            viewport.SetSiblingIndex(1);

            var first = FirstPick();
            SelectNode(first, false);
            var view = viewport.GetComponent<SkillTreeView>();
            if (view != null && first != null)
                view.Focus = first.Rect;
            bankTarget = data != null ? data.bank : 0;
            shownBank = bankTarget;
        }

        private void BuildPortraitTopBar(RectTransform area)
        {
            var arrow = Art(HomeArt + "home_arrow_left");
            var arrowSize = arrow != null ? arrow.rect.size * KitScale : new Vector2(90f, 86f);
            var back = HudFactory.Rect(area, "Back", new Vector2(0f, 1f), new Vector2(20f, -20f), arrowSize);
            back.pivot = new Vector2(0f, 1f);
            var backArt = HudFactory.Icon(back, "Art", arrow, arrowSize);
            backArt.raycastTarget = true;
            var backButton = back.gameObject.AddComponent<Button>();
            backButton.targetGraphic = backArt;
            backButton.onClick.AddListener(Back);

            var chip = Art(HomeArt + "home_chip");
            var chipSize = chip != null ? chip.rect.size * KitScale : new Vector2(218f, 58f);
            var bank = HudFactory.Rect(area, "Bank", Vector2.one, new Vector2(-20f, -34f), chipSize);
            bank.pivot = Vector2.one;
            HudFactory.Icon(bank, "Frame", chip, chipSize).rectTransform.anchoredPosition = Vector2.zero;
            var coinIcon = HudFactory.Icon(bank, "Coin", Art(HomeArt + "home_coin") ?? coin, Vector2.one * 44f);
            Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), Vector2.one * 44f);
            bankLabel = HudFactory.Label(bank, "Amount", font, 24, TextAnchor.MiddleRight, GoldText);
            Place(bankLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 2f), new Vector2(chipSize.x - 84f, chipSize.y));
            PixelTextEffect.Apply(bankLabel);

            var title = HudFactory.Label(area, "Title", UiFonts.Title, 40, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            title.text = Loc.Format("camp.title", ClassName(ClassCatalog.SelectedClassId));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(-10f, -36f), new Vector2(400f, 56f));

            // "-40": alınca altının altında yükselip söner.
            spendLabel = HudFactory.Label(bank, "Spend", font, 24, TextAnchor.MiddleRight, CantAfford);
            spendLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            spendLabel.raycastTarget = false;
            Place(spendLabel.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, -30f), new Vector2(160f, 30f));
            PixelTextEffect.Apply(spendLabel);
            spendLabel.enabled = false;

            // Sessiz ikinci sıra: solda küçük tablet amblemi (dokununca kart anlatır), sağda soluk Sıfırla yazısı.
            // Tabletler yan yana küçük amblem, altında yalnız sayı ("2/3"); tek tabletse sayı yanında.
            tabletViews.Clear();
            portraitTabletLabels = true;
            var views = TabletArts();
            for (var v = 0; v < views.Count; v++)
            {
                var view = views[v];
                const float size = 64f;
                var box = HudFactory.Rect(area, "Tablet_" + view.Id, new Vector2(0f, 1f), new Vector2(28f + v * (size + 14f), -124f),
                    new Vector2(size, size));
                box.pivot = new Vector2(0f, 1f);
                var empty = HudFactory.Icon(box, "Empty", view.Empty, Vector2.one * size);
                empty.raycastTarget = true;
                view.Images = new Image[view.Pieces.Length];
                for (var i = 0; i < view.Images.Length; i++)
                    view.Images[i] = HudFactory.Icon(box, "Piece" + i, view.Pieces[i], Vector2.one * size);
                var single = views.Count == 1;
                view.Label = HudFactory.Label(box, "Label", font, single ? 17 : 15,
                    single ? TextAnchor.MiddleLeft : TextAnchor.UpperCenter, new Color(0.85f, 0.75f, 0.5f));
                view.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                view.Label.raycastTarget = false;
                if (single)
                {
                    Place(view.Label.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(64f, 30f));
                    view.Label.rectTransform.pivot = new Vector2(0f, 0.5f);
                    view.Label.rectTransform.anchoredPosition = new Vector2(8f, 0f);
                }
                else
                {
                    Place(view.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(size + 14f, 22f));
                    view.Label.rectTransform.pivot = new Vector2(0.5f, 1f);
                }
                PixelTextEffect.Apply(view.Label);
                var tabletButton = box.gameObject.AddComponent<Button>();
                tabletButton.targetGraphic = empty;
                tabletButton.transition = Selectable.Transition.None;
                var id = view.Id;
                tabletButton.onClick.AddListener(() => ShowTabletCard(id));
                tabletViews.Add(view);
            }

            var reset = HudFactory.Rect(area, "Reset", Vector2.one, new Vector2(-28f, -134f), new Vector2(220f, 44f));
            reset.pivot = Vector2.one;
            var resetHit = HudFactory.Fill(reset, "Hit", Color.clear);
            resetHit.raycastTarget = true;
            var resetLabel = HudFactory.Label(reset, "Label", font, 17, TextAnchor.MiddleRight, new Color(0.62f, 0.58f, 0.7f));
            resetLabel.text = ResetLabel;
            resetLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            resetLabel.raycastTarget = false;
            UiFactory.Stretch(resetLabel.rectTransform);
            PixelTextEffect.Apply(resetLabel);
            var resetButton = reset.gameObject.AddComponent<Button>();
            resetButton.targetGraphic = resetLabel;
            resetButton.onClick.AddListener(AskReset);
        }

        /// <summary>En altta, kartın alt kenarına oturan "Al [altın] fiyat"; üst kenarının yüksekliğini döner.</summary>
        private float BuildBuyButton(RectTransform area, float below)
        {
            var art = Art(PortraitArt + "camp_buy");
            var size = art != null ? art.rect.size * BuyScale : new Vector2(250f, 103f);
            buyRect = HudFactory.Rect(area, "Buy", new Vector2(0.5f, 0f), new Vector2(0f, below + size.y / 2f), size);
            buyRect.pivot = new Vector2(0.5f, 0.5f);
            var face = HudFactory.Icon(buyRect, "Face", art, size);
            face.rectTransform.anchoredPosition = Vector2.zero;
            face.raycastTarget = true;
            buyButton = buyRect.gameObject.AddComponent<Button>();
            buyButton.targetGraphic = face;
            var colors = buyButton.colors;
            colors.pressedColor = new Color(0.78f, 0.72f, 0.9f, 1f);
            colors.disabledColor = new Color(0.5f, 0.48f, 0.56f, 1f);
            buyButton.colors = colors;
            buyWord = HudFactory.Label(buyRect, "Word", font, 24, TextAnchor.MiddleCenter, Color.white);
            buyWord.horizontalOverflow = HorizontalWrapMode.Overflow;
            buyWord.raycastTarget = false;
            Place(buyWord.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(120f, 40f));
            buyWord.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            PixelTextEffect.Apply(buyWord).OutlineColor = new Color(0.08f, 0.03f, 0.14f, 1f);
            buyCoin = HudFactory.Icon(buyRect, "Coin", Art(HomeArt + "home_coin") ?? coin, Vector2.one * 26f);
            buyCoin.raycastTarget = false;
            buyPrice = HudFactory.Label(buyRect, "Price", font, 24, TextAnchor.MiddleLeft, GoldText);
            buyPrice.horizontalOverflow = HorizontalWrapMode.Overflow;
            buyPrice.raycastTarget = false;
            Place(buyPrice.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 40f));
            buyPrice.rectTransform.pivot = new Vector2(0f, 0.5f);
            PixelTextEffect.Apply(buyPrice).OutlineColor = new Color(0.08f, 0.03f, 0.14f, 1f);
            var checkSize = new Vector2(CheckPattern[0].Length, CheckPattern.Length) * 5f;
            buyCheck = HudFactory.Icon(buyRect, "Check", CheckSprite, checkSize);
            buyCheck.raycastTarget = false;
            buyCheck.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            buyCheck.enabled = false;
            buyButton.onClick.AddListener(BuySelected);
            return below + size.y;
        }

        /// <summary>Seçili gelişimin kartı; üst kenarının yüksekliğini döner.</summary>
        private float BuildCard(RectTransform area, float below)
        {
            var art = Art(PortraitArt + "camp_card");
            var size = (art != null ? art.rect.size : new Vector2(206f, 64f)) * CardScale;
            cardBaseHeight = size.y;
            var card = HudFactory.Rect(area, "Card", new Vector2(0.5f, 0f), new Vector2(0f, below), size);
            card.pivot = new Vector2(0.5f, 0f);
            cardRect = card;
            cardTargetHeight = size.y;
            if (art != null)
            {
                var tiled = Sprite.Create(art.texture, art.textureRect, new Vector2(0.5f, 0.5f), art.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect, CardBorder);
                tiled.name = art.name + "_tiled";
                HudFactory.Sliced(card, "Face", tiled, true, CardScale);
            }
            // İçerik ayrı katmanda: yeni seçimde söner ve kayarak gelir.
            cardContent = HudFactory.Rect(card, "Content", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(cardContent);
            cardGroup = cardContent.gameObject.AddComponent<CanvasGroup>();
            cardGroup.blocksRaycasts = false;

            var socketSize = (socketSelectedSprite != null ? socketSelectedSprite.rect.size : new Vector2(36f, 37f)) * 3f;
            var socket = HudFactory.Icon(cardContent, "Socket", socketSelectedSprite, socketSize);
            Place(socket.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -60f), socketSize);
            cardIcon = HudFactory.Icon(socket.rectTransform, "Icon", null, Vector2.one * 64f);
            cardIcon.rectTransform.anchoredPosition = new Vector2(0f, 0f);

            const float left = 182f;
            var width = size.x - left - 56f;
            cardName = HudFactory.Label(cardContent, "Name", font, 24, TextAnchor.MiddleLeft, GoldText);
            cardName.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(cardName.rectTransform, new Vector2(0f, 1f), new Vector2(left, -62f), new Vector2(width - 140f, 38f));
            PixelTextEffect.Apply(cardName);

            // Seviye kutucukları ad satırının sağında; etki ve durum alt alta, yazının boyuna göre (RefreshCard).
            cardPips = HudFactory.Rect(cardContent, "Pips", Vector2.one, new Vector2(-48f, -81f), new Vector2(width, 16f));
            cardPips.pivot = new Vector2(1f, 0.5f);

            cardEffect = HudFactory.Label(cardContent, "Effect", font, 17, TextAnchor.UpperLeft, CardText);
            cardEffect.supportRichText = true;
            cardEffect.horizontalOverflow = HorizontalWrapMode.Wrap;
            cardEffect.verticalOverflow = VerticalWrapMode.Overflow;
            Place(cardEffect.rectTransform, new Vector2(0f, 1f), new Vector2(left, -108f), new Vector2(width, 50f));
            PixelTextEffect.Apply(cardEffect);

            cardState = HudFactory.Label(cardContent, "State", font, 15, TextAnchor.UpperLeft, CardText);
            cardState.supportRichText = true;
            cardState.horizontalOverflow = HorizontalWrapMode.Wrap;
            cardState.verticalOverflow = VerticalWrapMode.Overflow;
            Place(cardState.rectTransform, new Vector2(0f, 1f), new Vector2(left, -130f), new Vector2(width, 44f));
            PixelTextEffect.Apply(cardState);
            return below + size.y + CardMaxTiles * CardTilePixels * CardScale;
        }

        /// <summary>Kartın üstünde kısa bildirim (sıfırlama sonucu gibi); birkaç saniye görünür.</summary>
        private void BuildToast(RectTransform area, float above)
        {
            var rect = HudFactory.Rect(area, "Toast", new Vector2(0.5f, 0f), new Vector2(0f, above + 26f), new Vector2(740f, 48f));
            toastGroup = rect.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.alpha = 0f;
            detail = HudFactory.Label(rect, "Text", font, 18, TextAnchor.MiddleCenter, CardText);
            detail.supportRichText = true;
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.Stretch(detail.rectTransform);
            PixelTextEffect.Apply(detail).OutlineColor = new Color(0.04f, 0.02f, 0.08f, 1f);
            detail.text = string.Empty;
            toastShown = string.Empty;
        }

        /// <summary>Dik ekranda yuva: dokunmak seçer (satın almaz). Alınabilenin köşesinde altın, altında seviye kutucukları.</summary>
        private Node BuildPortraitNode(MetaUpgradeDefinition upgrade, Vector2 position)
        {
            var size = socketSprite != null ? socketSprite.rect.size * SocketScale : Vector2.one * PortraitNodeSize;
            var rect = HudFactory.Rect(tree, "Node_" + upgrade.id, new Vector2(0.5f, 0.5f), position, size);
            var node = new Node { Upgrade = upgrade, Rect = rect };
            node.Frame = HudFactory.Icon(rect, "Socket", socketSprite, size);
            node.Frame.rectTransform.anchoredPosition = Vector2.zero;
            node.Frame.raycastTarget = true;
            node.Icon = HudFactory.Icon(rect, "Icon", upgrade.icon, Vector2.one * PortraitIconSize);
            node.Icon.rectTransform.anchoredPosition = new Vector2(0f, 2f);

            // Seviye taşları yuvanın altında hafif bir yay çizer (CampScreen.Pips).
            node.Pips = new Image[upgrade.MaxLevel];
            for (var i = 0; i < node.Pips.Length; i++)
                node.Pips[i] = MakePip(rect, i, node.Pips.Length, PortraitPip, 1f, -22f, PipArc);

            node.Badge = HudFactory.Icon(rect, "Badge", Art(HomeArt + "home_coin") ?? coin, Vector2.one * PortraitBadge);
            Place(node.Badge.rectTransform, Vector2.one, new Vector2(8f, 6f), Vector2.one * PortraitBadge);
            node.Badge.raycastTarget = false;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = node.Frame;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SelectNode(node, true));
            return node;
        }

        /// <summary>Açılışta seçilen: açık ucun en üstündeki alınabilen gelişim, yoksa açık olan, yoksa dolmuş, yoksa ilk.</summary>
        private Node FirstPick()
        {
            if (nodes.Count == 0)
                return null;
            // Açık ucun en üstündeki (SHA-185: ağaç yukarı uzar, açılış oraya odaklanır).
            Node Highest(NodeState state)
            {
                Node best = null;
                foreach (var n in nodes)
                    if (StateOf(n.Upgrade, data) == state && (best == null || n.Upgrade.tier > best.Upgrade.tier))
                        best = n;
                return best;
            }
            return Highest(NodeState.Affordable) ?? Highest(NodeState.TooExpensive) ?? Highest(NodeState.Maxed) ?? nodes[0];
        }

        public void SelectNode(MetaUpgradeDefinition upgrade) => SelectNode(nodes.Find(n => n.Upgrade == upgrade), true);

        private void SelectNode(Node node, bool sound)
        {
            selected = node;
            shownTablet = null;
            if (sound)
                SfxPlayer.Play(SfxId.UiClick);
            if (node != null)
                node.PunchedAt = Time.unscaledTime;
            RefreshCard();
        }

        private void BuySelected()
        {
            if (selected != null)
                TryBuy(selected.Upgrade);
        }

        /// <summary>Tablete dokununca kart onu anlatır: parçalar, hikâye, açtığı güç.</summary>
        private void ShowTabletCard(string tablet)
        {
            selected = null;
            shownTablet = tablet;
            SfxPlayer.Play(SfxId.UiClick);
            RefreshCard();
        }

        /// <summary>Tabletin oyuk çizimi (kartın simgesi).</summary>
        private Sprite TabletSprite(string tablet)
        {
            foreach (var view in tabletViews)
            {
                if (view.Id == tablet)
                    return view.Empty;
            }
            return tabletEmpty;
        }

        /// <summary>Yuvaların durumu (seçili altın yuva, alınabilende altın) ve alttaki kart.</summary>
        private void RefreshCard()
        {
            if (cardName == null)
                return;
            // Başka bir şey gösterilecekse içerik yeniden belirir (alımda aynı kart yerinde kalır).
            var subject = tabletShown ? (object)TabletSprite(shownTablet) : selected;
            if (!ReferenceEquals(subject, cardSubject))
            {
                cardSubject = subject;
                cardShownAt = Time.unscaledTime;
            }
            foreach (var node in nodes)
            {
                var isSelected = node == selected;
                node.Frame.sprite = isSelected && socketSelectedSprite != null ? socketSelectedSprite : socketSprite;
                var state = StateOf(node.Upgrade, data);
                var dim = state == NodeState.Locked ? 0.45f : 1f;
                node.Frame.color = isSelected ? Color.white
                    : state == NodeState.Maxed ? new Color(1f, 0.9f, 0.6f, 1f) : new Color(dim, dim, dim + 0.05f, 1f);
                node.Icon.color = state == NodeState.Locked ? new Color(0.45f, 0.42f, 0.5f, 0.75f) : Color.white;
                if (node.Badge != null)
                    node.Badge.enabled = state == NodeState.Affordable;
                var level = MetaShop.LevelOf(node.Upgrade, data);
                for (var i = 0; i < node.Pips.Length; i++)
                    SetPip(node.Pips[i], i, level, node.Pips.Length);
            }

            if (tabletShown)
            {
                var count = data != null ? data.ShardCount(shownTablet) : 0;
                cardIcon.sprite = TabletSprite(shownTablet);
                cardIcon.enabled = cardIcon.sprite != null;
                cardName.text = Loc.Get(CrystalShards.NameKey(shownTablet));
                SetCardPips(count, CrystalShards.PiecesPerTablet);
                cardEffect.text = Loc.Get(CrystalShards.LoreKey(shownTablet));
                var reward = Loc.Get(CrystalShards.RewardNameKey(shownTablet));
                cardState.text = count >= CrystalShards.PiecesPerTablet
                    ? Colored(Loc.Format("shard.unlocked", reward), AffordHex)
                    : Colored(Loc.Format("camp.tablet_reward", reward), MutedHex);
                buyRect.gameObject.SetActive(false);
                StackCard();
                return;
            }

            buyRect.gameObject.SetActive(true);
            if (selected == null)
            {
                cardIcon.enabled = false;
                cardName.text = string.Empty;
                cardEffect.text = string.Empty;
                cardState.text = string.Empty;
                SetCardPips(0, 0);
                SetBuy(false, Loc.Get("camp.buy"), -1);
                StackCard();
                return;
            }

            var upgrade = selected.Upgrade;
            var current = MetaShop.LevelOf(upgrade, data);
            var stateNow = StateOf(upgrade, data);
            cardIcon.sprite = upgrade.icon;
            cardIcon.enabled = upgrade.icon != null;
            cardIcon.color = stateNow == NodeState.Locked ? new Color(0.55f, 0.52f, 0.6f, 1f) : Color.white;
            cardName.text = upgrade.Name;
            SetCardPips(current, upgrade.MaxLevel);
            switch (stateNow)
            {
                case NodeState.Locked:
                    cardEffect.text = Loc.Format("camp.per_level", upgrade.Describe());
                    cardState.text = Colored(LockText(upgrade), MutedHex);
                    SetBuy(false, Loc.Get("camp.locked_short"), -1);
                    break;
                case NodeState.Maxed:
                    cardEffect.text = EffectAt(upgrade, current);
                    cardState.text = Colored(Loc.Get("camp.max_level"), GoldHex);
                    SetBuy(false, string.Empty, -1);
                    buyCheck.enabled = true;
                    break;
                default:
                    var cost = MetaShop.NextCost(upgrade, data);
                    cardEffect.text = current > 0
                        ? EffectAt(upgrade, current) + "  →  " + Colored(EffectAt(upgrade, current + 1), AffordHex)
                        : Colored(EffectAt(upgrade, current + 1), AffordHex);
                    cardState.text = stateNow == NodeState.Affordable
                        ? string.Empty
                        : Colored(Loc.Format("camp.need_gold", cost - data.bank), CantAffordHex);
                    SetBuy(stateNow == NodeState.Affordable, Loc.Get("camp.buy"), cost);
                    break;
            }
            StackCard();
        }

        private void SetCardPips(int filled, int total)
        {
            for (var i = cardPips.childCount - 1; i >= 0; i--)
                Destroy(cardPips.GetChild(i).gameObject);
            const float size = PipPixels * 3f;
            for (var i = 0; i < total; i++)
            {
                var pip = HudFactory.Icon(cardPips, "Pip" + i, PipEmptySprite, Vector2.one * size);
                pip.raycastTarget = false;
                SetPip(pip, i, filled, total);
                Place(pip.rectTransform, new Vector2(1f, 0.5f), new Vector2(-(total - 1 - i) * (size + 1f), 0f), Vector2.one * size);
            }
        }

        /// <summary>Durum satırı etkinin hemen altında (etki bir ya da iki satır).</summary>
        private void StackCard()
        {
            var effectHeight = string.IsNullOrEmpty(cardEffect.text) ? 0f : cardEffect.preferredHeight;
            var effect = cardEffect.rectTransform;
            effect.sizeDelta = new Vector2(effect.sizeDelta.x, effectHeight);
            var state = cardState.rectTransform;
            state.anchoredPosition = new Vector2(state.anchoredPosition.x, effect.anchoredPosition.y - effectHeight - 8f);
            var stateHeight = string.IsNullOrEmpty(cardState.text) ? 0f : cardState.preferredHeight;
            state.sizeDelta = new Vector2(state.sizeDelta.x, stateHeight);
            // Yazının bittiği yer (kartın üstünden) sığmıyorsa kart desen boyu uzar.
            var needed = -state.anchoredPosition.y + stateHeight + CardBottomPad;
            var tile = CardTilePixels * CardScale;
            var tiles = Mathf.Clamp(Mathf.CeilToInt((needed - cardBaseHeight) / tile - 0.01f), 0, CardMaxTiles);
            cardTargetHeight = cardBaseHeight + tiles * tile;
        }

        /// <summary>"Al [altın] 120" ya da tek kelime (Kilitli; tamamlanınca onay işareti); fiyat varsa yazı ile altın yan yana ortalanır.</summary>
        private void SetBuy(bool enabled, string word, int price)
        {
            buyButton.interactable = enabled;
            buyWord.text = word;
            if (buyCheck != null)
                buyCheck.enabled = false;
            var hasPrice = price >= 0;
            buyCoin.enabled = hasPrice;
            buyPrice.enabled = hasPrice;
            if (!hasPrice)
            {
                buyWord.rectTransform.anchoredPosition = new Vector2(0f, 3f);
                buyWord.color = new Color(0.8f, 0.78f, 0.86f);
                return;
            }
            buyWord.color = Color.white;
            buyPrice.text = price.ToString("N0");
            buyPrice.color = enabled ? GoldText : CantAfford;
            const float coinSize = 26f;
            const float gap = 10f;
            var wordWidth = buyWord.preferredWidth;
            var priceWidth = buyPrice.preferredWidth;
            var total = wordWidth + gap + coinSize + 6f + priceWidth;
            var x = -total / 2f;
            buyWord.rectTransform.anchoredPosition = new Vector2(x + wordWidth / 2f, 3f);
            x += wordWidth + gap;
            Place(buyCoin.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * coinSize);
            buyCoin.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            buyCoin.rectTransform.anchoredPosition = new Vector2(x + coinSize / 2f, 2f);
            x += coinSize + 6f;
            buyPrice.rectTransform.anchoredPosition = new Vector2(x, 3f);
        }

        private void UpdatePortrait()
        {
            var time = Time.unscaledTime;
            var dt = Time.unscaledDeltaTime;

            // Açılış: ağaç belirir, yuvalar alttan üste sırayla yerine oturur.
            if (treeGroup != null)
                treeGroup.alpha = Mathf.Clamp01((time - introStart) / 0.3f);
            foreach (var node in nodes)
            {
                var start = introStart + node.Upgrade.tier * IntroRowDelay + node.Upgrade.branch * 0.02f;
                var t = (time - start) / IntroNodeSeconds;
                if (t < 1f)
                    node.Rect.localScale *= t <= 0f ? 0f : EaseOutBack(t);
            }

            // Seçili yuva hafifçe nefes alır (alım sıçraması bitince).
            if (selected != null && time - selected.PunchedAt >= PunchSeconds && time > introStart + 0.6f)
                selected.Rect.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(time * 4f));
            if (buyRect != null)
                buyRect.localScale = Vector3.one * (buyButton.interactable ? 1f + 0.03f * Mathf.Max(0f, Mathf.Sin(time * 3.2f)) : 1f);

            // Kart: yeni seçimde içerik söner ve kayarak gelir; boy yumuşakça kayar.
            if (cardGroup != null)
            {
                var t = Mathf.Clamp01((time - cardShownAt) / CardFadeSeconds);
                var eased = 1f - (1f - t) * (1f - t);
                cardGroup.alpha = eased;
                cardContent.anchoredPosition = new Vector2(0f, -CardSlide * (1f - eased));
                var size = cardRect.sizeDelta;
                size.y = Mathf.Abs(size.y - cardTargetHeight) < 0.5f
                    ? cardTargetHeight
                    : Mathf.Lerp(size.y, cardTargetHeight, 1f - Mathf.Exp(-CardResizeSpeed * dt));
                cardRect.sizeDelta = size;
            }

            // Altın: harcanınca sayarak azalır, altında "-fiyat" yükselip söner.
            if (data != null && data.bank != bankTarget)
            {
                var spent = bankTarget - data.bank;
                bankFrom = shownBank;
                bankTarget = data.bank;
                bankChangedAt = time;
                if (spent > 0 && spendLabel != null)
                {
                    spendLabel.text = "-" + spent.ToString("N0");
                    spentAt = time;
                }
            }
            if (bankLabel != null)
            {
                var t = Mathf.Clamp01((time - bankChangedAt) / BankCountSeconds);
                shownBank = Mathf.Lerp(bankFrom, bankTarget, 1f - (1f - t) * (1f - t));
                if (t >= 1f)
                    shownBank = bankTarget;
                bankLabel.text = Mathf.RoundToInt(shownBank).ToString("N0");
            }
            if (spendLabel != null)
            {
                var t = (time - spentAt) / SpendSeconds;
                spendLabel.enabled = t >= 0f && t < 1f;
                if (spendLabel.enabled)
                {
                    spendLabel.rectTransform.anchoredPosition = new Vector2(-24f, -40f + 26f * t);
                    var color = spendLabel.color;
                    color.a = 1f - t * t;
                    spendLabel.color = color;
                }
            }

            // Sıfırlama gibi bildirimler kısa süre görünür.
            if (detail != null && detail.text != toastShown)
            {
                toastShown = detail.text;
                toastUntil = string.IsNullOrEmpty(toastShown) ? 0f : time + ToastSeconds;
            }
            if (toastGroup != null)
                toastGroup.alpha = Mathf.Clamp01((toastUntil - time) / 0.4f);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            var x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
