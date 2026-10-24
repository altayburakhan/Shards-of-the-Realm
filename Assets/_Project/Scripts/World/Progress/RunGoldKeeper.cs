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

        /// <summary>Son biten run'da kasaya geçen altın.</summary>
        public int LastBanked { get; private set; }

        public bool RunActive => runActive;

        /// <summary>Kasa değişti (yeni değer).</summary>
        public event Action<int> BankChanged;

        private ProgressData Data => data ??= ProgressStore.LoadSettled();

        public void Bind(DungeonRun dungeonRun, Health playerHealth)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            run = dungeonRun;
            player = playerHealth;
            if (isActiveAndEnabled)
                Subscribe();
        }

        /// <summary>Run'a altın ekler (riskte).</summary>
        public void Add(int amount)
        {
            if (runActive)
                Gold.Add(amount);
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
        }

        /// <summary>Bölümden çıkılıyor: yerde kalan paralar toplanır, normal bölüm geçme altını verilir.</summary>
        private void OnTransitionStarted(float seconds)
        {
            GoldPickup.CollectAll();
            if (!run.IsInBossRoom && run.Progress != null)
                Add(GoldDrops.ForRoomClear(run.Progress.RoomIndex + 1));
        }

        private void OnRoomStarted(int roomIndex, int totalRooms)
        {
            // İlk bölüm: yeni run. Kayıt önce okunur ki önceki oturumdan kalan run ölüm sayılsın; aynı sahnede baştan
            // başlatılan run'ın yarıdaki altını da ölüm gibi kasaya geçer.
            if (!runActive || roomIndex == 0)
            {
                if (runActive)
                    EndRun(Gold.KeptOnDeath());
                _ = Data;
                Gold.Reset();
                runActive = true;
            }
            SavePending();
        }

        private void SavePending()
        {
            if (!runActive)
                return;
            Data.SetPendingRun(Gold.Secured, Gold.AtRisk);
            ProgressStore.Save(Data);
        }

        private void OnDeath() => EndRun(Gold.KeptOnDeath());

        private void OnVictory() => EndRun(Gold.Total);

        private void EndRun(int banked)
        {
            if (!runActive)
                return;
            runActive = false;
            LastBanked = banked;
            Data.bank += banked;
            Data.ClearPendingRun();
            ProgressStore.Save(Data);
            BankChanged?.Invoke(Data.bank);
        }

        // Sahneden çıkılırken (ana menü, oyunu kapatmak) run'ın son altını kaydedilir; sonraki açılışta ölüm sayılır.
        private void OnDestroy() => SavePending();
    }
}
