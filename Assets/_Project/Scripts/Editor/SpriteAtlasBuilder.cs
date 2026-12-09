using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Sprite atlasları (SHA-193): aynı atlastaki sprite'lar tek çizim çağrısında birleşir (telefonda en büyük çizim
    /// kazancı). Zindan karoları ve eşyaları tek atlas, her düşman türü kendi atlası (aynı türden düşmanlar birlikte
    /// çizilir), efektler, silah / kalkan / odak, HUD ve ana menü ayrı. Karakter gövdesi, saç, zırh ve cüppe atlasa girmez:
    /// görünüme göre çalışırken boyanır (SpriteRecolor tüm dokuyu okur). Kamp kartları girmez (kodda dokudan döşenir).
    /// Ayarlar piksel sanatı için: sıkıştırma yok, point filtre, mipmap yok, döndürme ve sıkı paketleme yok (düşman
    /// resimleri arayüz kartlarında da gösterilir; sıkı paketlemede komşu kareler taşardı). Var olan atlasın içeriği
    /// ve ayarları her kurulumda eşitlenir.
    /// </summary>
    public static class SpriteAtlasBuilder
    {
        public const string Folder = "Assets/_Project/Art/Atlases";
        private const string Art = "Assets/_Project/Art/";
        private const int MaxSize = 2048;
        private const int Padding = 2;

        private static readonly string[] BuildTargets = { "DefaultTexturePlatform", "Standalone", "Android", "iPhone" };

        [MenuItem("Shards/Optimizasyon/Sprite Atlaslarini Kur")]
        public static void BuildMenu() => Build();

        public static List<string> Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Atlases");
            var built = new List<string>();
            Make("Dungeon", built, Art + "Biomes/Dungeon", Art + "ThirdParty", Art + "Generated");
            Make("Effects", built, Art + "Characters/Effects", "Assets/_Project/Resources/Effects");
            Make("Items", built, Art + "Characters/Weapons", Art + "Characters/Shields", Art + "Characters/Foci",
                Art + "Characters/Pickups");
            Make("Hud", built, Art + "UI/Hud", "Assets/_Project/Resources/Hud");
            // Ana menü (ana ekran sahnesi, kaideler, sınıf armaları; Kamp ve karakter yaratma da ana ekran resimlerini kullanır).
            Make("Menu", built, "Assets/_Project/Resources/MainMenu", Art + "UI/MainMenu", Art + "UI/Menu");
            foreach (var enemy in AssetDatabase.GetSubFolders(Art + "Characters/Enemies"))
                Make("Enemy_" + Path.GetFileName(enemy), built, enemy);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return built;
        }

        private static void Make(string name, List<string> built, params string[] folders)
        {
            var existing = new List<string>();
            foreach (var folder in folders)
            {
                if (AssetDatabase.IsValidFolder(folder))
                    existing.Add(folder);
            }
            if (existing.Count == 0)
                return;
            var path = $"{Folder}/{name}.spriteatlasv2";
            var asset = File.Exists(path) ? SpriteAtlasAsset.Load(path) : new SpriteAtlasAsset();
            // İçerik baştan: klasörler (klasör eklenince içindeki her sprite girer, yeni eklenenler de).
            var packables = new List<Object>();
            foreach (var folder in existing)
                packables.Add(AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder));
            asset.Remove(ReadPackables(path).ToArray());
            asset.Add(packables.ToArray());
            SpriteAtlasAsset.Save(asset, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            Configure(path);
            built.Add(path);
        }

        /// <summary>Atlasın şu anki içeriği (yeniden kurulumda eskiler çıkarılır).</summary>
        private static List<Object> ReadPackables(string path)
        {
            var list = new List<Object>();
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas != null)
                list.AddRange(atlas.GetPackables());
            return list;
        }

        private static void Configure(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer))
                return;
            importer.includeInBuild = true;
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                padding = Padding,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = false,
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Point,
                anisoLevel = 0,
            };
            foreach (var target in BuildTargets)
            {
                var platform = importer.GetPlatformSettings(target);
                platform.name = target;
                platform.overridden = target != "DefaultTexturePlatform";
                platform.maxTextureSize = MaxSize;
                platform.format = TextureImporterFormat.RGBA32;
                platform.textureCompression = TextureImporterCompression.Uncompressed;
                platform.crunchedCompression = false;
                importer.SetPlatformSettings(platform);
            }
            importer.SaveAndReimport();
        }
    }
}
