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

        /// <summary>
        /// Telefonda ve ekran dik mi (SHA-140): dik düzen (kamera, tuvaller, kontroller) buna bakar. Editörde mobil önizleme
        /// açıkken Game penceresi dik oranda ise de true.
        /// </summary>
        public static bool IsPortrait => IsMobile && Screen.height > Screen.width;

        /// <summary>Telefonda kare hızı (Android varsayılanı 30; dövüş 60'ta akıcı).</summary>
        public const int MobileFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyMobileFrameRate()
        {
            if (!Application.isMobilePlatform)
                return;
            Application.targetFrameRate = MobileFrameRate;
            // Fizik adımı kare hızıyla aynı (PC'de 50 Hz): 60 fps'te 50 Hz adım bazı karelerde atlanır, hareket bir sonraki
            // adımı (20 ms'ye dek) bekler ve aradeğerleme bir adım geriden gösterir; telefonda girdi gecikmesi ve takılma
            // olarak hissediliyordu. Hızlar birim/sn olduğundan oynanış değişmez.
            Time.fixedDeltaTime = 1f / MobileFrameRate;
        }
    }
}
