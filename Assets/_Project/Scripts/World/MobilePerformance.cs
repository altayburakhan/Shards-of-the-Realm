using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Telefonda görüntü ayarları hafifler (PC'ye ve editöre dokunmaz; editörde asset'leri değiştirmesin diye yalnızca
    /// gerçek cihazda çalışır):
    /// - Çizim çözünürlüğü kısa kenarda en fazla 720 piksel (piksel sanatı 180 satır; fark görünmez, ekran kartı ~4 kat az boyar).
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
            // Kısa kenar sınırlanır: yatayda yükseklik, dikte (SHA-140) genişlik.
            var shortSide = Mathf.Min(width, height);
            if (shortSide <= maxHeight)
                return new Vector2Int(Even(width), Even(height));
            var factor = maxHeight / (float)shortSide;
            return width <= height
                ? new Vector2Int(Even(maxHeight), Even(Mathf.RoundToInt(height * factor)))
                : new Vector2Int(Even(Mathf.RoundToInt(width * factor)), Even(maxHeight));
        }

        /// <summary>
        /// Dik ekranda (SHA-140) piksel kameranın referansı çevrilir (320x180 → 180x320): kısa kenarda yatayla aynı sayıda
        /// piksel görünür, karakterler küçülmez; dik alan daha uzun görünür. Editörde mobil önizleme + dik Game penceresinde de.
        /// </summary>
        public static void FitCameraToOrientation()
        {
            var portrait = Core.PlatformInfo.IsPortrait;
            foreach (var camera in Object.FindObjectsByType<PixelPerfectCamera>(FindObjectsInactive.Include))
            {
                var wide = camera.refResolutionX > camera.refResolutionY;
                if (portrait == wide)
                    (camera.refResolutionX, camera.refResolutionY) = (camera.refResolutionY, camera.refResolutionX);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookOrientation()
        {
            if (!Core.PlatformInfo.IsMobile)
                return;
            SceneManager.sceneLoaded += (_, _) => FitCameraToOrientation();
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
