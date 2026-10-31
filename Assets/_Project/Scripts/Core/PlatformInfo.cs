using UnityEngine;

namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Oyun telefonda mı: dokunmatik kontroller ve mobil arayüz buna bakar. Editörde "Tools/Shards/Mobil Önizleme"
    /// açıkken de telefon gibi davranır (PC'de dokunmatik kontrolleri fareyle denemek için).
    /// </summary>
    public static class PlatformInfo
    {
        public const string PreviewPrefKey = "Shards.MobilePreview";

        /// <summary>Testler için: null değilse gerçek platformun yerine geçer.</summary>
        public static bool? Override { get; set; }

        public static bool IsMobile
        {
            get
            {
                if (Override.HasValue)
                    return Override.Value;
#if UNITY_EDITOR
                if (UnityEditor.EditorPrefs.GetBool(PreviewPrefKey, false))
                    return true;
#endif
                return Application.isMobilePlatform;
            }
        }

        /// <summary>Telefonda kare hızı (Android varsayılanı 30; dövüş 60'ta akıcı).</summary>
        public const int MobileFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyMobileFrameRate()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = MobileFrameRate;
        }
    }
}
