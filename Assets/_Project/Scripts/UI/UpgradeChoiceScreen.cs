using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sandık açılınca çıkan "3 yükseltmeden birini seç" ekranı. Oyun bu sırada duraklatılmıştır
    /// (UI zamandan bağımsız çalışır). Her seçenek ince ahşap çerçeveli bir parşömen kart (PixelLab): türü, oyuk kutuda
    /// simgesi, adı, kademesi (alınmış kademeler altın, alınacak olan yeşil) ve açıklaması. Fare üstüne gelince kart
    /// hafifçe kalkar; tıklayınca seçim run'a iletilir ve ekran kapanır.
    /// Arayüzünü kendisi kurar; buton ve fare geri çağrıları her açılışta (Awake) yeniden bağlanır.
    /// </summary>
    public class UpgradeChoiceScreen : MonoBehaviour
    {
        public const float ReferenceHeight = 360f;
        public const int CardCount = UpgradeRoller.DefaultOfferSize;
        public const string Title = "Sandıktan bir güç seç";
        public const string Hint = "Oyun seçim yapana kadar duraklatıldı.";
        public static readonly Vector2 CardSize = new Vector2(190f, 270f);
        /// <summary>Kart çiziminin 9-dilim kenarları: ahşap çerçeve ve pirinç köşeler.</summary>
        public static readonly Vector4 CardBorder = new Vector4(20f, 20f, 20f, 20f);
        /// <summary>Bundan çok alınabilen yükseltmede (ör. İyileşme) sahip sayısı yazılmaz.</summary>
        public const int CountShownUpTo = 10;

        private const int FontSize = 8;
        private const int TitleSize = 16;
        private const float CardGap = 12f;
        private const float CardY = -12f;
        private const float SocketSize = 72f;
        private const float IconSize = 64f;
        private const float TextWidth = 152f;
        private const float DescriptionTop = -14f;
        private const float DescriptionHeight = 104f;
        private const float PipSize = 8f;
        private const float PipGap = 4f;
        private const float HoverLift = 4f;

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
        [SerializeField] private Button[] cards = new Button[0];
        [SerializeField] private Text[] kinds = new Text[0];
        [SerializeField] private Image[] icons = new Image[0];
        [SerializeField] private Text[] names = new Text[0];
        [SerializeField] private Text[] levels = new Text[0];
        [SerializeField] private RectTransform[] pipRows = new RectTransform[0];
        [SerializeField] private Text[] descriptions = new Text[0];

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
                return $"{upgrade.displayName}\n\n{upgrade.description}\n\nSahip: {owned}/{upgrade.MaxLevel}";
            var next = Mathf.Min(owned + 1, upgrade.MaxLevel);
            var subclass = string.IsNullOrEmpty(upgrade.subclass) ? "" : $" [{upgrade.subclass}]";
            return $"{upgrade.displayName}{subclass}\nTier {next}/{upgrade.MaxLevel}\n\n{upgrade.DescriptionAt(next)}";
        }

        /// <summary>Kartın üstündeki tür satırı: genel yükseltme ya da sınıfın alt dalı.</summary>
        public static string KindText(UpgradeDefinition upgrade) =>
            upgrade.category == UpgradeCategory.Class
                ? string.IsNullOrEmpty(upgrade.subclass) ? "Sınıf" : "Sınıf · " + upgrade.subclass
                : upgrade.category == UpgradeCategory.Weapon ? "Silah" : "Genel";

        /// <summary>Kademe satırı: tier'lıda alınacak kademe, birikende sahip olunan (çok birikende boş).</summary>
        public static string LevelText(UpgradeDefinition upgrade, int owned)
        {
            if (upgrade.IsTiered)
                return $"Kademe {Mathf.Min(owned + 1, upgrade.MaxLevel)}/{upgrade.MaxLevel}";
            return upgrade.MaxLevel <= CountShownUpTo ? $"Sahip: {owned}/{upgrade.MaxLevel}" : string.Empty;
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

        public void Show(IReadOnlyList<UpgradeDefinition> upgrades)
        {
            EnsureBuilt();
            Wire();
            offer.Clear();
            offer.AddRange(upgrades);

            var player = run != null ? run.PlayerUpgrades : null;
            for (var i = 0; i < cards.Length; i++)
            {
                var visible = i < offer.Count;
                cards[i].gameObject.SetActive(visible);
                Lift(i, false);
                if (visible)
                    Fill(i, offer[i], player != null ? player.CountOf(offer[i]) : 0);
            }

            panel.SetActive(true);
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        /// <summary>Karta tıklamak: seçimi run'a iletir ve ekranı kapatır.</summary>
        public bool ClickCard(int index)
        {
            if (!IsShown || index < 0 || index >= offer.Count || run == null || !run.ChooseUpgrade(index))
                return false;

            Hide();
            return true;
        }

        private void Awake()
        {
            EnsureBuilt();
            Wire();
            Hide();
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
            kinds[index].text = KindText(upgrade);
            icons[index].sprite = upgrade.icon;
            icons[index].enabled = upgrade.icon != null;
            names[index].text = upgrade.displayName;
            levels[index].text = LevelText(upgrade, owned);
            BuildPips(pipRows[index], upgrade.IsTiered ? upgrade.MaxLevel : 0, owned);

            var next = upgrade.IsTiered ? Mathf.Min(owned + 1, upgrade.MaxLevel) : owned + 1;
            descriptions[index].text = upgrade.DescriptionAt(next);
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

        /// <summary>Metin kutusuna sığana kadar satır aralığını daraltır.</summary>
        private static void Fit(Text text, float maxHeight)
        {
            foreach (var spacing in LineSpacings)
            {
                text.lineSpacing = spacing;
                if (text.preferredHeight <= maxHeight)
                    return;
            }
        }

        private void Wire()
        {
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
            }
        }

        private void Lift(int index, bool lifted)
        {
            var rect = (RectTransform)cards[index].transform;
            rect.anchoredPosition = new Vector2(CardX(index), CardY + (lifted ? HoverLift : 0f));
        }

        private static float CardX(int index) => (index - (CardCount - 1) * 0.5f) * (CardSize.x + CardGap);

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

            var title = HudFactory.Label(root, "Title", font, TitleSize, TextAnchor.MiddleCenter, Gold);
            Place(title.rectTransform, new Vector2(0f, CardY + CardSize.y * 0.5f + 28f), new Vector2(600f, 20f));
            title.text = Title;

            var hint = HudFactory.Label(root, "Hint", font, FontSize, TextAnchor.MiddleCenter, new Color(0.85f, 0.78f, 0.62f));
            // Başlığın altında (kartların altı HUD'a denk gelir).
            Place(hint.rectTransform, new Vector2(0f, CardY + CardSize.y * 0.5f + 12f), new Vector2(600f, 10f));
            hint.text = Hint;

            cards = new Button[CardCount];
            kinds = new Text[CardCount];
            icons = new Image[CardCount];
            names = new Text[CardCount];
            levels = new Text[CardCount];
            pipRows = new RectTransform[CardCount];
            descriptions = new Text[CardCount];
            for (var i = 0; i < CardCount; i++)
                BuildCard(root, i);
        }

        private void BuildCard(RectTransform root, int i)
        {
            var rect = HudFactory.Rect(root, "Card" + i, new Vector2(0.5f, 0.5f), new Vector2(CardX(i), CardY), CardSize);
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

            descriptions[i] = Ink(rect, "Description", InkColor, TextAnchor.UpperCenter,
                new Vector2(0f, DescriptionTop - DescriptionHeight * 0.5f), new Vector2(TextWidth, DescriptionHeight));
            descriptions[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            descriptions[i].lineSpacing = LineSpacings[0];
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
