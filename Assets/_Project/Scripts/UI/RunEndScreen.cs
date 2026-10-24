using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Run bitince (zafer ya da ölüm) açılan ekran: özet, seed, altın dökümü (GoldBreakdown: kaynaklar tek tek, kasaya geçen
    /// sayarak), "Kamp", "Tekrar Oyna" (R / gamepad Start) ve "Ana Menü".
    /// Oyunu durdurur. Kendi alt Canvas'ı ile bölüm geçişi kararmasının da üstünde çizilir.
    /// </summary>
    public class RunEndScreen : MonoBehaviour
    {
        public const int SortingOrder = 100;

        [SerializeField] private DungeonRun run;
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private Font font;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text title;
        [SerializeField] private Text body;
        [SerializeField] private Text gold;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button campButton;
        [SerializeField] private string campScenePath;
        [SerializeField] private string menuScenePath;

        private InputAction restartAction;
        private GoldReport goldReport;
        private float shownAt;

        public bool IsShown => panel != null && panel.activeSelf;
        public int Kills { get; private set; }
        public RunSummary LastSummary { get; private set; }
        public string TitleText => title != null ? title.text : string.Empty;
        public string BodyText => body != null ? body.text : string.Empty;
        public string GoldText => gold != null ? gold.text : string.Empty;
        public GoldReport GoldReport => goldReport;
        public string MenuScenePath => menuScenePath;

        /// <summary>Menü sahnesi build ayarlarında varsa "Ana Menü" butonu gösterilir.</summary>
        public bool HasMenu => !string.IsNullOrEmpty(menuScenePath) && SceneUtility.GetBuildIndexByScenePath(menuScenePath) >= 0;

        public void Bind(DungeonRun dungeonRun, Health health, PlayerCombat combat, Font labelFont = null, string menuScene = null)
        {
            if (isActiveAndEnabled)
                Unsubscribe();

            run = dungeonRun;
            playerHealth = health;
            playerCombat = combat;
            if (labelFont != null)
                font = labelFont;
            menuScenePath = menuScene;

            EnsureBuilt();
            Hide();

            if (isActiveAndEnabled)
                Subscribe();
        }

        /// <summary>O anki run bilgisinden özeti oluşturur.</summary>
        public RunSummary BuildSummary(bool victory)
        {
            var summary = new RunSummary { Victory = victory, Kills = Kills };
            if (run != null)
            {
                summary.Seed = run.RunSeed;
                summary.TotalRooms = run.RoomCount;
                summary.RoomNumber = run.Progress != null ? run.Progress.DisplayRoomNumber : 1;
                summary.BossReached = run.IsInBossRoom;
                if (run.PlayerUpgrades != null)
                {
                    foreach (var upgrade in run.PlayerUpgrades.Owned)
                        summary.Upgrades.Add(upgrade.displayName);
                }
            }
            return summary;
        }

        public void Show(bool victory)
        {
            if (IsShown)
                return;

            EnsureBuilt();
            LastSummary = BuildSummary(victory);
            title.text = LastSummary.Title;
            title.color = victory ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.45f, 0.4f);
            body.text = LastSummary.Body();
            // Kasa ölümü / zaferi bu ekrandan önce ya da sonra duymuş olabilir; Settle iki durumda da aynı dökümü verir.
            goldReport = run != null && run.TryGetComponent(out RunGoldKeeper keeper) ? keeper.Settle(victory) : null;
            shownAt = Time.unscaledTime;
            if (gold != null)
                gold.text = GoldBreakdown.Text(goldReport, 0f);
            menuButton.gameObject.SetActive(HasMenu);
            if (campButton != null)
                campButton.gameObject.SetActive(HasCamp);
            panel.SetActive(true);
            Time.timeScale = 0f;
        }

        public void Hide()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        /// <summary>Aynı sahneyi baştan yükler; DungeonRun yeni bir seed ile başlar.</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Kamp sahnesi (kalıcı gelişimler); build ayarlarında varsa "Kamp" düğmesi görünür.</summary>
        public void SetCampScene(string scenePath) => campScenePath = scenePath;

        public bool HasCamp =>
            !string.IsNullOrEmpty(campScenePath) && SceneUtility.GetBuildIndexByScenePath(campScenePath) >= 0;

        public void GoToCamp()
        {
            if (!HasCamp)
                return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(campScenePath);
        }

        public void GoToMenu()
        {
            if (!HasMenu)
                return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScenePath);
        }

        private void Awake()
        {
            restartAction = GameOverScreen.CreateRestartAction();
            EnsureBuilt();
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(Restart);
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(GoToMenu);
            if (campButton != null)
            {
                campButton.onClick.RemoveAllListeners();
                campButton.onClick.AddListener(GoToCamp);
            }
            Hide();
        }

        private void OnEnable()
        {
            restartAction.Enable();
            Subscribe();
        }

        private void OnDisable()
        {
            restartAction.Disable();
            Unsubscribe();
        }

        private void OnDestroy() => restartAction?.Dispose();

        private void Update()
        {
            if (!IsShown)
                return;
            // Oyun durmuş (timeScale 0): döküm gerçek zamanla açılır.
            if (gold != null && goldReport != null && Time.unscaledTime - shownAt <= GoldBreakdown.Duration(goldReport) + 0.1f)
                gold.text = GoldBreakdown.Text(goldReport, Time.unscaledTime - shownAt);
            if (restartAction.WasPressedThisFrame())
                Restart();
        }

        private void Subscribe()
        {
            if (run != null)
                run.RunCompleted += ShowVictory;
            if (playerHealth != null)
                playerHealth.Died += ShowDefeat;
            if (playerCombat != null)
                playerCombat.Killed += CountKill;
        }

        private void Unsubscribe()
        {
            if (run != null)
                run.RunCompleted -= ShowVictory;
            if (playerHealth != null)
                playerHealth.Died -= ShowDefeat;
            if (playerCombat != null)
                playerCombat.Killed -= CountKill;
        }

        private void ShowVictory() => Show(true);

        private void ShowDefeat() => Show(false);

        // Gizli duvar da Health taşır; yalnızca gerçek düşmanlar sayılır.
        private void CountKill(Health victim)
        {
            if (victim != null && victim.GetComponent<EnemyController>() != null)
                Kills++;
        }

        private void EnsureBuilt()
        {
            if (panel != null)
                return;

            if (font == null)
                font = UiFactory.DefaultFont();

            // Kararma (ScreenFade) aynı Canvas'ta en üstte; bu ekran ondan da üstte olmalı.
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
                canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            // Alt Canvas'ın tıklamaları kendi GraphicRaycaster'ı ile algılanır.
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            panel = UiFactory.CreatePanel(transform, new Color(0.03f, 0.02f, 0.04f, 0.94f), 14f, new RectOffset(16, 16, 16, 16));
            title = UiFactory.CreateText(panel.transform, "Title", RunSummary.DefeatTitle, font, 34, 560f, 44f);
            body = UiFactory.CreateText(panel.transform, "Summary", string.Empty, font, 14, 560f, 80f);
            gold = UiFactory.CreateText(panel.transform, "Gold", string.Empty, font, 14, 560f, 150f);
            gold.supportRichText = true;
            var buttons = UiFactory.CreateRow(panel.transform, "Buttons", 560f, 40f, 14f);
            campButton = UiFactory.CreateButton(buttons, "Camp", font, 16, 160f, 40f);
            UiFactory.SetLabel(campButton, "Kamp");
            restartButton = UiFactory.CreateButton(buttons, "Restart", font, 16, 200f, 40f);
            UiFactory.SetLabel(restartButton, "Tekrar Oyna  (R)");
            menuButton = UiFactory.CreateButton(buttons, "Menu", font, 16, 200f, 40f);
            UiFactory.SetLabel(menuButton, "Ana Menü");
        }
    }
}
