using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamp: run'lar arasında altınla kalıcı gelişim alınan yetenek ağacı. Dört sütun (Dayanıklılık, Saldırı, Hazine, Takla);
    /// her dalın temeli altta, ön koşullu düğümler üstte, aralarında çizgi. Düğümde yalnızca simge ve seviye kutucukları;
    /// kilitli düğüm soluk, alınabilenin çerçevesi yeşil, son seviyedeki altın. Ağaç bir pencerede (SkillTreeView):
    /// sürükleyince kayar, tekerlekle yakınlaşır. Üstüne gelince yanında bir pencere adını, etkisini ("+20 → +30 azami can")
    /// ve fiyatını ya da kilidini yazar; tıklayınca alınır (ses, kısa parıltı), kasa düşer, kaydedilir.
    /// [Maceraya Başla] karakter yaratma ekranını, [Geri] ana menüyü açar.
    /// </summary>
    public partial class CampScreen : MonoBehaviour
    {
        public enum NodeState
        {
            Locked,
            TooExpensive,
            Affordable,
            Maxed,
        }

        public static readonly Color GoldText = new Color(1f, 0.83f, 0.35f);
        public static readonly Color CantAfford = new Color(1f, 0.42f, 0.36f);
        public static readonly Color CanAfford = new Color(0.55f, 1f, 0.5f);
        public static readonly Color LineLocked = new Color(0.35f, 0.3f, 0.26f, 0.7f);
        public static readonly Color LineOpen = new Color(0.95f, 0.78f, 0.4f, 0.9f);

        // Sıralar RowStep aralıklı; ikili sırada düğümler ortanın iki yanında (PairSpread). Ağaç pencereden büyürse kaydırılır.
        private const float BaseRowY = 0f;
        private const float RowStep = 84f;
        /// <summary>İkili sırada düğümün ortadan uzaklığı.</summary>
        private const float PairSpread = 70f;
        private const float NodeSize = 52f;
        private const float IconSize = 36f;
        private const float TooltipWidth = 420f;
        private const float TooltipMinHeight = 56f;

        // Ağacın ölçüleri: yatayda sabitler, dik ekranda (CampScreen.Portrait) büyük düğümler.
        private float Row => portrait ? PortraitRowStep : RowStep;
        private float PairOffset => portrait ? PortraitPairOffset : PairSpread;
        private float NodeExtent => portrait ? PortraitNodeSize : NodeSize;
        public static readonly Color FrameAffordable = new Color(0.55f, 1f, 0.5f);
        private const float PunchSeconds = 0.25f;
        /// <summary>Kamp 1280x720 tuvalde: çizimlerin 1 pikseli 2 birim (640x360 HUD'la aynı kalınlık).</summary>
        public const float PixelScale = 2f;
        public const int DetailFontSize = 12;

        [Tooltip("Sınıfların ağaçları; seçili sınıfınki gösterilir (ClassCatalog.SelectedClassId).")]
        [SerializeField] private MetaUpgradeCatalog[] catalogs = new MetaUpgradeCatalog[0];
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite frame;
        [SerializeField] private Sprite coin;
        [SerializeField] private AudioClip buySound;
        [SerializeField] private Font font;
        [Tooltip("Kristal tableti: oyuk ve parçalar (CrystalShardsBuilder).")]
        [SerializeField] private Sprite tabletEmpty;
        [SerializeField] private Sprite[] tabletPieces = new Sprite[0];
        [Tooltip("Zindan dışındaki tabletler (Tapınak Kristali...), yan yana.")]
        [SerializeField] private ShardTabletScreen.TabletArt[] otherTablets = new ShardTabletScreen.TabletArt[0];
        [Tooltip("Maceraya Başla'nın açtığı sahne (karakter yaratma).")]
        [SerializeField] private string adventureScenePath;
        [SerializeField] private string menuScenePath;

        private readonly List<Node> nodes = new List<Node>();
        private readonly List<(Image line, MetaUpgradeDefinition parent)> lines = new List<(Image, MetaUpgradeDefinition)>();
        /// <summary>Her çizginin üstteki ucu (lines ile aynı sırada): sisli / gizli sırada çizgi de söner (CampScreen.Reveal).</summary>
        private readonly List<MetaUpgradeDefinition> lineChildren = new List<MetaUpgradeDefinition>();
        private ProgressData data;
        private Text bankLabel;
        private Text detail;
        private RectTransform tree;
        private RectTransform tooltip;
        private Text tooltipText;
        private Node hovered;
        private AudioSource audioSource;
        private MetaUpgradeCatalog catalog;
        private CanvasGroup fade;

        private class Node
        {
            public MetaUpgradeDefinition Upgrade;
            public RectTransform Rect;
            public Image Frame;
            public Image Icon;
            public Image[] Pips;
            /// <summary>Dik ekranda: alınabilir işareti (köşede altın).</summary>
            public Image Badge;
            public float PunchedAt = -10f;
        }

        public int Bank => data != null ? data.bank : 0;
        public int NodeCount => nodes.Count;
        public string DetailText => detail != null ? detail.text : string.Empty;
        public string TooltipText => tooltipText != null ? tooltipText.text : string.Empty;

        public void Configure(MetaUpgradeCatalog[] upgrades, Sprite backgroundSprite, Sprite frameSprite, Sprite coinSprite,
            AudioClip sound, Font labelFont)
        {
            catalogs = upgrades ?? new MetaUpgradeCatalog[0];
            background = backgroundSprite;
            frame = frameSprite;
            coin = coinSprite;
            buySound = sound;
            font = labelFont;
        }

        public string AdventureScenePath => adventureScenePath;

        public void SetTablet(Sprite empty, Sprite[] pieces)
        {
            tabletEmpty = empty;
            tabletPieces = pieces ?? new Sprite[0];
        }

        public void SetOtherTablets(ShardTabletScreen.TabletArt[] others) =>
            otherTablets = others ?? new ShardTabletScreen.TabletArt[0];

        /// <summary>Kamp'ta gösterilen bir tablet: çizimleri, takılı parça görüntüleri ve yazısı.</summary>
        private sealed class TabletView
        {
            public string Id;
            public Sprite Empty;
            public Sprite[] Pieces;
            public Image[] Images = new Image[0];
            public Text Label;
        }

        private readonly List<TabletView> tabletViews = new List<TabletView>();

        /// <summary>Çizimi olan tabletler, bölge sırasıyla (zindan, tapınak).</summary>
        private List<TabletView> TabletArts()
        {
            var list = new List<TabletView>();
            if (tabletEmpty != null)
                list.Add(new TabletView { Id = CrystalShards.DungeonTablet, Empty = tabletEmpty, Pieces = tabletPieces });
            foreach (var art in otherTablets)
            {
                if (art != null && art.empty != null)
                    list.Add(new TabletView { Id = art.id, Empty = art.empty, Pieces = art.pieces ?? new Sprite[0] });
            }
            return list;
        }

        /// <summary>Tablet yazıları ("Zindan Kristali 2/3", ...), alt alta.</summary>
        public string TabletText
        {
            get
            {
                var text = new StringBuilder();
                foreach (var view in tabletViews)
                {
                    if (view.Label != null)
                        text.Append(text.Length > 0 ? "\n" : string.Empty).Append(view.Label.text);
                }
                return text.ToString();
            }
        }

        /// <summary>Zindan tabletinin ayrıntısı (eski çağrılar).</summary>
        public static string TabletDetail(ProgressData progress) => TabletDetail(progress, CrystalShards.DungeonTablet);

        /// <summary>Tabletin üstüne gelince alttaki kutuda: hikâye, parçalar ve açtığı güç.</summary>
        public static string TabletDetail(ProgressData progress, string tablet)
        {
            var count = progress != null ? progress.ShardCount(tablet) : 0;
            var text = new StringBuilder();
            text.Append(Colored(Loc.Format("shard.progress", Loc.Get(CrystalShards.NameKey(tablet)), count,
                CrystalShards.PiecesPerTablet), GoldHex)).Append('\n').Append(Loc.Get(CrystalShards.LoreKey(tablet))).Append('\n');
            var reward = Loc.Get(CrystalShards.RewardNameKey(tablet));
            text.Append(count >= CrystalShards.PiecesPerTablet
                ? Colored(Loc.Format("shard.unlocked", reward), AffordHex)
                : Colored(Loc.Format("camp.tablet_reward", reward), MutedHex));
            return text.ToString();
        }

        /// <summary>
        /// Sol üstte, sıfırla düğmesinin altında kristal tabletleri yan yana (tek tablet varsa ortada büyük); toplanan
        /// parçalar takılı, altında adı ve sayısı. Üstüne gelince alttaki kutu anlatır.
        /// </summary>
        private void BuildTablet(RectTransform root)
        {
            tabletViews.Clear();
            portraitTabletLabels = false;
            var views = TabletArts();
            if (views.Count == 0)
                return;
            var size = views.Count == 1 ? 144f : 108f;
            const float gap = 18f;
            var total = views.Count * size + (views.Count - 1) * gap;
            for (var v = 0; v < views.Count; v++)
            {
                var view = views[v];
                var x = 24f + 135f - total / 2f + v * (size + gap);
                var box = HudFactory.Rect(root, "Tablet_" + view.Id, new Vector2(0f, 1f), new Vector2(x, -76f),
                    new Vector2(size, size));
                box.pivot = new Vector2(0f, 1f);
                var empty = HudFactory.Icon(box, "Empty", view.Empty, Vector2.one * size);
                empty.raycastTarget = true;
                view.Images = new Image[view.Pieces.Length];
                for (var i = 0; i < view.Images.Length; i++)
                    view.Images[i] = HudFactory.Icon(box, "Piece" + i, view.Pieces[i], Vector2.one * size);
                view.Label = HudFactory.Label(box, "Label", font, views.Count == 1 ? 16 : 14, TextAnchor.UpperCenter, GoldText);
                view.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(view.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(size + gap, 40f));
                view.Label.rectTransform.pivot = new Vector2(0.5f, 1f);
                var id = view.Id;
                var hover = box.gameObject.AddComponent<HoverRelay>();
                hover.Entered = () =>
                {
                    if (detail != null)
                        detail.text = TabletDetail(data, id);
                };
                hover.Exited = () =>
                {
                    if (detail != null)
                        detail.text = string.Empty;
                };
                tabletViews.Add(view);
            }
        }

        /// <summary>Tabletin yazısı: tek tabletse "Zindan Kristali 2/3", yan yanaysa ad ve altında sayı.</summary>
        private string TabletLabelText(string tablet, bool compact)
        {
            var count = data != null ? data.ShardCount(tablet) : 0;
            var name = Loc.Get(CrystalShards.NameKey(tablet));
            return compact
                ? name + "\n" + count + "/" + CrystalShards.PiecesPerTablet
                : Loc.Format("shard.progress", name, count, CrystalShards.PiecesPerTablet);
        }

        private void RefreshTablet()
        {
            foreach (var view in tabletViews)
            {
                for (var i = 0; i < view.Images.Length; i++)
                    view.Images[i].enabled = data != null && data.HasShard(view.Id, i);
                if (view.Label != null)
                    view.Label.text = portraitTabletLabels
                        ? (data != null ? data.ShardCount(view.Id) : 0) + "/" + CrystalShards.PiecesPerTablet
                        : TabletLabelText(view.Id, tabletViews.Count > 1);
            }
        }

        public void Bind(string adventureScene, string menuScene)
        {
            adventureScenePath = adventureScene;
            menuScenePath = menuScene;
        }

        public static string ClassName(string id)
        {
            foreach (var option in ClassCatalog.All)
            {
                if (option.Id == id)
                    return option.Name;
            }
            return id;
        }

        public static NodeState StateOf(MetaUpgradeDefinition upgrade, ProgressData progress)
        {
            if (!MetaShop.IsUnlocked(upgrade, progress))
                return NodeState.Locked;
            if (MetaShop.IsMaxed(upgrade, progress))
                return NodeState.Maxed;
            return MetaShop.CanBuy(upgrade, progress) ? NodeState.Affordable : NodeState.TooExpensive;
        }

        /// <summary>Bu seviyedeki toplam etki, açıklamanın biçimiyle ("+20 azami can").</summary>
        public static string EffectAt(MetaUpgradeDefinition upgrade, int level)
        {
            var value = upgrade.ValueAt(level);
            var shown = upgrade.IsPercent ? value * 100f : Mathf.Abs(value);
            return upgrade.DescribeValue(shown);
        }

        /// <summary>"Kilitli: Toparlanma sv.1 ve 3. Darbe sv.1 gerekir".</summary>
        public static string LockText(MetaUpgradeDefinition upgrade)
        {
            var need = Loc.Format("camp.requirement", upgrade.requires.Name, upgrade.requiresLevel);
            if (upgrade.requiresAlso != null)
                need = Loc.Format("camp.requirement_and", need,
                    Loc.Format("camp.requirement", upgrade.requiresAlso.Name, upgrade.requiresAlsoLevel));
            return Loc.Format("camp.locked", need);
        }

        private const string GoldHex = "#FFD45A";
        private const string MutedHex = "#A89C8C";
        private const string AffordHex = "#8CFF80";
        private const string CantAffordHex = "#FF6B5C";

        private static string Colored(string text, string hex) => $"<color={hex}>{text}</color>";

        /// <summary>Alttaki ayrıntı satırı: ad, seviye, etki şimdi → sonra, fiyat ya da kilit.</summary>
        public static string Detail(MetaUpgradeDefinition upgrade, ProgressData progress)
        {
            var level = MetaShop.LevelOf(upgrade, progress);
            var state = StateOf(upgrade, progress);
            var text = new StringBuilder();
            text.Append(Colored(upgrade.Name, GoldHex)).Append("  (").Append(level).Append('/')
                .Append(upgrade.MaxLevel).Append(")\n");
            switch (state)
            {
                case NodeState.Locked:
                    text.Append(Loc.Format("camp.per_level", upgrade.Describe())).Append('\n')
                        .Append(Colored(LockText(upgrade), MutedHex));
                    break;
                case NodeState.Maxed:
                    text.Append(EffectAt(upgrade, level)).Append('\n').Append(Colored(Loc.Get("camp.max_level"), GoldHex));
                    break;
                default:
                    text.Append(level > 0 ? EffectAt(upgrade, level) + "  →  " : string.Empty)
                        .Append(EffectAt(upgrade, level + 1)).Append('\n')
                        .Append(Colored(Loc.Format("camp.price", MetaShop.NextCost(upgrade, progress)),
                            state == NodeState.Affordable ? AffordHex : CantAffordHex));
                    break;
            }
            return text.ToString();
        }

        /// <summary>Bir seviye satın almayı dener; alınırsa kaydeder ve ekranı günceller.</summary>
        public bool TryBuy(MetaUpgradeDefinition upgrade)
        {
            data ??= ProgressStore.LoadSettled();
            if (!MetaShop.Buy(upgrade, data))
            {
                // Altın yetmiyor ya da kilitli.
                SfxPlayer.Play(SfxId.UiError);
                return false;
            }
            SfxPlayer.Play(SfxId.Purchase);
            ProgressStore.Save(data);
            var node = nodes.Find(n => n.Upgrade == upgrade);
            if (node != null)
                node.PunchedAt = Time.unscaledTime;
            if (audioSource != null && buySound != null)
                audioSource.PlayOneShot(buySound, AudioPrefs.Effects);
            Refresh();
            if (tooltipText != null)
                tooltipText.text = Detail(upgrade, data);
            return true;
        }

        public static string ResetLabel => Loc.Format("camp.reset_button", MetaShop.ResetCost);
        public static string NothingToResetText => Loc.Get("camp.nothing_to_reset");

        private GameObject confirm;
        private Text confirmText;

        public bool IsConfirmOpen => confirm != null && confirm.activeSelf;
        public string ConfirmText => confirmText != null ? confirmText.text : string.Empty;
        private IEnumerable<MetaUpgradeDefinition> TreeUpgrades =>
            catalog != null ? catalog.upgrades : (IEnumerable<MetaUpgradeDefinition>)new MetaUpgradeDefinition[0];

        /// <summary>Onay penceresinin yazısı: ne olacağı ve kasanın sonra ne olacağı.</summary>
        public static string ResetSummary(int refund, int bank) =>
            Loc.Format("camp.reset_summary", Colored(Loc.Format("common.gold_amount", MetaShop.ResetCost), CantAffordHex),
                Colored(Loc.Format("common.gold_amount", refund), GoldHex), bank,
                Colored((bank - MetaShop.ResetCost + refund).ToString(), GoldHex));

        /// <summary>Sıfırla düğmesi: yapılabiliyorsa onay penceresini açar, yapılamıyorsa nedenini yazar.</summary>
        public void AskReset()
        {
            data ??= ProgressStore.LoadSettled();
            var refund = MetaShop.Refund(TreeUpgrades, data);
            if (!MetaShop.CanReset(TreeUpgrades, data))
            {
                SfxPlayer.Play(SfxId.UiError);
                if (detail != null)
                    detail.text = MetaShop.Spent(TreeUpgrades, data) <= 0
                        ? NothingToResetText
                        : Colored(Loc.Format("camp.reset_not_enough", MetaShop.ResetCost), CantAffordHex);
                return;
            }
            if (confirmText != null)
                confirmText.text = ResetSummary(refund, data.bank);
            if (confirm != null)
                confirm.SetActive(true);
        }

        /// <summary>Onaylandı: gelişimler sıfırlanır, altın geri döner (ücret düşülür), kaydedilir.</summary>
        public bool ConfirmReset()
        {
            data ??= ProgressStore.LoadSettled();
            var refund = MetaShop.Refund(TreeUpgrades, data);
            CloseConfirm();
            if (!MetaShop.Reset(TreeUpgrades, data))
            {
                SfxPlayer.Play(SfxId.UiError);
                return false;
            }
            SfxPlayer.Play(SfxId.Purchase);
            ProgressStore.Save(data);
            Refresh();
            if (detail != null)
                detail.text = Loc.Format("camp.reset_done", MetaShop.ResetCost, Colored(Loc.Format("common.gold_amount", refund), GoldHex));
            return true;
        }

        public void CloseConfirm()
        {
            if (confirm != null)
                confirm.SetActive(false);
        }

        public void StartAdventure() => Load(adventureScenePath);

        public void Back() => Load(menuScenePath);

        public const float SceneFadeSeconds = 0.4f;

        public bool IsLoading { get; private set; }

        /// <summary>Kararıp sahneyi yükler (bir kez).</summary>
        private void Load(string path)
        {
            if (IsLoading || string.IsNullOrEmpty(path) || !Application.isPlaying)
                return;
            IsLoading = true;
            StartCoroutine(FadeOutAndLoad(path));
        }

        private System.Collections.IEnumerator FadeOutAndLoad(string path)
        {
            if (fade != null)
                yield return UiFactory.Fade(fade, fade.alpha, 1f, SceneFadeSeconds);
            Time.timeScale = 1f;
            SceneManager.LoadScene(path);
        }

        // Önceki sahne kararıp geldi: siyahtan açılır.
        private void Start()
        {
            if (fade != null && Application.isPlaying)
                StartCoroutine(UiFactory.Fade(fade, 1f, 0f, SceneFadeSeconds));
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            data = ProgressStore.LoadSettled();
            catalog = MetaUpgradeCatalog.ForClass(catalogs, ClassCatalog.SelectedClassId);
            portrait = Core.PlatformInfo.IsPortrait;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            Build();
            Refresh();
            OpenSmithyIfRequested();
        }

        private void Update()
        {
            foreach (var node in nodes)
            {
                var t = (Time.unscaledTime - node.PunchedAt) / PunchSeconds;
                node.Rect.localScale = Vector3.one * (t >= 0f && t < 1f ? 1f + 0.15f * Mathf.Sin(t * Mathf.PI) : 1f);
            }
            if (portrait)
                UpdatePortrait();
            UpdateMist();
            // Kolun B'si / Esc: Demirci açıksa onu kapatır (UpdateSmithy), değilse onay penceresini, o da yoksa menüye döner.
            var back = UiInput.BackPressed && Application.isPlaying;
            var smithyWasOpen = IsSmithyOpen;
            UpdateSmithy();
            if (back && !smithyWasOpen)
            {
                if (confirm != null && confirm.activeSelf)
                    CloseConfirm();
                else
                    Back();
            }
        }

        /// <summary>Kasaya altın ekler (test aracı); eksi değer düşer, kasa 0'ın altına inmez.</summary>
        public void AddBank(int amount)
        {
            data ??= ProgressStore.LoadSettled();
            data.bank = Mathf.Max(0, data.bank + amount);
            ProgressStore.Save(data);
            Refresh();
        }

        private void Refresh()
        {
            if (bankLabel != null)
                bankLabel.text = data.bank.ToString();
            RefreshTablet();
            foreach (var node in nodes)
            {
                var state = StateOf(node.Upgrade, data);
                var level = MetaShop.LevelOf(node.Upgrade, data);
                var dim = state == NodeState.Locked ? 0.4f : 1f;
                var tint = state == NodeState.Maxed ? GoldText : state == NodeState.Affordable ? FrameAffordable : Color.white;
                node.Frame.color = new Color(tint.r, tint.g, tint.b, dim);
                node.Icon.color = new Color(dim, dim, dim, state == NodeState.Locked ? 0.6f : 1f);
                for (var i = 0; i < node.Pips.Length; i++)
                    SetPip(node.Pips[i], i, level, node.Pips.Length);
            }
            foreach (var (line, parent) in lines)
                line.color = MetaShop.LevelOf(parent, data) > 0 ? LineOpen : LineLocked;
            if (portrait)
                RefreshCard();
            ApplyReveal();
        }

        private void Build()
        {
            if (font == null)
                font = UiFactory.DefaultFont();
            var root = (RectTransform)transform;

            if (background != null)
            {
                var image = HudFactory.Icon(root, "Background", background, Vector2.zero);
                image.preserveAspect = false;
                UiFactory.Stretch(image.rectTransform);
            }
            var shade = HudFactory.Fill(root, "Shade", new Color(0f, 0f, 0f, portrait ? PortraitShade : 0.35f));
            shade.raycastTarget = false;
            if (portrait)
            {
                BuildPortrait(root);
            }
            else
            {
                BuildLandscape(root);
            }
            BuildSmithy(root);
            BuildConfirm(root);

            // En son: her şeyin üstünde; açılışta siyah.
            fade = UiFactory.CreateFadeOverlay(root);
            fade.alpha = 1f;
        }

        /// <summary>PC ve yatay ekran: başlık, kasa, kayan ağaç, alttaki ayrıntı, düğmeler, tablet, üstüne gelince pencere.</summary>
        private void BuildLandscape(RectTransform root)
        {
            var title = HudFactory.Label(root, "Title", UiFonts.Title, 48, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            title.text = Loc.Format("camp.title", ClassName(ClassCatalog.SelectedClassId));
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 56f));

            BuildBank(root);

            // Ağaç penceresi: başlığın altından ayrıntı panelinin üstüne; dışı kırpılır, sürükleme ve tekerlek burada.
            var viewport = HudFactory.Rect(root, "TreeView", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(viewport);
            viewport.offsetMin = new Vector2(24f, 150f);
            viewport.offsetMax = new Vector2(-24f, -76f);
            BuildTree(viewport);

            // Ayrıntı: çerçeveli koyu panelde, küçük ve satır aralığı geniş (arka planın üstünde okunsun).
            var panel = HudFactory.Rect(root, "DetailPanel", new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(720f, 84f));
            HudFactory.Fill(panel, "Dim", new Color(0.04f, 0.03f, 0.06f, 0.88f), 2f);
            if (frame != null)
                HudFactory.Sliced(panel, "Frame", frame, false, PixelScale);
            detail = HudFactory.Label(panel, "Detail", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.92f, 0.9f, 0.86f));
            detail.supportRichText = true;
            detail.lineSpacing = 1.45f;
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.Stretch(detail.rectTransform);
            detail.rectTransform.offsetMin = new Vector2(16f, 8f);
            detail.rectTransform.offsetMax = new Vector2(-16f, -8f);
            detail.text = string.Empty;

            var start = MenuWidgets.FramedButton(root, "Start", Loc.Get("creation.start"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(150f, 34f), new Vector2(280f, 46f));
            start.onClick.AddListener(StartAdventure);
            var back = MenuWidgets.FramedButton(root, "Back", Loc.Get("common.back"), font, 16, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(-150f, 34f), new Vector2(200f, 46f));
            back.onClick.AddListener(Back);

            // Sol üstte ücretli sıfırlama (kasa sağ üstte).
            var reset = MenuWidgets.FramedButton(root, "Reset", ResetLabel, font, 16, frame, null, PixelScale,
                new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(270f, 36f));
            ((RectTransform)reset.transform).pivot = new Vector2(0f, 1f);
            reset.onClick.AddListener(AskReset);
            BuildTablet(root);
            BuildSmithyButton(root);
            BuildTooltip(root);
        }

        /// <summary>Ağaç penceresi (dışı kırpılır, sürükleme ve tekerlek burada), düğümler ve aralarındaki çizgiler.</summary>
        private void BuildTree(RectTransform viewport)
        {
            HudFactory.Fill(viewport, "Catcher", new Color(0f, 0f, 0f, 0f)).raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            tree = HudFactory.Rect(viewport, "Tree", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            if (catalog != null)
            {
                foreach (var upgrade in catalog.upgrades)
                {
                    if (upgrade != null)
                        nodes.Add(BuildNode(upgrade, NodePosition(upgrade)));
                }
                // Çizgiler düğümlerin altında çizilsin.
                foreach (var node in nodes)
                {
                    foreach (var required in new[] { node.Upgrade.requires, node.Upgrade.requiresAlso })
                    {
                        if (required == null)
                            continue;
                        var parent = nodes.Find(n => n.Upgrade == required);
                        if (parent == null)
                            continue;
                        var line = BuildLine(parent.Rect.anchoredPosition, node.Rect.anchoredPosition);
                        line.transform.SetAsFirstSibling();
                        lines.Add((line, parent.Upgrade));
                        lineChildren.Add(node.Upgrade);
                    }
                }
            }
            var view = viewport.gameObject.AddComponent<SkillTreeView>();
            // Telefonda ağaç tek sayfaya sığdırılmaz, parmakla kaydırılır (SHA-177).
            view.ScrollMode = portrait;
            view.Bind(tree, Bounds());
        }

        /// <summary>Sıfırlama onayı: ekranı karartan perde, ortada çerçeveli pencere, [Sıfırla] ve [Vazgeç].</summary>
        private void BuildConfirm(RectTransform root)
        {
            var veil = HudFactory.Rect(root, "ResetConfirm", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(veil);
            confirm = veil.gameObject;
            // Perde arkadaki düğmelere tıklanmasın diye fareyi yakalar.
            HudFactory.Fill(veil, "Veil", new Color(0f, 0f, 0f, 0.85f)).raycastTarget = true;

            var window = HudFactory.Rect(veil, "Window", new Vector2(0.5f, 0.5f), Vector2.zero,
                portrait ? new Vector2(740f, 380f) : new Vector2(800f, 240f));
            HudFactory.Fill(window, "Dim", new Color(0.04f, 0.03f, 0.06f, 0.95f), 2f);
            if (frame != null)
                HudFactory.Sliced(window, "Frame", frame, false, PixelScale);

            var title = HudFactory.Label(window, "Title", UiFonts.Title, 32, TextAnchor.MiddleCenter, Color.white);
            PixelTextEffect.ApplyGold(title);
            title.text = Loc.Get("camp.reset_title");
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(600f, 30f));

            confirmText = HudFactory.Label(window, "Text", font, portrait ? 20 : DetailFontSize, TextAnchor.MiddleCenter, new Color(0.92f, 0.9f, 0.86f));
            confirmText.supportRichText = true;
            confirmText.lineSpacing = portrait ? 1.3f : 1.6f;
            confirmText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(confirmText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, portrait ? 16f : 8f),
                portrait ? new Vector2(680f, 200f) : new Vector2(760f, 90f));

            var buttonSize = portrait ? new Vector2(240f, 64f) : new Vector2(180f, 40f);
            var buttonFont = portrait ? 22 : 16;
            var buttonX = portrait ? 140f : 110f;
            var yes = MenuWidgets.FramedButton(window, "Confirm", Loc.Get("camp.reset_confirm"), font, buttonFont, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(-buttonX, 30f), buttonSize);
            yes.onClick.AddListener(() => ConfirmReset());
            var no = MenuWidgets.FramedButton(window, "Cancel", Loc.Get("common.cancel"), font, buttonFont, frame, null, PixelScale,
                new Vector2(0.5f, 0f), new Vector2(buttonX, 30f), buttonSize);
            no.onClick.AddListener(CloseConfirm);
            confirm.SetActive(false);
        }

        private void BuildBank(RectTransform root)
        {
            var bank = HudFactory.Rect(root, "Bank", Vector2.one, new Vector2(-24f, -24f), new Vector2(150f, 36f));
            if (frame != null)
                HudFactory.Sliced(bank, "Frame", frame, false, PixelScale);
            var icon = HudFactory.Icon(bank, "Coin", coin, new Vector2(18f, 18f));
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(18f, 18f));
            bankLabel = HudFactory.Label(bank, "Amount", font, 16, TextAnchor.MiddleRight, GoldText);
            Place(bankLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(100f, 30f));
        }

        /// <summary>
        /// Ağaçtaki yer (SHA-185, tek gövde): sıra aşağıdan yukarı; sırada iki düğüm varsa branch 0 solda, 1 sağda, tek
        /// düğüm ortada.
        /// </summary>
        private Vector2 NodePosition(MetaUpgradeDefinition upgrade)
        {
            var y = BaseRowY + upgrade.tier * Row;
            var paired = catalog.upgrades.Exists(u => u != null && u != upgrade && u.tier == upgrade.tier);
            return new Vector2(paired ? (upgrade.branch == 0 ? -PairOffset : PairOffset) : 0f, y);
        }

        private Node BuildNode(MetaUpgradeDefinition upgrade, Vector2 position)
        {
            if (portrait)
                return BuildPortraitNode(upgrade, position);
            var rect = HudFactory.Rect(tree, "Node_" + upgrade.id, new Vector2(0.5f, 0.5f), position,
                new Vector2(NodeSize, NodeSize));
            var node = new Node { Upgrade = upgrade, Rect = rect };
            node.Frame = frame != null ? HudFactory.Sliced(rect, "Frame", frame, false, PixelScale) : HudFactory.Fill(rect, "Frame", HudFactory.Panel);
            node.Frame.raycastTarget = true;

            // Yalnızca simge; seviye kutucukları çerçevenin altında.
            node.Icon = HudFactory.Icon(rect, "Icon", upgrade.icon, new Vector2(IconSize, IconSize));
            Place(node.Icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(IconSize, IconSize));

            node.Pips = new Image[upgrade.MaxLevel];
            for (var i = 0; i < node.Pips.Length; i++)
                node.Pips[i] = MakePip(rect, i, node.Pips.Length, PipPixels, 0f, -3f, 0f);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = node.Frame;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => TryBuy(upgrade));
            var hover = rect.gameObject.AddComponent<HoverRelay>();
            hover.Entered += () => ShowTooltip(node);
            hover.Exited += () => HideTooltip(node);
            return node;
        }

        /// <summary>
        /// Düğümlerin ağaçta kapladığı alan (pencere sınırı ve ilk ortalama için). Genişlik bütün ağacın; yükseklik yalnız
        /// görünen sıraların (gizli sıralara kaydırılamaz, CampScreen.Reveal).
        /// </summary>
        private Rect Bounds()
        {
            if (nodes.Count == 0)
                return new Rect(-NodeExtent, -NodeExtent, NodeExtent * 2f, NodeExtent * 2f);
            var min = nodes[0].Rect.anchoredPosition;
            var max = min;
            foreach (var node in nodes)
            {
                var position = node.Rect.anchoredPosition;
                min.x = Mathf.Min(min.x, position.x);
                max.x = Mathf.Max(max.x, position.x);
                if (revealedTier >= 0 && IsHidden(node.Upgrade))
                    continue;
                min.y = Mathf.Min(min.y, position.y);
                max.y = Mathf.Max(max.y, position.y);
            }
            var pad = Vector2.one * NodeExtent * (portrait ? 0.6f : 1f);
            return Rect.MinMaxRect(min.x - pad.x, min.y - pad.y, max.x + pad.x, max.y + pad.y);
        }

        /// <summary>Üstüne gelinen düğümün yanında açılan pencere (ağacın kırpmasının dışında, her şeyin üstünde).</summary>
        private void BuildTooltip(RectTransform root)
        {
            tooltip = HudFactory.Rect(root, "Tooltip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TooltipWidth, TooltipMinHeight));
            HudFactory.Fill(tooltip, "Dim", new Color(0.04f, 0.03f, 0.06f, 0.94f), 2f);
            if (frame != null)
                HudFactory.Sliced(tooltip, "Frame", frame, false, PixelScale);
            tooltipText = HudFactory.Label(tooltip, "Text", font, DetailFontSize, TextAnchor.MiddleCenter, new Color(0.92f, 0.9f, 0.86f));
            tooltipText.supportRichText = true;
            tooltipText.lineSpacing = 1.45f;
            tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.Stretch(tooltipText.rectTransform);
            tooltipText.rectTransform.offsetMin = new Vector2(14f, 10f);
            tooltipText.rectTransform.offsetMax = new Vector2(-14f, -10f);
            foreach (var graphic in tooltip.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;
            tooltip.gameObject.SetActive(false);
        }

        /// <summary>Pencereyi düğümün sağına (sığmazsa soluna) koyar ve ayrıntıyı yazar.</summary>
        private void ShowTooltip(Node node)
        {
            hovered = node;
            if (tooltip == null)
                return;
            tooltipText.text = Detail(node.Upgrade, data);
            // Yükseklik yazıya göre (genişlik sabit, satırlar kaydırılır).
            tooltip.sizeDelta = new Vector2(TooltipWidth, TooltipMinHeight);
            tooltip.sizeDelta = new Vector2(TooltipWidth, Mathf.Max(TooltipMinHeight, tooltipText.preferredHeight + 20f));
            var height = tooltip.sizeDelta.y;
            var root = (RectTransform)transform;
            var half = NodeSize / 2f * node.Rect.lossyScale.x / root.lossyScale.x;
            var center = (Vector2)root.InverseTransformPoint(node.Rect.position);
            var right = center.x + half + 8f + TooltipWidth <= root.rect.xMax;
            tooltip.pivot = new Vector2(right ? 0f : 1f, 0.5f);
            var y = Mathf.Clamp(center.y, root.rect.yMin + height / 2f, root.rect.yMax - height / 2f);
            tooltip.anchoredPosition = new Vector2(center.x + (right ? half + 8f : -half - 8f), y);
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
            if (fade != null)
                fade.transform.SetAsLastSibling();
        }

        private void HideTooltip(Node node)
        {
            if (hovered != node)
                return;
            hovered = null;
            if (tooltip != null)
                tooltip.gameObject.SetActive(false);
        }

        private Image BuildLine(Vector2 from, Vector2 to)
        {
            var line = HudFactory.Fill(tree, "Line", LineLocked);
            line.raycastTarget = false;
            var rect = line.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var delta = to - from;
            rect.anchoredPosition = (from + to) / 2f;
            rect.sizeDelta = new Vector2(delta.magnitude, portrait ? 6f : 3f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            return line;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
