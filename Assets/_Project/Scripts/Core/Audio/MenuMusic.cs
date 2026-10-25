using UnityEngine;

namespace ShardsOfTheRealm.Core.Audio
{
    /// <summary>
    /// Sahnenin arka plan müziği (ana menü): açılınca klibi döngüde çalar, sesi FadeInSeconds içinde sıfırdan yavaşça
    /// açılır. Gerçek zamanla işler (oyun dursa da). Müzik ayarı (AudioPrefs.Music) ve ana ses (AudioListener) kısar.
    /// </summary>
    public class MenuMusic : MonoBehaviour
    {
        public const float FadeInSeconds = 3f;

        [SerializeField] private AudioClip clip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.5f;

        private AudioSource source;
        private float startTime;

        public AudioClip Clip => clip;
        public float Volume => volume;

        public void Configure(AudioClip musicClip, float musicVolume)
        {
            clip = musicClip;
            volume = Mathf.Clamp01(musicVolume);
        }

        /// <summary>Başlangıçtan bu yana geçen süreye göre ses: sıfırdan hedefe düzgün artar, sonra hedefte kalır.</summary>
        public static float FadeVolume(float elapsed, float target) =>
            target * Mathf.Clamp01(elapsed / FadeInSeconds);

        private void Start()
        {
            if (clip == null)
                return;
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.Play();
            startTime = Time.unscaledTime;
        }

        private void Update()
        {
            if (source != null)
                source.volume = FadeVolume(Time.unscaledTime - startTime, volume * AudioPrefs.Music);
        }
    }
}
