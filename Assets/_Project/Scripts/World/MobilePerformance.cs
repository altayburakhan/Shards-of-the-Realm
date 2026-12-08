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
        /// Telefonda piksel kameranın gösterdiği alan (uzun x kısa kenar; PC'de 320x180). SHA-163: telefonda kamera çok
        /// yakındı; 1,33 kat uzak. Kısa kenar 240: çizim kısa kenarda 720 piksel olduğundan tam 3 kat büyür, pikseller net.
        /// </summary>
        public static readonly Vector2Int MobileView = new Vector2Int(426, 240);

        /// <summary>
        /// Telefonda piksel kameranın referansı (yalnızca Dungeon ve Sandbox'ta piksel kamera var): yatayda 426x240, dikte
        /// (SHA-140) çevrilir, 240x426; dik alan daha uzun görünür. Editörde mobil önizlemeyle de.
        /// </summary>
        public static void FitCameraToOrientation()
        {
            var portrait = Core.PlatformInfo.IsPortrait;
            var size = portrait ? new Vector2Int(MobileView.y, MobileView.x) : MobileView;
            foreach (var camera in Object.FindObjectsByType<PixelPerfectCamera>(FindObjectsInactive.Include))
            {
                camera.refResolutionX = size.x;
                camera.refResolutionY = size.y;
            }
            // Kamera oyuncuya sıkı yetişir (SHA-164): 0,3 sn gecikme telefonda karakteri ekranda kayıyor gösteriyordu.
            foreach (var composer in Object.FindObjectsByType<Unity.Cinemachine.CinemachinePositionComposer>(FindObjectsInactive.Include))
                composer.Damping = new Vector3(Core.MobileTuning.CameraDamping, Core.MobileTuning.CameraDamping, composer.Damping.z);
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
