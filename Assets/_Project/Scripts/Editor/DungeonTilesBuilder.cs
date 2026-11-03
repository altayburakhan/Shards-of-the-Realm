using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Klasik zindan setini (bölüm 1-24; Art/Biomes/Dungeon, Tools/world_art/dungeon_tiles.py ile PixelLab çıktısından,
    /// 32 piksel = 1 karo) tile setine bağlar: kesintisiz taş döşeme (12x12 parçalık doku, karo sınırı görünmez);
    /// 2 sıralık tuğla duvar yüzü (bazıları zincirli, pencereli, sancaklı, çatlak; alt kenarı kırık); kenarı kırık taş gibi
    /// girintili çıkıntılı (yalnızca zemine bakan kenarlar), çizgili koyu duvar üstü (3 çeşit, girintide alttaki zemin görünür);
    /// derindeki kaya ve harita dışı da kaya, zeminin iç köşelerinde yuvarlak kaya dolgusu;
    /// oda ortasına iskelet ve kan lekesi, üst duvarın dibine kafes ve zincirli iskelet.
    /// </summary>
    public static class DungeonTilesBuilder
    {
        public const string ArtFolder = "Assets/_Project/Art/Biomes/Dungeon/";

        /// <summary>Zemin dokusu kaç parça (kenar); Tools/world_art/dungeon_floor.py SIZE / 32.</summary>
        public const int FloorAtlasSize = 12;
        public const int PlainFace = 0;
        /// <summary>Süslü 2 sıralık yüzler: düz çeşit, çatlak, yosun, zincir, pencere, sancak, oyuk, su lekesi.</summary>
        public static readonly int[] FaceDecor = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
        public static readonly string[] OpenProps = { "skeleton", "blood" };
        public static readonly string[] WallDecor = { "cage", "cage_skeleton", "chained_skeleton" };

        public static string FloorPath(int col, int row) => $"{ArtFolder}floor_{col:00}_{row:00}.png";
        public static string FacePath(int i, bool upper) => $"{ArtFolder}face_{i:00}_{(upper ? "upper" : "lower")}.png";
        /// <summary>Duvar üstünün her kenar biçimi için kaç çeşit (kırık kenarlar farklı); Tools/world_art/dungeon_tiles.py TOP_VARIANTS.</summary>
        public const int WallTopVariants = 3;

        public static string WallTopPath(int mask, int open, int variant) => $"{ArtFolder}wall_top_{mask:00}_{open}_{variant}.png";

        /// <summary>Açık kenar ancak çizgili (komşusu duvar üstü olmayan) bir kenar olabilir.</summary>
        public static bool IsPossible(int mask, int open) =>
            ((open & DungeonTiling.OpenNorth) == 0 || (mask & DungeonTiling.North) != 0)
            && ((open & DungeonTiling.OpenEast) == 0 || (mask & DungeonTiling.East) != 0)
            && ((open & DungeonTiling.OpenWest) == 0 || (mask & DungeonTiling.West) != 0);
        public static string PropPath(string name) => $"{ArtFolder}prop_{name}.png";

        /// <summary>Kesintisiz kaya dokusu (Tools/world_art/dungeon_rock.py) ve onu duvar karolarına uygulayan malzeme.</summary>
        public const string RockTexturePath = ArtFolder + "rock.png";
        public const string RockMaterialPath = "Assets/_Project/Art/Shaders/RockFill.mat";
        public const string RockShaderName = "Shards/RockFill";
        /// <summary>Kaya dokusu kaç birimde (karoda) bir tekrar eder: 384 piksel / 32.</summary>
        public const float RockSize = 12f;

        /// <summary>Duvar ve köşe dolgusu katmanlarının malzemesi: anahtar renkli pikseller kaya dokusundan boyanır.</summary>
        public static Material RockMaterial()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(RockTexturePath);
            if (importer != null && importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(RockMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find(RockShaderName));
                AssetDatabase.CreateAsset(material, RockMaterialPath);
            }
            material.shader = Shader.Find(RockShaderName);
            material.SetTexture("_RockTex", AssetDatabase.LoadAssetAtPath<Texture2D>(RockTexturePath));
            material.SetFloat("_RockSize", RockSize);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        /// <summary>
        /// Kırılabilir fıçı, kasa, küp ve testi (PixelLab, 32x32, önden; sandıklarla aynı tarz: siyah dış çizgi, orta
        /// gölge). 32 piksel = 1 karo. barrel_b adı eski; çizimi demir köşeli tahta kasa.
        /// </summary>
        public const string BreakablePropsFolder = "Assets/_Project/Art/Biomes/Dungeon/Props/";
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

            set.floorAtlasSize = FloorAtlasSize;
            set.floorAtlas = new TileBase[FloorAtlasSize * FloorAtlasSize];
            for (var row = 0; row < FloorAtlasSize; row++)
            {
                for (var col = 0; col < FloorAtlasSize; col++)
                {
                    set.floorAtlas[row * FloorAtlasSize + col] = MakeTile(folder, $"Floor_{col:00}_{row:00}",
                        FloorPath(col, row), Tile.ColliderType.None);
                }
            }
            set.floor = set.floorAtlas[0];
            set.corridor = null;
            set.door = null;
            // Doku zaten çeşitli; çatlak, yosun ve toprak içinde.
            set.floorDetails = new TileBase[0];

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

            // Kenarlar girintili çizilir; girintide alttaki zemin görünür.
            set.floorUnderWalls = true;
            // Derindeki kaya da kaya (iki duvar arası boşluk kalmaz); çarpışmasız, oraya zaten ulaşılamaz.
            set.rockFill = MakeTile(folder, "RockFill", $"{ArtFolder}rock_fill.png", Tile.ColliderType.None);
            // Zeminin içbükey alt köşelerine yuvarlak kaya; sıra çeşit * 4 + köşeler, 0'lar boş.
            set.cornerTrims = new TileBase[DungeonTiling.CornerCombos * WallTopVariants];
            for (var variant = 0; variant < WallTopVariants; variant++)
            {
                for (var corners = 1; corners < DungeonTiling.CornerCombos; corners++)
                {
                    set.cornerTrims[variant * DungeonTiling.CornerCombos + corners] = MakeTile(folder,
                        $"CornerTrim_{corners}_{variant}", $"{ArtFolder}corner_trim_{corners}_{variant}.png", Tile.ColliderType.None);
                }
            }
            // Sıra: (çeşit * 8 + açık kenarlar) * 16 + maske. Açık kenarı maskede olmayan bileşim boş kalır (oluşmaz).
            set.wallTops = new TileBase[MapTileSet.WallTopCount * DungeonTiling.OpenEdgeCombos * WallTopVariants];
            for (var variant = 0; variant < WallTopVariants; variant++)
            {
                for (var open = 0; open < DungeonTiling.OpenEdgeCombos; open++)
                {
                    for (var mask = 0; mask < MapTileSet.WallTopCount; mask++)
                    {
                        if (!IsPossible(mask, open))
                            continue;
                        set.wallTops[(variant * DungeonTiling.OpenEdgeCombos + open) * MapTileSet.WallTopCount + mask] =
                            MakeTile(folder, $"WallTop_{mask:00}_{open}_{variant}", WallTopPath(mask, open, variant),
                                Tile.ColliderType.Grid);
                    }
                }
            }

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
