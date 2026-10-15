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

        public static bool AppliesTo(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.Replace('\\', '/').StartsWith(ArtRoot, System.StringComparison.OrdinalIgnoreCase);
        }

        public static void Apply(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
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
