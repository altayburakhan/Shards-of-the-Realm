using System.IO;
using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class PixelArtTextureImporterTests
    {
        private const string TestFolder = PixelArtTextureImporter.ArtRoot + "__ImporterTest";
        private const string TestTexturePath = TestFolder + "/test_sprite.png";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TestFolder);
        }

        [TestCase("Assets/_Project/Art/Tiles/floor.png", true)]
        [TestCase("Assets\\_Project\\Art\\hero.png", true)]
        [TestCase("Assets/_Project/Scripts/icon.png", false)]
        [TestCase("Assets/Settings/foo.png", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void AppliesTo_OnlyMatchesArtFolder(string path, bool expected)
        {
            Assert.AreEqual(expected, PixelArtTextureImporter.AppliesTo(path));
        }

        [Test]
        public void NewTextureInArtFolder_GetsPixelArtSettings()
        {
            Directory.CreateDirectory(TestFolder);
            var texture = new Texture2D(16, 16);
            File.WriteAllBytes(TestTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TestTexturePath);

            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(PixelArtTextureImporter.PixelsPerUnit, importer.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsFalse(importer.mipmapEnabled);
        }

        [Test]
        public void PixelsPerUnit_ByFolder_CharactersAndBiomesAreFiner()
        {
            Assert.AreEqual(PixelArtTextureImporter.PixelsPerUnit, PixelArtTextureImporter.PixelsPerUnitFor("Assets/_Project/Art/UI/x.png"));
            Assert.AreEqual(PixelArtTextureImporter.CharacterPixelsPerUnit,
                PixelArtTextureImporter.PixelsPerUnitFor("Assets/_Project/Art/Characters/Body/x.png"));
            Assert.AreEqual(PixelArtTextureImporter.BiomePixelsPerUnit,
                PixelArtTextureImporter.PixelsPerUnitFor("Assets/_Project/Art/Biomes/Dungeon/floor_00.png"));
        }
    }
}
