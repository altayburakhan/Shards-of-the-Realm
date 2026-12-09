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
    /// - 2D ışık dokuları oyunun piksel çözünürlüğünde (ScaleLightTextures); yavaş kareden sonra fizik en çok 0,1 sn yetişir.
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
        /// Telefonda ekranın kısa kenarında görünen piksel (PC'de yükseklik 180). SHA-165: dik ekranın genişliği PC'nin
        /// yüksekliği kadar dünya gösterir (11,25 birim); önceki ~5,2 birimin 2,2 katı. 720 piksellik çizimde tam 4 kat
        /// büyür, pikseller net. SHA-197: kamera çok uzaktı; 144 piksel (9 birim), 720 piksellik çizimde tam 5 kat:
        /// pikseller yine net.
        /// </summary>
        public const int MobileShortSide = 144;

        /// <summary>
        /// Telefonda kameranın gösterdiği alan (yalnızca Dungeon ve Sandbox'ta piksel kamera var). Görünen alanı
        /// Cinemachine kamerasının boyu belirler (CinemachinePixelPerfect ona en yakın tam katı seçer); SHA-163'teki yalnızca
        /// piksel kamera referansını değiştiren ayar bu yüzden etki etmiyordu. Kısa kenar MobileShortSide piksel; uzun
        /// kenar ekranın oranından. Editörde mobil önizlemeyle de.
        /// </summary>
        public static void FitCameraToOrientation()
        {
            var aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 9f / 16f;
            var longSide = Mathf.RoundToInt(MobileShortSide / Mathf.Min(aspect, 1f / aspect));
            var portrait = aspect < 1f;
            var size = portrait ? new Vector2Int(MobileShortSide, longSide) : new Vector2Int(longSide, MobileShortSide);
            var pixelCameras = Object.FindObjectsByType<PixelPerfectCamera>(FindObjectsInactive.Include);
            if (pixelCameras.Length == 0)
                return;
            var pixelsPerUnit = 16f;
            foreach (var camera in pixelCameras)
            {
                camera.refResolutionX = size.x;
                camera.refResolutionY = size.y;
                pixelsPerUnit = camera.assetsPPU;
            }
            var orthographicSize = size.y / 2f / pixelsPerUnit;
            foreach (var follow in Object.FindObjectsByType<Unity.Cinemachine.CinemachineCamera>(FindObjectsInactive.Include))
            {
                var lens = follow.Lens;
                lens.OrthographicSize = orthographicSize;
                follow.Lens = lens;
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
            {
                pipeline.supportsHDR = false;
                ScaleLightTextures(pipeline);
            }
            // Yavaş bir kareden sonra fizik en çok 0,1 sn yetişir (0,33 sn'de takılmanın ardından üst üste 20 adım atıp
            // takılmayı uzatıyordu).
            Time.maximumDeltaTime = MaxCatchUpSeconds;
            SceneManager.sceneLoaded += (_, _) => DisableBloom();
        }

        public const float MaxCatchUpSeconds = 0.1f;

        /// <summary>
        /// Telefonda 2D ışık dokuları çizimin çeyreği: 720 piksellik çizimde 180, yani oyunun piksel çözünürlüğü (bir ışık
        /// pikseli bir oyun pikseli; ışık zaten yumuşak, fark görünmez). Işık ve gölge boyaması ~4 kat az. Asset'in
        /// kendisi değil, yalnız cihazdaki kopyası değişir.
        /// </summary>
        public const float MobileLightTextureScale = 0.25f;

        private static void ScaleLightTextures(UniversalRenderPipelineAsset pipeline)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            if (!(typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", flags)?.GetValue(pipeline) is ScriptableRendererData[] list))
                return;
            var scale = typeof(Renderer2DData).GetField("m_LightRenderTextureScale", flags);
            if (scale == null)
                return;
            foreach (var data in list)
            {
                if (data is Renderer2DData renderer2D)
                    scale.SetValue(renderer2D, MobileLightTextureScale);
            }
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
