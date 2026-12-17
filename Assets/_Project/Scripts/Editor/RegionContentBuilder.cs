using System.Collections.Generic;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Bölge içerikleri (SHA-272): Data/Regions altındaki RegionContent asset'leri. Sessiz Zindan sahnenin varsayılanı
    /// olduğu için asset'i yoktur; sonraki bölgelerin asset'i yoksa kurulur, kurulu olanın elle verilen değerlerine
    /// dokunulmaz (yalnızca boş alanlar doldurulur).
    /// </summary>
    public static class RegionContentBuilder
    {
        public const string Folder = "Assets/_Project/Data/Regions";

        public static string ContentPath(string regionId) => $"{Folder}/{regionId}.asset";

        /// <summary>Bölgenin içerik asset'i; yoksa kurulur.</summary>
        public static RegionContent GetOrCreate(string regionId)
        {
            SandboxSceneBuilder.EnsureFolder(Folder);
            var path = ContentPath(regionId);
            var content = AssetDatabase.LoadAssetAtPath<RegionContent>(path);
            if (content != null)
                return content;
            content = ScriptableObject.CreateInstance<RegionContent>();
            content.regionId = regionId;
            AssetDatabase.CreateAsset(content, path);
            AssetDatabase.SaveAssetIfDirty(content);
            return content;
        }

        /// <summary>Sahneye bağlanacak bütün bölge içerikleri (Sessiz Zindan dışındakiler).</summary>
        public static List<RegionContent> BuildAll()
        {
            var result = new List<RegionContent>();
            foreach (var region in Regions.All)
            {
                if (region.Id == Regions.SilentDungeon)
                    continue;
                var content = GetOrCreate(region.Id);
                if (region.Id == Regions.MossTemple)
                {
                    BuildTempleLook(content, SandboxSceneBuilder.DefaultRoot);
                    // Düşman listesi koddan (TempleEnemiesBuilder); tanımların sayısal ayarları Inspector'da kalır.
                    content.enemies = TempleEnemiesBuilder.Build(SandboxSceneBuilder.DefaultRoot);
                    // Bosslar koddan (TempleBossesBuilder): 4. bölümden sonra Taş Bekçi, 8. bölümden sonra Yılan Ana.
                    content.midBosses = new[]
                    {
                        TempleBossesBuilder.CreateStoneWarden(SandboxSceneBuilder.DefaultRoot),
                        TempleBossesBuilder.CreateSerpentMother(SandboxSceneBuilder.DefaultRoot),
                    };
                    content.finalBoss = TempleBossesBuilder.CreateRootKing(SandboxSceneBuilder.DefaultRoot);
                }
                EditorUtility.SetDirty(content);
                AssetDatabase.SaveAssetIfDirty(content);
                result.Add(content);
            }
            return result;
        }

        public const string TempleTileSetPath = "Assets/_Project/Data/Tiles/TempleTileSet.asset";
        public static string TempleTorchPrefabPath(string root) => root + "/Prefabs/WallTorch_Temple.prefab";
        public const string TempleBreakablesFolder = "Assets/_Project/Art/Biomes/Temple/Props/";

        /// <summary>Tapınağın ruh ateşi: soluk yeşil ışık.</summary>
        public static readonly Color TempleTorchColor = new Color(0.55f, 1f, 0.6f);

        /// <summary>Tapınağın kırılabilir eşyaları: yılan desenli testi, sepet, taş çömlek, küçük kavanoz.</summary>
        private static readonly (string name, Color debris, Core.Audio.SfxId sound)[] TempleBreakables =
        {
            ("temple_urn", new Color(0.62f, 0.42f, 0.28f), Core.Audio.SfxId.PotBreak),
            ("temple_basket", new Color(0.55f, 0.48f, 0.3f), Core.Audio.SfxId.Breakable),
            ("temple_stone_pot", new Color(0.42f, 0.48f, 0.4f), Core.Audio.SfxId.PotBreak),
            ("temple_jar", new Color(0.4f, 0.55f, 0.38f), Core.Audio.SfxId.PotBreak),
        };

        /// <summary>
        /// Yosunlu Tapınak görünüşü (SHA-273): harita seti (DungeonTilesBuilder.Temple), kaya malzemesi, ruh ateşi meşalesi,
        /// kırılabilir eşyalar. Görünüş her kurulumda karelerden yeniden yazılır; düşman ve bosslara dokunulmaz.
        /// </summary>
        public static void BuildTempleLook(RegionContent content, string root)
        {
            var biome = DungeonTilesBuilder.Temple;
            var set = AssetDatabase.LoadAssetAtPath<MapTileSet>(TempleTileSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<MapTileSet>();
                AssetDatabase.CreateAsset(set, TempleTileSetPath);
            }
            DungeonTilesBuilder.Apply(set, biome);
            // Yedek duvar karosu (ayrıntılı parçası olmayan kenar duvar) zindanınki gibi.
            var dungeonSet = AssetDatabase.LoadAssetAtPath<MapTileSet>(DungeonSceneBuilder.TileSetPath);
            if (dungeonSet != null)
                set.wall = dungeonSet.wall;
            set.pit = SandboxSceneBuilder.GetOrCreateTile(
                SandboxSceneBuilder.TilesFolder(SandboxSceneBuilder.DefaultRoot) + "/" + biome.TilesSubfolder + "/Pit.asset",
                SandboxSceneBuilder.LoadSprite(biome.PitPath), UnityEngine.Tilemaps.Tile.ColliderType.Grid);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);

            content.tileSet = set;
            content.rockMaterial = DungeonTilesBuilder.RockMaterial(biome);
            content.wallTorch = LightingBuilder.CreateWallTorchPrefab(TempleTorchPrefabPath(root), biome.TorchFramePath,
                TempleTorchColor);
            content.breakables = DungeonSceneBuilder.CreateBreakablePrefabs(root, TempleBreakables,
                name => TempleBreakablesFolder + name + ".png");
        }
    }
}
