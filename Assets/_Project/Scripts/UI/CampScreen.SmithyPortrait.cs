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
    /// Telefonda (dik ekran) Demirci: sade ve akıcı. PC'nin üç panelli ocak sahnesi yerine:
    /// - Üst çubuk: geri oku, "Demirci", altın sayacı (sayarak azalır, harcanınca "-9" yükselir).
    /// - Altta üç yuvarlak istasyon sekmesi: Eritme Potası, Örs, Malzeme Rafı. Değişince sayfa kayarak geçer, arkadaki ocak
    ///   o istasyona kayar.
    /// - Örs: üstte iki alt sınıf ve başlangıç takımı yazısı; ortada runlu kaidede süzülen parça; altında beş parça yuvası;
    ///   kartta ad, tier/seviye, ilerleme çubuğu, şu anki değerler, sıradaki aşama ve bedel; kartın altında tek düğme
    ///   (Üret / Döv / Tier atlat). Dövünce kıvılcım, sarsıntı, parça sıçrar, "Seviye 3!" yükselir.
    /// - Eritme Potası: eşya ızgarası; seçilen kaidede süzülür, kart eritince ne vereceğini yazar; tek düğme Erit
    ///   (eşya kaideye düşer, köz saçılır, kazanç yükselir). "Hepsini Erit" soluk yazı.
    /// - Malzeme Rafı: malzeme ızgarası (simge, ad, tier renkli miktarlar).
    /// Kit: Kamp'ın telefon çizimleri (Resources/CampMobile, MainMenu/Home).
    /// </summary>
    public partial class CampScreen
    {
        private const float TabSocketScale = 2.4f;
        private const float TabsBottom = 46f;
        private const float ActionBottom = 152f;
        private const float PieceSocketScale = 2.2f;
        private const float PieceRowY = 690f;
        private const float ShowcaseItemSize = 160f;
        // Parça kaidenin üstünde havada süzülür (kaideye değmez).
        private const float ShowcaseHover = 115f;
        private const float PedestalArtScale = 3f;
        private const float PageSwapSeconds = 0.35f;
        private const float PageSwapDistance = 260f;
        private const float MeltSeconds = 0.45f;
        private const float RiseSeconds = 1.4f;
        private const float ItemGridCell = 84f;
        /// <summary>
        /// Pota ızgarası envanter gibi sabit yuvalı (SHA-187): 8 sütun, en az 5 sıra (40 yuva); eşyalar baştan dolar, kalanı
        /// boş yuva. Pencerede ~3,5 sıra görünür, ızgara kayar; eşya çoksa sıra eklenir.
        /// </summary>
        private const int CrucibleColumns = 8;
        private const int CrucibleMinRows = 5;
        /// <summary>Izgara penceresi: kaidenin altından kartın üstüne kadar.</summary>
        private const float CrucibleViewBottom = 525f;
        private const float CrucibleViewHeight = 320f;
        private static readonly Color EmptySlot = new Color(0.5f, 0.46f, 0.58f, 1f);
        private static readonly Color SlotHollowColor = new Color(0.03f, 0.015f, 0.05f, 0.9f);
        private static readonly SmithyTab[] MobileTabOrder = { SmithyTab.Items, SmithyTab.Workshop, SmithyTab.Materials };

        private RectTransform mArea;
        private RectTransform mStage;
        private RectTransform mBackdrop;
        private float mBackdropAspect = 16f / 9f;
        private Text mBank;
        private Text mSpend;
        private float mBankShown;
        private float mBankFrom;
        private int mBankTarget;
        private float mBankChangedAt = -10f;
        private float mSpentAt = -10f;
        private readonly Dictionary<SmithyTab, (Image socket, Text label, RectTransform rect)> mTabs =
            new Dictionary<SmithyTab, (Image, Text, RectTransform)>();
        private readonly Dictionary<SmithyTab, RectTransform> mPages = new Dictionary<SmithyTab, RectTransform>();
        private SmithyTab mTab = SmithyTab.Workshop;
        private RectTransform mSwapOut;
        private RectTransform mSwapIn;
        private float mSwapAt = -10f;
        private float mSwapDir;

        // Vitrin: kaide ve üstünde süzülen parça/eşya.
        private RectTransform mShowcase;
        private RectTransform mShowItem;
        private Image mShowIcon;
        private float mShowPoppedAt = -10f;
        private float mShowPunchAt = -10f;
        private Sprite mShowSprite;
        private float mMeltAt = -10f;

        // Kart ve tek düğme.
        private RectTransform mCard;
        private RectTransform mCardContent;
        private CanvasGroup mCardGroup;
        private float mCardBase;
        private float mCardTarget;
        private object mCardSubject;
        private float mCardShownAt = -10f;
        private Text mCardTitle;
        private Text mCardSub;
        private RectTransform mBar;
        private Image mBarFill;
        private Text mCardBody;
        /// <summary>Gövde yazısının maskeli penceresi: kart en uzun haline gelince taşan yazı burada kaydırılır.</summary>
        private RectTransform mCardBodyView;
        private ScrollRect mCardBodyScroll;
        /// <summary>Demirci kartının en fazla uzayabileceği karo sayısı; ötesi gövdede kaydırılır.</summary>
        private const int SmithyCardMaxTiles = 3;
        private readonly List<(Image icon, Text label)> mCost = new List<(Image, Text)>();
        private RectTransform mAction;
        private Button mActionButton;
        private Text mActionLabel;

        // Örs.
        private readonly List<(string subclass, Text label, Image plate)> mSubclassTabs = new List<(string, Text, Image)>();
        private readonly Dictionary<string, RectTransform> mPieceRows = new Dictionary<string, RectTransform>();
        private readonly List<(CraftedGear.Piece piece, RectTransform rect, Image socket, Image icon)> mPieces =
            new List<(CraftedGear.Piece, RectTransform, Image, Image)>();
        private Text mKitLabel;

        // Pota.
        private RectTransform mItemGrid;
        private Text mMeltAll;
        private int mItem = -1;

        // Raf.
        private readonly List<(CraftMaterial material, Image icon, Text name, Text counts)> mMaterials =
            new List<(CraftMaterial, Image, Text, Text)>();

        // Sekme açılışı: yuvalar sırayla yerine oturur.
        private readonly List<RectTransform> mIntro = new List<RectTransform>();
        private readonly List<RectTransform> mShelfCells = new List<RectTransform>();
        private float mIntroAt = -10f;
        private const float IntroStep = 0.035f;

        // Yükselen yazı ("Seviye 3!", "+2 Demir").
        private Text mRise;
        private CanvasGroup mRiseGroup;
        private float mRiseAt = -10f;

        public bool IsSmithyPortrait => portrait && smithy != null;

        private void BuildSmithyPortrait(RectTransform root)
        {
            socketSprite ??= Art(PortraitArt + "camp_socket");
            socketSelectedSprite ??= Art(PortraitArt + "camp_socket_selected");

            smithyRoot = HudFactory.Rect(root, "SmithyMobile", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(smithyRoot);
            smithy = smithyRoot.gameObject;
            // Düzen zaten 800 genişliğe göre; dik ekran sığdırması geniş arka planı küçültmesin.
            smithy.AddComponent<PortraitLayoutIgnore>();
            HudFactory.Fill(smithyRoot, "Blocker", Color.black).raycastTarget = true;

            // Sallanma bütün sahneyi oynatır.
            mStage = HudFactory.Rect(smithyRoot, "Stage", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(mStage);
            mBackdrop = HudFactory.Rect(mStage, "Backdrop", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3000f, 1700f));
            var back = mBackdrop.gameObject.AddComponent<Image>();
            back.sprite = smithyBackground;
            back.color = smithyBackground != null ? Color.white : new Color(0.08f, 0.05f, 0.05f);
            back.raycastTarget = false;
            if (smithyBackground != null)
                mBackdropAspect = smithyBackground.rect.width / smithyBackground.rect.height;
            HudFactory.Fill(mStage, "Shade", new Color(0.02f, 0.01f, 0.03f, 0.5f)).raycastTarget = false;

            // Çentik ve alt çubuk payı.
            mArea = HudFactory.Rect(mStage, "Area", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(mArea);
            var safe = Screen.safeArea;
            var canvas = root.GetComponentInParent<Canvas>();
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            mArea.offsetMin = new Vector2(0f, safe.yMin / scale);
            mArea.offsetMax = new Vector2(0f, -(Screen.height - safe.yMax) / scale);

            BuildMobileShowcase(mArea);
            foreach (var tab in MobileTabOrder)
            {
                var page = HudFactory.Rect(mArea, "Page" + tab, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                UiFactory.Stretch(page);
                page.gameObject.AddComponent<CanvasGroup>();
                mPages[tab] = page;
            }
            BuildMobileAnvil(mPages[SmithyTab.Workshop]);
            BuildMobileCrucible(mPages[SmithyTab.Items]);
            BuildMobileShelf(mPages[SmithyTab.Materials]);
            BuildMobileCard(mArea);
            BuildMobileTabs(mArea);
            BuildMobileTopBar(mArea);

            mRise = HudFactory.Label(mArea, "Rise", font, 26, TextAnchor.MiddleCenter, GoldText);
            mRise.supportRichText = true;
            mRise.horizontalOverflow = HorizontalWrapMode.Wrap;
            mRise.raycastTarget = false;
            Place(mRise.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(700f, 80f));
            mRise.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            PixelTextEffect.Apply(mRise).OutlineColor = new Color(0.06f, 0.02f, 0.02f, 1f);
            mRiseGroup = mRise.gameObject.AddComponent<CanvasGroup>();
            mRiseGroup.blocksRaycasts = false;
            mRise.enabled = false;

            // Kıvılcımlar her şeyin üstünde (Burst bu katmana çizer).
            fxLayer = HudFactory.Rect(smithyRoot, "Fx", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(fxLayer);
            smithy.SetActive(false);
        }

        private void BuildMobileTopBar(RectTransform area)
        {
            var arrow = Art(HomeArt + "home_arrow_left");
            var arrowSize = arrow != null ? arrow.rect.size * KitScale : new Vector2(90f, 86f);
            var back = HudFactory.Rect(area, "Back", new Vector2(0f, 1f), new Vector2(20f, -20f), arrowSize);
            back.pivot = new Vector2(0f, 1f);
            var backArt = HudFactory.Icon(back, "Art", arrow, arrowSize);
            backArt.raycastTarget = true;
            var backButton = back.gameObject.AddComponent<Button>();
            backButton.targetGraphic = backArt;
            backButton.onClick.AddListener(CloseSmithy);

            var chip = Art(HomeArt + "home_chip");
            var chipSize = chip != null ? chip.rect.size * KitScale : new Vector2(218f, 58f);
            var bank = HudFactory.Rect(area, "Bank", Vector2.one, new Vector2(-20f, -34f), chipSize);
            bank.pivot = Vector2.one;
            HudFactory.Icon(bank, "Frame", chip, chipSize).rectTransform.anchoredPosition = Vector2.zero;
            var coinIcon = HudFactory.Icon(bank, "Coin", Art(HomeArt + "home_coin") ?? coin, Vector2.one * 44f);
            Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), Vector2.one * 44f);
            mBank = HudFactory.Label(bank, "Amount", font, 24, TextAnchor.MiddleRight, GoldText);
            Place(mBank.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 2f), new Vector2(chipSize.x - 84f, chipSize.y));
            PixelTextEffect.Apply(mBank);
            mSpend = HudFactory.Label(bank, "Spend", font, 24, TextAnchor.MiddleRight, CantAfford);
            mSpend.horizontalOverflow = HorizontalWrapMode.Overflow;
            mSpend.raycastTarget = false;
            Place(mSpend.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, -30f), new Vector2(160f, 30f));
            PixelTextEffect.Apply(mSpend);
            mSpend.enabled = false;

            var title = HudFactory.Label(area, "Title", UiFonts.Title, 44, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            title.text = Loc.Get("camp.smithy");
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(-10f, -34f), new Vector2(400f, 60f));
        }

        /// <summary>Altta üç yuvarlak sekme (Pota, Örs, Raf); seçili olan altın yuvada.</summary>
        private void BuildMobileTabs(RectTransform area)
        {
            var size = (socketSprite != null ? socketSprite.rect.size : new Vector2(34f, 37f)) * TabSocketScale;
            for (var i = 0; i < MobileTabOrder.Length; i++)
            {
                var tab = MobileTabOrder[i];
                var rect = HudFactory.Rect(area, "Tab" + tab, new Vector2(0.5f, 0f), new Vector2((i - 1) * 240f, TabsBottom + size.y / 2f), size);
                rect.pivot = new Vector2(0.5f, 0.5f);
                var socket = HudFactory.Icon(rect, "Socket", socketSprite, size);
                socket.raycastTarget = true;
                var icon = HudFactory.Icon(rect, "Icon", Resources.Load<Sprite>(SmithyResources + "smithy_icon_" + StationIconName(tab)),
                    Vector2.one * 52f);
                icon.raycastTarget = false;
                icon.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                var label = HudFactory.Label(rect, "Label", font, 17, TextAnchor.MiddleCenter, CardText);
                label.text = StationLabel(tab);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
                Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(220f, 26f));
                PixelTextEffect.Apply(label);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = socket;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => OpenSmithy(tab));
                mTabs[tab] = (socket, label, rect);
            }
        }

        /// <summary>Runlu kaide ve üstünde süzülen parça (Örs ve Pota'da; Raf'ta gizli).</summary>
        private void BuildMobileShowcase(RectTransform area)
        {
            mShowcase = HudFactory.Rect(area, "Showcase", new Vector2(0.5f, 0f), new Vector2(0f, 1000f), new Vector2(400f, 320f));
            mShowcase.pivot = new Vector2(0.5f, 0.5f);
            var pedestal = Art(HomeArt + "home_pedestal");
            if (pedestal != null)
            {
                var image = HudFactory.Icon(mShowcase, "Pedestal", pedestal, pedestal.rect.size * PedestalArtScale);
                image.raycastTarget = false;
                image.rectTransform.anchoredPosition = new Vector2(0f, -70f);
            }
            mShowItem = HudFactory.Rect(mShowcase, "Item", new Vector2(0.5f, 0.5f), new Vector2(0f, ShowcaseHover), Vector2.one * ShowcaseItemSize);
            mShowIcon = HudFactory.Icon(mShowItem, "Icon", null, Vector2.one * ShowcaseItemSize);
            mShowIcon.raycastTarget = false;
        }

        // ---- Örs ----

        private void BuildMobileAnvil(RectTransform page)
        {
            var classId = ClassCatalog.SelectedClassId;
            var subclasses = CraftedGear.SubclassesOf(classId);
            var plate = Art(HomeArt + "home_plate");
            var plateSize = plate != null ? plate.rect.size * 1.5f : new Vector2(218f, 62f);
            for (var i = 0; i < subclasses.Length; i++)
            {
                var subclass = subclasses[i];
                var x = (i - (subclasses.Length - 1) / 2f) * (plateSize.x + 16f);
                var rect = HudFactory.Rect(page, "Sub" + subclass, new Vector2(0.5f, 1f), new Vector2(x, -150f), plateSize);
                rect.pivot = new Vector2(0.5f, 1f);
                var art = HudFactory.Icon(rect, "Plate", plate, plateSize);
                art.raycastTarget = true;
                var label = HudFactory.Label(rect, "Label", font, 20, TextAnchor.MiddleCenter, CardText);
                label.text = Loc.Get("subclass." + subclass.ToLowerInvariant() + ".name");
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
                UiFactory.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(0f, 2f);
                PixelTextEffect.Apply(label);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = art;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => ShowSubclass(subclass));
                mSubclassTabs.Add((subclass, label, art));

                // O alt sınıfın beş parçası: kartın üstünde yuva sırası.
                var row = HudFactory.Rect(page, "Pieces" + subclass, new Vector2(0.5f, 0f), new Vector2(0f, PieceRowY), new Vector2(800f, 100f));
                mPieceRows[subclass] = row;
                var pieces = new List<CraftedGear.Piece>(CraftedGear.PiecesOf(subclass));
                var size = (socketSprite != null ? socketSprite.rect.size : new Vector2(34f, 37f)) * PieceSocketScale;
                for (var p = 0; p < pieces.Count; p++)
                {
                    var piece = pieces[p];
                    var cell = HudFactory.Rect(row, "Piece_" + piece.Id, new Vector2(0.5f, 0.5f),
                        new Vector2((p - (pieces.Count - 1) / 2f) * 134f, 0f), size);
                    var socket = HudFactory.Icon(cell, "Socket", socketSprite, size);
                    socket.raycastTarget = true;
                    var preview = CraftedGear.CreateItem(piece, 1);
                    var icon = HudFactory.Icon(cell, "Icon", preview != null ? EquipmentPickup.IconOf(preview) : null, Vector2.one * 50f);
                    icon.raycastTarget = false;
                    icon.rectTransform.anchoredPosition = new Vector2(0f, 1f);
                    var pieceButton = cell.gameObject.AddComponent<Button>();
                    pieceButton.targetGraphic = socket;
                    pieceButton.transition = Selectable.Transition.None;
                    pieceButton.onClick.AddListener(() => SelectPiece(piece));
                    mPieces.Add((piece, cell, socket, icon));
                }
            }

            // Başlangıç takımı: seçiliyse altın yazı, değilse dokununca seçilen soluk yazı.
            var kit = HudFactory.Rect(page, "Kit", new Vector2(0.5f, 1f), new Vector2(0f, -150f - plateSize.y - 6f), new Vector2(420f, 40f));
            kit.pivot = new Vector2(0.5f, 1f);
            var kitHit = HudFactory.Fill(kit, "Hit", Color.clear);
            kitHit.raycastTarget = true;
            mKitLabel = HudFactory.Label(kit, "Label", font, 18, TextAnchor.MiddleCenter, CardText);
            mKitLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            mKitLabel.raycastTarget = false;
            UiFactory.Stretch(mKitLabel.rectTransform);
            PixelTextEffect.Apply(mKitLabel);
            var kitButton = kit.gameObject.AddComponent<Button>();
            kitButton.targetGraphic = kitHit;
            kitButton.transition = Selectable.Transition.None;
            kitButton.onClick.AddListener(() =>
            {
                if (shownSubclass != null && CraftedGear.ActiveKit(data, classId) != shownSubclass)
                    ChooseKit(classId, shownSubclass);
            });
        }

        private void RefreshMobileAnvil()
        {
            var classId = ClassCatalog.SelectedClassId;
            var active = CraftedGear.ActiveKit(data, classId);
            shownSubclass = selectedPiece != null ? selectedPiece.Subclass : shownSubclass ?? active;
            foreach (var (subclass, label, plate) in mSubclassTabs)
            {
                var shown = subclass == shownSubclass;
                label.color = shown ? GoldText : new Color(0.6f, 0.56f, 0.68f);
                plate.color = shown ? Color.white : new Color(0.6f, 0.58f, 0.66f, 1f);
            }
            foreach (var pair in mPieceRows)
                pair.Value.gameObject.SetActive(pair.Key == shownSubclass);
            var isKit = shownSubclass == active;
            mKitLabel.text = isKit ? "★ " + Loc.Get("camp.kit_active") : Loc.Get("camp.kit_choose");
            mKitLabel.color = isKit ? GoldText : new Color(0.62f, 0.58f, 0.7f);

            foreach (var (piece, rect, socket, icon) in mPieces)
            {
                var crafted = CraftedGear.LevelOf(data, piece) > 0;
                var chosen = piece == selectedPiece;
                socket.sprite = chosen && socketSelectedSprite != null ? socketSelectedSprite : socketSprite;
                socket.color = chosen || crafted ? Color.white : new Color(0.6f, 0.58f, 0.66f, 1f);
                icon.color = crafted ? Color.white : new Color(0.5f, 0.47f, 0.55f, 0.85f);
            }

            if (selectedPiece == null || mTab != SmithyTab.Workshop)
                return;
            var item = CraftedGear.CreateItem(selectedPiece, Mathf.Max(1, CraftedGear.LevelOf(data, selectedPiece)));
            ShowOnPedestal(item != null ? EquipmentPickup.IconOf(item) : null, CraftedGear.LevelOf(data, selectedPiece) > 0);
            FillAnvilCard();
        }

        private void FillAnvilCard()
        {
            var piece = selectedPiece;
            var progress = CraftedGear.LevelOf(data, piece);
            var crafted = progress > 0;
            var tier = CraftedGear.TierOf(progress);
            var inTier = CraftedGear.LevelInTier(progress);
            var maxed = progress >= CraftedGear.MaxProgress;
            var next = progress + 1;
            var ascend = crafted && !maxed && CraftedGear.IsAscension(next);

            SetCardSubject(piece);
            mCardTitle.text = crafted ? EquipmentTiers.Colored(piece.Name, tier) : piece.Name;
            mCardSub.text = crafted
                ? Loc.Format("camp.craft_level", EquipmentTiers.Colored(EquipmentTiers.NameOf(tier), tier), inTier, CraftedGear.LevelsPerTier)
                : Loc.Get("smithy.not_crafted");
            mBar.gameObject.SetActive(true);
            var color = TierColor(tier);
            mBarFill.color = color;
            mBarFill.rectTransform.anchorMax = new Vector2(crafted ? (float)inTier / CraftedGear.LevelsPerTier : 0f, 1f);

            // Yalnızca değerler: şu an ne verdiği ve açılmış özellikleri (açıklama cümlesi yok).
            var body = new StringBuilder();
            if (crafted)
                body.Append(NowText(piece, progress));
            var opened = CraftedGear.FeatureCount(progress);
            if (opened > 0)
                body.Append(body.Length > 0 ? "\n" : string.Empty).Append(FeaturesText(piece, opened));
            mCardBody.text = body.ToString();

            var row = 0;
            if (!maxed)
            {
                var gold = CraftedGear.GoldFor(next);
                SetCost(row++, Art(HomeArt + "home_coin") ?? coin,
                    $"<color={(data.bank >= gold ? AffordHexWorkshop : CantAffordHexWorkshop)}>{Loc.Format("common.gold_amount", gold)}</color>");
                foreach (var need in CraftedGear.MaterialsFor(piece, next))
                    SetCost(row++, CraftMaterials.Icon(need.Material),
                        HaveNeed(CraftedMaterialName(need), CraftedGear.Have(data, need.Material, need.MinTier), need.Count));
            }
            ClearCost(row);

            mAction.gameObject.SetActive(true);
            mActionLabel.text = Loc.Get(maxed ? "camp.craft_max" : !crafted ? "camp.craft" : ascend ? "camp.craft_ascend" : "smithy.forge");
            mActionButton.interactable = !maxed && CraftedGear.CanAfford(data, piece, next);
            StackMobileCard();
        }

        /// <summary>Dövme kutlaması: parça sıçrar, kıvılcım, sarsıntı; yükselen "Seviye 3!" (üretim/tier atlamada büyük).</summary>
        private void CelebrateForgePortrait(int before, int after)
        {
            var tier = CraftedGear.TierOf(after);
            var at = ShowcasePoint();
            mShowPunchAt = Time.unscaledTime;
            Shake();
            SfxPlayer.Play(SfxId.Block);
            var inTier = CraftedGear.LevelInTier(after);
            var level = EquipmentTiers.Colored(Loc.Format("smithy.level_up", inTier), tier);
            if (before == 0 || CraftedGear.IsAscension(after))
            {
                Burst(at, TierColor(tier), 60, 520f);
                Burst(at, EmberColor, 26, 380f);
                SfxPlayer.Play(before == 0 ? SfxId.UpgradeChosen : SfxId.AngelChime);
                Rise(before == 0
                    ? Loc.Format("smithy.crafted", EquipmentTiers.Colored(selectedPiece.Name, tier))
                    : Loc.Format("smithy.ascended", TierName((int)tier)));
                return;
            }
            Burst(at, EmberColor, 24);
            SfxPlayer.Play(SfxId.Purchase, 0.6f);
            Rise(CraftedGear.OpensStage(selectedPiece, after)
                ? level + "\n" + Loc.Get("smithy.stage_opened")
                : level);
        }

        // ---- Pota ----

        private void BuildMobileCrucible(RectTransform page)
        {
            var view = HudFactory.Rect(page, "View", new Vector2(0.5f, 0f), new Vector2(0f, CrucibleViewBottom),
                new Vector2(760f, CrucibleViewHeight));
            view.pivot = new Vector2(0.5f, 0f);
            HudFactory.Fill(view, "Catch", Color.clear).raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            mItemGrid = HudFactory.Rect(view, "Grid", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760f, 0f));
            mItemGrid.pivot = new Vector2(0.5f, 1f);
            var grid = mItemGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = Vector2.one * ItemGridCell;
            grid.spacing = new Vector2(8f, 8f);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = CrucibleColumns;
            grid.padding = new RectOffset(4, 4, 4, 4);
            mItemGrid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = mItemGrid;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            var all = HudFactory.Rect(page, "MeltAll", new Vector2(1f, 0f), new Vector2(-28f, PieceRowY + 154f), new Vector2(240f, 40f));
            all.pivot = new Vector2(1f, 0f);
            var hit = HudFactory.Fill(all, "Hit", Color.clear);
            hit.raycastTarget = true;
            mMeltAll = HudFactory.Label(all, "Label", font, 18, TextAnchor.MiddleRight, new Color(0.62f, 0.58f, 0.7f));
            mMeltAll.text = Loc.Get("camp.melt_all");
            mMeltAll.raycastTarget = false;
            UiFactory.Stretch(mMeltAll.rectTransform);
            PixelTextEffect.Apply(mMeltAll);
            var button = all.gameObject.AddComponent<Button>();
            button.targetGraphic = mMeltAll;
            button.onClick.AddListener(MeltAllPortrait);
        }

        private void RefreshMobileCrucible()
        {
            for (var i = mItemGrid.childCount - 1; i >= 0; i--)
            {
                var old = mItemGrid.GetChild(i);
                old.SetParent(null, false);
                Destroy(old.gameObject);
            }
            var items = data?.storedItems ?? new List<StoredItem>();
            if (mItem >= items.Count)
                mItem = -1;
            var size = (socketSprite != null ? socketSprite.rect.size : new Vector2(34f, 37f)) * 2.2f;
            for (var i = 0; i < items.Count; i++)
            {
                var index = i;
                var stored = items[i];
                var item = EquipmentIndex.Find(stored.id);
                var cell = HudFactory.Rect(mItemGrid, "Item" + i, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ItemGridCell);
                SlotHollow(cell, size);
                var socket = HudFactory.Icon(cell, "Socket", i == mItem ? socketSelectedSprite : socketSprite, size);
                socket.raycastTarget = true;
                if (item != null && i != mItem)
                {
                    var c = EquipmentTiers.ColorOf(item, (EquipmentTier)stored.tier);
                    socket.color = Color.Lerp(Color.white, c, 0.45f);
                }
                var icon = HudFactory.Icon(cell, "Icon", item != null ? EquipmentPickup.IconOf(item) : null, Vector2.one * 50f);
                icon.raycastTarget = false;
                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = socket;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    mItem = index;
                    SfxPlayer.Play(SfxId.UiClick);
                    RefreshMobileCrucible();
                });
            }
            // Boş yuvalar: üzerimizde eşya olmadığı (ya da ne kadar yer kaldığı) bir bakışta görünür.
            var rows = Mathf.Max(CrucibleMinRows, Mathf.CeilToInt(items.Count / (float)CrucibleColumns));
            for (var i = items.Count; i < rows * CrucibleColumns; i++)
            {
                var cell = HudFactory.Rect(mItemGrid, "Empty" + i, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ItemGridCell);
                SlotHollow(cell, size);
                var socket = HudFactory.Icon(cell, "Socket", socketSprite, size);
                socket.color = EmptySlot;
                socket.raycastTarget = false;
            }
            mMeltAll.transform.parent.gameObject.SetActive(items.Count > 0);

            if (mTab != SmithyTab.Items)
                return;
            // Eşya yoksa pota boş durur: kart ve düğme de yok.
            var any = items.Count > 0;
            mCard.gameObject.SetActive(any);
            mAction.gameObject.SetActive(any);
            if (!any)
            {
                if (mMeltAt < 0f)
                    ShowOnPedestal(null, true);
                return;
            }
            var selectedStored = mItem >= 0 ? items[mItem] : null;
            var selectedDef = selectedStored != null ? EquipmentIndex.Find(selectedStored.id) : null;
            if (mMeltAt < 0f)
                ShowOnPedestal(selectedDef != null ? EquipmentPickup.IconOf(selectedDef) : null, true);
            SetCardSubject(selectedStored != null ? (object)selectedStored : mItemGrid);
            mBar.gameObject.SetActive(false);
            ClearCost(0);
            if (selectedStored != null && selectedDef != null)
            {
                var tier = (EquipmentTier)selectedStored.tier;
                mCardTitle.text = EquipmentTiers.Colored(selectedDef.Name, selectedDef.hasTiers ? tier : EquipmentTier.Orange);
                mCardSub.text = string.Empty;
                mCardBody.text = Loc.Format("camp.melt_gives", YieldText(ItemStash.MeltYield(selectedDef, tier, selectedStored.level)));
            }
            else
            {
                mCardTitle.text = Loc.Get("smithy.crucible");
                mCardSub.text = string.Empty;
                mCardBody.text = string.Empty;
            }
            mAction.gameObject.SetActive(true);
            mActionLabel.text = Loc.Get("camp.melt");
            mActionButton.interactable = selectedStored != null;
            StackMobileCard();
        }

        /// <summary>Yuvanın içi koyu çukur: arkadaki ateş yuvadan görünmez, yuva oyulmuş gibi durur.</summary>
        private static void SlotHollow(RectTransform cell, Vector2 size)
        {
            var hollow = HudFactory.Icon(cell, "Hollow", MainMenuScreen.SoftGlow, size * 0.95f);
            hollow.preserveAspect = false;
            hollow.color = SlotHollowColor;
            hollow.raycastTarget = false;
        }

        private void MeltSelectedPortrait()
        {
            if (data == null || mItem < 0)
                return;
            var drops = ItemStash.Melt(data, mItem);
            ProgressStore.Save(data);
            // Sıradaki eşya seçili kalır (eritme peş peşe akar).
            mItem = Mathf.Min(mItem, data.storedItems.Count - 1);
            // Eşya kaideye düşer; düşünce köz ve kazanç (UpdateMobileShowcase).
            mMeltAt = Time.unscaledTime;
            pendingYield = YieldRiseText(drops);
            RefreshMobileCrucible();
        }

        private string pendingYield;

        private void MeltAllPortrait()
        {
            if (data?.storedItems == null || data.storedItems.Count == 0)
                return;
            var total = new Dictionary<(CraftMaterial, EquipmentTier), int>();
            while (data.storedItems.Count > 0)
                foreach (var drop in ItemStash.Melt(data, 0))
                    total[(drop.Material, drop.Tier)] = (total.TryGetValue((drop.Material, drop.Tier), out var n) ? n : 0) + drop.Count;
            ProgressStore.Save(data);
            mItem = -1;
            var drops = new List<MaterialDrop>();
            foreach (var pair in total)
                drops.Add(new MaterialDrop(pair.Key.Item1, pair.Key.Item2, pair.Value));
            RefreshMobileCrucible();
            MeltBurst();
            Burst(ShowcasePoint(), new Color(1f, 0.85f, 0.4f), 40, 460f);
            Rise(YieldRiseText(drops));
        }

        private static string YieldRiseText(IReadOnlyList<MaterialDrop> drops)
        {
            var text = new StringBuilder();
            foreach (var drop in drops)
            {
                if (text.Length > 0)
                    text.Append("  ");
                text.Append('+').Append(drop.Count).Append(' ').Append(CraftMaterials.ColoredName(drop.Material, drop.Tier));
            }
            return text.ToString();
        }

        private void MeltBurst()
        {
            Burst(ShowcasePoint() + new Vector2(0f, -60f), EmberColor, 36, 380f);
            Shake();
            SfxPlayer.Play(SfxId.EmberBurst);
            PlayBuy();
        }

        // ---- Raf ----

        private void BuildMobileShelf(RectTransform page)
        {
            const int columns = 2;
            const float cellW = 370f;
            const float cellH = 92f;
            var rows = Mathf.CeilToInt(CraftMaterials.Count / (float)columns);
            var grid = HudFactory.Rect(page, "Grid", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f),
                new Vector2(columns * cellW, rows * cellH));
            var size = (socketSprite != null ? socketSprite.rect.size : new Vector2(34f, 37f)) * 2.2f;
            for (var i = 0; i < CraftMaterials.Count; i++)
            {
                var material = (CraftMaterial)i;
                var cell = HudFactory.Rect(grid, "Cell_" + CraftMaterials.Key(material), new Vector2(0f, 1f),
                    new Vector2((i % columns) * cellW, -(i / columns) * cellH), new Vector2(cellW - 10f, cellH - 8f));
                cell.pivot = new Vector2(0f, 1f);
                MakeMaterialCellTappable(cell, HudFactory.Fill(cell, "Hit", Color.clear), material);
                var socket = HudFactory.Icon(cell, "Socket", socketSprite, size);
                Place(socket.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), size);
                socket.raycastTarget = false;
                var icon = HudFactory.Icon(socket.rectTransform, "Icon", CraftMaterials.Icon(material), Vector2.one * 44f);
                icon.raycastTarget = false;
                var name = HudFactory.Label(cell, "Name", font, 18, TextAnchor.LowerLeft, CardText);
                name.text = CraftMaterials.Name(material);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.x + 18f, 4f), new Vector2(cellW - size.x - 30f, 26f));
                PixelTextEffect.Apply(name);
                var counts = HudFactory.Label(cell, "Counts", font, 18, TextAnchor.UpperLeft, Color.white);
                counts.supportRichText = true;
                Place(counts.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.x + 18f, -4f), new Vector2(cellW - size.x - 30f, 26f));
                counts.rectTransform.pivot = new Vector2(0f, 1f);
                name.rectTransform.pivot = new Vector2(0f, 0f);
                PixelTextEffect.Apply(counts);
                mMaterials.Add((material, icon, name, counts));
                mShelfCells.Add(cell);
            }
            // Adlar aynı boyda: en uzunu sığmıyorsa hepsi küçük.
            var fontSize = 18;
            foreach (var cell in mMaterials)
                if (cell.name.preferredWidth > cellW - size.x - 30f)
                    fontSize = 15;
            foreach (var cell in mMaterials)
                cell.name.fontSize = fontSize;
        }

        private void RefreshMobileShelf()
        {
            foreach (var (material, icon, name, counts) in mMaterials)
            {
                var key = CraftMaterials.Key(material);
                var any = data.MaterialTotal(key) > 0;
                counts.text = any ? CountsText(data, key) : "<color=#6b625a>0</color>";
                icon.color = any ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                name.color = any ? CardText : new Color(0.55f, 0.52f, 0.6f);
            }
        }

        // ---- Kart ve tek düğme ----

        private void BuildMobileCard(RectTransform area)
        {
            var buyArt = Art(PortraitArt + "camp_buy");
            var buySize = buyArt != null ? buyArt.rect.size * BuyScale : new Vector2(250f, 103f);
            var cardArt = Art(PortraitArt + "camp_card");
            var size = (cardArt != null ? cardArt.rect.size : new Vector2(206f, 64f)) * CardScale;
            mCardBase = size.y;
            mCardTarget = size.y;
            mCard = HudFactory.Rect(area, "Card", new Vector2(0.5f, 0f), new Vector2(0f, ActionBottom + buySize.y - BuyOverlap), size);
            mCard.pivot = new Vector2(0.5f, 0f);
            if (cardArt != null)
            {
                var tiled = Sprite.Create(cardArt.texture, cardArt.textureRect, new Vector2(0.5f, 0.5f), cardArt.pixelsPerUnit, 0,
                    SpriteMeshType.FullRect, CardBorder);
                tiled.name = cardArt.name + "_tiled";
                HudFactory.Sliced(mCard, "Face", tiled, true, CardScale);
            }
            mCardContent = HudFactory.Rect(mCard, "Content", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(mCardContent);
            mCardGroup = mCardContent.gameObject.AddComponent<CanvasGroup>();
            // Kart içindeki yazılar dokunmayı tutmaz; yalnız gövde penceresi kaydırma için tutar.
            mCardGroup.blocksRaycasts = true;

            const float left = 56f;
            var width = size.x - left * 2f;
            mCardTitle = HudFactory.Label(mCardContent, "Title", font, 24, TextAnchor.MiddleLeft, GoldText);
            mCardTitle.supportRichText = true;
            mCardTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(mCardTitle.rectTransform, new Vector2(0f, 1f), new Vector2(left, -52f), new Vector2(width, 36f));
            PixelTextEffect.Apply(mCardTitle);
            mCardSub = HudFactory.Label(mCardContent, "Sub", font, 16, TextAnchor.MiddleLeft, CardText);
            mCardSub.supportRichText = true;
            mCardSub.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(mCardSub.rectTransform, new Vector2(0f, 1f), new Vector2(left, -88f), new Vector2(width, 26f));
            PixelTextEffect.Apply(mCardSub);

            mBar = HudFactory.Rect(mCardContent, "Bar", new Vector2(0f, 1f), new Vector2(left, -118f), new Vector2(width, 8f));
            mBar.pivot = new Vector2(0f, 1f);
            HudFactory.Fill(mBar, "Back", PipEmpty).raycastTarget = false;
            mBarFill = HudFactory.Fill(mBar, "Fill", GoldText);
            mBarFill.raycastTarget = false;
            mBarFill.rectTransform.anchorMin = Vector2.zero;
            mBarFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            mBarFill.rectTransform.offsetMin = mBarFill.rectTransform.offsetMax = Vector2.zero;

            mCardBodyView = HudFactory.Rect(mCardContent, "BodyView", new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            Place(mCardBodyView, new Vector2(0f, 1f), new Vector2(left, -122f), new Vector2(width, 40f));
            HudFactory.Fill(mCardBodyView, "Catch", Color.clear).raycastTarget = true;
            mCardBodyView.gameObject.AddComponent<RectMask2D>();
            mCardBody = HudFactory.Label(mCardBodyView, "Body", font, 17, TextAnchor.UpperLeft, CardText);
            mCardBody.supportRichText = true;
            mCardBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            mCardBody.verticalOverflow = VerticalWrapMode.Overflow;
            mCardBody.lineSpacing = 1.1f;
            Place(mCardBody.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(width, 40f));
            PixelTextEffect.Apply(mCardBody);
            mCardBodyScroll = mCardBodyView.gameObject.AddComponent<ScrollRect>();
            mCardBodyScroll.content = mCardBody.rectTransform;
            mCardBodyScroll.viewport = mCardBodyView;
            mCardBodyScroll.horizontal = false;
            mCardBodyScroll.movementType = ScrollRect.MovementType.Clamped;
            mCardBodyScroll.scrollSensitivity = 20f;

            for (var i = 0; i < 5; i++)
            {
                var icon = HudFactory.Icon(mCardContent, "CostIcon" + i, null, Vector2.one * 26f);
                icon.raycastTarget = false;
                var label = HudFactory.Label(mCardContent, "Cost" + i, font, 16, TextAnchor.MiddleLeft, CardText);
                label.supportRichText = true;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                PixelTextEffect.Apply(label);
                mCost.Add((icon, label));
            }

            mAction = HudFactory.Rect(area, "Action", new Vector2(0.5f, 0f), new Vector2(0f, ActionBottom + buySize.y / 2f), buySize);
            mAction.pivot = new Vector2(0.5f, 0.5f);
            var face = HudFactory.Icon(mAction, "Face", buyArt, buySize);
            face.raycastTarget = true;
            mActionButton = mAction.gameObject.AddComponent<Button>();
            mActionButton.targetGraphic = face;
            var colors = mActionButton.colors;
            colors.pressedColor = new Color(0.78f, 0.72f, 0.9f, 1f);
            colors.disabledColor = new Color(0.5f, 0.48f, 0.56f, 1f);
            mActionButton.colors = colors;
            mActionLabel = HudFactory.Label(mAction, "Label", font, 24, TextAnchor.MiddleCenter, Color.white);
            mActionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            mActionLabel.raycastTarget = false;
            UiFactory.Stretch(mActionLabel.rectTransform);
            mActionLabel.rectTransform.offsetMin = new Vector2(0f, 4f);
            PixelTextEffect.Apply(mActionLabel).OutlineColor = new Color(0.08f, 0.03f, 0.14f, 1f);
            // Geliştirmede basılı tutunca tekrarlanır (SHA-239); eritme tekrarlanmaz.
            var actionHold = mActionButton.gameObject.AddComponent<HoldRepeat>();
            actionHold.Step = ForgeStep;
            actionHold.CanRepeat = () => mTab != SmithyTab.Items;
            mActionButton.onClick.AddListener(() =>
            {
                if (actionHold.SwallowClick())
                    return;
                if (mTab == SmithyTab.Items)
                    MeltSelectedPortrait();
                else if (selectedPiece != null)
                    UpgradePiece(selectedPiece);
            });
        }

        private void SetCardSubject(object subject)
        {
            if (ReferenceEquals(subject, mCardSubject))
                return;
            mCardSubject = subject;
            mCardShownAt = Time.unscaledTime;
        }

        private void SetCost(int row, Sprite icon, string text)
        {
            if (row >= mCost.Count)
                return;
            mCost[row].icon.sprite = icon;
            mCost[row].icon.enabled = icon != null;
            mCost[row].label.text = text;
            mCost[row].label.enabled = true;
        }

        private void ClearCost(int from)
        {
            for (var i = from; i < mCost.Count; i++)
            {
                mCost[i].icon.enabled = false;
                mCost[i].label.enabled = false;
                mCost[i].label.text = string.Empty;
            }
        }

        /// <summary>Gövde yazısı ve bedel satırları alt alta (iki sütun); kart gerekirse desen boyu uzar.</summary>
        private void StackMobileCard()
        {
            const float left = 56f;
            var width = mCard.sizeDelta.x - left * 2f;
            var top = mBar.gameObject.activeSelf ? -136f : string.IsNullOrEmpty(mCardSub.text) ? -92f : -120f;
            // İki sütun; bir bedel yazısı yarım sütuna sığmıyorsa (uzun malzeme adı) hepsi tek sütun, alt alta (SHA-187).
            var columnWidth = width / 2f - 40f;
            var columns = 2;
            var costCount = 0;
            foreach (var (_, label) in mCost)
                if (label.enabled)
                {
                    costCount++;
                    if (label.preferredWidth > columnWidth)
                        columns = 1;
                }
            var costHeight = costCount > 0 ? ((costCount + columns - 1) / columns) * 34f : 0f;

            // Gövde yazısı kartın en uzun halini aşarsa görünen kısım kesilir, kalanı parmakla kaydırılır (SHA-264).
            var tile = CardTilePixels * CardScale;
            var room = mCardBase + SmithyCardMaxTiles * tile - CardBottomPad - costHeight - 10f + top;
            var body = mCardBody.rectTransform;
            var fullHeight = string.IsNullOrEmpty(mCardBody.text) ? 0f : mCardBody.preferredHeight;
            body.sizeDelta = new Vector2(width, fullHeight);
            body.anchoredPosition = Vector2.zero;
            var bodyHeight = Mathf.Min(fullHeight, Mathf.Max(40f, room));
            mCardBodyView.anchoredPosition = new Vector2(left, top);
            mCardBodyView.sizeDelta = new Vector2(width, bodyHeight);
            mCardBodyScroll.StopMovement();
            mCardBodyScroll.vertical = fullHeight > bodyHeight + 0.5f;
            var y = top - bodyHeight - 10f;
            var shown = 0;
            for (var i = 0; i < mCost.Count; i++)
            {
                if (!mCost[i].label.enabled)
                    continue;
                var column = shown % columns;
                var x = left + column * (width / 2f);
                var rowY = y - (shown / columns) * 34f;
                Place(mCost[i].icon.rectTransform, new Vector2(0f, 1f), new Vector2(x, rowY), Vector2.one * 26f);
                Place(mCost[i].label.rectTransform, new Vector2(0f, 1f), new Vector2(x + 36f, rowY),
                    new Vector2(columns == 1 ? width - 40f : columnWidth, 28f));
                shown++;
            }
            var end = -y + costHeight + CardBottomPad;
            var tiles = Mathf.Clamp(Mathf.CeilToInt((end - mCardBase) / tile - 0.01f), 0, SmithyCardMaxTiles);
            mCardTarget = mCardBase + tiles * tile;
        }

        // ---- Açma, kapama, sekmeler ----

        private void OpenSmithyPortrait(SmithyTab tab)
        {
            var wasOpen = IsSmithyOpen;
            smithy.SetActive(true);
            smithy.transform.SetAsLastSibling();
            if (fade != null)
                fade.transform.SetAsLastSibling();
            var previous = mTab;
            mTab = tab;
            station = tab;
            foreach (var pair in mTabs)
            {
                var active = pair.Key == tab;
                pair.Value.socket.sprite = active && socketSelectedSprite != null ? socketSelectedSprite : socketSprite;
                pair.Value.label.color = active ? GoldText : new Color(0.62f, 0.58f, 0.7f);
            }
            SwapPage(wasOpen ? previous : tab, tab);
            mShowcase.gameObject.SetActive(tab != SmithyTab.Materials);
            mCard.gameObject.SetActive(tab != SmithyTab.Materials);
            mAction.gameObject.SetActive(tab != SmithyTab.Materials);
            mMeltAt = -10f;
            mIntro.Clear();
            switch (tab)
            {
                case SmithyTab.Materials:
                    RefreshMobileShelf();
                    mIntro.AddRange(mShelfCells);
                    break;
                case SmithyTab.Items:
                    if (previous != tab || !wasOpen)
                        mItem = data.storedItems != null && data.storedItems.Count > 0 ? 0 : -1;
                    RefreshMobileCrucible();
                    foreach (Transform cell in mItemGrid)
                        mIntro.Add((RectTransform)cell);
                    break;
                default:
                    OpenWorkshop();
                    foreach (var entry in mPieces)
                        if (entry.piece.Subclass == shownSubclass)
                            mIntro.Add(entry.rect);
                    break;
            }
            mIntroAt = Time.unscaledTime + (wasOpen ? 0.08f : 0.15f);
            foreach (var cell in mIntro)
                cell.localScale = Vector3.zero;
            if (!wasOpen)
            {
                mBankTarget = data.bank;
                mBankShown = data.bank;
                mBackdrop.anchoredPosition = BackdropTargetPortrait();
            }
            else if (previous != tab)
            {
                SfxPlayer.Play(SfxId.UiClick);
            }
        }

        private void SwapPage(SmithyTab from, SmithyTab to)
        {
            FinishPageSwap();
            foreach (var pair in mPages)
            {
                pair.Value.gameObject.SetActive(pair.Key == to || pair.Key == from);
                pair.Value.anchoredPosition = Vector2.zero;
                SetAreaAlpha(pair.Value, 1f, pair.Key == to);
            }
            if (from == to)
                return;
            mSwapOut = mPages[from];
            mSwapIn = mPages[to];
            mSwapDir = StationOrder(to) < StationOrder(from) ? 1f : -1f;
            mSwapAt = Time.unscaledTime;
            SetAreaAlpha(mSwapOut, 1f, false);
            SetAreaAlpha(mSwapIn, 0f, true);
            mSwapIn.anchoredPosition = new Vector2(-mSwapDir * PageSwapDistance, 0f);
        }

        private void FinishPageSwap()
        {
            if (mSwapIn == null)
                return;
            mSwapOut.gameObject.SetActive(false);
            mSwapOut.anchoredPosition = Vector2.zero;
            SetAreaAlpha(mSwapOut, 1f, true);
            mSwapIn.anchoredPosition = Vector2.zero;
            SetAreaAlpha(mSwapIn, 1f, true);
            mSwapOut = mSwapIn = null;
        }

        private void CloseSmithyPortrait()
        {
            ClearSparks();
            FinishPageSwap();
            smithy.SetActive(false);
            Refresh();
        }

        /// <summary>Örs'ün yenilenmesi (seçim, alt sınıf, takım, dövme) telefonda bu ekrana gelir.</summary>
        private IEnumerable<RackRow> PortraitPieceRows()
        {
            foreach (var entry in mPieces)
                yield return new RackRow { Piece = entry.piece };
        }

        private void RefreshSmithyPortrait()
        {
            if (mTab == SmithyTab.Workshop)
                RefreshMobileAnvil();
        }

        // ---- Vitrin, kart, sayaç, kıvılcım ----

        private void ShowOnPedestal(Sprite sprite, bool lit)
        {
            if (sprite != mShowSprite)
            {
                mShowSprite = sprite;
                mShowPoppedAt = Time.unscaledTime;
            }
            mShowIcon.sprite = sprite;
            mShowIcon.enabled = sprite != null;
            mShowIcon.color = lit ? Color.white : new Color(0.62f, 0.6f, 0.7f, 0.95f);
        }

        /// <summary>Vitrindeki parçanın Fx katmanındaki yeri (kıvılcım oradan saçılır).</summary>
        private Vector2 ShowcasePoint() =>
            fxLayer.InverseTransformPoint(mShowItem.TransformPoint(Vector3.zero));

        private Vector2 BackdropTargetPortrait()
        {
            var h = smithyRoot.rect.height > 1f ? smithyRoot.rect.height : 1778f;
            var w = smithyRoot.rect.width > 1f ? smithyRoot.rect.width : 800f;
            var size = new Vector2(h * mBackdropAspect, h);
            mBackdrop.sizeDelta = size;
            var x = -(StationSpot(mTab).x - 0.5f) * size.x;
            var limit = Mathf.Max(0f, (size.x - w) * 0.5f);
            return new Vector2(Mathf.Clamp(x, -limit, limit), 0f);
        }

        private void Rise(string text)
        {
            mRise.text = text;
            mRiseAt = Time.unscaledTime;
        }

        private void UpdateSmithyPortrait()
        {
            var time = Time.unscaledTime;
            var dt = Time.unscaledDeltaTime;

            mBackdrop.anchoredPosition = Vector2.Lerp(mBackdrop.anchoredPosition, BackdropTargetPortrait(), 1f - Mathf.Exp(-4f * dt));
            var shaking = time < shakeUntil;
            mStage.anchoredPosition = shaking
                ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 7f * ((shakeUntil - time) / ShakeSeconds)
                : Vector2.zero;

            // Sayfa geçişi: eski sayfa kayıp söner, yenisi öbür yandan gelir.
            if (mSwapIn != null)
            {
                var t = Mathf.Clamp01((time - mSwapAt) / PageSwapSeconds);
                var outT = Mathf.Clamp01(t / 0.6f);
                var inT = Mathf.Clamp01((t - 0.25f) / 0.75f);
                mSwapOut.anchoredPosition = new Vector2(mSwapDir * PageSwapDistance * outT * outT, 0f);
                SetAreaAlpha(mSwapOut, 1f - outT, false);
                var ease = 1f - (1f - inT) * (1f - inT) * (1f - inT);
                mSwapIn.anchoredPosition = new Vector2(-mSwapDir * PageSwapDistance * (1f - ease), 0f);
                SetAreaAlpha(mSwapIn, ease, true);
                if (t >= 1f)
                    FinishPageSwap();
            }

            // Vitrin: parça ve kaide, parça sırası ile başlığın arasında ortada; parça süzülür, yeni seçimde belirir.
            var areaHeight = mArea.rect.height;
            var low = PieceRowY + 80f;
            var high = areaHeight - 250f;
            mShowcase.anchoredPosition = new Vector2(0f, Mathf.Max(low + 120f, (low + high) * 0.5f));
            var pop = Mathf.Clamp01((time - mShowPoppedAt) / 0.35f);
            var punch = (time - mShowPunchAt) / 0.3f;
            var scale = (pop < 1f ? EaseOutBack(pop) : 1f) * (punch >= 0f && punch < 1f ? 1f + 0.22f * Mathf.Sin(punch * Mathf.PI) : 1f);
            var hover = new Vector2(0f, ShowcaseHover + Mathf.Sin(time * 2f) * 6f);
            if (mMeltAt > 0f)
            {
                var m = (time - mMeltAt) / MeltSeconds;
                if (m >= 1f)
                {
                    mMeltAt = -10f;
                    ShowOnPedestal(null, true);
                    mShowItem.localScale = Vector3.one;
                    if (mTab == SmithyTab.Items)
                        RefreshMobileCrucible();
                    MeltBurst();
                    if (!string.IsNullOrEmpty(pendingYield))
                        Rise(pendingYield);
                    pendingYield = null;
                    mShowItem.anchoredPosition = hover;
                    mShowItem.localScale = Vector3.one;
                }
                else
                {
                    mShowItem.anchoredPosition = Vector2.Lerp(hover, new Vector2(0f, -40f), m * m);
                    mShowItem.localScale = Vector3.one * (1f - 0.7f * m);
                    mShowIcon.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.2f), m);
                }
            }
            else
            {
                mShowItem.anchoredPosition = hover;
                mShowItem.localScale = Vector3.one * scale;
            }

            // Kart: yeni konuda içerik söner ve kayarak gelir; boy yumuşakça kayar.
            var c = Mathf.Clamp01((time - mCardShownAt) / CardFadeSeconds);
            var eased = 1f - (1f - c) * (1f - c);
            mCardGroup.alpha = eased;
            mCardContent.anchoredPosition = new Vector2(0f, -CardSlide * (1f - eased));
            var size = mCard.sizeDelta;
            size.y = Mathf.Abs(size.y - mCardTarget) < 0.5f ? mCardTarget : Mathf.Lerp(size.y, mCardTarget, 1f - Mathf.Exp(-CardResizeSpeed * dt));
            mCard.sizeDelta = size;
            mAction.localScale = Vector3.one * (mActionButton.interactable ? 1f + 0.03f * Mathf.Max(0f, Mathf.Sin(time * 3.2f)) : 1f);

            // Altın sayacı.
            if (data != null && data.bank != mBankTarget)
            {
                var spent = mBankTarget - data.bank;
                mBankFrom = mBankShown;
                mBankTarget = data.bank;
                mBankChangedAt = time;
                if (spent > 0)
                {
                    mSpend.text = "-" + spent.ToString("N0");
                    mSpentAt = time;
                }
            }
            var b = Mathf.Clamp01((time - mBankChangedAt) / BankCountSeconds);
            mBankShown = b >= 1f ? mBankTarget : Mathf.Lerp(mBankFrom, mBankTarget, 1f - (1f - b) * (1f - b));
            mBank.text = Mathf.RoundToInt(mBankShown).ToString("N0");
            var s = (time - mSpentAt) / SpendSeconds;
            mSpend.enabled = s >= 0f && s < 1f;
            if (mSpend.enabled)
            {
                mSpend.rectTransform.anchoredPosition = new Vector2(-24f, -40f + 26f * s);
                mSpend.color = new Color(mSpend.color.r, mSpend.color.g, mSpend.color.b, 1f - s * s);
            }

            // Yükselen yazı vitrinin üstünden.
            var r = (time - mRiseAt) / RiseSeconds;
            mRise.enabled = r >= 0f && r < 1f;
            if (mRise.enabled)
            {
                mRise.rectTransform.anchoredPosition = mShowcase.anchoredPosition + new Vector2(0f, ShowcaseHover + 140f + 70f * r);
                mRiseGroup.alpha = r < 0.7f ? 1f : (1f - r) / 0.3f;
            }

            for (var i = 0; i < mIntro.Count; i++)
            {
                if (mIntro[i] == null)
                    continue;
                var k = (time - mIntroAt - i * IntroStep) / 0.28f;
                mIntro[i].localScale = Vector3.one * (k <= 0f ? 0f : k >= 1f ? 1f : EaseOutBack(k));
            }
            if (mIntro.Count > 0 && time - mIntroAt - mIntro.Count * IntroStep > 0.3f)
                mIntro.Clear();

            UpdateSparks();
            if (UiInput.BackPressed && (confirm == null || !confirm.activeSelf))
                CloseSmithy();
        }
    }
}
