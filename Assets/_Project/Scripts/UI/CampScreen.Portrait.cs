using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Telefonda (dik ekran) Kamp: sade ve dokunmaya göre. Yukarıdan aşağı:
    /// - Üst çubuk: geri oku, "Kamp · Sınıf", altın sayacı; altında kristal tableti ve Sıfırla.
    /// - Ağaç: büyük yuvalar, kaydırmaya gerek kalmadan ortada. Alınabilen yuvanın köşesinde altın; seçili yuva altın.
    /// - Dokunmak satın almaz, seçer. Alttaki kart: simge, ad, seviye kutucukları, etki (şimdi → sonra), kilit ya da eksik altın.
    /// - Büyük "Al" düğmesi fiyatı gösterir; kilitli, altın yetmez ya da son seviyedeyse kapalıdır ve nedenini yazar.
    /// - En altta Başla.
    /// Çizimler ana ekranın diliyle (Kırık Hilal; Resources/CampMobile, sayaç ve oklar MainMenu/Home).
    /// </summary>
    public partial class CampScreen
    {
        public const string PortraitArt = "CampMobile/";
        private const string HomeArt = "MainMenu/Home/";
        private const float PortraitShade = 0.5f;
        private const float PortraitColumnWidth = 172f;
        private const float PortraitRowStep = 200f;
        /// <summary>Yuva çizimi (34 piksel) 2 katı; simge 32 piksellik çizimden.</summary>
        private const float SocketScale = 2f;
        private const float PortraitNodeSize = 68f;
        private const float PortraitIconSize = 44f;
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
        private const float PlayScale = 2f;
        private const float KitScale = 2f;
        private const float BottomMargin = 24f;
        private const float StackGap = 16f;
        private const float TopReserve = 236f;
        private const float ToastSeconds = 3.5f;
        private static readonly Color CardText = new Color(0.9f, 0.88f, 0.96f);
        private static readonly Color PipEmpty = new Color(0.36f, 0.32f, 0.46f, 1f);

        private bool portrait;
        private Node selected;
        private bool tabletShown;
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
        private Text buyPrice;
        private RectTransform playRect;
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
            var play = BuildPortraitPlay(area);
            var buyTop = BuildBuyButton(area, play);
            var cardTop = BuildCard(area, buyTop);
            BuildToast(area, cardTop);

            var viewport = HudFactory.Rect(area, "TreeView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            viewport.offsetMin = new Vector2(0f, cardTop + 56f);
            viewport.offsetMax = new Vector2(0f, -TopReserve);
            BuildTree(viewport);
            // Kart ve toast ağacın önünde.
            viewport.SetSiblingIndex(1);

            SelectNode(FirstPick(), false);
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

            // İkinci sıra: solda kristal tableti, sağda Sıfırla.
            if (tabletEmpty != null)
            {
                const float size = 96f;
                var box = HudFactory.Rect(area, "Tablet", new Vector2(0f, 1f), new Vector2(24f, -118f), new Vector2(size, size));
                box.pivot = new Vector2(0f, 1f);
                var empty = HudFactory.Icon(box, "Empty", tabletEmpty, Vector2.one * size);
                empty.raycastTarget = true;
                tabletImages = new Image[tabletPieces.Length];
                for (var i = 0; i < tabletImages.Length; i++)
                    tabletImages[i] = HudFactory.Icon(box, "Piece" + i, tabletPieces[i], Vector2.one * size);
                tabletLabel = HudFactory.Label(box, "Label", font, 20, TextAnchor.MiddleLeft, GoldText);
                tabletLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(tabletLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(300f, 30f));
                tabletLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
                tabletLabel.rectTransform.anchoredPosition = new Vector2(10f, 0f);
                PixelTextEffect.Apply(tabletLabel);
                var tabletButton = box.gameObject.AddComponent<Button>();
                tabletButton.targetGraphic = empty;
                tabletButton.transition = Selectable.Transition.None;
                tabletButton.onClick.AddListener(ShowTabletCard);
            }

            var plate = Art(HomeArt + "home_plate");
            var plateSize = plate != null ? plate.rect.size * 1.5f : new Vector2(218f, 62f);
            var reset = HudFactory.Rect(area, "Reset", Vector2.one, new Vector2(-20f, -136f), plateSize);
            reset.pivot = Vector2.one;
            var resetArt = HudFactory.Icon(reset, "Art", plate, plateSize);
            resetArt.raycastTarget = true;
            var resetLabel = HudFactory.Label(reset, "Label", font, 18, TextAnchor.MiddleCenter, CardText);
            resetLabel.text = ResetLabel;
            resetLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiFactory.Stretch(resetLabel.rectTransform);
            PixelTextEffect.Apply(resetLabel);
            var resetButton = reset.gameObject.AddComponent<Button>();
            resetButton.targetGraphic = resetArt;
            resetButton.onClick.AddListener(AskReset);
        }

        /// <summary>En altta büyük Başla; üst kenarının yüksekliğini döner.</summary>
        private float BuildPortraitPlay(RectTransform area)
        {
            var art = Art(PortraitArt + "camp_play");
            var size = art != null ? art.rect.size * PlayScale : new Vector2(452f, 156f);
            playRect = HudFactory.Rect(area, "Start", new Vector2(0.5f, 0f), new Vector2(0f, BottomMargin + size.y / 2f), size);
            playRect.pivot = new Vector2(0.5f, 0.5f);
            var face = HudFactory.Icon(playRect, "Face", art, size);
            face.rectTransform.anchoredPosition = Vector2.zero;
            face.raycastTarget = true;
            var button = playRect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.pressedColor = new Color(0.78f, 0.72f, 0.9f, 1f);
            button.colors = colors;
            var label = HudFactory.Label(playRect, "Label", UiFonts.Title, 56, TextAnchor.MiddleCenter, Color.white);
            label.text = Loc.Get("creation.start");
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), size);
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            PixelTextEffect.ApplyGold(label).OutlineColor = new Color(0.12f, 0.05f, 0.02f, 1f);
            button.onClick.AddListener(StartAdventure);
            return BottomMargin + size.y;
        }

        /// <summary>Kartın altında "Al [altın] fiyat"; üst kenarının yüksekliğini döner.</summary>
        private float BuildBuyButton(RectTransform area, float below)
        {
            var art = Art(PortraitArt + "camp_buy");
            var size = art != null ? art.rect.size * BuyScale : new Vector2(250f, 103f);
            buyRect = HudFactory.Rect(area, "Buy", new Vector2(0.5f, 0f), new Vector2(0f, below + StackGap + size.y / 2f), size);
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
            buyWord = HudFactory.Label(buyRect, "Word", font, 30, TextAnchor.MiddleCenter, Color.white);
            buyWord.horizontalOverflow = HorizontalWrapMode.Overflow;
            buyWord.raycastTarget = false;
            Place(buyWord.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(120f, 40f));
            buyWord.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            PixelTextEffect.Apply(buyWord).OutlineColor = new Color(0.08f, 0.03f, 0.14f, 1f);
            buyCoin = HudFactory.Icon(buyRect, "Coin", Art(HomeArt + "home_coin") ?? coin, Vector2.one * 32f);
            buyCoin.raycastTarget = false;
            buyPrice = HudFactory.Label(buyRect, "Price", font, 30, TextAnchor.MiddleLeft, GoldText);
            buyPrice.horizontalOverflow = HorizontalWrapMode.Overflow;
            buyPrice.raycastTarget = false;
            Place(buyPrice.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 40f));
            buyPrice.rectTransform.pivot = new Vector2(0f, 0.5f);
            PixelTextEffect.Apply(buyPrice).OutlineColor = new Color(0.08f, 0.03f, 0.14f, 1f);
            buyButton.onClick.AddListener(BuySelected);
            return below + StackGap + size.y;
        }

        /// <summary>Seçili gelişimin kartı; üst kenarının yüksekliğini döner.</summary>
        private float BuildCard(RectTransform area, float below)
        {
            var art = Art(PortraitArt + "camp_card");
            var size = (art != null ? art.rect.size : new Vector2(206f, 64f)) * CardScale;
            cardBaseHeight = size.y;
            var card = HudFactory.Rect(area, "Card", new Vector2(0.5f, 0f), new Vector2(0f, below + StackGap), size);
            card.pivot = new Vector2(0.5f, 0f);
            cardRect = card;
            if (art != null)
            {
                var tiled = Sprite.Create(art.texture, art.textureRect, new Vector2(0.5f, 0.5f), art.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect, CardBorder);
                tiled.name = art.name + "_tiled";
                HudFactory.Sliced(card, "Face", tiled, true, CardScale);
            }

            var socketSize = (socketSelectedSprite != null ? socketSelectedSprite.rect.size : new Vector2(36f, 37f)) * 3f;
            var socket = HudFactory.Icon(card, "Socket", socketSelectedSprite, socketSize);
            Place(socket.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -60f), socketSize);
            cardIcon = HudFactory.Icon(socket.rectTransform, "Icon", null, Vector2.one * 64f);
            cardIcon.rectTransform.anchoredPosition = new Vector2(0f, 0f);

            const float left = 182f;
            var width = size.x - left - 56f;
            cardName = HudFactory.Label(card, "Name", font, 30, TextAnchor.MiddleLeft, GoldText);
            cardName.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(cardName.rectTransform, new Vector2(0f, 1f), new Vector2(left, -62f), new Vector2(width - 140f, 38f));
            PixelTextEffect.Apply(cardName);

            // Seviye kutucukları ad satırının sağında; etki ve durum alt alta, yazının boyuna göre (RefreshCard).
            cardPips = HudFactory.Rect(card, "Pips", Vector2.one, new Vector2(-48f, -81f), new Vector2(width, 16f));
            cardPips.pivot = new Vector2(1f, 0.5f);

            cardEffect = HudFactory.Label(card, "Effect", font, 20, TextAnchor.UpperLeft, CardText);
            cardEffect.supportRichText = true;
            cardEffect.horizontalOverflow = HorizontalWrapMode.Wrap;
            cardEffect.verticalOverflow = VerticalWrapMode.Overflow;
            Place(cardEffect.rectTransform, new Vector2(0f, 1f), new Vector2(left, -108f), new Vector2(width, 50f));
            PixelTextEffect.Apply(cardEffect);

            cardState = HudFactory.Label(card, "State", font, 17, TextAnchor.UpperLeft, CardText);
            cardState.supportRichText = true;
            cardState.horizontalOverflow = HorizontalWrapMode.Wrap;
            cardState.verticalOverflow = VerticalWrapMode.Overflow;
            Place(cardState.rectTransform, new Vector2(0f, 1f), new Vector2(left, -130f), new Vector2(width, 44f));
            PixelTextEffect.Apply(cardState);
            return below + StackGap + size.y + CardMaxTiles * CardTilePixels * CardScale;
        }

        /// <summary>Kartın üstünde kısa bildirim (sıfırlama sonucu gibi); birkaç saniye görünür.</summary>
        private void BuildToast(RectTransform area, float above)
        {
            var rect = HudFactory.Rect(area, "Toast", new Vector2(0.5f, 0f), new Vector2(0f, above + 26f), new Vector2(740f, 48f));
            toastGroup = rect.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.alpha = 0f;
            detail = HudFactory.Label(rect, "Text", font, 20, TextAnchor.MiddleCenter, CardText);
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
            node.Icon.rectTransform.anchoredPosition = new Vector2(0f, 1f);

            node.Pips = new Image[upgrade.MaxLevel];
            const float pip = 7f;
            for (var i = 0; i < node.Pips.Length; i++)
            {
                node.Pips[i] = HudFactory.Fill(rect, "Pip" + i, PipEmpty);
                Place(node.Pips[i].rectTransform, new Vector2(0.5f, 0f),
                    new Vector2((i - (node.Pips.Length - 1) / 2f) * (pip + 3f), -12f), new Vector2(pip, pip));
            }

            node.Badge = HudFactory.Icon(rect, "Badge", Art(HomeArt + "home_coin") ?? coin, Vector2.one * 26f);
            Place(node.Badge.rectTransform, Vector2.one, new Vector2(8f, 6f), Vector2.one * 26f);
            node.Badge.raycastTarget = false;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = node.Frame;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SelectNode(node, true));
            return node;
        }

        /// <summary>Açılışta seçilen: alınabilen ilk gelişim, yoksa açık ilk, yoksa ilk.</summary>
        private Node FirstPick()
        {
            if (nodes.Count == 0)
                return null;
            var open = nodes.Find(n => StateOf(n.Upgrade, data) == NodeState.Affordable);
            open ??= nodes.Find(n => StateOf(n.Upgrade, data) == NodeState.TooExpensive);
            return open ?? nodes[0];
        }

        public void SelectNode(MetaUpgradeDefinition upgrade) => SelectNode(nodes.Find(n => n.Upgrade == upgrade), true);

        private void SelectNode(Node node, bool sound)
        {
            selected = node;
            tabletShown = false;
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
        private void ShowTabletCard()
        {
            selected = null;
            tabletShown = true;
            SfxPlayer.Play(SfxId.UiClick);
            RefreshCard();
        }

        /// <summary>Yuvaların durumu (seçili altın yuva, alınabilende altın) ve alttaki kart.</summary>
        private void RefreshCard()
        {
            if (cardName == null)
                return;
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
                    node.Pips[i].color = i < level ? GoldText : PipEmpty;
            }

            if (tabletShown)
            {
                var count = data != null ? data.ShardCount(CrystalShards.DungeonTablet) : 0;
                cardIcon.sprite = tabletEmpty;
                cardIcon.enabled = tabletEmpty != null;
                cardName.text = Loc.Get("shard.tablet.dungeon");
                SetCardPips(count, CrystalShards.PiecesPerTablet);
                cardEffect.text = Loc.Get("shard.lore.dungeon");
                var reward = Loc.Get("upgrade.physical_resistance.name");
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
                cardEffect.text = Loc.Get("camp.hint.touch");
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
                    SetBuy(false, Loc.Get("camp.maxed_short"), -1);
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
            const float size = 16f;
            for (var i = 0; i < total; i++)
            {
                var pip = HudFactory.Fill(cardPips, "Pip" + i, i < filled ? GoldText : PipEmpty);
                Place(pip.rectTransform, new Vector2(1f, 0.5f), new Vector2(-(total - 1 - i) * (size + 6f), 0f), Vector2.one * size);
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
            cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, cardBaseHeight + tiles * tile);
        }

        /// <summary>"Al [altın] 120" ya da tek kelime (Kilitli, Tamamlandı); fiyat varsa yazı ile altın yan yana ortalanır.</summary>
        private void SetBuy(bool enabled, string word, int price)
        {
            buyButton.interactable = enabled;
            buyWord.text = word;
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
            const float coinSize = 32f;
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
            // Seçili yuva hafifçe nefes alır (alım sıçraması bitince).
            if (selected != null && time - selected.PunchedAt >= PunchSeconds)
                selected.Rect.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(time * 4f));
            if (buyRect != null)
                buyRect.localScale = Vector3.one * (buyButton.interactable ? 1f + 0.03f * Mathf.Max(0f, Mathf.Sin(time * 3.2f)) : 1f);

            // Sıfırlama gibi bildirimler kısa süre görünür.
            if (detail != null && detail.text != toastShown)
            {
                toastShown = detail.text;
                toastUntil = string.IsNullOrEmpty(toastShown) ? 0f : time + ToastSeconds;
            }
            if (toastGroup != null)
                toastGroup.alpha = Mathf.Clamp01((toastUntil - time) / 0.4f);
        }
    }
}
