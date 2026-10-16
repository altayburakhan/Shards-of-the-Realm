using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Assets/_Project/Art altına ilk kez eklenen her texture'a pixel-art
    /// ayarlarını uygular (PPU 16, Point filtre, sıkıştırma yok).
    /// Sonradan Inspector'da elle yapılan değişikliklere dokunmaz.
    /// </summary>
    public class PixelArtTextureImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Project/Art/";
        public const float PixelsPerUnit = 16f;
        /// <summary>Tiny Swords çizimleri 64 piksellik karoya göre çizilmiş: 64 piksel = 1 birim (karo).</summary>
        public const string TinySwordsRoot = ArtRoot + "ThirdParty/TinySwords/";
        public const float TinySwordsPixelsPerUnit = 64f;

        public static float PixelsPerUnitFor(string assetPath) =>
            assetPath.Replace('\\', '/').StartsWith(TinySwordsRoot, System.StringComparison.OrdinalIgnoreCase)
                ? TinySwordsPixelsPerUnit
                : PixelsPerUnit;

        public static bool AppliesTo(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.Replace('\\', '/').StartsWith(ArtRoot, System.StringComparison.OrdinalIgnoreCase);
        }

        public static void Apply(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            // Her dosya tek bir kare: Unity'nin otomatik bölmesi (Multiple) karakteri parçalara ayırıyordu.
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnitFor(importer.assetPath);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
        }

        private void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing || !AppliesTo(assetPath))
                return;

            Apply((TextureImporter)assetImporter);
        }
    }
}
