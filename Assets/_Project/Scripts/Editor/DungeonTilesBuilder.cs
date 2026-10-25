using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Klasik zindan setini (bölüm 1-24; Art/Biomes/Dungeon, Tools/world_art/dungeon_tiles.py ile PixelLab çıktısından,
    /// 32 piksel = 1 karo) tile setine bağlar: çoğunlukla düz taş döşeme, arada çatlaklı/yosunlu/ızgaralı/lekeli döşeme;
    /// 2 sıralık tuğla duvar yüzü (bazıları zincirli, pencereli, sancaklı, çatlak); kenarı otomatik çizgili koyu duvar üstü;
    /// oda ortasına iskelet ve kan lekesi, üst duvarın dibine kafes ve zincirli iskelet.
    /// </summary>
    public static class DungeonTilesBuilder
    {
        public const string ArtFolder = "Assets/_Project/Art/Biomes/Dungeon/";

        public const int PlainFloor = 0;
        /// <summary>
        /// Düz döşemenin çeşitleri (tek büyük taş, başka derz) sık; süslüler (çatlak, yosun, moloz, leke) bir kez, ızgara
        /// (8, 9) yalnızca biri ve o da seyrek.
        /// </summary>
        public static readonly int[] FloorDetails = { 1, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13, 14, 15 };
        public const float FloorDetailChance = 0.4f;
        public const int PlainFace = 0;
        /// <summary>Süslü 2 sıralık yüzler: düz çeşit, çatlak, yosun, zincir, pencere, sancak, oyuk, su lekesi.</summary>
        public static readonly int[] FaceDecor = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
        public static readonly string[] OpenProps = { "skeleton", "blood" };
        public static readonly string[] WallDecor = { "cage", "cage_skeleton", "chained_skeleton" };

        public static string FloorPath(int i) => $"{ArtFolder}floor_{i:00}.png";
        public static string FacePath(int i, bool upper) => $"{ArtFolder}face_{i:00}_{(upper ? "upper" : "lower")}.png";
        public static string WallTopPath(int mask) => $"{ArtFolder}wall_top_{mask:00}.png";
        public static string PropPath(string name) => $"{ArtFolder}prop_{name}.png";

        /// <summary>Kırılabilir fıçı/küp/testi ve molozu eski setten (16 piksel = 1 karo).</summary>
        public const string BreakablePropsFolder = "Assets/_Project/Art/ThirdParty/DungeonTileset/Props/";
        public static string BreakablePropPath(string name) => $"{BreakablePropsFolder}{name}.png";

        /// <summary>
        /// Tile asset'lerini (Assets/_Project/Art/Tiles/Dungeon) oluşturur ve sete yazar.
        /// Tile seti tek ve ortak olduğu için her zaman ana klasör kullanılır: testlerin geçici klasörüne bağlanırsa
        /// test bitip klasör silinince setteki bağlantılar kopar.
        /// </summary>
        public static void Apply(MapTileSet set)
        {
            var folder = SandboxSceneBuilder.TilesFolder(SandboxSceneBuilder.DefaultRoot) + "/Dungeon";
            SandboxSceneBuilder.EnsureFolder(folder);

            set.floor = MakeTile(folder, "Floor_00", FloorPath(PlainFloor), Tile.ColliderType.None);
            set.corridor = null;
            set.door = null;
            set.floorDetails = new TileBase[FloorDetails.Length];
            for (var i = 0; i < FloorDetails.Length; i++)
                set.floorDetails[i] = MakeTile(folder, $"Floor_{FloorDetails[i]:00}", FloorPath(FloorDetails[i]), Tile.ColliderType.None);
            set.floorDetailChance = FloorDetailChance;

            set.wallFaceLower = new TileBase[] { FaceTile(folder, PlainFace, false) };
            set.wallFaceUpper = new TileBase[] { FaceTile(folder, PlainFace, true) };
            set.wallFaceSingle = MakeTile(folder, "Face_Single", $"{ArtFolder}face_single.png", Tile.ColliderType.Grid);

            set.faceDecorUpper = new TileBase[FaceDecor.Length];
            set.faceDecorLower = new TileBase[FaceDecor.Length];
            for (var i = 0; i < FaceDecor.Length; i++)
            {
                set.faceDecorUpper[i] = FaceTile(folder, FaceDecor[i], true);
                set.faceDecorLower[i] = FaceTile(folder, FaceDecor[i], false);
            }
            // Duvar dibi eşyaları karo değil, kırılabilir nesne (BreakableProp; SpawnDirector koyar).
            set.wallProps = new TileBase[0];
            set.openProps = PropTiles(folder, OpenProps);
            set.wallDecor = PropTiles(folder, WallDecor);

            set.wallTops = new TileBase[MapTileSet.WallTopCount];
            for (var mask = 0; mask < MapTileSet.WallTopCount; mask++)
                set.wallTops[mask] = MakeTile(folder, $"WallTop_{mask:00}", WallTopPath(mask), Tile.ColliderType.Grid);

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
        }

        private static Tile MakeTile(string folder, string name, string spritePath, Tile.ColliderType collider) =>
            SandboxSceneBuilder.GetOrCreateTile($"{folder}/{name}.asset", SandboxSceneBuilder.LoadSprite(spritePath), collider);

        private static Tile FaceTile(string folder, int index, bool upper) =>
            MakeTile(folder, $"Face_{index:00}_{(upper ? "Upper" : "Lower")}", FacePath(index, upper), Tile.ColliderType.Grid);

        /// <summary>
        /// Süsler karodan büyük olabilir (kafes 40x56): resmin alt kenarı hücrenin alt kenarına oturur, yukarı taşar.
        /// </summary>
        private static TileBase[] PropTiles(string folder, string[] names)
        {
            var result = new TileBase[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                var path = PropPath(names[i]);
                StandOnCellBottom(path);
                result[i] = MakeTile(folder, $"Prop_{names[i]}", path, Tile.ColliderType.None);
            }
            return result;
        }

        private static void StandOnCellBottom(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (importer == null || texture == null)
                return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var halfCell = PixelArtTextureImporter.BiomePixelsPerUnit / 2f;
            var pivot = new Vector2(0.5f, Mathf.Min(0.5f, halfCell / texture.height));
            if (settings.spriteAlignment == (int)SpriteAlignment.Custom && settings.spritePivot == pivot)
                return;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
