using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Analytics;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Koşunun olaylarını analize yazar (SHA-126): koşu başı/sonu, bölüm başı/bitişi, ölüm ve öldüren, boss, gelişme
    /// seçimi, parşömen. Koşu olan her sahnede (DungeonRun) çalışma anında kendini takar; sahne kurulumu gerekmez.
    /// Analiz kapalıyken (PC sürümü) <see cref="Telemetry.Log"/> bir şey yapmaz. Olay adları Docs/Analytics/olay_sozlugu.md.
    /// </summary>
    public class RunTelemetry : MonoBehaviour
    {
        public const string RunCountPrefKey = "Shards.Telemetry.RunCount";

        private DungeonRun run;
        private Health player;
        private RunGoldKeeper keeper;

        private bool runActive;
        private int runNumber;
        private float runStartTime;
        private float roomStartTime;
        private float bossStartTime;
        private string lastHitBy = "unknown";
        private int upgradesTaken;
        private int scrollsGained;
        private string[] offered = new string[0];
        private int offerRerolls;
        private bool backgrounded;
        private static bool surrenderPending;

        /// <summary>
        /// Oyuncu duraklatma penceresinden Pes Et'e bastı (SHA-236): ardından gelen ölüm player_death sayılmaz (öldüren
        /// yok), koşu run_end "surrender" ile biter.
        /// </summary>
        public static void NoteSurrender() => surrenderPending = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        private static void Attach()
        {
            var dungeonRun = FindAnyObjectByType<DungeonRun>();
            if (dungeonRun != null && dungeonRun.GetComponent<RunTelemetry>() == null)
                dungeonRun.gameObject.AddComponent<RunTelemetry>();
        }

        private void Awake()
        {
            run = GetComponent<DungeonRun>();
            keeper = GetComponent<RunGoldKeeper>();
            foreach (var health in FindObjectsByType<Health>())
            {
                if (health.Faction == Faction.Player)
                {
                    player = health;
                    break;
                }
            }
        }

        private void OnEnable()
        {
            if (run != null)
            {
                run.RoomStarted += OnRoomStarted;
                run.TransitionStarted += OnTransitionStarted;
                run.RunCompleted += OnVictory;
                run.BossSpawned += OnBossSpawned;
                run.BossDefeated += OnBossDefeated;
                run.UpgradeOfferRequested += OnUpgradeOffered;
                run.UpgradeChosen += OnUpgradeChosen;
                run.LootGained += OnLootGained;
            }
            if (player != null)
            {
                player.Damaged += OnPlayerDamaged;
                player.Died += OnPlayerDied;
            }
        }

        private void OnDisable()
        {
            if (run != null)
            {
                run.RoomStarted -= OnRoomStarted;
                run.TransitionStarted -= OnTransitionStarted;
                run.RunCompleted -= OnVictory;
                run.BossSpawned -= OnBossSpawned;
                run.BossDefeated -= OnBossDefeated;
                run.UpgradeOfferRequested -= OnUpgradeOffered;
                run.UpgradeChosen -= OnUpgradeChosen;
                run.LootGained -= OnLootGained;
            }
            if (player != null)
            {
                player.Damaged -= OnPlayerDamaged;
                player.Died -= OnPlayerDied;
            }
        }

        // Sahneden çıkılıyor (menüye dönüş) ya da oyun kapanıyor: biten koşu "quit" sayılır.
        private void OnDestroy() => EndRun("quit");

        private void OnApplicationQuit() => EndRun("quit");

        /// <summary>
        /// Telefonda uygulama arka plana gidince (SHA-236): Android kaydırılıp kapatılan uygulamada OnApplicationQuit'i
        /// çağırmıyor, koşunun sonu hiç gelmiyordu. Arka plana geçerken run_end "background" yazılır; oyuncu geri dönerse
        /// koşu aynı numarayla sürer ve gerçek sonu ayrı bir run_end olur (analizde koşunun son run_end'i geçerli).
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (!runActive)
                    return;
                EndRun("background");
                backgrounded = true;
            }
            else if (backgrounded)
            {
                backgrounded = false;
                runActive = true;
            }
        }

        private string ClassId => PlayerClasses.Selected;
        /// <summary>Koşunun bölgesi (SHA-266); bölgesiz koşu (test, Map Preview) "none".</summary>
        private string RegionId => run != null && run.Region != null ? run.Region.Id : "none";
        private int Level => run != null && run.Progress != null ? run.Progress.RoomIndex + 1 : 0;
        private int TotalLevels => run != null && run.Progress != null ? run.Progress.TotalRooms : 0;

        private void OnRoomStarted(int roomIndex, int totalRooms)
        {
            // Seçilmeden kapanan teklif (bölüm sıfırlandı) bir sonrakine yeniden atma diye sayılmasın.
            offered = new string[0];
            offerRerolls = 0;
            if (!runActive || roomIndex == 0)
            {
                if (runActive)
                    EndRun("restart");
                BeginRun();
            }
            roomStartTime = Time.time;
            Telemetry.Log(TelemetryEvents.LevelStart,
                ("class", ClassId), ("level", roomIndex + 1), ("total_levels", totalRooms));
        }

        private void BeginRun()
        {
            runActive = true;
            backgrounded = false;
            surrenderPending = false;
            runNumber = PlayerPrefs.GetInt(RunCountPrefKey, 0) + 1;
            PlayerPrefs.SetInt(RunCountPrefKey, runNumber);
            runStartTime = Time.time;
            lastHitBy = "unknown";
            upgradesTaken = 0;
            scrollsGained = 0;
            Telemetry.SetUserProperty("last_class", ClassId);
            Telemetry.Log(TelemetryEvents.RunStart,
                ("class", ClassId), ("run_number", runNumber), ("scene", Telemetry.ToId(gameObject.scene.name)),
                ("region", RegionId));
        }

        private void OnTransitionStarted(float seconds)
        {
            if (!runActive)
                return;
            Telemetry.Log(TelemetryEvents.LevelComplete,
                ("class", ClassId), ("level", Level), ("is_boss", run.IsInBossRoom),
                ("duration_s", Time.time - roomStartTime), ("hp_pct", HealthPercent()));
        }

        private void OnBossSpawned(BossController boss)
        {
            bossStartTime = Time.time;
            Telemetry.Log(TelemetryEvents.BossStart,
                ("class", ClassId), ("level", Level), ("boss", BossId(boss)));
        }

        private void OnBossDefeated()
        {
            Telemetry.Log(TelemetryEvents.BossDefeated,
                ("class", ClassId), ("level", Level), ("boss", BossId(run.Boss)),
                ("duration_s", Time.time - bossStartTime), ("hp_pct", HealthPercent()));
        }

        /// <summary>Teklif açıldı ya da yeniden atıldı: seçimde gönderilmek üzere ekrandaki kartlar saklanır.</summary>
        private void OnUpgradeOffered(System.Collections.Generic.IReadOnlyList<UpgradeDefinition> offer)
        {
            if (offered.Length > 0 && run != null && run.IsAwaitingUpgradeChoice)
                offerRerolls++;
            else
                offerRerolls = 0;
            offered = new string[offer != null ? offer.Count : 0];
            for (var i = 0; i < offered.Length; i++)
                offered[i] = offer[i] != null ? offer[i].id : "unknown";
        }

        /// <summary>
        /// Seçilen kart ve o an ekranda sunulan kartlar (offered_1..n): sunulduğunda seçilme oranı (pick rate) için.
        /// </summary>
        private void OnUpgradeChosen(UpgradeDefinition upgrade)
        {
            upgradesTaken++;
            var parameters = new System.Collections.Generic.List<TelemetryParam>
            {
                ("class", ClassId), ("level", Level), ("upgrade", upgrade != null ? upgrade.id : "unknown"),
                ("offer_size", offered.Length), ("rerolls", offerRerolls)
            };
            for (var i = 0; i < offered.Length && i < MaxOfferedParams; i++)
                parameters.Add(($"offered_{i + 1}", offered[i]));
            Telemetry.Log(TelemetryEvents.UpgradeChosen, parameters.ToArray());
            offered = new string[0];
            offerRerolls = 0;
        }

        private const int MaxOfferedParams = 6;

        private void OnLootGained(ScrollDefinition scroll)
        {
            scrollsGained++;
            Telemetry.Log(TelemetryEvents.ScrollGained,
                ("class", ClassId), ("level", Level), ("scroll", scroll != null ? scroll.id : "unknown"));
        }

        private void OnPlayerDamaged(DamageInfo hit, int dealt) => lastHitBy = SourceId(hit);

        private void OnPlayerDied()
        {
            if (!runActive)
                return;
            if (surrenderPending)
            {
                surrenderPending = false;
                EndRun("surrender");
                return;
            }
            Telemetry.Log(TelemetryEvents.PlayerDeath,
                ("class", ClassId), ("level", Level), ("is_boss", run != null && run.IsInBossRoom),
                ("killer", lastHitBy), ("level_time_s", Time.time - roomStartTime),
                ("run_time_s", Time.time - runStartTime));
            EndRun("death");
        }

        private void OnVictory() => EndRun("victory");

        private void EndRun(string result)
        {
            if (!runActive)
                return;
            runActive = false;
            Telemetry.Log(TelemetryEvents.RunEnd,
                ("class", ClassId), ("region", RegionId), ("result", result), ("run_number", runNumber), ("level", Level),
                ("total_levels", TotalLevels), ("run_time_s", Time.time - runStartTime),
                ("gold", keeper != null ? keeper.Gold.Total : 0), ("upgrades", upgradesTaken),
                ("scrolls", scrollsGained));
        }

        private int HealthPercent() =>
            player != null && player.Max > 0 ? Mathf.RoundToInt(100f * player.Current / player.Max) : 0;

        private static string BossId(BossController boss)
        {
            if (boss == null)
                return "unknown";
            return Telemetry.ToId(boss.Definition != null ? boss.Definition.name : boss.name);
        }

        /// <summary>Vuranın kimliği: düşman tanımı, boss tanımı, yoksa nesne adı; kaynaksız hasar türüyle (tuzak, kanama).</summary>
        private static string SourceId(DamageInfo hit)
        {
            var source = hit.Source;
            if (source == null)
                return "env_" + Telemetry.ToId(hit.Kind.ToString());
            var enemy = source.GetComponentInParent<EnemyController>();
            if (enemy != null && enemy.Definition != null)
                return Telemetry.ToId(enemy.Definition.id);
            var boss = source.GetComponentInParent<BossController>();
            if (boss != null)
                return BossId(boss);
            return Telemetry.ToId(source.name);
        }
    }
}
