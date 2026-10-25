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
        /// <summary>Karakterler (PixelLab, 64x64) daha ayrıntılı çizildi: 52 piksel = 1 birim (karo); karakter ve eşyaları karodan biraz büyük görünür.</summary>
        public const string CharactersRoot = ArtRoot + "Characters/";
        public const float CharacterPixelsPerUnit = 52f;

        /// <summary>Biyom karoları (PixelLab, 32x32) daha ayrıntılı: 32 piksel = 1 birim (karo).</summary>
        public const string BiomesRoot = ArtRoot + "Biomes/";
        public const float BiomePixelsPerUnit = 32f;

        public static float PixelsPerUnitFor(string assetPath)
        {
            var path = assetPath.Replace('\\', '/');
            if (path.StartsWith(CharactersRoot, System.StringComparison.OrdinalIgnoreCase))
                return CharacterPixelsPerUnit;
            if (path.StartsWith(BiomesRoot, System.StringComparison.OrdinalIgnoreCase))
                return BiomePixelsPerUnit;
            return PixelsPerUnit;
        }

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
