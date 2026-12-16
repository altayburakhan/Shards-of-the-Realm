using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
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
    /// Run bitince (zafer ya da ölüm) açılan ekran: kararan ekranın ortasında PixelLab penceresi; pirinç plakada başlık,
    /// altında büyük altın yazıyla ulaşılan bölüm, onun altında çerçeveli üç kutu (öldürülen düşman, yükseltme sayısı, süre),
    /// ölüm sebebi (son vuran düşman ya da süreli hasar; zaferde "Bütün bölümler temizlendi"), alınan yükseltmelerin simgeleri,
    /// seed ekranın sol alt köşesinde soluk (hata tekrarı için), sonra altın dökümü: her kaynağın simgeli satırı tek tek açılır
    /// (para sesiyle), ölünce kaybolan altın kırık kalpli kırmızı satırda, en altta para yığınıyla kasaya geçen ve yeni
    /// kasa sayarak dolar (GoldBreakdown). Çerçeveli "Kamp", "Tekrar Oyna" (R / gamepad Start) ve "Ana Menü".
    /// Oyunu durdurur. Kendi alt Canvas'ı ile bölüm geçişi kararmasının da üstünde çizilir.
    /// </summary>
    public partial class RunEndScreen : MonoBehaviour
    {
        public const int SortingOrder = 100;

        [SerializeField] private DungeonRun run;
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private Font font;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text title;
        [SerializeField] private Text progress;
        [SerializeField] private Text killsValue;
        [SerializeField] private Text upgradesValue;
        [SerializeField] private Text timeValue;
        [SerializeField] private Text causeLabel;
        [SerializeField] private RectTransform buildRow;
        [SerializeField] private Text seedLabel;
        [SerializeField] private Sprite windowSprite;
        [Tooltip("Kaynak satırlarının simgeleri (GoldBreakdown.Rows sırasıyla).")]
        [SerializeField] private Sprite[] sourceIcons = new Sprite[0];
        [SerializeField] private Sprite lostIcon;
        [SerializeField] private Sprite totalIcon;
        [SerializeField] private Sprite buttonFrame;
        [SerializeField] private AudioClip tickSound;
        [SerializeField] private GameObject[] rowObjects = new GameObject[0];
        [SerializeField] private Text[] rowValues = new Text[0];
        [SerializeField] private GameObject totalRow;
        [SerializeField] private Text totalValue;
        [SerializeField] private Text bankValue;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button campButton;
        [SerializeField] private string campScenePath;
        [SerializeField] private string menuScenePath;

        private InputAction restartAction;
        private GoldReport goldReport;
        private float shownAt;
        private int rowsTicked;
        private AudioSource audioSource;
        private string lastHitBy;

        public const float WindowWidth = 420f;
        /// <summary>Döküm (6 satır), toplam ve kasa düğmelerin üstünde kalsın diye 340.</summary>
        public const float WindowHeight = 340f;
        /// <summary>Pencere görselinin 1 pikseli = 2/3 HUD birimi (1080p'de tam 2 ekran pikseli).</summary>
        public const float WindowPixelScale = 2f / 3f;
        /// <summary>Çerçevenin iç kısmının genişliği (yazılar ve satırlar buna sığar).</summary>
        private const float InnerWidth = 300f;
        private const float RowTop = -124f;
        private const float BuildIconSize = 16f;
        private const float RowStep = 16f;

        public bool IsShown => panel != null && panel.activeSelf;
        public int Kills { get; private set; }
        public RunSummary LastSummary { get; private set; }
        public string TitleText => title != null ? title.text : string.Empty;
        public string ProgressText => progress != null ? progress.text : string.Empty;
        public string KillsText => killsValue != null ? killsValue.text : string.Empty;
        public string UpgradesText => upgradesValue != null ? upgradesValue.text : string.Empty;
        public string TimeText => timeValue != null ? timeValue.text : string.Empty;
        public string CauseText => causeLabel != null ? causeLabel.text : string.Empty;
        public int BuildIconCount => buildRow != null ? buildRow.childCount : 0;
        public string SeedText => seedLabel != null ? seedLabel.text : string.Empty;
        /// <summary>Dökümün tamamı yazı olarak (testler için).</summary>
        public string GoldText => GoldBreakdown.Text(goldReport, float.MaxValue);

        /// <summary>Görseller: pencere (9 dilimli), kaynak simgeleri, kayıp ve toplam simgesi, düğme çerçevesi, sayma sesi.</summary>
        public void SetArt(Sprite window, Sprite[] icons, Sprite lost, Sprite total, Sprite frame, AudioClip tick)
        {
            windowSprite = window;
            sourceIcons = icons ?? new Sprite[0];
            lostIcon = lost;
            totalIcon = total;
            buttonFrame = frame;
            tickSound = tick;
        }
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
                        summary.Upgrades.Add(upgrade.Name);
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
            // Ölüm çanını Health çalar; zaferin kendi sesi var.
            if (victory)
                SfxPlayer.Play(SfxId.Victory);
            title.text = LastSummary.Title;
            title.color = victory ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.45f, 0.4f);
            progress.text = LastSummary.Progress;
            killsValue.text = LastSummary.Kills.ToString();
            upgradesValue.text = LastSummary.Upgrades.Count.ToString();
            timeValue.text = FormatTime(Time.timeSinceLevelLoad);
            causeLabel.text = victory ? Loc.Get("runend.victory_cause") : Loc.Format("runend.killed_by", lastHitBy ?? Loc.Get("runend.unknown_killer"));
            causeLabel.color = victory ? CampScreen.GoldText : new Color(1f, 0.55f, 0.5f);
            FillBuild();
            seedLabel.text = Loc.Format("runend.seed", LastSummary.Seed);
            // Kasa ölümü / zaferi bu ekrandan önce ya da sonra duymuş olabilir; Settle iki durumda da aynı dökümü verir.
            goldReport = run != null && run.TryGetComponent(out RunGoldKeeper keeper) ? keeper.Settle(victory) : null;
            shownAt = Time.unscaledTime;
            rowsTicked = 0;
            FillGold(0f);
            menuButton.gameObject.SetActive(HasMenu);
            if (campButton != null)
                campButton.gameObject.SetActive(HasCamp);
            panel.SetActive(true);
            Time.timeScale = 0f;
            // Ana ekrana dönünce Kamp ve Demirci tanıtılır (SHA-208; bir kez).
            MainMenuScreen.MarkTourPending();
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
            // Satırlar açılırken para sesi.
            if (!TryGetComponent(out audioSource))
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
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
            if (goldReport != null && Time.unscaledTime - shownAt <= GoldBreakdown.Duration(goldReport) + 0.1f)
                FillGold(Time.unscaledTime - shownAt);
            if (restartAction.WasPressedThisFrame())
                Restart();
        }

        private void Subscribe()
        {
            if (run != null)
                run.RunCompleted += ShowVictory;
            if (playerHealth != null)
            {
                playerHealth.Died += ShowDefeat;
                playerHealth.Damaged += RememberHit;
            }
            if (playerCombat != null)
                playerCombat.Killed += CountKill;
        }

        private void Unsubscribe()
        {
            if (run != null)
                run.RunCompleted -= ShowVictory;
            if (playerHealth != null)
            {
                playerHealth.Died -= ShowDefeat;
                playerHealth.Damaged -= RememberHit;
            }
            if (playerCombat != null)
                playerCombat.Killed -= CountKill;
        }

        // Ölüm sebebi: son vuranın adı vurduğu anda alınır (ok atan düşman o sırada ölmüş olabilir).
        private void RememberHit(DamageInfo hit, int dealt) => lastHitBy = CauseOf(hit);

        /// <summary>Vuruşun kaynağının adı: boss, düşman (elitse elementiyle), tuzak ya da süreli hasarın türü.</summary>
        public static string CauseOf(DamageInfo hit)
        {
            var source = hit.Source;
            if (source != null)
            {
                if (source.TryGetComponent(out BossController boss))
                    return boss.Name;
                if (source.TryGetComponent(out EnemyController enemy) && enemy.Definition != null)
                    return source.TryGetComponent(out EnemyElite elite)
                        ? Loc.Format("runend.elite_killer", enemy.Definition.Name, EnemyElite.NameOf(elite.Element))
                        : enemy.Definition.Name;
                if (source.GetComponent<Trap>() != null)
                    return Loc.Get("damage.trap");
            }
            switch (hit.Kind)
            {
                case DamageKind.Poison: return Loc.Get("damage.poison");
                case DamageKind.Burn: return Loc.Get("damage.burn");
                case DamageKind.Bleed: return Loc.Get("damage.bleed");
                case DamageKind.Rot: return Loc.Get("damage.rot");
                case DamageKind.Lightning: return Loc.Get("damage.lightning");
                default: return null;
            }
        }

        /// <summary>Süre "dd:ss" (bir saati geçerse "s:dd:ss"); oyun durduğunda (seçim ekranları) geçen süre sayılmaz.</summary>
        public static string FormatTime(float seconds)
        {
            var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            var hours = total / 3600;
            return hours > 0 ? $"{hours}:{total / 60 % 60:00}:{total % 60:00}" : $"{total / 60:00}:{total % 60:00}";
        }

        /// <summary>Alınan yükseltmelerin simgeleri (aynısı bir kez), ortalanmış tek satır.</summary>
        private void FillBuild()
        {
            for (var i = buildRow.childCount - 1; i >= 0; i--)
                DestroyImmediate(buildRow.GetChild(i).gameObject);
            if (run == null || run.PlayerUpgrades == null)
                return;
            var groups = UpgradeIcons.Group(run.PlayerUpgrades.Owned);
            // Telefonda simgeler iri; sığmayanlar alt satıra (SHA-258).
            var size = mobileLayout ? MobileBuildIcon : BuildIconSize;
            var step = size + 4f;
            var perRow = Mathf.Max(1, Mathf.FloorToInt((buildRow.rect.width + 4f) / step));
            var rows = Mathf.CeilToInt(groups.Count / (float)perRow);
            for (var i = 0; i < groups.Count; i++)
            {
                var upgrade = groups[i].upgrade;
                var row = i / perRow;
                var inRow = row < rows - 1 ? perRow : groups.Count - row * perRow;
                var left = -(inRow * step - 4f) / 2f;
                var box = HudFactory.Rect(buildRow, upgrade.id, new Vector2(0.5f, 0.5f),
                    new Vector2(left + (i % perRow) * step + size / 2f, (rows - 1) * step / 2f - row * step), Vector2.one * (size + 2f));
                HudFactory.Fill(box, "Border", UpgradeIcons.ColorFor(upgrade.category));
                HudFactory.Fill(box, "Face", HudFactory.Panel, 1f);
                if (upgrade.icon != null)
                    HudFactory.Icon(box, "Icon", upgrade.icon, Vector2.one * size);
            }
        }

        private void ShowVictory() => Show(true);

        private void ShowDefeat() => Show(false);

        /// <summary>Altın dökümünü elapsed saniye sonraki hâliyle gösterir; yeni açılan her satırda para sesi.</summary>
        private void FillGold(float elapsed)
        {
            var listed = GoldBreakdown.ListedRows(goldReport);
            var shown = goldReport != null ? GoldBreakdown.RowsShown(elapsed) : 0;
            for (var i = 0; i < rowObjects.Length; i++)
            {
                var visible = goldReport != null && i < listed && i < shown;
                if (rowObjects[i] != null)
                    rowObjects[i].SetActive(visible);
                if (!visible || i >= rowValues.Length || rowValues[i] == null)
                    continue;
                rowValues[i].text = i < GoldBreakdown.Rows.Length
                    ? "+" + goldReport.EarnedFrom(GoldBreakdown.Rows[i].source)
                    : "-" + goldReport.Lost;
            }

            var totalVisible = goldReport != null && shown > listed;
            if (totalRow != null)
                totalRow.SetActive(totalVisible);
            if (totalVisible && totalValue != null)
            {
                var (kept, bank) = GoldBreakdown.CountedTotal(goldReport, elapsed);
                totalValue.text = "+" + kept;
                bankValue.text = Loc.Format("runend.bank", bank);
            }

            var opened = Mathf.Min(shown, listed + 1);
            if (goldReport != null && opened > rowsTicked)
            {
                rowsTicked = opened;
                if (audioSource != null && tickSound != null && Application.isPlaying)
                    audioSource.PlayOneShot(tickSound, 0.6f * AudioPrefs.Effects);
            }
        }

        // Gizli duvar da Health taşır; yalnızca gerçek düşmanlar sayılır.
        private void CountKill(Health victim)
        {
            if (victim != null && victim.GetComponent<EnemyController>() != null)
                Kills++;
        }

        private void EnsureBuilt()
        {
            // Telefonda sahnede kayıtlı PC penceresi kalkar, yerine telefon penceresi kurulur (SHA-258).
            if (panel != null && Core.PlatformInfo.IsMobile && !mobileLayout)
            {
                panel.SetActive(false);
                if (Application.isPlaying)
                    Destroy(panel);
                else
                    DestroyImmediate(panel);
                panel = null;
            }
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

            if (Core.PlatformInfo.IsMobile)
                BuildMobileWindow();
            else
                BuildWindow();
        }

        /// <summary>Kararan ekran, ortada pencere: başlık, özet, altın satırları, toplam ve düğmeler.</summary>
        private void BuildWindow()
        {
            var root = (RectTransform)transform;
            var dimRect = HudFactory.Rect(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.Stretch(dimRect);
            panel = dimRect.gameObject;
            var dim = HudFactory.Fill(dimRect, "Dim", new Color(0f, 0f, 0f, 0.72f));
            dim.raycastTarget = true;

            var window = HudFactory.Rect(dimRect, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(WindowWidth, WindowHeight));
            if (windowSprite != null)
                HudFactory.Sliced(window, "Frame", windowSprite, pixelScale: WindowPixelScale);
            else
                HudFactory.Frame(window);

            // Başlık üstteki pirinç plakada. Piksel font 8'in katlarında keskin.
            title = HudFactory.Label(window, "Title", font, 8, TextAnchor.MiddleCenter, Color.white);
            title.text = RunSummary.DefeatTitle;
            // Pirinç plakanın üstünde okunsun: koyu dış çizgi.
            PixelTextEffect.Apply(title).OutlineColor = new Color(0.1f, 0.05f, 0.02f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -9f), new Vector2(76f, 18f));

            // Ulaşılan bölüm: başlığın altında büyük altın yazı.
            progress = HudFactory.Label(window, "Progress", font, 16, TextAnchor.MiddleCenter, CampScreen.GoldText);
            progress.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(progress.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(InnerWidth, 18f));

            // İstatistikler: çerçeveli üç kutu, solda ad, sağda değer.
            killsValue = BuildStat(window, "Kills", "runend.stat.kills", -120f);
            upgradesValue = BuildStat(window, "Upgrades", "runend.stat.upgrades", 0f);
            timeValue = BuildStat(window, "Time", "runend.stat.time", 120f);

            causeLabel = HudFactory.Label(window, "Cause", font, 8, TextAnchor.MiddleCenter, Color.white);
            causeLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(causeLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(InnerWidth, 10f));
            buildRow = HudFactory.Rect(window, "Build", new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(InnerWidth, 18f));

            // Seed hata tekrarı içindir: pencerenin dışında, ekranın sol alt köşesinde soluk.
            seedLabel = HudFactory.Label(dimRect, "Seed", font, 8, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.35f));
            seedLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(seedLabel.rectTransform, Vector2.zero, new Vector2(8f, 8f), new Vector2(240f, 10f));

            var count = GoldBreakdown.Rows.Length + 1;
            rowObjects = new GameObject[count];
            rowValues = new Text[count];
            for (var i = 0; i < count; i++)
            {
                var lost = i == GoldBreakdown.Rows.Length;
                var label = lost ? Loc.Key("runend.row.lost") : GoldBreakdown.Rows[i].label;
                var icon = lost ? lostIcon : i < sourceIcons.Length ? sourceIcons[i] : null;
                var color = lost ? new Color(1f, 0.42f, 0.36f) : CampScreen.GoldText;
                var row = BuildRow(window, "Row" + i, RowTop - i * RowStep, icon, 16f, label, color, out rowValues[i]);
                rowObjects[i] = row;
            }

            var lineY = RowTop - count * RowStep - 2f;
            var line = HudFactory.Fill(window, "Line", new Color(0.85f, 0.65f, 0.3f, 0.7f));
            Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, lineY), new Vector2(InnerWidth, 1f));

            totalRow = BuildRow(window, "Total", lineY - 14f, totalIcon, 20f, Loc.Key("runend.row.total"), CampScreen.GoldText, out totalValue);
            totalValue.fontSize = 16;
            bankValue = HudFactory.Label(totalRow.transform, "Bank", font, 8, TextAnchor.MiddleRight, new Color(0.85f, 0.82f, 0.9f));
            Place(bankValue.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, -18f), new Vector2(160f, 12f));

            // Düğmeler çerçevenin içinde, alt tahtanın hemen üstünde.
            const float buttonY = 40f;
            // Genişlikler yazıya göre (piksel font harf başına 8 birim + iki yanda 10'ar boşluk).
            campButton = MenuWidgets.FramedButton(window, "Camp", Loc.Get("menu.camp"), font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(-120f, buttonY), new Vector2(60f, 22f));
            restartButton = MenuWidgets.FramedButton(window, "Restart", Loc.Get("runend.restart"), font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(-12f, buttonY), new Vector2(140f, 22f));
            menuButton = MenuWidgets.FramedButton(window, "Menu", Loc.Get("runend.main_menu"), font, 8, buttonFrame, null, 1f,
                new Vector2(0.5f, 0f), new Vector2(108f, buttonY), new Vector2(84f, 22f));
            // Piksel font geniş: düğme yazıları alt satıra kaymasın.
            LocalizedText.Set(campButton, "menu.camp");
            LocalizedText.Set(restartButton, "runend.restart");
            LocalizedText.Set(menuButton, "runend.main_menu");
            foreach (var button in new[] { campButton, restartButton, menuButton })
                button.GetComponentInChildren<Text>().horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        /// <summary>Çerçeveli istatistik kutusu: solda soluk ad, sağda beyaz değer (değer yazısını verir).</summary>
        /// <summary>labelKey: tr.txt anahtarı.</summary>
        private Text BuildStat(RectTransform window, string name, string labelKey, float x)
        {
            var box = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(x, -64f), new Vector2(112f, 20f));
            HudFactory.Fill(box, "Background", new Color(0.06f, 0.04f, 0.09f, 0.82f), 2f);
            if (buttonFrame != null)
                HudFactory.Sliced(box, "Frame", buttonFrame);
            var text = HudFactory.Label(box, "Label", font, 8, TextAnchor.MiddleLeft, new Color(0.7f, 0.66f, 0.62f));
            LocalizedText.Set(text, labelKey);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(80f, 10f));
            var value = HudFactory.Label(box, "Value", font, 8, TextAnchor.MiddleRight, Color.white);
            Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(-7f, 0f), new Vector2(40f, 10f));
            return value;
        }

        /// <summary>Bir döküm satırı: solda simge ve ad (labelKey: tr.txt anahtarı), sağda değer (değeri out ile verir).</summary>
        private GameObject BuildRow(RectTransform window, string name, float y, Sprite icon, float iconSize, string labelKey,
            Color valueColor, out Text value)
        {
            var row = HudFactory.Rect(window, name, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(InnerWidth - 10f, iconSize));
            if (icon != null)
            {
                var image = HudFactory.Icon(row, "Icon", icon, Vector2.one * iconSize);
                Place(image.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, Vector2.one * iconSize);
            }
            var text = HudFactory.Label(row, "Label", font, 8, TextAnchor.MiddleLeft, new Color(0.9f, 0.88f, 0.84f));
            LocalizedText.Set(text, labelKey);
            Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(iconSize + 8f, 0f), new Vector2(170f, 12f));
            value = HudFactory.Label(row, "Value", font, 8, TextAnchor.MiddleRight, valueColor);
            Place(value.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(110f, 20f));
            return row.gameObject;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
