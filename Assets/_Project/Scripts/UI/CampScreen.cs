using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Kamp: run'lar arasında altınla kalıcı gelişim alınan yetenek ağacı. Dört sütun (Dayanıklılık, Saldırı, Hazine, Takla);
    /// her dalın temeli altta, ön koşullu düğümler üstte, aralarında çizgi. Düğümde simge, ad, seviye kutucukları ve fiyat;
    /// kilitli düğüm soluk, alınamayanın fiyatı kırmızı, son seviyedeki "MAKS". Üstüne gelince altta etkisi ("+20 → +30
    /// azami can") ve fiyatı ya da kilidi yazar; tıklayınca alınır (ses, kısa parıltı), kasa düşer, kaydedilir.
    /// [Maceraya Başla] zindanı, [Geri] ana menüyü açar.
    /// </summary>
    public class CampScreen : MonoBehaviour
    {
        public enum NodeState
        {
            Locked,
            TooExpensive,
            Affordable,
            Maxed,
        }

        public const string MaxedText = "MAKS";
        public static readonly Color GoldText = new Color(1f, 0.83f, 0.35f);
        public static readonly Color CantAfford = new Color(1f, 0.42f, 0.36f);
        public static readonly Color CanAfford = new Color(0.55f, 1f, 0.5f);
        public static readonly Color LineLocked = new Color(0.35f, 0.3f, 0.26f, 0.7f);
        public static readonly Color LineOpen = new Color(0.95f, 0.78f, 0.4f, 0.9f);

        private const float ColumnWidth = 250f;
        private const float BaseRowY = -120f;
        private const float UpperRowY = 70f;
        private const float UpperSpread = 62f;
        private const float NodeWidth = 112f;
        private const float NodeHeight = 116f;
        private const float IconSize = 48f;
        private const float PunchSeconds = 0.25f;

        [SerializeField] private MetaUpgradeCatalog catalog;
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite frame;
        [SerializeField] private Sprite coin;
        [SerializeField] private AudioClip buySound;
        [SerializeField] private Font font;
        [SerializeField] private string dungeonScenePath;
        [SerializeField] private string menuScenePath;

        private readonly List<Node> nodes = new List<Node>();
        private readonly List<(Image line, MetaUpgradeDefinition parent)> lines = new List<(Image, MetaUpgradeDefinition)>();
        private ProgressData data;
        private Text bankLabel;
        private Text detail;
        private RectTransform tree;
        private AudioSource audioSource;

        private class Node
        {
            public MetaUpgradeDefinition Upgrade;
            public RectTransform Rect;
            public Image Frame;
            public Image Icon;
            public Text Name;
            public Text Cost;
            public Image[] Pips;
            public float PunchedAt = -10f;
        }

        public int Bank => data != null ? data.bank : 0;
        public int NodeCount => nodes.Count;
        public string DetailText => detail != null ? detail.text : string.Empty;

        public void Configure(MetaUpgradeCatalog upgrades, Sprite backgroundSprite, Sprite frameSprite, Sprite coinSprite,
            AudioClip sound, Font labelFont)
        {
            catalog = upgrades;
            background = backgroundSprite;
            frame = frameSprite;
            coin = coinSprite;
            buySound = sound;
            font = labelFont;
        }

        public void Bind(string dungeonScene, string menuScene)
        {
            dungeonScenePath = dungeonScene;
            menuScenePath = menuScene;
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
            return string.Format(upgrade.description, MetaUpgradeDefinition.FormatValue(shown));
        }

        /// <summary>Alttaki ayrıntı satırı: ad, seviye, etki şimdi → sonra, fiyat ya da kilit.</summary>
        public static string Detail(MetaUpgradeDefinition upgrade, ProgressData progress)
        {
            var level = MetaShop.LevelOf(upgrade, progress);
            var text = new StringBuilder();
            text.Append(upgrade.displayName).Append("  (").Append(level).Append('/').Append(upgrade.MaxLevel).Append(")\n");
            switch (StateOf(upgrade, progress))
            {
                case NodeState.Locked:
                    text.Append(upgrade.Describe()).Append(" / seviye\n")
                        .Append("Kilitli: ").Append(upgrade.requires.displayName).Append(" seviye ")
                        .Append(upgrade.requiresLevel).Append(" gerekir");
                    break;
                case NodeState.Maxed:
                    text.Append(EffectAt(upgrade, level)).Append("\nSon seviye");
                    break;
                default:
                    text.Append(level > 0 ? EffectAt(upgrade, level) + "  →  " : string.Empty)
                        .Append(EffectAt(upgrade, level + 1))
                        .Append("\nFiyat: ").Append(MetaShop.NextCost(upgrade, progress)).Append(" altın");
                    break;
            }
            return text.ToString();
        }

        /// <summary>Bir seviye satın almayı dener; alınırsa kaydeder ve ekranı günceller.</summary>
        public bool TryBuy(MetaUpgradeDefinition upgrade)
        {
            data ??= ProgressStore.LoadSettled();
            if (!MetaShop.Buy(upgrade, data))
                return false;
            ProgressStore.Save(data);
            var node = nodes.Find(n => n.Upgrade == upgrade);
            if (node != null)
                node.PunchedAt = Time.unscaledTime;
            if (audioSource != null && buySound != null)
                audioSource.PlayOneShot(buySound);
            Refresh();
            if (detail != null)
                detail.text = Detail(upgrade, data);
            return true;
        }

        public void StartAdventure() => Load(dungeonScenePath);

        public void Back() => Load(menuScenePath);

        private static void Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !Application.isPlaying)
                return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(path);
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            data = ProgressStore.LoadSettled();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            Build();
            Refresh();
        }

        private void Update()
        {
            foreach (var node in nodes)
            {
                var t = (Time.unscaledTime - node.PunchedAt) / PunchSeconds;
                node.Rect.localScale = Vector3.one * (t >= 0f && t < 1f ? 1f + 0.15f * Mathf.Sin(t * Mathf.PI) : 1f);
            }
        }

        private void Refresh()
        {
            if (bankLabel != null)
                bankLabel.text = data.bank.ToString();
            foreach (var node in nodes)
            {
                var state = StateOf(node.Upgrade, data);
                var level = MetaShop.LevelOf(node.Upgrade, data);
                var dim = state == NodeState.Locked ? 0.4f : 1f;
                node.Frame.color = new Color(1f, 1f, 1f, dim);
                node.Icon.color = new Color(dim, dim, dim, state == NodeState.Locked ? 0.6f : 1f);
                node.Name.color = state == NodeState.Locked ? new Color(0.6f, 0.55f, 0.5f) : HudFactory.KeyText;
                for (var i = 0; i < node.Pips.Length; i++)
                    node.Pips[i].color = i < level ? GoldText : new Color(0.25f, 0.22f, 0.2f, 0.9f);
                switch (state)
                {
                    case NodeState.Maxed:
                        node.Cost.text = MaxedText;
                        node.Cost.color = GoldText;
                        break;
                    case NodeState.Locked:
                        node.Cost.text = "Kilitli";
                        node.Cost.color = new Color(0.6f, 0.55f, 0.5f);
                        break;
                    default:
                        node.Cost.text = MetaShop.NextCost(node.Upgrade, data).ToString();
                        node.Cost.color = state == NodeState.Affordable ? CanAfford : CantAfford;
                        break;
                }
            }
            foreach (var (line, parent) in lines)
                line.color = MetaShop.LevelOf(parent, data) > 0 ? LineOpen : LineLocked;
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
            var shade = HudFactory.Fill(root, "Shade", new Color(0f, 0f, 0f, 0.35f));
            shade.raycastTarget = false;

            var title = HudFactory.Label(root, "Title", font, 28, TextAnchor.MiddleCenter, GoldText);
            title.text = "Kamp";
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(400f, 44f));

            BuildBank(root);

            tree = HudFactory.Rect(root, "Tree", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), Vector2.zero);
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
                    if (node.Upgrade.requires == null)
                        continue;
                    var parent = nodes.Find(n => n.Upgrade == node.Upgrade.requires);
                    if (parent == null)
                        continue;
                    var line = BuildLine(parent.Rect.anchoredPosition, node.Rect.anchoredPosition);
                    line.transform.SetAsFirstSibling();
                    lines.Add((line, parent.Upgrade));
                }
            }

            detail = HudFactory.Label(root, "Detail", font, 14, TextAnchor.MiddleCenter, HudFactory.KeyText);
            detail.supportRichText = true;
            detail.text = "Bir gelişimin üstüne gel.";
            Place(detail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(700f, 64f));

            var start = UiFactory.CreateButton(root, "Start", font, 16, 200f, 40f);
            UiFactory.SetLabel(start, "Maceraya Başla");
            Place((RectTransform)start.transform, new Vector2(0.5f, 0f), new Vector2(110f, 50f), new Vector2(200f, 40f));
            start.onClick.AddListener(StartAdventure);
            var back = UiFactory.CreateButton(root, "Back", font, 16, 200f, 40f);
            UiFactory.SetLabel(back, "Geri");
            Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(-110f, 50f), new Vector2(200f, 40f));
            back.onClick.AddListener(Back);
        }

        private void BuildBank(RectTransform root)
        {
            var bank = HudFactory.Rect(root, "Bank", Vector2.one, new Vector2(-24f, -24f), new Vector2(150f, 36f));
            if (frame != null)
                HudFactory.Sliced(bank, "Frame", frame);
            var icon = HudFactory.Icon(bank, "Coin", coin, new Vector2(18f, 18f));
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(18f, 18f));
            bankLabel = HudFactory.Label(bank, "Amount", font, 18, TextAnchor.MiddleRight, GoldText);
            Place(bankLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(100f, 30f));
        }

        /// <summary>Ağaçtaki yer: dal sütunu, temel altta; üst satırdaki düğümler sütunda yan yana.</summary>
        private Vector2 NodePosition(MetaUpgradeDefinition upgrade)
        {
            var x = (upgrade.branch - 1.5f) * ColumnWidth;
            if (upgrade.tier <= 0)
                return new Vector2(x, BaseRowY);

            var siblings = catalog.upgrades.FindAll(u => u != null && u.branch == upgrade.branch && u.tier == upgrade.tier);
            var index = siblings.IndexOf(upgrade);
            var offset = (index - (siblings.Count - 1) / 2f) * UpperSpread * 2f;
            return new Vector2(x + offset, BaseRowY + upgrade.tier * (UpperRowY - BaseRowY));
        }

        private Node BuildNode(MetaUpgradeDefinition upgrade, Vector2 position)
        {
            var rect = HudFactory.Rect(tree, "Node_" + upgrade.id, new Vector2(0.5f, 0.5f), position,
                new Vector2(NodeWidth, NodeHeight));
            var node = new Node { Upgrade = upgrade, Rect = rect };
            node.Frame = frame != null ? HudFactory.Sliced(rect, "Frame", frame) : HudFactory.Fill(rect, "Frame", HudFactory.Panel);
            node.Frame.raycastTarget = true;

            node.Icon = HudFactory.Icon(rect, "Icon", upgrade.icon, new Vector2(IconSize, IconSize));
            Place(node.Icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(IconSize, IconSize));

            node.Name = HudFactory.Label(rect, "Name", font, 11, TextAnchor.MiddleCenter, HudFactory.KeyText);
            node.Name.text = upgrade.displayName;
            Place(node.Name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(NodeWidth - 6f, 18f));

            node.Pips = new Image[upgrade.MaxLevel];
            const float pip = 7f;
            for (var i = 0; i < node.Pips.Length; i++)
            {
                node.Pips[i] = HudFactory.Fill(rect, "Pip" + i, Color.gray);
                Place(node.Pips[i].rectTransform, new Vector2(0.5f, 0f),
                    new Vector2((i - (node.Pips.Length - 1) / 2f) * (pip + 3f), 30f), new Vector2(pip, pip));
            }

            node.Cost = HudFactory.Label(rect, "Cost", font, 12, TextAnchor.MiddleCenter, CanAfford);
            Place(node.Cost.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(NodeWidth - 6f, 16f));

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = node.Frame;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => TryBuy(upgrade));
            var hover = rect.gameObject.AddComponent<HoverRelay>();
            hover.Entered += () => detail.text = Detail(upgrade, data);
            return node;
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
            rect.sizeDelta = new Vector2(delta.magnitude, 4f);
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
