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
        private const int DetailSalt = 1, DetailPickSalt = 2, FaceSalt = 3;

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

        [Tooltip("Duvar üstü, 16 çeşit; sıra = çizgili kenarlar (1 Kuzey, 2 Doğu, 4 Güney, 8 Batı)")]
        public TileBase[] wallTops;

        public bool IsComplete => floor != null && wall != null;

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
            if (tile == null || floorDetails == null || floorDetails.Length == 0)
                return tile;
            if (DungeonTiling.Noise(cell, DetailSalt) >= floorDetailChance)
                return tile;
            return DungeonTiling.Pick(floorDetails, cell, DetailPickSalt) ?? tile;
        }

        /// <summary>Duvar parçasının tile'ı. Ayrıntılı parça yoksa kenar duvarlara düz wall, kayaya hiçbir şey.</summary>
        public TileBase WallFor(WallPiece piece, int topMask, Vector2Int cell, bool isEdgeWall)
        {
            TileBase tile = null;
            switch (piece)
            {
                case WallPiece.Top:
                    if (wallTops != null && wallTops.Length == WallTopCount)
                        tile = wallTops[topMask & (WallTopCount - 1)];
                    break;
                case WallPiece.FaceLower:
                    tile = DungeonTiling.Pick(wallFaceLower, cell, FaceSalt);
                    break;
                case WallPiece.FaceUpper:
                    tile = DungeonTiling.Pick(wallFaceUpper, cell, FaceSalt);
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
    }
}
