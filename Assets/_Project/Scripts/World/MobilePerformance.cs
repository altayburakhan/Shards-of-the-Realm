using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Telefonda görüntü ayarları hafifler (PC'ye ve editöre dokunmaz; editörde asset'leri değiştirmesin diye yalnızca
    /// gerçek cihazda çalışır):
    /// - Çizim çözünürlüğü en fazla 720 satır (piksel sanatı 180 satır; fark görünmez, ekran kartı ~4 kat az boyar).
    /// - HDR kapalı, Bloom (parlama taşması) kapalı; kararma ve renk ayarı kalır.
    /// - Duvar meşaleleri gölge düşürmez (her biri bütün duvarın gölgesini her kare yeniden çiziyordu); oyuncunun
    ///   meşalesi gölgeli kalır.
    /// </summary>
    public static class MobilePerformance
    {
        public const int MaxRenderHeight = 720;

        public static bool Enabled => Application.isMobilePlatform;

        /// <summary>
        /// Yüksekliği en fazla maxHeight olan, en-boy oranı korunmuş çözünürlük; genişlik ve yükseklik çift sayı
        /// (Pixel Perfect Camera tek sayıda kayıyor).
        /// </summary>
        public static Vector2Int CappedResolution(int width, int height, int maxHeight = MaxRenderHeight)
        {
            if (height <= maxHeight)
                return new Vector2Int(Even(width), Even(height));
            var scaled = Mathf.RoundToInt(width * (maxHeight / (float)height));
            return new Vector2Int(Even(scaled), Even(maxHeight));
        }

        private static int Even(int value) => value - (value & 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            if (!Enabled)
                return;
            var size = CappedResolution(Screen.width, Screen.height);
            if (size.x != Screen.width || size.y != Screen.height)
                Screen.SetResolution(size.x, size.y, FullScreenMode.FullScreenWindow);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                pipeline.supportsHDR = false;
            SceneManager.sceneLoaded += (_, _) => DisableBloom();
        }

        /// <summary>Sahnedeki son işlem ayarlarında Bloom'u kapatır (profilin kopyasında; asset değişmez).</summary>
        private static void DisableBloom()
        {
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            {
                if (volume.profile != null && volume.profile.TryGet<Bloom>(out var bloom))
                    bloom.active = false;
            }
        }

        /// <summary>Duvar meşalesinin ışığı telefonda gölge düşürmez.</summary>
        public static void TrimTorch(GameObject torch)
        {
            if (!Enabled || torch == null)
                return;
            foreach (var light in torch.GetComponentsInChildren<Light2D>(true))
                light.shadowsEnabled = false;
        }
    }
}
