using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Meydan okuma taşı: bazı bölümlerde odanın kenarında durur. "[E] Meydan oku" ile başlar: çevresinden dalga dalga
    /// düşman gelir (WaveSizes), bir dalga temizlenince (bölünen balçıklar ve çağrılan iskeletler dahil) WaveDelay sonra
    /// sıradaki; üstünde "Dalga 2/3" yazar, WaveStarted ekranın üstünde "1. Dalga" duyurur. Hepsi
    /// bitince Completed (SpawnDirector ödülü düşürür: garanti bir parça ve altın), taşın ışığı söner. Düşmanları SpawnWave
    /// çağırır (SpawnDirector verir); dalgadakiler bölümün düşman sayısına katılmaz.
    /// Lanetli Arena (Tehlikeli Gizem): kızıl ışık, kendi dalgaları (CursedWaveSizes); başlayınca çevresinde kızıl bir
    /// halka kapanır, dalgalar bitene kadar içinden çıkılmaz. Ödülü lanetli sandık tierinde bir silah (lanetsiz).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ChallengeShrine : MonoBehaviour, IInteractable
    {
        public static readonly int[] WaveSizes = { 3, 4, 5 };
        public const float WaveDelay = 2f;
        public const int FromRoom = 2;
        public const float Chance = 0.25f;
        public const int RewardGold = 20;
        public static string PromptText => Core.Localization.Loc.Get("world.shrine.prompt");
        public static string CursedPromptText => Core.Localization.Loc.Get("world.shrine.cursed_prompt");
        public static readonly int[] CursedWaveSizes = Generation.RuleValues.CursedArenaWaveSizes;
        /// <summary>Lanetli Arena'nın halkasının yarıçapı (dalgalar ChallengeSpawnRadius'ta çıkar, içeride kalır).</summary>
        public const float ArenaRadius = 4.2f;
        public static readonly Color CursedColor = new Color(1f, 0.25f, 0.2f);
        public const int CursedRewardGold = Generation.RuleValues.CursedArenaGold;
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

        /// <summary>Bir dalga başladı: (kaçıncı, 1'den; toplam).</summary>
        public event Action<int, int> WaveStarted;

        public Phase Current { get; private set; } = Phase.Idle;
        /// <summary>Lanetli Arena mı (Tehlikeli Gizem)?</summary>
        public bool Cursed { get; private set; }
        public int[] Waves => Cursed ? CursedWaveSizes : WaveSizes;
        /// <summary>Kapanan halka (arena sürerken; yoksa null).</summary>
        public GameObject ArenaWall { get; private set; }

        /// <summary>Lanetli Arena yapar: kızıl ışık ve taş, kendi yazısı, büyük dalgalar.</summary>
        public void MakeCursed()
        {
            Cursed = true;
            if (glow != null)
                glow.color = CursedColor;
            if (body != null)
                body.color = new Color(1f, 0.7f, 0.7f);
            if (prompt != null)
                prompt.text = CursedPromptText;
        }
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
            prompt.text = Cursed ? CursedPromptText : PromptText;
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
            if (Cursed)
                SealArena();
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
            if (Wave + 1 < Waves.Length)
                StartWave(Wave + 1);
            else
                Complete();
        }

        private void Update() => Tick(Time.time);

        private void StartWave(int wave)
        {
            Wave = wave;
            if (prompt != null)
                prompt.text = Core.Localization.Loc.Format("world.shrine.wave", wave + 1, Waves.Length);
            WaveStarted?.Invoke(wave + 1, Waves.Length);
            var spawned = SpawnWave?.Invoke(Waves[wave], wave);
            if (spawned == null)
                return;
            foreach (var enemy in spawned)
                Track(enemy);
        }

        /// <summary>Dalganın düşmanı; bölünürse ya da çağırırsa çıkanlar da dalgaya sayılır (dalga onlar ölmeden bitmez).</summary>
        public void Track(GameObject enemy)
        {
            if (enemy == null)
                return;
            if (enemy.TryGetComponent(out Health health))
                alive.Add(health);
            if (enemy.TryGetComponent(out EnemySlime slime))
                slime.Spawned += Track;
            if (enemy.TryGetComponent(out EnemyNecromancer necromancer))
                necromancer.Spawned += Track;
        }

        /// <summary>Arenanın çevresine kızıl halka: içinden geçilmez (kenar çarpıştırıcısı), dalgalar bitince kalkar.</summary>
        private void SealArena()
        {
            ArenaWall = new GameObject("ArenaWall");
            ArenaWall.transform.SetParent(transform, false);
            const int segments = 40;
            var points = new Vector2[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var angle = i / (float)segments * Mathf.PI * 2f;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ArenaRadius;
            }
            ArenaWall.AddComponent<EdgeCollider2D>().points = points;
            var ring = ArenaWall.AddComponent<SpriteRenderer>();
            ring.sprite = RingSprite();
            ring.color = new Color(CursedColor.r, CursedColor.g, CursedColor.b, 0.8f);
            ring.sortingOrder = 1;
            var light = ArenaWall.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = CursedColor;
            light.intensity = 0.6f;
            light.pointLightInnerRadius = ArenaRadius - 0.6f;
            light.pointLightOuterRadius = ArenaRadius + 0.6f;
        }

        private static Sprite ringSprite;

        /// <summary>İnce kızıl halka dokusu (çapı 2 × ArenaRadius birim).</summary>
        private static Sprite RingSprite()
        {
            if (ringSprite != null)
                return ringSprite;
            const int size = 136;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave,
            };
            var center = (size - 1) / 2f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                var on = d <= size / 2f - 0.5f && d >= size / 2f - 3f;
                texture.SetPixel(x, y, on ? Color.white : Color.clear);
            }
            texture.Apply();
            ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / (2f * ArenaRadius));
            ringSprite.hideFlags = HideFlags.DontSave;
            return ringSprite;
        }

        private void Complete()
        {
            Current = Phase.Done;
            if (ArenaWall != null)
            {
                if (Application.isPlaying)
                    Destroy(ArenaWall);
                else
                    DestroyImmediate(ArenaWall);
                ArenaWall = null;
            }
            if (prompt != null)
            {
                prompt.text = Core.Localization.Loc.Get("runend.victory");
                prompt.gameObject.SetActive(true);
            }
            if (glow != null)
                glow.enabled = false;
            SfxPlayer.Play(SfxId.Victory, transform.position);
            Completed?.Invoke(this);
        }
    }
}
