using System;
using System.Collections;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Run'ı yönetir: ilk bölümü kurar, çıkışa ulaşılınca ekran kararırken sonraki bölümü kurar,
    /// son bölümden sonra RunCompleted yayar. Arayüz (kararma, sayaç) olaylara abone olur.
    /// </summary>
    public class DungeonRun : MonoBehaviour
    {
        public const int DefaultRoomCount = 8;

        [SerializeField] private DungeonLevel level;
        [SerializeField] private long runSeed = 12345;
        [Tooltip("Açıksa her oyunda yeni run seed'i seçilir (Console'a yazılır).")]
        [SerializeField] private bool randomizeSeed = true;
        [SerializeField] private int roomCount = DefaultRoomCount;
        [SerializeField] private float transitionSeconds = 0.6f;
        [Tooltip("Geçiş sırasında kapatılacak bileşenler (ör. oyuncu girişi).")]
        [SerializeField] private Behaviour[] disableDuringTransition = new Behaviour[0];
        [Tooltip("Kapalıysa run'ı başka bir kod StartRun ile başlatmalıdır (testler, kayıttan devam).")]
        [SerializeField] private bool startOnPlay = true;

        /// <summary>(bölüm indeksi, toplam bölüm)</summary>
        public event Action<int, int> RoomStarted;
        /// <summary>Parametre: kararma süresi (geçişin yarısı).</summary>
        public event Action<float> TransitionStarted;
        public event Action TransitionFinished;
        public event Action RunCompleted;

        public RunProgress Progress { get; private set; }
        public bool IsTransitioning { get; private set; }
        public DungeonLevel Level => level;
        public int RoomCount => roomCount;
        public ulong RunSeed => unchecked((ulong)runSeed);

        public bool StartOnPlay
        {
            get => startOnPlay;
            set => startOnPlay = value;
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

        /// <summary>Run'ı verilen seed ile baştan başlatır ve ilk bölümü kurar.</summary>
        public void StartRun(ulong seed)
        {
            StopAllCoroutines();
            SetPaused(false);
            IsTransitioning = false;

            runSeed = unchecked((long)seed);
            Progress = new RunProgress(seed, roomCount);
            level.Build(Progress.CurrentMapSeed);
            RoomStarted?.Invoke(Progress.RoomIndex, Progress.TotalRooms);
        }

        private void OnEnable()
        {
            if (level != null)
                level.ExitReached += OnExitReached;
        }

        private void OnDisable()
        {
            if (level != null)
                level.ExitReached -= OnExitReached;
        }

        private void Start()
        {
            // Başka bir kod run'ı zaten başlattıysa (ör. kayıttan devam) üzerine yazma.
            if (!startOnPlay || Progress != null)
                return;

            var seed = randomizeSeed ? NewRandomSeed() : RunSeed;
            Debug.Log($"Run seed: {seed}");
            StartRun(seed);
        }

        private static ulong NewRandomSeed() => unchecked((ulong)DateTime.UtcNow.Ticks);

        private void OnExitReached()
        {
            if (IsTransitioning || Progress == null || Progress.IsComplete)
                return;

            StartCoroutine(Transition());
        }

        private IEnumerator Transition()
        {
            IsTransitioning = true;
            SetPaused(true);

            var half = transitionSeconds / 2f;
            TransitionStarted?.Invoke(half);
            if (half > 0f)
                yield return new WaitForSeconds(half);

            if (Progress.Advance())
            {
                level.Build(Progress.CurrentMapSeed);
                RoomStarted?.Invoke(Progress.RoomIndex, Progress.TotalRooms);
            }
            else
            {
                RunCompleted?.Invoke();
            }

            if (half > 0f)
                yield return new WaitForSeconds(half);

            TransitionFinished?.Invoke();
            SetPaused(false);
            IsTransitioning = false;
        }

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
