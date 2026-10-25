using UnityEngine;

namespace ShardsOfTheRealm.Core.Audio
{
    /// <summary>
    /// Oyuncunun ses ayarları (0-1), PlayerPrefs'te kalıcı. Ana ses her şeyi (AudioListener) kısar; efekt ve düşman
    /// sesleri SfxPlayer'ın çaldığı seslerin iki grubu (SfxPlayer.IsEnemySound).
    /// </summary>
    public static class AudioPrefs
    {
        public const string MasterKey = "audio.master";
        public const string EffectsKey = "audio.effects";
        public const string EnemiesKey = "audio.enemies";
        public const string MusicKey = "audio.music";
        public const float Default = 1f;

        public static float Master
        {
            get => Get(MasterKey);
            set
            {
                Set(MasterKey, value);
                AudioListener.volume = Master;
            }
        }

        public static float Effects
        {
            get => Get(EffectsKey);
            set => Set(EffectsKey, value);
        }

        public static float Enemies
        {
            get => Get(EnemiesKey);
            set => Set(EnemiesKey, value);
        }

        /// <summary>Arka plan müziği (MenuMusic).</summary>
        public static float Music
        {
            get => Get(MusicKey);
            set => Set(MusicKey, value);
        }

        /// <summary>Kayıtlı ana sesi dinleyiciye uygular (sahne açılınca).</summary>
        public static void Apply() => AudioListener.volume = Master;

        private static float Get(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, Default));

        private static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
    }
}
