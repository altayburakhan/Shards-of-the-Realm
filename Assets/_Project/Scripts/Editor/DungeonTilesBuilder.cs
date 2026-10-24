using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Mor taş zindan setini (Art/ThirdParty/DungeonTileset, 16x16 karelere bölünmüş) tile setine bağlar:
    /// düz zemin + ara sıra çatlaklı zemin, 2 sıralık tuğla duvar yüzü (bazıları sancaklı/pencereli),
    /// kenarları otomatik seçilen duvar üstü, zemine fıçı/küp/moloz gibi süsler.
    /// Kare adı dt_SS_RR: SS sütun, RR satır (sol üstten).
    /// </summary>
    public static class DungeonTilesBuilder
    {
        public const string TilesFolder = "Assets/_Project/Art/ThirdParty/DungeonTileset/Tiles/";
        public const string WallTopFolder = "Assets/_Project/Art/Generated/WallTop/";

        public static readonly Vector2Int PlainFloor = new Vector2Int(1, 0);
        public static readonly Vector2Int[] FloorDetails =
        {
            new Vector2Int(0, 9), new Vector2Int(2, 9), new Vector2Int(0, 10), new Vector2Int(3, 10),
            new Vector2Int(0, 11), new Vector2Int(2, 11), new Vector2Int(7, 11), new Vector2Int(8, 11),
        };
        public static readonly Vector2Int[] FaceLower = { new Vector2Int(0, 2), new Vector2Int(1, 2) };
        public static readonly Vector2Int[] FaceUpper = { new Vector2Int(0, 1), new Vector2Int(1, 1) };
        public static readonly Vector2Int FaceSingle = new Vector2Int(0, 1);
        /// <summary>Süslü 2 sıralık yüzler: sütun c için üst (c,3), alt (c,4). Kırmızı/mavi sancak, parmaklıklı ve kemerli pencere.</summary>
        public static readonly int[] FaceDecorColumns = { 0, 1, 4, 5, 6 };
        public const int FaceDecorUpperRow = 3, FaceDecorLowerRow = 4;

        /// <summary>Setten tek tek kesilmiş eşyalar (ızgaraya oturmuyorlar).</summary>
        public const string PropsFolder = "Assets/_Project/Art/ThirdParty/DungeonTileset/Props/";
        public static readonly string[] WallProps = { "barrel_a", "barrel_b", "pot", "jug" };
        public static readonly string[] OpenProps = { "rubble", "skull" };

        public static string SpritePath(Vector2Int tile) => $"{TilesFolder}dt_{tile.x:00}_{tile.y:00}.png";
        public static string WallTopPath(int mask) => $"{WallTopFolder}wall_top_{mask:00}.png";
        public static string PropPath(string name) => $"{PropsFolder}{name}.png";

        /// <summary>
        /// Tile asset'lerini (Assets/_Project/Art/Tiles/Dungeon) oluşturur ve sete yazar.
        /// Tile seti tek ve ortak olduğu için her zaman ana klasör kullanılır: testlerin geçici klasörüne bağlanırsa
        /// test bitip klasör silinince setteki bağlantılar kopar.
        /// </summary>
        public static void Apply(MapTileSet set)
        {
            var folder = SandboxSceneBuilder.TilesFolder(SandboxSceneBuilder.DefaultRoot) + "/Dungeon";
            SandboxSceneBuilder.EnsureFolder(folder);

            set.floor = FloorTile(folder, PlainFloor);
            set.corridor = null;
            set.door = null;
            set.floorDetails = new TileBase[FloorDetails.Length];
            for (var i = 0; i < FloorDetails.Length; i++)
                set.floorDetails[i] = FloorTile(folder, FloorDetails[i]);

            set.wallFaceLower = WallTiles(folder, FaceLower);
            set.wallFaceUpper = WallTiles(folder, FaceUpper);
            set.wallFaceSingle = WallTile(folder, FaceSingle);

            set.faceDecorUpper = new TileBase[FaceDecorColumns.Length];
            set.faceDecorLower = new TileBase[FaceDecorColumns.Length];
            for (var i = 0; i < FaceDecorColumns.Length; i++)
            {
                set.faceDecorUpper[i] = WallTile(folder, new Vector2Int(FaceDecorColumns[i], FaceDecorUpperRow));
                set.faceDecorLower[i] = WallTile(folder, new Vector2Int(FaceDecorColumns[i], FaceDecorLowerRow));
            }
            // Duvar dibi eşyaları artık karo değil, kırılabilir nesne (BreakableProp; SpawnDirector koyar).
            set.wallProps = new TileBase[0];
            set.openProps = PropTiles(folder, OpenProps);

            set.wallTops = new TileBase[MapTileSet.WallTopCount];
            for (var mask = 0; mask < MapTileSet.WallTopCount; mask++)
            {
                set.wallTops[mask] = SandboxSceneBuilder.GetOrCreateTile($"{folder}/WallTop_{mask:00}.asset",
                    SandboxSceneBuilder.LoadSprite(WallTopPath(mask)), Tile.ColliderType.Grid);
            }

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
        }

        private static Tile FloorTile(string folder, Vector2Int tile) =>
            SandboxSceneBuilder.GetOrCreateTile($"{folder}/Floor_{tile.x:00}_{tile.y:00}.asset",
                SandboxSceneBuilder.LoadSprite(SpritePath(tile)), Tile.ColliderType.None);

        private static Tile WallTile(string folder, Vector2Int tile) =>
            SandboxSceneBuilder.GetOrCreateTile($"{folder}/Wall_{tile.x:00}_{tile.y:00}.asset",
                SandboxSceneBuilder.LoadSprite(SpritePath(tile)), Tile.ColliderType.Grid);

        private static TileBase[] PropTiles(string folder, string[] names)
        {
            var result = new TileBase[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                result[i] = SandboxSceneBuilder.GetOrCreateTile($"{folder}/Prop_{names[i]}.asset",
                    SandboxSceneBuilder.LoadSprite(PropPath(names[i])), Tile.ColliderType.None);
            }
            return result;
        }

        private static TileBase[] WallTiles(string folder, Vector2Int[] tiles)
        {
            var result = new TileBase[tiles.Length];
            for (var i = 0; i < tiles.Length; i++)
                result[i] = WallTile(folder, tiles[i]);
            return result;
        }
    }
}
