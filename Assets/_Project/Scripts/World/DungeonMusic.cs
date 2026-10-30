using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Zindanın müziği: keşif müziği ve altında alçak sesle ortam katmanı (rüzgâr, uzak sesler) döngüde çalar. Boss çıkınca
    /// keşif müziği CrossfadeSeconds içinde boss müziğine geçer, boss yenilince geri döner; run bitince (zafer ya da ölüm)
    /// hepsi FadeOutSeconds içinde söner. Gerçek zamanla işler (oyun dursa da çalar). Ayarlardaki Müzik düzeyi
    /// (AudioPrefs.Music) kısar. Run'ı olmayan sahnede (Sandbox) yalnızca keşif müziği ve ortam.
    /// </summary>
    public class DungeonMusic : MonoBehaviour
    {
        public enum Mode
        {
            Explore,
            Boss,
            Silent,
        }

        public const float CrossfadeSeconds = 2f;
        public const float FadeOutSeconds = 2.5f;

        [SerializeField] private AudioClip exploreClip;
        [SerializeField] private AudioClip ambienceClip;
        [SerializeField] private AudioClip bossClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.45f;
        [Tooltip("Ortam katmanının müziğe göre düzeyi.")]
        [Range(0f, 1f)] [SerializeField] private float ambienceVolume = 0.35f;
        [SerializeField] private DungeonRun run;
        [SerializeField] private Health player;

        private AudioSource explore;
        private AudioSource ambience;
        private AudioSource boss;
        private float exploreWeight;
        private float ambienceWeight;
        private float bossWeight;

        public Mode Current { get; private set; } = Mode.Explore;
        public AudioClip ExploreClip => exploreClip;
        public AudioClip AmbienceClip => ambienceClip;
        public AudioClip BossClip => bossClip;

        public void Configure(AudioClip exploreMusic, AudioClip ambienceLoop, AudioClip bossMusic, float musicVolume,
            DungeonRun dungeonRun, Health playerHealth)
        {
            exploreClip = exploreMusic;
            ambienceClip = ambienceLoop;
            bossClip = bossMusic;
            volume = Mathf.Clamp01(musicVolume);
            run = dungeonRun;
            player = playerHealth;
        }

        public void SetMode(Mode mode) => Current = mode;

        /// <summary>Katmanın ağırlığını hedefe doğru seconds sürede tamamlanacak hızla taşır.</summary>
        public static float Step(float current, float target, float deltaTime, float seconds) =>
            Mathf.MoveTowards(current, target, seconds <= 0f ? 1f : deltaTime / seconds);

        private void OnEnable()
        {
            if (run != null)
            {
                run.BossSpawned += OnBossSpawned;
                run.BossDefeated += OnBossDefeated;
                run.RunCompleted += OnRunEnded;
            }
            if (player != null)
                player.Died += OnRunEnded;
        }

        private void OnDisable()
        {
            if (run != null)
            {
                run.BossSpawned -= OnBossSpawned;
                run.BossDefeated -= OnBossDefeated;
                run.RunCompleted -= OnRunEnded;
            }
            if (player != null)
                player.Died -= OnRunEnded;
        }

        private void OnBossSpawned(BossController controller) => SetMode(Mode.Boss);

        private void OnBossDefeated() => SetMode(Mode.Explore);

        private void OnRunEnded() => SetMode(Mode.Silent);

        private void Start()
        {
            explore = Source(exploreClip, true);
            ambience = Source(ambienceClip, true);
            boss = Source(bossClip, false);
        }

        private AudioSource Source(AudioClip clip, bool play)
        {
            if (clip == null)
                return null;
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            if (play)
                source.Play();
            return source;
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            var seconds = Current == Mode.Silent ? FadeOutSeconds : CrossfadeSeconds;
            exploreWeight = Step(exploreWeight, Current == Mode.Explore ? 1f : 0f, dt, seconds);
            bossWeight = Step(bossWeight, Current == Mode.Boss ? 1f : 0f, dt, seconds);
            ambienceWeight = Step(ambienceWeight, Current == Mode.Silent ? 0f : 1f, dt, seconds);

            // Boss müziği her boss'ta baştan başlar; sönünce durur.
            if (boss != null)
            {
                if (Current == Mode.Boss && !boss.isPlaying)
                    boss.Play();
                else if (bossWeight <= 0f && boss.isPlaying)
                    boss.Stop();
            }

            var level = volume * AudioPrefs.Music;
            if (explore != null)
                explore.volume = exploreWeight * level;
            if (boss != null)
                boss.volume = bossWeight * level;
            if (ambience != null)
                ambience.volume = ambienceWeight * ambienceVolume * level;
        }
    }
}
