using ShardsOfTheRealm.Generation;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Hücre türlerinin hangi tile ile çizileceği. Farklı biyomlar için farklı setler oluşturulabilir.
    /// Duvar yüzü / duvar üstü / zemin süsü alanları boşsa düz floor ve wall kullanılır.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Map Tile Set", fileName = "MapTileSet")]
    public class MapTileSet : ScriptableObject
    {
        public const int WallTopCount = 16;
        private const int DetailSalt = 1, DetailPickSalt = 2, FaceSalt = 3, DecorSalt = 4, PropPickSalt = 5, TopVariantSalt = 6, TrimSalt = 7;

        [Tooltip("Oda zemini (zorunlu)")]
        public TileBase floor;

        [Tooltip("Koridor zemini; boşsa oda zemini kullanılır")]
        public TileBase corridor;

        [Tooltip("Kapı; boşsa oda zemini kullanılır")]
        public TileBase door;

        [Tooltip("Duvar (zorunlu); aşağıdaki duvar parçaları boşsa bu kullanılır")]
        public TileBase wall;

        [Tooltip("Çukur (zeminin üstüne ayrı katmana çizilir); boşsa çukur görünmez")]
        public TileBase pit;

        [Tooltip("Kesintisiz zemin dokusunun parçaları (floorAtlasSize x floorAtlasSize, satır satır, üst satır önce). " +
                 "Doluysa oda, koridor ve kapı zemini hücrenin yerine göre buradan seçilir: karo sınırı görünmez.")]
        public TileBase[] floorAtlas;

        [Min(0)] public int floorAtlasSize;

        [Tooltip("Açık alana komşu duvarların altına da zemin döşenir: duvar kenarları girintili çizilebilir, " +
                 "girintide zemin görünür (açılmamış gizli oda hariç).")]
        public bool floorUnderWalls;

        [Header("Ayrıntı (isteğe bağlı)")]
        [Tooltip("Zeminde ara sıra çıkan çatlaklı/taşlı kareler")]
        public TileBase[] floorDetails;

        [Range(0f, 1f)] public float floorDetailChance = 0.12f;

        [Tooltip("Altı açık duvarın tuğla yüzü, alt sıra (çeşitler)")]
        public TileBase[] wallFaceLower;

        [Tooltip("Tuğla yüzün taş kenarlı üst sırası (çeşitler)")]
        public TileBase[] wallFaceUpper;

        [Tooltip("İnce duvar: tek sıralık yüz")]
        public TileBase wallFaceSingle;

        [Tooltip("Duvar üstü, 16 çeşit; maske = çizgili kenarlar (1 Kuzey, 2 Doğu, 4 Güney, 8 Batı). Ya da kenar çeşitli: " +
                 "16 * 8 * çeşit, sıra (çeşit * 8 + açık kenarlar) * 16 + maske (açık kenarlar girintili; olmayan bileşim boş)")]
        public TileBase[] wallTops;

        [Tooltip("Derindeki kaya (açık alana değmeyen duvar): boşsa çizilmez (karanlık). Doluysa her yer kaya, harita " +
                 "dışına da RockMargin kadar; çarpışmasız (zaten ulaşılamaz).")]
        public TileBase rockFill;

        [Tooltip("Zeminin içbükey alt köşelerine yuvarlak kaya dolgusu; sıra çeşit * 4 + köşeler (1 sol alt, 2 sağ alt), 0'lar boş")]
        public TileBase[] cornerTrims;

        public const int RockMargin = 16;

        [Header("Süsler (isteğe bağlı)")]
        [Tooltip("Süslü tuğla yüz, üst sıra (sancak, pencere...); faceDecorLower ile aynı sırada eşleşir")]
        public TileBase[] faceDecorUpper;

        [Tooltip("Süslü tuğla yüz, alt sıra")]
        public TileBase[] faceDecorLower;

        [Tooltip("Üst duvarın dibine konan eşyalar (fıçı, küp...)")]
        public TileBase[] wallProps;

        [Tooltip("Oda ortasına arada bir konan eşyalar (iskelet, kan lekesi)")]
        public TileBase[] openProps;

        [Tooltip("Üst duvarın dibine konan, kırılmayan süsler (kafes, zincirli iskelet)")]
        public TileBase[] wallDecor;

        private bool HasFaceDecor =>
            faceDecorUpper != null && faceDecorLower != null && faceDecorLower.Length > 0 && faceDecorUpper.Length == faceDecorLower.Length;

        public bool IsComplete => floor != null && wall != null;

        /// <summary>Zemin hücresinin köşe dolgusu (DungeonTiling.ConcaveCorners); yoksa null.</summary>
        public TileBase CornerTrimFor(int corners, Vector2Int cell)
        {
            if (corners == 0 || cornerTrims == null || cornerTrims.Length < DungeonTiling.CornerCombos)
                return null;
            var variants = cornerTrims.Length / DungeonTiling.CornerCombos;
            return cornerTrims[DungeonTiling.PickIndex(variants, cell, TrimSalt) * DungeonTiling.CornerCombos + corners];
        }

        private bool HasEdgeVariants =>
            wallTops != null && wallTops.Length > 0 && wallTops.Length % (WallTopCount * DungeonTiling.OpenEdgeCombos) == 0;

        private bool HasFloorAtlas =>
            floorAtlasSize > 0 && floorAtlas != null && floorAtlas.Length == floorAtlasSize * floorAtlasSize;

        /// <summary>Hücrenin zemin dokusu parçası: komşu hücreler dokuda da komşu, n hücrede bir tekrar eder.</summary>
        public TileBase AtlasAt(Vector2Int cell)
        {
            var n = floorAtlasSize;
            var col = ((cell.x % n) + n) % n;
            var row = n - 1 - ((cell.y % n) + n) % n;
            return floorAtlas[row * n + col];
        }

        /// <summary>Duvarın altındaki zemin (floorUnderWalls): komşu zeminle aynı doku.</summary>
        public TileBase UnderWallFloor(Vector2Int cell) => HasFloorAtlas ? AtlasAt(cell) : floor;

        /// <summary>Hücrenin zemin tile'ı (çukurun altı da zemin). Duvar için null.</summary>
        public TileBase FloorFor(CellType type)
        {
            switch (type)
            {
                case CellType.Floor:
                case CellType.Pit:
                    return floor;
                case CellType.Corridor:
                    return corridor != null ? corridor : floor;
                case CellType.Door:
                    return door != null ? door : floor;
                default:
                    return null;
            }
        }

        /// <summary>FloorFor + ara sıra süslü zemin (hücreye bağlı, hep aynı).</summary>
        public TileBase FloorAt(CellType type, Vector2Int cell)
        {
            var tile = FloorFor(type);
            if (tile != null && HasFloorAtlas)
                return AtlasAt(cell);
            if (tile == null || floorDetails == null || floorDetails.Length == 0)
                return tile;
            if (DungeonTiling.Noise(cell, DetailSalt) >= floorDetailChance)
                return tile;
            return DungeonTiling.Pick(floorDetails, cell, DetailPickSalt) ?? tile;
        }

        /// <summary>
        /// Duvar parçasının tile'ı. Ayrıntılı parça yoksa kenar duvarlara düz wall, kayaya hiçbir şey.
        /// faceDecorated: bu yüz süslü mü (bkz. DungeonTiling.IsFaceDecorated); üst ve alt sıra aynı süsü seçer.
        /// </summary>
        /// <param name="openEdges">Duvar üstünün açık alana bakan kenarları (DungeonTiling.OpenEdges); wallTops kenar
        /// çeşitli ise (16 * 8 * çeşit) bunlar girintili, diğerleri düz çizilir.</param>
        public TileBase WallFor(WallPiece piece, int topMask, Vector2Int cell, bool isEdgeWall, bool faceDecorated = false,
            int openEdges = 0)
        {
            TileBase tile = null;
            switch (piece)
            {
                case WallPiece.Top:
                    // Kenar çeşitli set: sıra (çeşit * 8 + açık kenarlar) * 16 + maske; çeşit hücreye göre seçilir.
                    var mask = topMask & (WallTopCount - 1);
                    if (HasEdgeVariants)
                    {
                        var perVariant = WallTopCount * DungeonTiling.OpenEdgeCombos;
                        var variant = DungeonTiling.PickIndex(wallTops.Length / perVariant, cell, TopVariantSalt);
                        tile = wallTops[(variant * DungeonTiling.OpenEdgeCombos + (openEdges & 7)) * WallTopCount + mask];
                    }
                    else if (wallTops != null && wallTops.Length == WallTopCount)
                        tile = wallTops[mask];
                    break;
                case WallPiece.FaceLower:
                    tile = faceDecorated && HasFaceDecor
                        ? faceDecorLower[DungeonTiling.PickIndex(faceDecorLower.Length, cell, DecorSalt)]
                        : DungeonTiling.Pick(wallFaceLower, cell, FaceSalt);
                    break;
                case WallPiece.FaceUpper:
                    // Süs seçimi alt sıranın hücresine göre yapılır ki iki parça birbirini tutsun.
                    tile = faceDecorated && HasFaceDecor
                        ? faceDecorUpper[DungeonTiling.PickIndex(faceDecorUpper.Length, cell + Vector2Int.down, DecorSalt)]
                        : DungeonTiling.Pick(wallFaceUpper, cell, FaceSalt);
                    break;
                case WallPiece.FaceSingle:
                    tile = wallFaceSingle;
                    break;
                default:
                    return null;
            }
            if (tile != null)
                return tile;
            return isEdgeWall ? wall : null;
        }

        /// <summary>Zemindeki süs eşyası; yer yoksa ya da liste boşsa null.</summary>
        public TileBase PropFor(PropSpot spot, Vector2Int cell)
        {
            switch (spot)
            {
                case PropSpot.AgainstWall:
                    return DungeonTiling.Pick(wallProps, cell, PropPickSalt);
                case PropSpot.Open:
                    return DungeonTiling.Pick(openProps, cell, PropPickSalt);
                case PropSpot.WallDecor:
                    return DungeonTiling.Pick(wallDecor, cell, PropPickSalt);
                default:
                    return null;
            }
        }
    }
}
