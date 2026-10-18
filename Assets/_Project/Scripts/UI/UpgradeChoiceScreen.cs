using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sandık açılınca çıkan "3 yükseltmeden birini seç" ekranı. Oyun bu sırada duraklatılmıştır
    /// (UI zamandan bağımsız çalışır). Karta tıklayınca seçim run'a iletilir ve ekran kapanır.
    /// Arayüzünü kendisi kurar; buton tıklamaları her açılışta (Awake) yeniden bağlanır.
    /// </summary>
    public class UpgradeChoiceScreen : MonoBehaviour
    {
        public const float ReferenceHeight = 360f;
        public const int CardCount = UpgradeRoller.DefaultOfferSize;

        [SerializeField] private DungeonRun run;
        [SerializeField] private Font font;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button[] cards = new Button[0];

        private readonly List<UpgradeDefinition> offer = new List<UpgradeDefinition>();

        public bool IsShown => panel != null && panel.activeSelf;
        public float PreferredContentHeight => UiFactory.PreferredHeight(panel);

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

        public string CardLabel(int index) => cards[index].GetComponentInChildren<Text>(true).text;

        public void Bind(DungeonRun dungeonRun, Font labelFont = null)
        {
            if (isActiveAndEnabled && run != null)
                run.UpgradeOfferRequested -= Show;

            run = dungeonRun;
            if (labelFont != null)
                font = labelFont;

            EnsureBuilt();
            Hide();

            if (isActiveAndEnabled && run != null)
                run.UpgradeOfferRequested += Show;
        }

        public void Show(IReadOnlyList<UpgradeDefinition> upgrades)
        {
            EnsureBuilt();
            offer.Clear();
            offer.AddRange(upgrades);

            var player = run != null ? run.PlayerUpgrades : null;
            for (var i = 0; i < cards.Length; i++)
            {
                var visible = i < offer.Count;
                cards[i].gameObject.SetActive(visible);
                if (visible)
                    UiFactory.SetLabel(cards[i], CardText(offer[i], player != null ? player.CountOf(offer[i]) : 0));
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
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                cards[i].onClick.RemoveAllListeners();
                cards[i].onClick.AddListener(() => ClickCard(index));
            }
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

        private void EnsureBuilt()
        {
            if (panel != null)
                return;

            if (font == null)
                font = UiFactory.DefaultFont();

            panel = UiFactory.CreatePanel(transform, new Color(0.05f, 0.04f, 0.06f, 0.96f), 12f, new RectOffset(16, 16, 16, 16));
            UiFactory.CreateText(panel.transform, "Title", "Bir yükseltme seç", font, 20, 560f, 28f);

            var row = UiFactory.CreateRow(panel.transform, "Cards", 600f, 170f, 14f);
            cards = new Button[CardCount];
            for (var i = 0; i < cards.Length; i++)
                cards[i] = UiFactory.CreateButton(row, "Card" + i, font, 13, 180f, 170f);

            UiFactory.CreateText(panel.transform, "Hint", "Oyun seçim yapana kadar duraklatıldı.", font, 12, 560f, 18f);
        }
    }
}
