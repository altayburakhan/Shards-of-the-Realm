using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sandık açılınca çıkan "3 yükseltmeden birini seç" ekranı. Oyun bu sırada duraklatılmıştır
    /// (UI zamandan bağımsız çalışır). Her seçenek ince ahşap çerçeveli bir parşömen kart (PixelLab): türü, oyuk kutuda
    /// simgesi, adı, kademesi (alınmış kademeler altın, alınacak olan yeşil) ve açıklaması. Sınıf yükseltmesinde sağ üstte
    /// alt dalın arması durur; üstüne gelince alt dalın adı ve ne yaptığı yazar. Fare üstüne gelince kart hafifçe kalkar;
    /// tıklayınca seçim run'a iletilir ve ekran kapanır.
    /// Arayüzünü kendisi kurar; buton ve fare geri çağrıları her açılışta (Awake) yeniden bağlanır.
    /// </summary>
    public class UpgradeChoiceScreen : MonoBehaviour
    {
        public const float ReferenceHeight = 360f;
        public const int CardCount = UpgradeRoller.MaxOfferSize;
        /// <summary>Üçten fazla kart sunulunca sığsınlar diye bu kadar küçülür.</summary>
        public const float CrowdedCardScale = 0.78f;
        public static string Title => Loc.Get("upgrades.title");
        /// <summary>Kâhin (Kamp): "Yeniden at (1)".</summary>
        public static string RerollText(int left) => Loc.Format("upgrades.reroll", left);
        public bool IsRerollShown => rerollButton != null && rerollButton.gameObject.activeSelf;
        public static readonly Vector2 CardSize = new Vector2(190f, 270f);
        /// <summary>Kart çiziminin 9-dilim kenarları: ahşap çerçeve ve pirinç köşeler.</summary>
        public static readonly Vector4 CardBorder = new Vector4(20f, 20f, 20f, 20f);
        /// <summary>Bundan çok alınabilen yükseltmede (ör. İyileşme) sahip sayısı yazılmaz.</summary>
        public const int CountShownUpTo = 10;

        private const int FontSize = 8;
        /// <summary>Açıklama sığmazsa yazı en fazla bu boyuta kadar küçülür.</summary>
        private const int MinFontSize = 6;
        private const int TitleSize = 16;
        private const float CardGap = 12f;
        private const float CardY = -12f;
        private const float SocketSize = 72f;
        private const float IconSize = 64f;
        private const float TextWidth = 152f;
        private const float DescriptionTop = -14f;
        /// <summary>
        /// Açıklama alanı: kademe kutucuklarının altından kartın alt çerçevesinin iç kenarına kadar (kart 270, çerçeve 20;
        /// eskiden 116'ydı ve alt çerçeveye taşıyordu, uzun yazı "sığıyor" sayılıp küçülmüyordu: SHA-63).
        /// </summary>
        private const float DescriptionHeight = 96f;
        private static Vector2 DescriptionCenter => new Vector2(0f, DescriptionTop - DescriptionHeight * 0.5f);
        private const float PipSize = 8f;
        private const float PipGap = 4f;
        private const float HoverLift = 4f;
        private const float EmblemSize = 32f;
        private const float TipWidth = 180f;
        private const float TipPadding = 6f;

        private static readonly float[] LineSpacings = { 1.4f, 1.25f, 1.1f };
        private static readonly Color InkColor = new Color(0.23f, 0.13f, 0.08f, 1f);
        private static readonly Color Heading = new Color(0.45f, 0.15f, 0.09f, 1f);
        private static readonly Color Gold = new Color(1f, 0.84f, 0.45f, 1f);
        private static readonly Color Next = new Color(0.25f, 0.62f, 0.25f, 1f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.72f);

        [SerializeField] private DungeonRun run;
        [SerializeField] private Font font;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite socketSprite;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Button[] cards = new Button[0];
        [SerializeField] private Text[] kinds = new Text[0];
        [SerializeField] private Image[] icons = new Image[0];
        [SerializeField] private Text[] names = new Text[0];
        [SerializeField] private Text[] levels = new Text[0];
        [SerializeField] private RectTransform[] pipRows = new RectTransform[0];
        [SerializeField] private Text[] descriptions = new Text[0];
        [SerializeField] private Image[] emblems = new Image[0];
        [Tooltip("Alt dalların (UpgradeDefinition.subclass) armaları, subclassIds sırasıyla.")]
        [SerializeField] private string[] subclassIds = new string[0];
        [SerializeField] private Sprite[] subclassIcons = new Sprite[0];
        [SerializeField] private RectTransform tip;
        [SerializeField] private Button rerollButton;
        [SerializeField] private Text rerollLabel;
        [SerializeField] private Text tipText;

        private readonly List<UpgradeDefinition> offer = new List<UpgradeDefinition>();

        public bool IsShown => panel != null && panel.activeSelf;
        /// <summary>Başlık, kartlar ve ipucunun kapladığı yükseklik: referans ekrana sığmalı.</summary>
        public float PreferredContentHeight => CardSize.y + 48f;

        public int VisibleCardCount
        {
            get
            {
                var count = 0;
                foreach (var card in cards)
                {
                    if (card.gameObject.activeSelf)
                        count++;
                }
                return count;
            }
        }

        /// <summary>
        /// Kart yazısı: ad, açıklama ve kaç kez alındığı. Tier'lı yükseltmede alınacak tier, alt sınıf ve o tier'ın açıklaması.
        /// </summary>
        public static string CardText(UpgradeDefinition upgrade, int owned)
        {
            if (!upgrade.IsTiered)
                return $"{upgrade.Name}\n\n{upgrade.DescriptionAt(1)}\n\n{Loc.Format("upgrades.owned", owned, upgrade.MaxLevel)}";
            var next = Mathf.Min(owned + 1, upgrade.MaxLevel);
            var subclass = string.IsNullOrEmpty(upgrade.subclass) ? "" : $" [{upgrade.subclass}]";
            return $"{upgrade.Name}{subclass}\n{Loc.Format("upgrades.tier", next, upgrade.MaxLevel)}\n\n{upgrade.DescriptionAt(next)}";
        }

        /// <summary>Kartın üstündeki tür satırı: genel, silah ya da ana sınıfın adı (alt dalı arması gösterir).</summary>
        public static string KindText(UpgradeDefinition upgrade) =>
            upgrade.category == UpgradeCategory.Class
                ? SubclassCatalog.ClassName(upgrade.classId)
                : upgrade.category == UpgradeCategory.Weapon ? Loc.Get("upgrade_category.weapon") : Loc.Get("upgrade_category.general");

        /// <summary>Armanın bilgi kutusu: alt dalın adı (altın) ve ne yaptığı.</summary>
        public static string TipText(string subclass)
        {
            var info = SubclassCatalog.Find(subclass);
            return string.IsNullOrEmpty(info.Description)
                ? $"<color=#ffd673>{info.Name}</color>"
                : $"<color=#ffd673>{info.Name}</color>\n{info.Description}";
        }

        /// <summary>Gösterilen kartın arması (yoksa null).</summary>
        public Sprite EmblemOf(int index) => index < emblems.Length && emblems[index].enabled ? emblems[index].sprite : null;

        public bool IsTipShown => tip != null && tip.gameObject.activeSelf;
        public string ShownTipText => tipText != null ? tipText.text : string.Empty;

        /// <summary>Kademe satırı: tier'lıda alınacak kademe, birikende sahip olunan (çok birikende boş).</summary>
        public static string LevelText(UpgradeDefinition upgrade, int owned)
        {
            if (upgrade.IsTiered)
                return Loc.Format("gamemenu.tier", Mathf.Min(owned + 1, upgrade.MaxLevel), upgrade.MaxLevel);
            return upgrade.MaxLevel <= CountShownUpTo ? Loc.Format("upgrades.owned", owned, upgrade.MaxLevel) : string.Empty;
        }

        public string CardLabel(int index)
        {
            var player = run != null ? run.PlayerUpgrades : null;
            return index < offer.Count ? CardText(offer[index], player != null ? player.CountOf(offer[index]) : 0) : string.Empty;
        }

        /// <summary>Sahne kurulurken: kart ve simge kutusu çizimleri (Bind'den önce).</summary>
        public void SetArt(Sprite card, Sprite socket)
        {
            cardSprite = card;
            socketSprite = socket;
        }

        /// <summary>Sahne kurulurken: alt dalların armaları (ids[i] -> icons[i]).</summary>
        public void SetSubclassIcons(string[] ids, Sprite[] icons)
        {
            subclassIds = ids ?? new string[0];
            subclassIcons = icons ?? new Sprite[0];
        }

        private Sprite SubclassIcon(string subclass)
        {
            for (var i = 0; i < subclassIds.Length && i < subclassIcons.Length; i++)
            {
                if (subclassIds[i] == subclass)
                    return subclassIcons[i];
            }
            return null;
        }

        public void Bind(DungeonRun dungeonRun, Font labelFont = null)
        {
            if (isActiveAndEnabled && run != null)
                run.UpgradeOfferRequested -= Show;

            run = dungeonRun;
            if (labelFont != null)
                font = labelFont;

            EnsureBuilt();
            Wire();
            Hide();

            if (isActiveAndEnabled && run != null)
                run.UpgradeOfferRequested += Show;
        }

        /// <summary>
        /// Ekran açıldıktan sonra tıklamaların yok sayıldığı süre (gerçek zaman; oyun durur): saldırı tuşuna basmaya devam
        /// eden oyuncu (ör. mimik ölürken) yanlışlıkla bir kart seçmesin.
        /// </summary>
        public const float DefaultInputGuardSeconds = 0.6f;

        public float InputGuardSeconds { get; set; } = DefaultInputGuardSeconds;

        /// <summary>
        /// Koruma sürerken tıklamaya devam edilirse koruma uzar: oyuncu bu kadar saniye tıklamadan durunca biter. Böylece
        /// saldırı tuşunu uzun süre art arda basan oyuncu da yanlışlıkla kart seçmez (SHA-12).
        /// </summary>
        public const float QuietSeconds = 0.35f;
        /// <summary>Korunurken kartların soluk görünümü (tıklanamaz oldukları anlaşılsın).</summary>
        public const float GuardedCardAlpha = 0.55f;

        private float shownAt = float.NegativeInfinity;
        private float lastGuardedPressAt = float.NegativeInfinity;

        /// <summary>Açılış koruması sürüyor mu (tıklamalar yok sayılır)?</summary>
        public bool IsGuarded => GuardedAt(Time.realtimeSinceStartup);

        /// <summary>Verilen anda korunuyor mu: açılıştan beri süre dolmadıysa ya da korunurken son basıştan beri sessizlik yoksa.</summary>
        public bool GuardedAt(float now) =>
            now - shownAt < InputGuardSeconds || (lastGuardedPressAt >= shownAt && now - lastGuardedPressAt < QuietSeconds);

        /// <summary>Oyuncu bastı (fare, dokunma): koruma sürüyorsa uzatır.</summary>
        public void NotePress(float now)
        {
            if (IsShown && GuardedAt(now))
                lastGuardedPressAt = now;
        }

        public void Show(IReadOnlyList<UpgradeDefinition> upgrades)
        {
            // Kâhin'in yeniden atması da ekranı yeniler: o zaman koruma yeniden başlamaz (oyuncu zaten bilerek tıkladı).
            if (!IsShown)
            {
                shownAt = Time.realtimeSinceStartup;
                lastGuardedPressAt = float.NegativeInfinity;
            }
            EnsureBuilt();
            Wire();
            offer.Clear();
            offer.AddRange(upgrades);
            shownCount = Mathf.Clamp(offer.Count, 1, cards.Length);

            var player = run != null ? run.PlayerUpgrades : null;
            for (var i = 0; i < cards.Length; i++)
            {
                var visible = i < offer.Count;
                cards[i].gameObject.SetActive(visible);
                Lift(i, false);
                emblems[i].enabled = false;
                if (visible)
                    Fill(i, offer[i], player != null ? player.CountOf(offer[i]) : 0);
            }

            HideTip();
            PlaceFrame();
            RefreshReroll();
            // Sandıktan mı özellik küresinden mi: başlık teklifin kaynağını söyler.
            if (titleText != null)
                titleText.text = run != null && !string.IsNullOrEmpty(run.PendingUpgradeTitle) ? run.PendingUpgradeTitle : Title;
            panel.SetActive(true);
            // Açılışta kartlar hemen soluk başlasın.
            shownGuarded = !IsGuarded;
            RefreshGuard();
        }

        /// <summary>Armanın üstüne gelindi: kartın sağ üstünün altında alt dalın adı ve açıklaması.</summary>
        public void ShowTip(int index)
        {
            if (index < 0 || index >= offer.Count || string.IsNullOrEmpty(offer[index].subclass))
                return;
            tipText.text = TipText(offer[index].subclass);
            var height = tipText.preferredHeight + TipPadding * 2f + 3f;
            tip.sizeDelta = new Vector2(TipWidth, height);
            var card = (RectTransform)cards[index].transform;
            tip.anchoredPosition = card.anchoredPosition + EmblemCenter + new Vector2(EmblemSize * 0.5f, -EmblemSize * 0.5f - 2f);
            tip.gameObject.SetActive(true);
            tip.SetAsLastSibling();
        }

        private void RefreshReroll()
        {
            if (rerollButton == null)
                return;
            var can = run != null && run.CanRerollOffer;
            rerollButton.gameObject.SetActive(can);
            if (can)
                rerollLabel.text = RerollText(run.RerollsLeft);
        }

        /// <summary>Kâhin: seçenekleri yeniden atar (run yeni teklifi gönderir, ekran onu gösterir).</summary>
        public bool ClickReroll() => IsShown && !IsGuarded && run != null && run.RerollOffer();

        public void HideTip()
        {
            if (tip != null)
                tip.gameObject.SetActive(false);
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        /// <summary>Karta tıklamak: seçimi run'a iletir ve ekranı kapatır.</summary>
        public bool ClickCard(int index)
        {
            if (!IsShown || IsGuarded || index < 0 || index >= offer.Count || run == null || !run.ChooseUpgrade(index))
                return false;
            SfxPlayer.Play(SfxId.UpgradeChosen);

            Hide();
            return true;
        }

        private void Awake()
        {
            EnsureBuilt();
            LocalizedText.HideRetired(this);
            Wire();
            Hide();
        }

        private bool shownGuarded;

        private void Update()
        {
            if (!IsShown)
                return;
            if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame))
                NotePress(Time.realtimeSinceStartup);
            RefreshGuard();
        }

        /// <summary>Korunurken kartlar soluk ve tıklanamaz; koruma bitince açılır (Update'ten; testlerde elle).</summary>
        public void RefreshGuard()
        {
            var guarded = IsGuarded;
            if (guarded == shownGuarded)
                return;
            shownGuarded = guarded;
            foreach (var card in cards)
            {
                if (card == null)
                    continue;
                card.interactable = !guarded;
                if (!card.TryGetComponent(out CanvasGroup group))
                    group = card.gameObject.AddComponent<CanvasGroup>();
                group.alpha = guarded ? GuardedCardAlpha : 1f;
            }
            if (rerollButton != null)
                rerollButton.interactable = !guarded;
        }

        private void OnEnable()
        {
            if (run != null)
                run.UpgradeOfferRequested += Show;
        }

        private void OnDisable()
        {
            if (run != null)
                run.UpgradeOfferRequested -= Show;
        }

        private void Fill(int index, UpgradeDefinition upgrade, int owned)
        {
            // Telefonda armanın bilgi kutusu açılmaz (üstüne gelme yok): tür satırı alt sınıfın adını yazar (SHA-223).
            kinds[index].text = Core.MobileTuning.Active && !string.IsNullOrEmpty(upgrade.subclass)
                ? SubclassCatalog.Find(upgrade.subclass).Name
                : KindText(upgrade);
            icons[index].sprite = upgrade.icon;
            icons[index].enabled = upgrade.icon != null;
            names[index].text = upgrade.Name;
            levels[index].text = LevelText(upgrade, owned);
            BuildPips(pipRows[index], upgrade.IsTiered ? upgrade.MaxLevel : 0, owned);
            var emblem = string.IsNullOrEmpty(upgrade.subclass) ? null : SubclassIcon(upgrade.subclass);
            emblems[index].sprite = emblem;
            emblems[index].enabled = emblem != null;

            var next = upgrade.IsTiered ? Mathf.Min(owned + 1, upgrade.MaxLevel) : owned + 1;
            descriptions[index].text = upgrade.DescriptionAt(next);
            // Sahnede eski (daha uzun) alanla kurulmuş olabilir: yeri ve boyu her seferinde düzeltilir.
            Place(descriptions[index].rectTransform, DescriptionCenter, new Vector2(TextWidth, DescriptionHeight));
            Fit(descriptions[index], DescriptionHeight);
        }

        /// <summary>Kademe kutucukları: alınmışlar altın, alınacak olan yeşil, kalanlar soluk.</summary>
        private static void BuildPips(RectTransform row, int count, int owned)
        {
            for (var i = row.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                    Destroy(row.GetChild(i).gameObject);
                else
                    DestroyImmediate(row.GetChild(i).gameObject);
            }
            var width = count * PipSize + Mathf.Max(0, count - 1) * PipGap;
            for (var i = 0; i < count; i++)
            {
                var pip = HudFactory.Rect(row, "Pip" + i, new Vector2(0.5f, 0.5f),
                    new Vector2(-width * 0.5f + PipSize * 0.5f + i * (PipSize + PipGap), 0f), Vector2.one * PipSize);
                HudFactory.Fill(pip, "Edge", InkColor);
                var color = i < owned ? Gold : i == owned ? Next : new Color(0.55f, 0.45f, 0.35f, 1f);
                HudFactory.Fill(pip, "Face", color, 1f);
            }
        }

        /// <summary>
        /// Metin kutusuna sığana kadar önce satır aralığını daraltır, yetmezse yazıyı küçültür (uzun açıklamalar kartın
        /// altından taşmasın).
        /// </summary>
        private static void Fit(Text text, float maxHeight)
        {
            for (var size = FontSize; size >= MinFontSize; size--)
            {
                text.fontSize = size;
                foreach (var spacing in LineSpacings)
                {
                    text.lineSpacing = spacing;
                    if (text.preferredHeight <= maxHeight)
                        return;
                }
            }
        }

        private void Wire()
        {
            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveAllListeners();
                rerollButton.onClick.AddListener(() => ClickReroll());
            }
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                cards[i].onClick.RemoveAllListeners();
                cards[i].onClick.AddListener(() => ClickCard(index));
                var hover = cards[i].GetComponent<HoverRelay>();
                if (hover == null)
                    continue;
                hover.Entered = () => Lift(index, true);
                hover.Exited = () => Lift(index, false);
                var emblemHover = emblems.Length > i ? emblems[i].GetComponent<HoverRelay>() : null;
                if (emblemHover == null)
                    continue;
                emblemHover.Entered = () => ShowTip(index);
                emblemHover.Exited = () => HideTip();
            }
        }

        private int shownCount = UpgradeRoller.DefaultOfferSize;

        /// <summary>Kartın boyu: üçten fazla kart sunulunca küçülür.</summary>
        public static float CardScale(int count) => count > UpgradeRoller.DefaultOfferSize ? CrowdedCardScale : 1f;

        private void Lift(int index, bool lifted)
        {
            var rect = (RectTransform)cards[index].transform;
            var portrait = Core.PlatformInfo.IsPortrait;
            var scale = portrait ? PortraitCardScale(shownCount) : CardScale(shownCount);
            rect.localScale = Vector3.one * scale;
            var position = portrait ? PortraitCardPosition(index, shownCount) : new Vector2(CardX(index, shownCount), CardY);
            rect.anchoredPosition = position + new Vector2(0f, lifted ? HoverLift : 0f);
        }

        /// <summary>Dik ekranda (SHA-142) kartlar iki sütunlu ızgarada; dörtten fazlasında küçülür.</summary>
        public static float PortraitCardScale(int count) => count > 4 ? CrowdedCardScale : 0.98f;

        private const int PortraitColumns = 2;

        /// <summary>Dik ekranda index'inci kartın yeri: iki sütun, tek kalan son kart ortada; ızgara ekranın ortasında.</summary>
        public static Vector2 PortraitCardPosition(int index, int count)
        {
            var scale = PortraitCardScale(count);
            var rows = (count + PortraitColumns - 1) / PortraitColumns;
            var row = index / PortraitColumns;
            var inRow = Mathf.Min(PortraitColumns, count - row * PortraitColumns);
            var column = index % PortraitColumns;
            var stepX = (CardSize.x + CardGap) * scale;
            var stepY = (CardSize.y + CardGap) * scale;
            var x = (column - (inRow - 1) * 0.5f) * stepX;
            var y = (rows - 1) * 0.5f * stepY - row * stepY;
            return new Vector2(x, y + CardY);
        }

        /// <summary>Dik ekranda kart ızgarasının yarı yüksekliği (başlık üstüne, Yeniden at altına konur).</summary>
        private static float PortraitHalfHeight(int count)
        {
            var scale = PortraitCardScale(count);
            var rows = (count + PortraitColumns - 1) / PortraitColumns;
            return (rows * CardSize.y + (rows - 1) * CardGap) * scale * 0.5f;
        }

        /// <summary>Başlık, ipucu ve Yeniden at: dikte ızgaranın üstüne / altına ve ekran genişliğine.</summary>
        private void PlaceFrame()
        {
            var portrait = Core.PlatformInfo.IsPortrait;
            var half = portrait ? PortraitHalfHeight(shownCount) : CardSize.y * 0.5f;
            var width = portrait ? PortraitTextWidth : 600f;
            if (titleText != null)
                Place(titleText.rectTransform, new Vector2(0f, CardY + half + 28f), new Vector2(width, 20f));
            if (hintText != null)
                Place(hintText.rectTransform, new Vector2(0f, CardY + half + 12f), new Vector2(width, 10f));
            if (rerollButton != null)
                ((RectTransform)rerollButton.transform).anchoredPosition = new Vector2(0f, CardY - half - 16f);
        }

        private const float PortraitTextWidth = 380f;
        private Text hintText;

        /// <summary>Armanın kartın ortasına göre yeri: sağ üst köşe, çerçevenin hemen içi.</summary>
        private static Vector2 EmblemCenter => new Vector2(CardSize.x * 0.5f - 34f, CardSize.y * 0.5f - 34f);

        /// <summary>count kart ortalanınca index'inci kartın yatay yeri.</summary>
        public static float CardX(int index, int count) =>
            (index - (count - 1) * 0.5f) * (CardSize.x + CardGap) * CardScale(count);

        // ---- Arayüz kurulumu: 640x360 referans ekranda, ortaya göre mutlak yerleşim ----

        private void EnsureBuilt()
        {
            if (panel != null)
                return;

            if (font == null)
                font = UiFactory.DefaultFont();

            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            UiFactory.Stretch((RectTransform)panel.transform);
            // Arkadaki oyunu karartır ve tıklamaları tutar.
            HudFactory.Fill(panel.transform, "Dim", Dim).raycastTarget = true;
            var root = (RectTransform)panel.transform;

            var title = HudFactory.Label(root, "Title", UiFonts.Title, TitleSize, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            Place(title.rectTransform, new Vector2(0f, CardY + CardSize.y * 0.5f + 28f), new Vector2(600f, 20f));
            LocalizedText.Set(title, "upgrades.title");
            titleText = title;

            var hint = HudFactory.Label(root, "Hint", font, FontSize, TextAnchor.MiddleCenter, new Color(0.85f, 0.78f, 0.62f));
            hint.enabled = false;
            // Başlığın altında (kartların altı HUD'a denk gelir).
            Place(hint.rectTransform, new Vector2(0f, CardY + CardSize.y * 0.5f + 12f), new Vector2(600f, 10f));
            hintText = hint;

            cards = new Button[CardCount];
            kinds = new Text[CardCount];
            icons = new Image[CardCount];
            names = new Text[CardCount];
            levels = new Text[CardCount];
            pipRows = new RectTransform[CardCount];
            descriptions = new Text[CardCount];
            emblems = new Image[CardCount];
            for (var i = 0; i < CardCount; i++)
                BuildCard(root, i);

            // Kâhin: kartların altında "Yeniden at"; hak yoksa gizli.
            var reroll = HudFactory.Rect(root, "Reroll", new Vector2(0.5f, 0.5f),
                new Vector2(0f, CardY - CardSize.y * 0.5f - 16f), new Vector2(120f, 20f));
            var rerollFrame = socketSprite != null ? HudFactory.Sliced(reroll, "Frame", socketSprite) : HudFactory.Fill(reroll, "Frame", HudFactory.Panel);
            rerollFrame.raycastTarget = true;
            rerollLabel = HudFactory.Label(reroll, "Label", font, FontSize, TextAnchor.MiddleCenter, Gold);
            UiFactory.Stretch(rerollLabel.rectTransform);
            rerollButton = reroll.gameObject.AddComponent<Button>();
            rerollButton.targetGraphic = rerollFrame;
            reroll.gameObject.SetActive(false);

            // Armanın bilgi kutusu (kartların önünde; sağ üst köşesi armanın sol altına denk gelir).
            tip = HudFactory.Rect(root, "SubclassTip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TipWidth, 40f));
            tip.pivot = new Vector2(1f, 1f);
            if (socketSprite != null)
                HudFactory.Sliced(tip, "Frame", socketSprite);
            else
                HudFactory.Frame(tip);
            tipText = HudFactory.Label(tip, "Text", font, FontSize, TextAnchor.UpperLeft, new Color(0.85f, 0.78f, 0.62f));
            var tipRect = tipText.rectTransform;
            tipRect.anchorMin = Vector2.zero;
            tipRect.anchorMax = Vector2.one;
            tipRect.offsetMin = new Vector2(TipPadding, TipPadding);
            tipRect.offsetMax = new Vector2(-TipPadding, -TipPadding);
            tipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tipText.lineSpacing = 1.3f;
            tip.gameObject.SetActive(false);
        }

        private void BuildCard(RectTransform root, int i)
        {
            var rect = HudFactory.Rect(root, "Card" + i, new Vector2(0.5f, 0.5f), new Vector2(CardX(i, UpgradeRoller.DefaultOfferSize), CardY), CardSize);
            var image = rect.gameObject.AddComponent<Image>();
            if (cardSprite != null)
                HudFactory.SetSliced(image, cardSprite);
            else
                image.color = new Color(0.86f, 0.76f, 0.6f, 1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f, 1f);
            colors.pressedColor = new Color(0.85f, 0.75f, 0.6f, 1f);
            button.colors = colors;
            rect.gameObject.AddComponent<HoverRelay>();
            cards[i] = button;

            var top = CardSize.y * 0.5f;
            kinds[i] = Ink(rect, "Kind", Heading, TextAnchor.MiddleCenter, new Vector2(0f, top - 24f), new Vector2(TextWidth, 10f));

            var socket = HudFactory.Rect(rect, "Socket", new Vector2(0.5f, 0.5f), new Vector2(0f, top - 68f), Vector2.one * SocketSize);
            if (socketSprite != null)
                HudFactory.Sliced(socket, "Frame", socketSprite);
            else
                HudFactory.Frame(socket);
            icons[i] = HudFactory.Icon(socket, "Icon", null, Vector2.one * IconSize);

            names[i] = Ink(rect, "Name", Heading, TextAnchor.MiddleCenter, new Vector2(0f, top - 114f), new Vector2(TextWidth, 10f));
            levels[i] = Ink(rect, "Level", InkColor, TextAnchor.MiddleCenter, new Vector2(0f, top - 127f), new Vector2(TextWidth, 10f));
            pipRows[i] = HudFactory.Rect(rect, "Pips", new Vector2(0.5f, 0.5f), new Vector2(0f, top - 139f), new Vector2(TextWidth, PipSize));

            // Kısa açıklama kartın ortasında dursun (alt yarı boş kalmasın), uzunu alanı doldurur.
            descriptions[i] = Ink(rect, "Description", InkColor, TextAnchor.MiddleCenter,
                DescriptionCenter, new Vector2(TextWidth, DescriptionHeight));
            descriptions[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            descriptions[i].lineSpacing = LineSpacings[0];

            // Alt dalın arması: üstüne gelince bilgi kutusu (tıklama karta geçer).
            emblems[i] = HudFactory.Icon(rect, "Emblem", null, Vector2.one * EmblemSize);
            emblems[i].rectTransform.anchoredPosition = EmblemCenter;
            emblems[i].raycastTarget = true;
            emblems[i].gameObject.AddComponent<HoverRelay>();
            emblems[i].enabled = false;
        }

        /// <summary>Parşömen üstüne mürekkeple yazı (gölgesiz).</summary>
        private Text Ink(RectTransform parent, string name, Color color, TextAnchor alignment, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = FontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place(text.rectTransform, center, size);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }
    }
}
