using UnityEngine;

namespace ShardsOfTheRealm.Core.Audio
{
    /// <summary>
    /// Sahnenin ses efekti çalıcısı (her sahnede bir tane, sahne kurucuları ekler). Oyunun her yeri SfxPlayer.Play ile
    /// çalar; çalıcı yoksa (testler, eski sahne) sessizce geçer. Kaynaklar havuzda: aynı anda en çok Voices ses.
    /// Konumlu seslerde: kameranın solundaki ses soldan, sağındaki sağdan gelir; ekrandan uzaklaştıkça kısılır.
    /// Oyun durunca da (timeScale 0, run sonu ekranı) çalar. Sahnede kulak (AudioListener) yoksa hiçbir ses duyulmaz:
    /// açılınca yoksa ana kameraya (kamera yoksa kendine) ekler.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        public const int Voices = 16;
        /// <summary>Kameradan bu uzaklığın yarısına kadar (ekranın içi) ses tam; oradan iki katına doğru azalıp susar.</summary>
        public const float HearRange = 9f;
        /// <summary>En yandaki ses bile iki kulaktan duyulsun: en çok bu kadar sola/sağa kayar.</summary>
        public const float MaxPan = 0.6f;

        [SerializeField] private SfxLibrary library;
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;

        private static SfxPlayer instance;
        private AudioSource[] sources;
        private int nextSource;
        private float[] lastPlayed;
        private int[] lastClip;

        public static SfxPlayer Instance => instance;
        public SfxLibrary Library => library;

        public float MasterVolume
        {
            get => masterVolume;
            set => masterVolume = Mathf.Clamp01(value);
        }

        public void Configure(SfxLibrary sfxLibrary) => library = sfxLibrary;

        /// <summary>Konumsuz ses (arayüz, oyuncunun kendi sesleri): ortadan.</summary>
        public static void Play(SfxId id, float volumeScale = 1f)
        {
            if (instance != null)
                instance.PlayAt(id, null, volumeScale);
        }

        /// <summary>Dünyadaki bir yerden gelen ses: kameraya göre sola/sağa kayar, uzaktaysa kısılır.</summary>
        public static void Play(SfxId id, Vector3 position, float volumeScale = 1f)
        {
            if (instance != null)
                instance.PlayAt(id, position, volumeScale);
        }

        /// <summary>Ses x farkına göre ne kadar sola (-) / sağa (+) kayar.</summary>
        public static float Pan(float offsetX, float halfWidth) =>
            halfWidth <= 0f ? 0f : Mathf.Clamp(offsetX / halfWidth, -1f, 1f) * MaxPan;

        /// <summary>Kameradan uzaklığa göre ses çarpanı: HearRange/2'ye kadar tam, oradan 2×HearRange'e kadar düzgün azalır.</summary>
        public static float DistanceVolume(float distance) =>
            Mathf.Clamp01(1f - Mathf.Max(0f, distance - HearRange * 0.5f) / (HearRange * 1.5f));

        /// <summary>Rastgele klip; birden çok varsa bir önceki tekrar seçilmez.</summary>
        public static int PickClip(int count, int last, float random01)
        {
            if (count <= 1)
                return 0;
            if (last < 0 || last >= count)
                return Mathf.Min(count - 1, Mathf.FloorToInt(random01 * count));
            var index = Mathf.Min(count - 2, Mathf.FloorToInt(random01 * (count - 1)));
            return index >= last ? index + 1 : index;
        }

        public static bool CanPlay(float lastTime, float now, float minInterval) => now - lastTime >= minInterval;

        /// <summary>Düşman sesi mi (ayarlardaki "Düşman Sesi" kısar): düşmanların sesleri, savurması, oku, boss.</summary>
        public static bool IsEnemySound(SfxId id) => id switch
        {
            SfxId.EnemySwing or SfxId.ArrowShoot or SfxId.EnemyHurt or SfxId.EnemyDeath or SfxId.GoblinHurt
                or SfxId.GoblinDeath or SfxId.SkeletonHurt or SfxId.SkeletonDeath or SfxId.Regen or SfxId.BossRoar or SfxId.BossTelegraph or SfxId.BossSlam
                or SfxId.BossWallHit or SfxId.MadSoldierGrunt or SfxId.MadSoldierShout or SfxId.MadSoldierBattleCry
                or SfxId.MadSoldierRage or SfxId.MadSoldierHurt or SfxId.MadSoldierStagger or SfxId.MadSoldierDeath => true,
            _ => false,
        };

        /// <summary>Ayarlardaki grup ses düzeyi: düşman sesleri ya da efektler.</summary>
        public static float GroupVolume(SfxId id) => IsEnemySound(id) ? AudioPrefs.Enemies : AudioPrefs.Effects;

        private void OnEnable() => instance = this;

        private void Start()
        {
            EnsureListener();
            AudioPrefs.Apply();
        }

        /// <summary>Sahnede kulak yoksa ana kameraya (yoksa bu nesneye) ekler; eklediğini döner.</summary>
        public AudioListener EnsureListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null)
                return null;
            var host = Camera.main != null ? Camera.main.gameObject : gameObject;
            return host.AddComponent<AudioListener>();
        }

        private void OnDisable()
        {
            if (instance == this)
                instance = null;
        }

        private void EnsureSources()
        {
            if (sources != null)
                return;
            sources = new AudioSource[Voices];
            for (var i = 0; i < Voices; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                sources[i] = source;
            }
            var count = System.Enum.GetValues(typeof(SfxId)).Length;
            lastPlayed = new float[count];
            lastClip = new int[count];
            for (var i = 0; i < count; i++)
            {
                lastPlayed[i] = float.NegativeInfinity;
                lastClip[i] = -1;
            }
        }

        private void PlayAt(SfxId id, Vector3? position, float volumeScale)
        {
            if (!Application.isPlaying || library == null || id == SfxId.None)
                return;
            var entry = library.Find(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0)
                return;

            EnsureSources();
            var slot = (int)id;
            var now = Time.unscaledTime;
            if (!CanPlay(lastPlayed[slot], now, entry.minInterval))
                return;

            var pan = 0f;
            var volume = entry.volume * volumeScale * masterVolume * GroupVolume(id);
            var camera = Camera.main;
            if (position.HasValue && camera != null)
            {
                var offset = position.Value - camera.transform.position;
                var halfWidth = camera.orthographic ? camera.orthographicSize * camera.aspect : HearRange;
                pan = Pan(offset.x, halfWidth);
                volume *= DistanceVolume(((Vector2)offset).magnitude);
            }
            if (volume <= 0.001f)
                return;

            var clipIndex = PickClip(entry.clips.Length, lastClip[slot], Random.value);
            var clip = entry.clips[clipIndex];
            if (clip == null)
                return;
            lastPlayed[slot] = now;
            lastClip[slot] = clipIndex;

            var source = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            source.Stop();
            source.clip = clip;
            source.volume = volume;
            source.panStereo = pan;
            source.pitch = Mathf.Max(0.1f, entry.pitch + Random.Range(-entry.pitchJitter, entry.pitchJitter));
            source.Play();
        }
    }
}
