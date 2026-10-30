using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Meydan okuma taşı: bazı bölümlerde odanın kenarında durur. "[E] Meydan oku" ile başlar: çevresinden dalga dalga
    /// düşman gelir (WaveSizes), bir dalga temizlenince WaveDelay sonra sıradaki; üstünde "Dalga 2/3" yazar. Hepsi
    /// bitince Completed (SpawnDirector ödülü düşürür: garanti bir parça ve altın), taşın ışığı söner. Düşmanları SpawnWave
    /// çağırır (SpawnDirector verir); dalgadakiler bölümün düşman sayısına katılmaz.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ChallengeShrine : MonoBehaviour, IInteractable
    {
        public static readonly int[] WaveSizes = { 3, 4, 5 };
        public const float WaveDelay = 1.2f;
        public const int FromRoom = 3;
        public const float Chance = 0.25f;
        public const int RewardGold = 20;
        public const string PromptText = "[E] Meydan oku";
        public static readonly ulong ShrineStream = Core.SeedHash.FromString("challenge");

        public enum Phase
        {
            Idle,
            Running,
            Done,
        }

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private TextMeshPro prompt;
        [SerializeField] private Light2D glow;

        private readonly List<Health> alive = new List<Health>();
        private float nextWaveAt = -1f;

        /// <summary>Bir dalga düşman çıkarır: (kaç tane, kaçıncı dalga) → çıkan düşmanlar.</summary>
        public Func<int, int, IReadOnlyList<GameObject>> SpawnWave { get; set; }

        /// <summary>Bütün dalgalar temizlendi.</summary>
        public event Action<ChallengeShrine> Completed;

        public Phase Current { get; private set; } = Phase.Idle;
        /// <summary>Şu anki dalga (0'dan); başlamadıysa -1.</summary>
        public int Wave { get; private set; } = -1;
        public int Alive
        {
            get
            {
                alive.RemoveAll(h => h == null || h.IsDead);
                return alive.Count;
            }
        }

        public bool CanInteract => Current == Phase.Idle && isActiveAndEnabled;
        public Vector2 Position => transform.position;
        public string StatusText => prompt != null ? prompt.text : string.Empty;

        public static bool ShouldAppear(int roomNumber, ulong mapSeed) =>
            roomNumber >= FromRoom && new Core.SeededRandom(Core.SeedHash.Combine(mapSeed, ShrineStream)).Chance(Chance);

        public void Configure(SpriteRenderer bodyRenderer, TextMeshPro promptText, Light2D light)
        {
            body = bodyRenderer;
            prompt = promptText;
            glow = light;
        }

        private void Awake() => SetFocused(false);

        public void SetFocused(bool focused)
        {
            // Meydan okuma sürerken durum yazısı hep görünür.
            if (prompt == null || Current == Phase.Running)
                return;
            prompt.text = PromptText;
            prompt.gameObject.SetActive(focused && CanInteract);
        }

        public void Interact(GameObject player)
        {
            if (!CanInteract)
                return;
            Current = Phase.Running;
            SfxPlayer.Play(SfxId.BossRoar, transform.position);
            if (prompt != null)
                prompt.gameObject.SetActive(true);
            StartWave(0);
        }

        /// <summary>Her kare (testlerde elle): dalga temizlendiyse sıradakini başlatır, hepsi bittiyse tamamlar.</summary>
        public void Tick(float now)
        {
            if (Current != Phase.Running || Alive > 0)
                return;
            if (nextWaveAt < 0f)
            {
                nextWaveAt = now + WaveDelay;
                return;
            }
            if (now < nextWaveAt)
                return;
            nextWaveAt = -1f;
            if (Wave + 1 < WaveSizes.Length)
                StartWave(Wave + 1);
            else
                Complete();
        }

        private void Update() => Tick(Time.time);

        private void StartWave(int wave)
        {
            Wave = wave;
            if (prompt != null)
                prompt.text = $"Dalga {wave + 1}/{WaveSizes.Length}";
            var spawned = SpawnWave?.Invoke(WaveSizes[wave], wave);
            if (spawned == null)
                return;
            foreach (var enemy in spawned)
            {
                if (enemy != null && enemy.TryGetComponent(out Health health))
                    alive.Add(health);
            }
        }

        private void Complete()
        {
            Current = Phase.Done;
            if (prompt != null)
            {
                prompt.text = "Zafer!";
                prompt.gameObject.SetActive(true);
            }
            if (glow != null)
                glow.enabled = false;
            SfxPlayer.Play(SfxId.Victory, transform.position);
            Completed?.Invoke(this);
        }
    }
}
