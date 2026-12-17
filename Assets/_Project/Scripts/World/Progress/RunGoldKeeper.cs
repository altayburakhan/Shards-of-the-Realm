using System;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Run'ın altınını kasaya bağlar. Run başlarken, önceki oturumda yarıda kalmış bir run varsa onu ölüm gibi kasaya
    /// geçirir. Her bölüm başında ve sahneden çıkılırken run'ın altını "yarıda kalan run" olarak kaydedilir (oyun
    /// kapanırsa bir sonraki açılışta ölüm sayılır). Oyuncu ölünce güvencedeki + riskteki altının yarısı, zaferde hepsi
    /// kasaya geçer.
    /// Toplanan paralar (GoldPickup) run'a eklenir; bölüm biterken yerde kalan paralar kendiliğinden toplanır ve normal
    /// bölümü geçmek 2 × bölüm altın verir.
    /// </summary>
    public class RunGoldKeeper : MonoBehaviour
    {
        [SerializeField] private DungeonRun run;
        [SerializeField] private Health player;

        private ProgressData data;
        private bool runActive;

        public RunGold Gold { get; } = new RunGold();

        /// <summary>Kasadaki altın (bu run'ın altını hariç).</summary>
        public int Bank => Data.bank;

        /// <summary>Son biten run'ın altın dökümü (run bitmediyse null).</summary>
        public GoldReport LastReport { get; private set; }

        public bool RunActive => runActive;

        /// <summary>Toplanan altına eklenen oran (Hazine Avcısı; 0.2 = %20). Küsurat birikir.</summary>
        public float GoldBonus { get; set; }

        private float bonusCarry;

        /// <summary>Bonuslu altın: küsurat carry'de birikir (1'lik paralarda da bonus kaybolmaz).</summary>
        public static int WithBonus(int amount, float bonus, ref float carry)
        {
            var exact = amount * (1f + Mathf.Max(0f, bonus)) + carry;
            var whole = Mathf.FloorToInt(exact + 0.0001f);
            carry = exact - whole;
            return whole;
        }

        /// <summary>Kasa değişti (yeni değer).</summary>
        public event Action<int> BankChanged;

        private ProgressData Data => data ??= ProgressStore.LoadSettled();

        /// <summary>
        /// Yazmadan önce kaydı diskten taze okur (SHA-118). Koşu sırasında başkaları da kayda yazar (malzemeler, kristal
        /// parçaları, görülen karşılaşmalar); koşu başındaki kopya yazılırsa onları siler.
        /// </summary>
        private ProgressData Fresh() => data = ProgressStore.Load();

        /// <summary>Son biten koşuda ortak envantere giden eşya sayısı.</summary>
        public int LastStoredItems { get; private set; }

        public void Bind(DungeonRun dungeonRun, Health playerHealth)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            run = dungeonRun;
            player = playerHealth;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void AddWearGold(int amount) => Add(amount, GoldSource.Enemy);

        /// <summary>Run'a altın ekler (riskte).</summary>
        public void Add(int amount, GoldSource source = GoldSource.Enemy)
        {
            if (runActive && amount > 0)
                Gold.Add(WithBonus(amount, GoldBonus, ref bonusCarry), source);
        }

        /// <summary>
        /// Run'ı bitirir: altın kasaya geçer (ölünce güvencedeki + risktekinin yarısı, zaferde hepsi) ve döküm döner.
        /// Run zaten bittiyse aynı dökümü döner (ölüm ekranı ve kasa aynı anda sorabilir).
        /// </summary>
        public GoldReport Settle(bool victory)
        {
            if (!runActive)
                return LastReport;
            var report = new GoldReport
            {
                Victory = victory,
                Secured = Gold.Secured,
                AtRisk = Gold.AtRisk,
                Kept = victory ? Gold.Total : Gold.KeptOnDeath(),
            };
            report.Lost = report.Total - report.Kept;
            for (var i = 0; i < GoldReport.SourceCount; i++)
                report.Earned[i] = Gold.EarnedFrom((GoldSource)i);
            EndRun(report.Kept);
            report.BankAfter = Data.bank;
            LastReport = report;
            return report;
        }

        /// <summary>Riskteki altını güvenceye alır ve kaydeder (ölüm meleği). Güvenceye geçen miktarı döner.</summary>
        public int SecureAll()
        {
            if (!runActive)
                return 0;
            var moved = Gold.SecureAll();
            SavePending();
            return moved;
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (run != null)
            {
                run.RoomStarted += OnRoomStarted;
                run.BossRoomStarted += SavePending;
                run.RunCompleted += OnVictory;
                run.TransitionStarted += OnTransitionStarted;
            }
            if (player != null)
                player.Died += OnDeath;
            GoldPickup.AnyCollected += Add;
            Gameplay.Equipment.WearEffects.GoldEarned += AddWearGold;
        }

        private void Unsubscribe()
        {
            if (run != null)
            {
                run.RoomStarted -= OnRoomStarted;
                run.BossRoomStarted -= SavePending;
                run.RunCompleted -= OnVictory;
                run.TransitionStarted -= OnTransitionStarted;
            }
            if (player != null)
                player.Died -= OnDeath;
            GoldPickup.AnyCollected -= Add;
            Gameplay.Equipment.WearEffects.GoldEarned -= AddWearGold;
        }

        /// <summary>Bölümden çıkılıyor: yerde kalan paralar ve malzemeler toplanır, normal bölüm geçme altını verilir.</summary>
        private void OnTransitionStarted(float seconds)
        {
            GoldPickup.CollectAll();
            MaterialPickup.CollectAll();
            if (!run.IsInBossRoom && run.Progress != null)
                Add(Mathf.RoundToInt(GoldDrops.ForRoomClear(run.Progress.RoomIndex + 1) * run.GoldMultiplier) + EquipmentRoomGold,
                    GoldSource.Room);
        }

        /// <summary>Takılı eşyaların bölüm sonu altını (Altın Kılıç/Kalkan, mavi tierden itibaren).</summary>
        public int EquipmentRoomGold =>
            player != null && player.TryGetComponent(out Gameplay.Equipment.PlayerEquipment equipment)
                ? Mathf.RoundToInt(equipment.Effect(Gameplay.Equipment.EquipmentEffect.RoomGold))
                : 0;

        private void OnRoomStarted(int roomIndex, int totalRooms)
        {
            // İlk bölüm: yeni run. Kayıt önce okunur ki önceki oturumdan kalan run ölüm sayılsın; aynı sahnede baştan
            // başlatılan run'ın yarıdaki altını da ölüm gibi kasaya geçer.
            if (!runActive || roomIndex == 0)
            {
                if (runActive)
                    Settle(false);
                data = ProgressStore.LoadSettled();
                Gold.Reset();
                bonusCarry = 0f;
                runActive = true;
            }
            SavePending();
        }

        private void SavePending()
        {
            if (!runActive)
                return;
            var fresh = Fresh();
            fresh.SetPendingRun(Gold.Secured, Gold.AtRisk);
            ProgressStore.Save(fresh);
        }

        private void OnDeath() => Settle(false);

        private void OnVictory()
        {
            MaterialPickup.CollectAll();
            Settle(true);
        }

        /// <summary>Kasaya doğrudan altın ekler (test aracı); eksi değer düşer, kasa 0'ın altına inmez.</summary>
        public void AddBank(int amount)
        {
            var fresh = Fresh();
            fresh.bank = Mathf.Max(0, fresh.bank + amount);
            ProgressStore.Save(fresh);
            BankChanged?.Invoke(fresh.bank);
        }

        private void EndRun(int banked)
        {
            if (!runActive)
                return;
            runActive = false;
            var fresh = Fresh();
            fresh.bank += banked;
            // Crafting (SHA-97): çantadaki ve takılı eşyalar ortak envantere (ölünce de).
            LastStoredItems = ItemStash.StoreRunItems(player != null ? player.gameObject : null, fresh);
            fresh.ClearPendingRun();
            ProgressStore.Save(fresh);
            BankChanged?.Invoke(fresh.bank);
        }

        // Sahneden çıkılırken (ana menü, oyunu kapatmak) run'ın son altını kaydedilir; sonraki açılışta ölüm sayılır.
        private void OnDestroy() => SavePending();
    }
}
