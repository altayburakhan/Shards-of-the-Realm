using System;
using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Run'ı yönetir: ilk bölümü kurar; bölümün çıkışı tüm düşmanlar ölünce açılır. Çıkışa ulaşılınca (envanterde 2+ parşömen varsa) oyuncudan
    /// parşömen seçimi bekler, seçilen tarifle sonraki bölümü kurar. Ara boss ayarlıysa o bölümün (ör. 8.) çıkışından
    /// ara boss arenasına geçilir (parşömen sorulmaz); ara boss odasının çıkışında parşömen sorulur ve sonraki bölüme
    /// devam edilir. Son bölümden sonra (açıksa) son boss arenasına geçer; son boss odasının çıkışı (ya da boss odası
    /// yoksa son bölümün çıkışı) RunCompleted yayar.
    /// Arayüz (kararma, sayaç, birleştirme ekranı) olaylara abone olur.
    /// </summary>
    public class DungeonRun : MonoBehaviour
    {
        /// <summary>Bir bölge 12 bölüm (SHA-266; önceden tek koşu 24 bölümdü). Oyunda bölüm sayısı seçili bölgeden gelir.</summary>
        public const int DefaultRoomCount = 12;
        /// <summary>Ara bosslar bu bölümlerin çıkışından sonra gelir (Deli Asker 4, Dev Minotor 8); son boss 12'den sonra.</summary>
        public static readonly int[] DefaultMidBossRooms = { 4, 8 };

        /// <summary>Bir ara boss: hangi bölümün çıkışından sonra, hangi boss.</summary>
        [Serializable]
        public class MidBoss
        {
            [Tooltip("Bu bölümün (1'den sayılır) çıkışından sonra gelir.")]
            public int afterRoom;
            public GameObject prefab;
        }
        /// <summary>Boss odasından çıkınca oyuncu azami canının bu kadarını geri kazanır (bölüm geçince iyileşme yok).</summary>
        public const float RoomClearHealFraction = 0.15f;

        /// <summary>
        /// İlk bölümlerden (EnemyBalance.earlyGrowthRooms'a kadar) geçince azami canın bu kadarı dolar (SHA-237). Normal
        /// bölüm geçişinde iyileşme yoktu; oyuncular 2. bölüme düşük canla girip saniyeler içinde ölüyordu. Sonraki
        /// bölümlerde iyileşme yine yok.
        /// </summary>
        public const float EarlyRoomHealFraction = 0.25f;

        private static readonly IReadOnlyList<ScrollDefinition> NoScrolls = new ScrollDefinition[0];
        private static readonly IReadOnlyList<ScrollSynergy> NoSynergies = new ScrollSynergy[0];

        [SerializeField] private DungeonLevel level;
        [SerializeField] private long runSeed = 12345;
        [Tooltip("Açıksa her oyunda yeni run seed'i seçilir (Console'a yazılır).")]
        [SerializeField] private bool randomizeSeed = true;
        [SerializeField] private int roomCount = DefaultRoomCount;
        [SerializeField] private float transitionSeconds = 0.6f;
        [Tooltip("Geçiş ve parşömen seçimi sırasında kapatılacak bileşenler (ör. oyuncu girişi).")]
        [SerializeField] private Behaviour[] disableDuringTransition = new Behaviour[0];
        [Tooltip("Kapalıysa run'ı başka bir kod StartRun ile başlatmalıdır (testler, kayıttan devam).")]
        [SerializeField] private bool startOnPlay = true;
        [Tooltip("Map Preview'ın 'Sahnede Oyna' isteği (yalnızca editörde doldurulur).")]
        [SerializeField] private PlaytestRequest playtestRequest;
        [Tooltip("Oyuncunun run'a başladığı parşömenler.")]
        [SerializeField] private List<ScrollDefinition> startingScrolls = new List<ScrollDefinition>();
        [Tooltip("Bilinen sinerjiler (belirli parşömenler birlikte seçilince ek etki).")]
        [SerializeField] private List<ScrollSynergy> synergies = new List<ScrollSynergy>();
        [Tooltip("Her bölümde düşman, sandık ve tuzakları yerleştirir (boşsa yerleşim yapılmaz).")]
        [SerializeField] private SpawnDirector spawnDirector;
        [Tooltip("Sandıklardan çıkabilecek yükseltmeler.")]
        [SerializeField] private List<UpgradeDefinition> upgradePool = new List<UpgradeDefinition>();
        [Tooltip("Yükseltmelerin uygulanacağı oyuncu.")]
        [SerializeField] private PlayerUpgrades playerUpgrades;
        [Tooltip("Açıksa son bölümden sonra boss arenasına geçilir.")]
        [SerializeField] private bool bossRoom;
        [Tooltip("Son boss odasında doğan boss (boşsa oda boş kalır).")]
        [SerializeField] private GameObject bossPrefab;
        [Tooltip("Ara bosslar, bölüm sırasıyla (boş: ara boss yok).")]
        [SerializeField] private List<MidBoss> midBosses = new List<MidBoss>();
        [Tooltip("Bölgelerin kendi içeriği (harita seti, düşmanlar, bosslar); listede olmayan bölge sahnedekini kullanır.")]
        [SerializeField] private List<RegionContent> regionContents = new List<RegionContent>();

        /// <summary>Geçilen ara bossların sayısı (sırayla gelirler).</summary>
        private int midBossesVisited;
        private bool bossIsMid;
        private GameObject currentBossPrefab;

        private GenerationSettings baseSettings;

        /// <summary>(bölüm indeksi, toplam bölüm)</summary>
        public event Action<int, int> RoomStarted;
        /// <summary>Parametre: kararma süresi (geçişin yarısı).</summary>
        public event Action<float> TransitionStarted;
        public event Action TransitionFinished;
        public event Action RunCompleted;
        /// <summary>Boss arenası kuruldu.</summary>
        public event Action BossRoomStarted;
        public event Action<BossController> BossSpawned;
        /// <summary>Boss öldü; boss odasının çıkışı açıldı.</summary>
        public event Action BossDefeated;
        /// <summary>Çıkışa ulaşıldı ve envanterde 2+ parşömen var: arayüz seçim ekranını açmalı.</summary>
        public event Action ScrollChoiceRequested;
        /// <summary>Yerden (ya da düşmanın düşürdüğü) parşömen alındı ve envantere eklendi.</summary>
        public event Action<ScrollDefinition> LootGained;
        /// <summary>Sandıktan ya da özellik küresinden yükseltme teklifi çıktı; oyun duraklatıldı, arayüz seçim ekranını açmalı.</summary>
        public event Action<IReadOnlyList<UpgradeDefinition>> UpgradeOfferRequested;
        public event Action<UpgradeDefinition> UpgradeChosen;
        /// <summary>Bölümde kalan düşman sayısı değişti (0 olunca çıkış açılır).</summary>
        public event Action<int> EnemiesRemainingChanged;

        public static readonly ulong UpgradeStream = SeedHash.FromString("upgrades");
        public static readonly ulong UpgradeOrbStream = SeedHash.FromString("upgrade-orbs");
        /// <summary>Yükseltme seçim ekranının başlığı: sandıktan ya da özellik küresinden.</summary>
        public static string ChestOfferTitle => Core.Localization.Loc.Get("upgrades.title");
        public static string OrbOfferTitle => Core.Localization.Loc.Get("upgrades.title_orb");
        public static string AltarOfferTitle => Core.Localization.Loc.Get("upgrades.title_altar");
        public static readonly ulong AltarOfferStream = SeedHash.FromString("altar-offers");

        public RunProgress Progress { get; private set; }
        public ScrollInventory Inventory { get; } = new ScrollInventory();
        public bool IsTransitioning { get; private set; }
        public bool IsInBossRoom { get; private set; }
        public bool IsRunOver { get; private set; }

        public BossController Boss { get; private set; }
        public bool IsBossDefeated { get; private set; }

        public GameObject BossPrefab
        {
            get => bossPrefab;
            set => bossPrefab = value;
        }

        public bool HasBossRoom
        {
            get => bossRoom;
            set => bossRoom = value;
        }

        /// <summary>Ara bosslar, bölüm sırasıyla.</summary>
        public IReadOnlyList<MidBoss> MidBosses => midBosses;

        public IReadOnlyList<RegionContent> RegionContents => regionContents;

        public void SetRegionContents(IEnumerable<RegionContent> contents)
        {
            regionContents = new List<RegionContent>();
            if (contents != null)
                regionContents.AddRange(contents);
        }

        /// <summary>Bölgenin içeriği; yoksa null (sahnedeki varsayılanlar).</summary>
        public RegionContent ContentFor(RegionInfo region)
        {
            if (region == null)
                return null;
            foreach (var content in regionContents)
            {
                if (content != null && content.regionId == region.Id)
                    return content;
            }
            return null;
        }

        /// <summary>Koşunun altın çarpanı (bölge; bölgesiz koşuda 1).</summary>
        public float GoldMultiplier => Region != null ? Region.GoldMultiplier : 1f;

        /// <summary>Ara bossları ayarlar (bölüm sırasına dizilir; bölümü 0 ya da son bölüm olan ve boş olan atlanır).</summary>
        public void SetMidBosses(IEnumerable<MidBoss> bosses)
        {
            midBosses = new List<MidBoss>();
            if (bosses != null)
                midBosses.AddRange(bosses);
            midBosses.Sort((a, b) => a.afterRoom.CompareTo(b.afterRoom));
        }

        /// <summary>Şu anki boss odası ara boss'un mu?</summary>
        public bool IsInMidBossRoom => IsInBossRoom && bossIsMid;

        /// <summary>Şu anki bossun sırası (altın için): ilk ara boss 1, ikincisi 2..., son boss hepsinden sonra.</summary>
        public int BossLevel => bossIsMid ? midBossesVisited : ValidMidBossCount + 1;

        private bool IsValid(MidBoss boss) => boss != null && boss.prefab != null && boss.afterRoom > 0 && boss.afterRoom < roomCount;

        private int ValidMidBossCount
        {
            get
            {
                var count = 0;
                foreach (var boss in midBosses)
                {
                    if (IsValid(boss))
                        count++;
                }
                return count;
            }
        }

        /// <summary>Sıradaki (henüz geçilmemiş) ara boss; yoksa null.</summary>
        private MidBoss NextMidBoss
        {
            get
            {
                var seen = 0;
                foreach (var boss in midBosses)
                {
                    if (!IsValid(boss))
                        continue;
                    if (seen++ == midBossesVisited)
                        return boss;
                }
                return null;
            }
        }

        /// <summary>Bulunulan bölümün çıkışı ara boss'a açılıyor mu?</summary>
        private bool MidBossPending => !IsInBossRoom && Progress != null && NextMidBoss != null &&
                                       Progress.DisplayRoomNumber == NextMidBoss.afterRoom;
        public bool IsAwaitingScrollChoice { get; private set; }
        /// <summary>Şu anki bölümü oluşturan parşömenler (sade bölümde boş).</summary>
        public IReadOnlyList<ScrollDefinition> CurrentScrolls { get; private set; } = NoScrolls;

        /// <summary>Bu bölüm bu parşömenle mi kuruldu.</summary>
        public bool HasScroll(string id)
        {
            foreach (var scroll in CurrentScrolls)
            {
                if (scroll != null && scroll.id == id)
                    return true;
            }
            return false;
        }
        /// <summary>Şu anki bölümde etkin sinerjiler; yerleşim (Faz 6) özelliklerini buradan okur.</summary>
        public IReadOnlyList<ScrollSynergy> CurrentSynergies { get; private set; } = NoSynergies;
        public IReadOnlyList<ScrollSynergy> Synergies => synergies;
        /// <summary>Parşömensiz bölümlerin ayarları; parşömenler bunun üzerine uygulanır.</summary>
        public GenerationSettings BaseSettings => baseSettings;
        public DungeonLevel Level => level;
        public int RoomCount => roomCount;
        public ulong RunSeed => unchecked((ulong)runSeed);
        public IReadOnlyList<ScrollDefinition> StartingScrolls => startingScrolls;
        public IReadOnlyList<UpgradeDefinition> UpgradePool => upgradePool;
        /// <summary>Seçim bekleyen yükseltme teklifi (yoksa boş).</summary>
        public IReadOnlyList<UpgradeDefinition> PendingUpgradeOffer { get; private set; } = new UpgradeDefinition[0];
        public bool IsAwaitingUpgradeChoice => PendingUpgradeOffer.Count > 0;
        /// <summary>
        /// Bekleyen teklifin başlığı (ChestOfferTitle ya da OrbOfferTitle). Alan başlatıcısında Loc okunmaz: dil ilk kez
        /// yüklenirken PlayerPrefs okur, Unity bunu nesne kurulurken yasaklar ("GetString is not allowed to be called from a
        /// MonoBehaviour constructor"). Başlık ilk okunduğunda çözülür.
        /// </summary>
        public string PendingUpgradeTitle
        {
            get => pendingUpgradeTitle ?? ChestOfferTitle;
            private set => pendingUpgradeTitle = value;
        }
        private string pendingUpgradeTitle;
        public int UpgradeOrbsCollected { get; private set; }
        public int ChestsOpened { get; private set; }
        public int EnemiesRemaining => spawnDirector != null ? spawnDirector.Enemies.Remaining : 0;

        public PlayerUpgrades PlayerUpgrades
        {
            get => playerUpgrades;
            set => playerUpgrades = value;
        }

        public void SetUpgradePool(IEnumerable<UpgradeDefinition> upgrades)
        {
            upgradePool = new List<UpgradeDefinition>(upgrades);
        }

        /// <summary>Teklifteki yükseltmelerden birini uygular ve oyunu sürdürür.</summary>
        public bool ChooseUpgrade(int index)
        {
            if (!IsAwaitingUpgradeChoice || index < 0 || index >= PendingUpgradeOffer.Count)
                return false;

            var chosen = PendingUpgradeOffer[index];
            EndUpgradeOffer();
            if (playerUpgrades != null)
                playerUpgrades.Apply(chosen);
            UpgradeChosen?.Invoke(chosen);
            return true;
        }

        private float timeScaleBeforeOffer = 1f;

        private void BeginUpgradeOffer(List<UpgradeDefinition> offer)
        {
            PendingUpgradeOffer = offer;
            timeScaleBeforeOffer = Time.timeScale;
            Time.timeScale = 0f;
            UpgradeOfferRequested?.Invoke(offer);
        }

        private void EndUpgradeOffer()
        {
            if (!IsAwaitingUpgradeChoice)
                return;
            PendingUpgradeOffer = new UpgradeDefinition[0];
            Time.timeScale = timeScaleBeforeOffer;
        }

        public bool StartOnPlay
        {
            get => startOnPlay;
            set => startOnPlay = value;
        }

        public SpawnDirector SpawnDirector
        {
            get => spawnDirector;
            set
            {
                if (isActiveAndEnabled)
                    UnsubscribeSpawns();
                spawnDirector = value;
                if (isActiveAndEnabled)
                    SubscribeSpawns();
            }
        }

        public PlaytestRequest PlaytestRequest
        {
            get => playtestRequest;
            set => playtestRequest = value;
        }

        public void Configure(DungeonLevel dungeonLevel, int rooms, float transition, bool randomize, params Behaviour[] behavioursToPause)
        {
            if (isActiveAndEnabled && level != null)
                level.ExitReached -= OnExitReached;

            level = dungeonLevel;
            roomCount = Mathf.Max(1, rooms);
            transitionSeconds = Mathf.Max(0f, transition);
            randomizeSeed = randomize;
            disableDuringTransition = behavioursToPause;

            if (isActiveAndEnabled && level != null)
                level.ExitReached += OnExitReached;
        }

        public void SetStartingScrolls(IEnumerable<ScrollDefinition> scrolls)
        {
            startingScrolls = new List<ScrollDefinition>(scrolls);
        }

        public void SetSynergies(IEnumerable<ScrollSynergy> catalog)
        {
            synergies = new List<ScrollSynergy>(catalog);
        }

        /// <summary>
        /// Run'ı verilen seed ile baştan başlatır: envanteri başlangıç parşömenleriyle doldurur ve ilk bölümü kurar.
        /// firstMapSeed verilirse ilk bölüm o harita seed'iyle kurulur (Map Preview'dan oynarken).
        /// </summary>
        public void StartRun(ulong seed, ulong? firstMapSeed = null)
        {
            RefreshUnlockedTablets();
            StopAllCoroutines();
            SetPaused(false);
            IsTransitioning = false;
            EndScrollChoice();
            IsInBossRoom = false;
            IsRunOver = false;
            jumpToBoss = false;
            midBossesVisited = 0;
            bossIsMid = false;
            currentBossPrefab = null;
            DespawnBoss();
            EndUpgradeOffer();
            ChestsOpened = 0;
            roomsWithoutAngel = 0;
            if (PlayerCurse != null)
                PlayerCurse.Clear();
            if (Rules != null)
                Rules.ResetRun();

            runSeed = unchecked((long)seed);
            Progress = new RunProgress(seed, roomCount);
            baseSettings = level.Settings.Clone();
            CurrentScrolls = NoScrolls;
            CurrentSynergies = NoSynergies;

            Inventory.Clear();
            foreach (var scroll in startingScrolls)
            {
                if (scroll != null)
                    Inventory.Add(scroll);
            }

            level.Build(firstMapSeed ?? Progress.CurrentMapSeed);
            SpawnContents();
            PlayerWear()?.OnRoomStarted();
            RoomStarted?.Invoke(Progress.RoomIndex, Progress.TotalRooms);
        }

        /// <summary>
        /// Seçim ekranından gelen 2-3 parşömen. Geçerliyse harcanır ve sonraki bölüm bu tarifle kurulur.
        /// Geçersizse (sayı yanlış, envanterde yok, seçim beklenmiyor) hiçbir şey olmaz ve false döner.
        /// </summary>
        public bool SubmitScrolls(IReadOnlyList<ScrollDefinition> selection)
        {
            if (!IsAwaitingScrollChoice || !Inventory.TryConsume(selection))
                return false;

            EndScrollChoice();
            StartCoroutine(Transition(new List<ScrollDefinition>(selection)));
            return true;
        }

        /// <summary>Oyuncu parşömen kullanmadan devam etmeyi seçti: sonraki bölüm sade olur.</summary>
        public bool SkipScrolls()
        {
            if (!IsAwaitingScrollChoice)
                return false;

            EndScrollChoice();
            StartCoroutine(Transition(NoScrolls));
            return true;
        }

        private float timeScaleBeforeScrollChoice = 1f;

        /// <summary>Seçim bitti: dondurulan zaman geri gelir (geçiş zamanlı beklediği için önce bu yapılmalı).</summary>
        private void EndScrollChoice()
        {
            if (!IsAwaitingScrollChoice)
                return;
            IsAwaitingScrollChoice = false;
            Time.timeScale = timeScaleBeforeScrollChoice;
        }

        private void OnEnable()
        {
            if (level != null)
                level.ExitReached += OnExitReached;
            SubscribeSpawns();
        }

        private void SubscribeSpawns()
        {
            if (spawnDirector == null)
                return;
            spawnDirector.ChestOpened += OnChestOpened;
            spawnDirector.ScrollCollected += OnScrollCollected;
            spawnDirector.UpgradeOrbCollected += OnUpgradeOrbCollected;
            spawnDirector.AltarUsed += OnAltarUsed;
            spawnDirector.Enemies.RemainingChanged += OnEnemiesRemainingChanged;
        }

        private void UnsubscribeSpawns()
        {
            if (spawnDirector == null)
                return;
            spawnDirector.ChestOpened -= OnChestOpened;
            spawnDirector.ScrollCollected -= OnScrollCollected;
            spawnDirector.UpgradeOrbCollected -= OnUpgradeOrbCollected;
            spawnDirector.AltarUsed -= OnAltarUsed;
            spawnDirector.Enemies.RemainingChanged -= OnEnemiesRemainingChanged;
        }

        /// <summary>Normal bölümlerde çıkış, tüm düşmanlar ölene kadar kilitli ve görünmez.</summary>
        private void OnEnemiesRemainingChanged(int remaining)
        {
            if (!IsInBossRoom && level != null && level.Exit != null)
                level.Exit.SetLocked(remaining > 0);
            if (!IsInBossRoom && Rules != null)
                Rules.OnEnemiesRemaining(remaining);
            EnemiesRemainingChanged?.Invoke(remaining);
            if (!IsInBossRoom && remaining == 0 && lastRemaining > 0)
                PlayerWear()?.OnRoomCleared();
            lastRemaining = remaining;
        }

        private int lastRemaining;

        /// <summary>Oyuncunun giysi etkileri (oda temizlenince / başlayınca haber verilir).</summary>
        private Gameplay.Equipment.WearEffects PlayerWear() =>
            level != null && level.Player != null ? level.Player.GetComponent<Gameplay.Equipment.WearEffects>() : null;

        private void OnDisable()
        {
            if (level != null)
                level.ExitReached -= OnExitReached;
            UnsubscribeSpawns();
            // Oyun duraklatılmış halde kalmasın.
            EndUpgradeOffer();
            EndScrollChoice();
        }

        private void OnChestOpened(Chest chest)
        {
            ChestsOpened++;
            OfferUpgrades(SeedHash.Combine(RunSeed, UpgradeStream, (ulong)ChestsOpened), ChestOfferTitle);
        }

        public int AltarsUsed { get; private set; }

        /// <summary>Kan sunağı kullanıldı: yükseltme seçimi (kendi seed akışıyla).</summary>
        private void OnAltarUsed()
        {
            AltarsUsed++;
            OfferUpgrades(SeedHash.Combine(RunSeed, AltarOfferStream, (ulong)AltarsUsed), AltarOfferTitle);
        }

        /// <summary>Özellik küresi alındı: sandıktaki gibi yükseltme seçimi (kendi seed akışıyla).</summary>
        private void OnUpgradeOrbCollected()
        {
            UpgradeOrbsCollected++;
            OfferUpgrades(SeedHash.Combine(RunSeed, UpgradeOrbStream, (ulong)UpgradeOrbsCollected), OrbOfferTitle);
        }

        private void OnScrollCollected(ScrollDefinition scroll)
        {
            if (scroll == null)
                return;
            Inventory.Add(scroll);
            LootGained?.Invoke(scroll);
        }

        /// <summary>
        /// Run seed'i ve kaçıncı sandık olduğuna göre 3 yükseltme seçer. Seçim ekranı yoksa (dinleyen yoksa)
        /// beklemek oyunu kilitler; o durumda teklif atlanır.
        /// </summary>
        public static readonly ulong RerollStream = SeedHash.FromString("offer-reroll");
        private ulong lastOfferSeed;
        private int rerollCount;

        /// <summary>Kâhin (Kamp): sandık seçiminde bölüm başına yeniden atma hakkı.</summary>
        public int RerollsPerRoom { get; set; }
        public int RerollsLeft { get; private set; }
        public bool CanRerollOffer => IsAwaitingUpgradeChoice && RerollsLeft > 0;

        /// <summary>
        /// Sandıkta çıkabilir mi: oyuncu alabiliyor ve (varsa) gerektirdiği kristal tableti tamamlanmış. Tabletler run başında
        /// kayıttan okunur (UnlockedTablets).
        /// </summary>
        private bool CanOffer(UpgradeDefinition upgrade) =>
            playerUpgrades.CanTake(upgrade) && TabletAllows(upgrade, UnlockedTablets) &&
            ElementPaths.CanOffer(upgrade, Caster != null && Caster.Queue.AllowTriples, Caster != null ? Caster.CurrentPath : null);

        /// <summary>Büyücü (açıksa; Element Yolu ve Simya teklifleri için).</summary>
        private Gameplay.Player.MageCasting Caster
        {
            get
            {
                var caster = playerUpgrades != null ? playerUpgrades.GetComponent<Gameplay.Player.MageCasting>() : null;
                return caster != null && caster.enabled ? caster : null;
            }
        }

        /// <summary>Teklif havuzu: telefonda büyücünün Element Yolu kartları da (SHA-151).</summary>
        private IReadOnlyList<UpgradeDefinition> OfferPool => ElementPaths.WithPaths(upgradePool);

        /// <summary>Özelliğin gerektirdiği tablet (varsa) tamamlanmış mı?</summary>
        public static bool TabletAllows(UpgradeDefinition upgrade, ICollection<string> unlocked) =>
            upgrade != null && (string.IsNullOrEmpty(upgrade.requiredTablet) ||
                                (unlocked != null && unlocked.Contains(upgrade.requiredTablet)));

        /// <summary>Tamamlanmış kristal tabletleri (run başında ve parça toplanınca güncellenir).</summary>
        public HashSet<string> UnlockedTablets { get; } = new HashSet<string>();

        /// <summary>Kayıttan tamamlanmış tabletleri okur.</summary>
        public void RefreshUnlockedTablets()
        {
            UnlockedTablets.Clear();
            var data = ProgressStore.Load();
            foreach (var tablet in CrystalShards.Tablets)
            {
                if (data.IsTabletComplete(tablet))
                    UnlockedTablets.Add(tablet);
            }
        }

        /// <summary>Yeni bölüm: yeniden atma hakları dolar.</summary>
        public void ResetRerolls() => RerollsLeft = RerollsPerRoom;

        /// <summary>Açık seçimi yeni seçeneklerle değiştirir (hak varsa); değiştiyse true.</summary>
        public bool RerollOffer()
        {
            if (!CanRerollOffer || playerUpgrades == null)
                return false;
            var seed = SeedHash.Combine(lastOfferSeed, RerollStream, (ulong)++rerollCount);
            var offer = UpgradeRoller.Roll(OfferPool, CanOffer, playerUpgrades.CountOf,
                Mathf.Max(PendingUpgradeOffer.Count, OfferSize(ExtraOfferChance, seed)), seed);
            if (offer.Count == 0)
                return false;
            RerollsLeft--;
            PendingUpgradeOffer = offer;
            UpgradeOfferRequested?.Invoke(offer);
            return true;
        }

        private void OfferUpgrades(ulong seed, string title)
        {
            if (playerUpgrades == null || UpgradeOfferRequested == null || IsAwaitingUpgradeChoice)
                return;

            PendingUpgradeTitle = title;
            lastOfferSeed = seed;
            var offer = UpgradeRoller.Roll(OfferPool, CanOffer, playerUpgrades.CountOf,
                OfferSize(ExtraOfferChance, seed), seed);
            if (offer.Count > 0)
                BeginUpgradeOffer(offer);
        }

        private void Start()
        {
            // Başka bir kod run'ı zaten başlattıysa (ör. kayıttan devam) üzerine yazma.
            if (!startOnPlay || Progress != null)
                return;

            ApplyRegion(Regions.Selected);
            if (playtestRequest != null && playtestRequest.TryConsume(out var mapSeed, out var settings))
            {
                Debug.Log($"Map Preview'dan oynanıyor: harita seed'i {mapSeed}");
                level.ApplySettings(settings);
                StartRun(mapSeed, mapSeed);
                return;
            }

            var seed = randomizeSeed ? NewRandomSeed() : RunSeed;
            Debug.Log($"Run seed: {seed} · bölge {Region?.Id}");
            StartRun(seed);
        }

        /// <summary>Koşunun bölgesi (oyunda Start'ta seçili bölge; testlerde ve Map Preview'da null).</summary>
        public RegionInfo Region { get; private set; }

        /// <summary>
        /// Bölgenin bölüm sayısını ve ara boss bölümlerini koşuya uygular (SHA-266). Sahnedeki i. ara boss bölgenin i. ara
        /// boss bölümüne taşınır; fazlası düşer. Bölgenin içeriği varsa (RegionContent, SHA-272) harita seti, düşmanlar ve
        /// bosslar onunkiler olur; içerikte boş kalan yerde sahnedeki kalır.
        /// </summary>
        public void ApplyRegion(RegionInfo region)
        {
            Region = region;
            if (region == null)
                return;
            roomCount = Mathf.Max(1, region.RoomCount);
            if (spawnDirector != null)
                spawnDirector.RegionGoldMultiplier = region.GoldMultiplier;
            var content = ContentFor(region);
            var bosses = new List<MidBoss>();
            foreach (var boss in midBosses)
            {
                if (boss == null || boss.prefab == null || bosses.Count >= region.MidBossRooms.Length)
                    continue;
                var prefab = content != null && content.MidBoss(bosses.Count) != null ? content.MidBoss(bosses.Count) : boss.prefab;
                bosses.Add(new MidBoss { afterRoom = region.MidBossRooms[bosses.Count], prefab = prefab });
            }
            midBosses = bosses;
            AtmosphereSettings.SetRegionOverride(content != null ? content.atmosphere : null);
            if (content == null)
                return;
            if (content.finalBoss != null)
                bossPrefab = content.finalBoss;
            if (content.HasEnemies && spawnDirector != null)
            {
                // Konuklar: sahnedeki (ilk bölgenin) düşmanları, bölgenin gücüne göre çarpılarak.
                var guests = content.firstRegionGuests ? spawnDirector.EnemyPrefabs : null;
                spawnDirector.SetEnemyPrefabs(content.enemies, guests, content.guestShare, content.guestHealthMultiplier,
                    content.guestDamageMultiplier);
            }
            if (RegionContent.AllSet(content.breakables) && spawnDirector != null)
                spawnDirector.SetBreakablePrefabs(content.breakables);
            if (level == null)
                return;
            if (level.Painter != null)
                level.Painter.ApplyRegionLook(content.tileSet, content.rockMaterial);
            var torches = level.GetComponentInChildren<WallTorches>();
            if (torches != null && content.wallTorch != null)
                torches.SetPrefab(content.wallTorch);
        }

        /// <summary>Son boss yenildi: bölge bitti sayılır, sonraki bölge açılır (kayıtta).</summary>
        private void RecordRegionComplete()
        {
            if (Region == null)
                return;
            var data = ProgressStore.Load();
            if (data.CompleteRegion(Region.Id))
                ProgressStore.Save(data);
        }

        private static ulong NewRandomSeed() => unchecked((ulong)DateTime.UtcNow.Ticks);

        private void OnExitReached()
        {
            if (IsTransitioning || IsAwaitingScrollChoice || Progress == null || IsRunOver)
                return;
            GrantSetScrolls();

            // Son bölümün ve ara boss'tan önceki bölümün çıkışında parşömen sorulmaz (sonraki oda boss arenası).
            // Seçim ekranı yoksa (dinleyen kimse yoksa) beklemek oyunu kilitler; sade bölüme geçilir.
            if (!Progress.IsFinalRoom && !MidBossPending && Inventory.CanCombine && ScrollChoiceRequested != null)
            {
                IsAwaitingScrollChoice = true;
                SetPaused(true);
                // Seçim sırasında oyun donar (düşmanlar da durur).
                timeScaleBeforeScrollChoice = Time.timeScale;
                Time.timeScale = 0f;
                ScrollChoiceRequested?.Invoke();
                return;
            }

            StartCoroutine(Transition(NoScrolls));
        }

        private IEnumerator Transition(IReadOnlyList<ScrollDefinition> scrolls)
        {
            IsTransitioning = true;
            SetPaused(true);

            var half = transitionSeconds / 2f;
            SfxPlayer.Play(SfxId.RoomTransition);
            TransitionStarted?.Invoke(half);
            if (half > 0f)
                yield return new WaitForSeconds(half);

            // yere dikilmiş kalkan bölümle birlikte kalmasın: sökülür, el boşsa oyuncuya döner
            if (playerUpgrades != null && playerUpgrades.TryGetComponent(out ShieldWallPlacer placer))
                placer.Recall();
            // Lanet bölüm sayar (boss odaları da bölüm).
            if (PlayerCurse != null)
                PlayerCurse.AdvanceRoom();

            if (jumpToBoss)
            {
                jumpToBoss = false;
                EnterBossRoom(NextBossPrefab(), mid: NextMidBoss != null);
            }
            else if (MidBossPending)
            {
                EnterBossRoom(NextMidBoss.prefab, mid: true);
            }
            else if (Progress.Advance(ScrollCombiner.RecipeId(scrolls)))
            {
                // Ara boss odasından çıkıldı: run normal bölümlerle sürer, oyuncu biraz iyileşir.
                var leftBossRoom = IsInBossRoom;
                if (leftBossRoom)
                {
                    IsInBossRoom = false;
                    DespawnBoss();
                }
                CurrentScrolls = scrolls;
                CurrentSynergies = ScrollCombiner.ActiveSynergies(scrolls, synergies);
                level.ApplySettings(WithEquipment(ScrollCombiner.Combine(baseSettings, scrolls, synergies), PlayerEquipment));
                level.Build(Progress.CurrentMapSeed);
                SpawnContents();
                if (leftBossRoom)
                    HealPlayerForClear();
                else if (Progress.RoomIndex <= Core.EnemyBalance.Current.earlyGrowthRooms)
                    HealPlayer(EarlyRoomHealFraction);
                PlayerWear()?.OnRoomStarted();
            RoomStarted?.Invoke(Progress.RoomIndex, Progress.TotalRooms);
            }
            else if (bossRoom && !IsInBossRoom)
            {
                EnterBossRoom(bossPrefab, mid: false);
            }
            else
            {
                IsRunOver = true;
                RecordRegionComplete();
                RunCompleted?.Invoke();
            }

            if (half > 0f)
                yield return new WaitForSeconds(half);

            TransitionFinished?.Invoke();
            SetPaused(false);
            IsTransitioning = false;
        }

        private bool jumpToBoss;

        /// <summary>Sıradaki boss: geçilmemiş ara boss varsa o, yoksa (açıksa) son boss; hiçbiri yoksa null.</summary>
        private GameObject NextBossPrefab() => NextMidBoss != null ? NextMidBoss.prefab : bossRoom ? bossPrefab : null;

        /// <summary>Hata ayıklama: bulunduğu bölümü atlayıp doğrudan sıradaki boss odasına geçer.</summary>
        public bool SkipToBossRoom()
        {
            if (NextBossPrefab() == null || IsInBossRoom || IsRunOver || IsTransitioning || IsAwaitingScrollChoice ||
                IsAwaitingUpgradeChoice || Progress == null)
                return false;

            jumpToBoss = true;
            StartCoroutine(Transition(NoScrolls));
            return true;
        }

        /// <summary>Ara bossun ya da son bölümün ardından: düşmansız, sandıksız boss arenası.</summary>
        private void EnterBossRoom(GameObject prefab, bool mid)
        {
            IsInBossRoom = true;
            currentBossPrefab = prefab;
            bossIsMid = mid;
            if (bossIsMid)
                midBossesVisited++;
            CurrentScrolls = NoScrolls;
            CurrentSynergies = NoSynergies;
            if (spawnDirector != null)
                spawnDirector.Clear();
            CurrentRules = new RoomRule[0];
            if (Rules != null)
                Rules.ClearRules();

            var seed = BossArenaBuilder.ArenaSeed(RunSeed);
            level.Build(BossArenaBuilder.Build(seed), seed);
            SpawnBoss();
            BossRoomStarted?.Invoke();
        }

        private void SpawnBoss()
        {
            DespawnBoss();
            if (currentBossPrefab == null)
                return;

            var position = level.Painter.CellCenter(BossArenaBuilder.BossSpawn);
            Boss = Instantiate(currentBossPrefab, position, Quaternion.identity).GetComponent<BossController>();
            if (Boss == null)
                return;
            Boss.Target = level.Player;
            // Boss ölene kadar çıkış görünmez ve kapalı.
            if (level.Exit != null)
                level.Exit.SetLocked(true);
            Boss.GetComponent<Gameplay.Combat.Health>().Died += OnBossDied;
            SfxPlayer.Play(SfxId.BossRoar);
            BossSpawned?.Invoke(Boss);
        }

        private void OnBossDied()
        {
            if (IsBossDefeated)
                return;
            IsBossDefeated = true;
            if (level.Exit != null)
                level.Exit.SetLocked(false);
            if (spawnDirector != null && Boss != null)
            {
                spawnDirector.DropBossEquipment(level.CurrentMap, level.Seed, Boss.transform.position);
                // Boss ayrıca 4 parşömen, 2 iksir ve bir özellik küresi düşürür.
                spawnDirector.DropBossScrolls(level.CurrentMap, level.Seed, Boss.transform.position);
                spawnDirector.DropBossPotions(Boss.transform.position, level.Seed);
                spawnDirector.DropUpgradeOrb(Boss.transform.position, level.Seed);
                spawnDirector.DropGold(Mathf.RoundToInt(GoldDrops.ForBoss(BossLevel) * GoldMultiplier), Boss.transform.position, level.Seed, GoldSource.Boss);
            }
            BossDefeated?.Invoke();
        }

        private void DespawnBoss()
        {
            IsBossDefeated = false;
            if (Boss != null)
            {
                Boss.GetComponent<Gameplay.Combat.Health>().Died -= OnBossDied;
                Destroy(Boss.gameObject);
            }
            Boss = null;
        }

        /// <summary>Boss odasından çıkma ödülü: azami canın %15'i + Toparlanma (Kamp) bonusu (yukarı yuvarlanır).</summary>
        private void HealPlayerForClear() => HealPlayer(RoomClearHealFraction + BossHealBonus);

        /// <summary>Oyuncuyu azami canının bu oranı kadar iyileştirir (yukarı yuvarlanır; ölüyse bir şey yapmaz).</summary>
        private void HealPlayer(float fraction)
        {
            if (level == null || level.Player == null || !level.Player.TryGetComponent(out Gameplay.Combat.Health health))
                return;
            if (!health.IsDead)
                health.Heal(Mathf.CeilToInt(health.Max * fraction));
        }

        /// <summary>Toparlanma (Kamp): boss odasından çıkınca iyileşmeye eklenen oran (0.1 = +%10).</summary>
        public float BossHealBonus { get; set; }

        /// <summary>Şanslı Sandık (Kamp): sandıkta 4. seçeneğin çıkma olasılığı.</summary>
        public float ExtraOfferChance { get; set; }

        public static readonly ulong ExtraOfferStream = SeedHash.FromString("extra-offer");
        public static readonly ulong PreparedStream = SeedHash.FromString("prepared");

        /// <summary>Sandık teklifinin kart sayısı: 3, ExtraOfferChance olasılıkla 4 (aynı seed hep aynı).</summary>
        public static int OfferSize(float extraChance, ulong seed) =>
            extraChance > 0f && new SeededRandom(SeedHash.Combine(seed, ExtraOfferStream)).Chance(extraChance)
                ? UpgradeRoller.MaxOfferSize
                : UpgradeRoller.DefaultOfferSize;

        /// <summary>Hazırlıklı (Kamp): envantere ganimet tablosundan count rastgele parşömen ekler (run seed'iyle).</summary>
        public void GrantRandomScrolls(int count)
        {
            var pool = spawnDirector != null ? spawnDirector.LootTable : null;
            if (count <= 0 || pool == null || pool.Count == 0)
                return;
            var random = new SeededRandom(SeedHash.Combine(RunSeed, PreparedStream));
            for (var i = 0; i < count; i++)
            {
                var scroll = pool[random.Range(0, pool.Count)];
                if (scroll != null)
                    Inventory.Add(scroll);
            }
        }

        public static readonly ulong SetScrollStream = SeedHash.FromString("set-scrolls");

        /// <summary>
        /// Altın takım: normal bölümün çıkışında takım bonusu kadar rastgele parşömen envantere eklenir (bölüm seed'iyle);
        /// seçim ekranından önce, eldekilerle birleştirilebilsin diye.
        /// </summary>
        private void GrantSetScrolls()
        {
            var equipment = PlayerEquipment;
            var pool = spawnDirector != null ? spawnDirector.LootTable : null;
            if (IsInBossRoom || equipment == null || pool == null || pool.Count == 0 || level == null)
                return;
            var count = Mathf.RoundToInt(equipment.SetEffect(EquipmentEffect.SetScrollsPerRoom));
            var random = new SeededRandom(SeedHash.Combine(level.Seed, SetScrollStream));
            for (var i = 0; i < count; i++)
            {
                var scroll = pool[random.Range(0, pool.Count)];
                if (scroll == null)
                    continue;
                Inventory.Add(scroll);
                LootGained?.Invoke(scroll);
            }
        }

        private PlayerCurse PlayerCurse => playerUpgrades != null ? playerUpgrades.GetComponent<PlayerCurse>() : null;

        private PlayerEquipment PlayerEquipment => playerUpgrades != null ? playerUpgrades.GetComponent<PlayerEquipment>() : null;

        /// <summary>Takılı ekipmanın üretime etkisi: sandık olasılığı eklemeleri (Altın Kılıç/Kalkan +%5).</summary>
        public static GenerationSettings WithEquipment(GenerationSettings settings, PlayerEquipment equipment)
        {
            if (settings == null || equipment == null)
                return settings;
            settings.chestChance = Mathf.Clamp01(settings.chestChance + equipment.ChestChanceBonus);
            return settings;
        }

        private void SpawnContents()
        {
            if (spawnDirector == null)
                return;
            spawnDirector.RoomNumber = Progress != null ? Progress.DisplayRoomNumber : 1;
            Gameplay.Equipment.EquipmentEffects.RoomNumber = spawnDirector.RoomNumber;
            spawnDirector.CurseDensityMultiplier = PlayerCurse != null ? PlayerCurse.EnemyDensityMultiplier : 1f;
            CurrentRules = RoomRules.Collect(CurrentScrolls);
            if (Rules != null)
            {
                Rules.Prepare(CurrentRules);
                Rules.MapFragments = SpawnPlanner.HasFeature(CurrentSynergies, SynergyFeature.HiddenChest);
                Rules.LevelHasPits = level.CurrentMap != null && level.CurrentMap.Count(CellType.Pit) > 0;
            }
            // Savaş parşömeni: düşmanlar daha sert (Kan Ayı'nın üstüne çarpılır; SHA-15).
            if (Rules != null)
                Rules.War = HasScroll(RuleValues.WarScrollId);
            spawnDirector.TreasureMimicChance = HasScroll(RuleValues.TreasureScrollId) ? RuleValues.TreasureMimicChance : 0f;
            if (HasScroll(RuleValues.WarScrollId))
            {
                spawnDirector.EnemyDamageMultiplier *= RuleValues.WarDamage;
                spawnDirector.EnemyHealthMultiplier *= RuleValues.WarHealth;
            }
            spawnDirector.Spawn(level.CurrentMap, level.Seed, level.Settings, CurrentSynergies);
            if (Rules != null)
                Rules.Begin(spawnDirector.Enemies.Remaining, level.Seed);

            // Ölüm meleği: her 3 normal bölümde en az bir kez.
            Angel = AngelPlacement.ShouldAppear(roomsWithoutAngel, level.Seed)
                ? spawnDirector.SpawnAngel(level.CurrentMap, level.Seed)
                : null;
            roomsWithoutAngel = Angel != null ? 0 : roomsWithoutAngel + 1;

            // Kan sunağı: 2. bölümden itibaren %30 (meleğin yerinde değil).
            var taken = new List<Vector2Int>();
            if (Angel != null)
                taken.Add(spawnDirector.CellOf(Angel.transform.position));
            Altar = BloodAltar.ShouldAppear(spawnDirector.RoomNumber, level.Seed)
                ? spawnDirector.SpawnAltar(level.CurrentMap, level.Seed, taken)
                : null;
            if (Altar != null)
                taken.Add(spawnDirector.CellOf(Altar.transform.position));

            // Meydan okuma taşı: 3. bölümden itibaren %25; Tehlikeli Gizem'de her zaman, Lanetli Arena olarak.
            var cursedArena = SpawnPlanner.HasFeature(CurrentSynergies, SynergyFeature.EliteEnemies);
            Challenge = cursedArena || ChallengeShrine.ShouldAppear(spawnDirector.RoomNumber, level.Seed)
                ? spawnDirector.SpawnChallenge(level.CurrentMap, level.Seed, taken, cursedArena)
                : null;
            if (Challenge != null)
            {
                taken.Add(spawnDirector.CellOf(Challenge.transform.position));
                Challenge.WaveStarted += (wave, total) =>
                {
                    if (Rules != null)
                        Rules.Announce(WaveText(wave, total));
                };
            }

            // Lanetli sandık: 3. bölümden itibaren %20.
            CursedChest = CursedChest.ShouldAppear(spawnDirector.RoomNumber, level.Seed)
                ? spawnDirector.SpawnCursedChest(level.CurrentMap, level.Seed, taken)
                : null;
        }

        /// <summary>Şu anki bölümün kuralları (parşömenlerden; sade bölümde ve boss odasında boş).</summary>
        public IReadOnlyList<RoomRule> CurrentRules { get; private set; } = new RoomRule[0];

        /// <summary>Kuralları uygulayan bileşen (aynı nesnede; yoksa kurallar etkisiz).</summary>
        public RoomRuleDirector Rules => rules != null ? rules : rules = GetComponent<RoomRuleDirector>();
        private RoomRuleDirector rules;

        /// <summary>Bu bölümdeki lanetli sandık (yoksa null).</summary>
        public CursedChest CursedChest { get; private set; }

        /// <summary>Bu bölümdeki meydan okuma taşı (yoksa null).</summary>
        public ChallengeShrine Challenge { get; private set; }

        /// <summary>Meydan okuma dalgasının duyurusu: "1. Dalga", sonuncusu "3. Dalga (son)".</summary>
        public static string WaveText(int wave, int total) =>
            Core.Localization.Loc.Format(wave >= total ? "world.wave_last" : "world.wave", wave);

        /// <summary>Bu bölümdeki kan sunağı (yoksa null).</summary>
        public BloodAltar Altar { get; private set; }

        private int roomsWithoutAngel;

        /// <summary>Bu bölümdeki ölüm meleği (yoksa null).</summary>
        public DeathAngel Angel { get; private set; }

        private void SetPaused(bool paused)
        {
            foreach (var behaviour in disableDuringTransition)
            {
                if (behaviour != null)
                    behaviour.enabled = !paused;
            }
        }
    }
}
