using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Bir duvar hücresinin nasıl görüneceği (3/4 bakış: odanın üst duvarının tuğla yüzü görünür).</summary>
    public enum WallPiece
    {
        /// <summary>Çizilmez (açık hücre ya da derindeki kaya).</summary>
        None,
        /// <summary>Yukarıdan görülen duvar üstü (yan ve alt duvarlar).</summary>
        Top,
        /// <summary>Altı açık duvarın tuğla yüzü (alt sıra, yere gölge düşer).</summary>
        FaceLower,
        /// <summary>Tuğla yüzün üst sırası (taş kenarlı); kayanın içine taşar.</summary>
        FaceUpper,
        /// <summary>Hem altı hem üstü açık ince duvar: tek sıralık yüz.</summary>
        FaceSingle,
    }

    /// <summary>Zemine konan süs eşyasının yeri.</summary>
    public enum PropSpot
    {
        None,
        /// <summary>Üst duvarın dibi: kırılabilir fıçı, küp... (SpawnDirector koyar).</summary>
        AgainstWall,
        /// <summary>Odanın ortası, etrafı tamamen zemin (iskelet, kan lekesi).</summary>
        Open,
        /// <summary>Üst duvarın dibi, kırılmayan süs: kafes, zincirli iskelet (karo olarak çizilir).</summary>
        WallDecor,
    }

    /// <summary>
    /// Haritadan duvar/zemin görünümünü hesaplayan saf kurallar (Tilemap'e dokunmaz, test edilebilir).
    /// Çukurlar açık sayılır: altlarında zemin vardır.
    /// </summary>
    public static class DungeonTiling
    {
        public const int North = 1, East = 2, South = 4, West = 8;

        public const float FaceDecorChance = 0.2f;
        public const float WallPropChance = 0.25f;
        /// <summary>Duvar dibi yerlerinden kaçının kırılabilir eşya yerine kafes/iskelet gibi süs olduğu.</summary>
        public const float WallDecorShare = 0.3f;
        public const float OpenPropChance = 0.018f;
        private const int FaceDecorSalt = 10, PropSalt = 20, WallDecorSalt = 21;

        public static bool IsOpen(MapData map, Vector2Int cell) => map.Get(cell) != CellType.Wall;

        public static WallPiece PieceAt(MapData map, Vector2Int cell)
        {
            if (IsOpen(map, cell))
                return WallPiece.None;

            var below = cell + Vector2Int.down;
            if (IsOpen(map, below))
                return IsOpen(map, cell + Vector2Int.up) ? WallPiece.FaceSingle : WallPiece.FaceLower;
            // Alttaki duvarın altı açıksa alttaki bir alt yüzdür; bu hücre onun üst sırasıdır.
            if (IsOpen(map, below + Vector2Int.down))
                return WallPiece.FaceUpper;
            if (map.IsEdgeWall(cell))
                return WallPiece.Top;
            // Oda köşesi: yan duvarın üstü, tuğla yüzün üst sırası hizasına kadar uzar (çentik kalmasın).
            if (map.IsEdgeWall(below) && (IsFaceUpper(map, cell + Vector2Int.left) || IsFaceUpper(map, cell + Vector2Int.right)))
                return WallPiece.Top;
            return WallPiece.None;
        }

        private static bool IsFaceUpper(MapData map, Vector2Int cell) =>
            !IsOpen(map, cell) && !IsOpen(map, cell + Vector2Int.down) && IsOpen(map, cell + Vector2Int.down * 2);

        /// <summary>
        /// Duvar üstünün hangi kenarlarına çizgi çekileceği: komşusu duvar üstü olmayan her kenar
        /// (açık zemin, tuğla yüz ya da karanlık). Bitler: North, East, South, West.
        /// </summary>
        /// <param name="solidRock">Derindeki kaya da kaya gibi çiziliyorsa (MapTileSet.rockFill) ona bakan kenar çizgisizdir.</param>
        public static int TopMask(MapData map, Vector2Int cell, bool solidRock = false)
        {
            var mask = 0;
            if (!IsRockLike(map, cell + Vector2Int.up, solidRock)) mask |= North;
            if (!IsRockLike(map, cell + Vector2Int.right, solidRock)) mask |= East;
            if (!IsRockLike(map, cell + Vector2Int.down, solidRock)) mask |= South;
            if (!IsRockLike(map, cell + Vector2Int.left, solidRock)) mask |= West;
            return mask;
        }

        private static bool IsRockLike(MapData map, Vector2Int cell, bool solidRock)
        {
            var piece = PieceAt(map, cell);
            // Tuğla yüzün üst sırasının üstü de koyu kaya dolgusu: yanındaki duvar üstüyle arasına çizgi çekilmez.
            return piece == WallPiece.Top
                || (solidRock && (piece == WallPiece.FaceUpper || (piece == WallPiece.None && !IsOpen(map, cell))));
        }

        /// <summary>
        /// Zemin hücresinin içbükey alt köşeleri: solu ve altı (CornerSouthWest) ya da sağı ve altı (CornerSouthEast) duvar.
        /// Bu köşelere yuvarlak kaya dolgusu konur (MapTileSet.cornerTrims); üst köşelerde tuğla yüz olduğu için konmaz.
        /// </summary>
        public static int ConcaveCorners(MapData map, Vector2Int cell)
        {
            if (!IsOpen(map, cell) || IsOpen(map, cell + Vector2Int.down))
                return 0;
            var corners = 0;
            if (!IsOpen(map, cell + Vector2Int.left)) corners |= CornerSouthWest;
            if (!IsOpen(map, cell + Vector2Int.right)) corners |= CornerSouthEast;
            return corners;
        }

        public const int CornerSouthWest = 1, CornerSouthEast = 2, CornerCombos = 4;

        /// <summary>
        /// Duvar üstünün açık alana (zemin, koridor, çukur) bakan kenarları: OpenNorth, OpenEast, OpenWest. Bu kenarlar
        /// kırık taş gibi girintili çizilir; kayaya bakanlar düz kalır. Güney sayılmaz (duvar üstünün altı açık olmaz).
        /// </summary>
        public static int OpenEdges(MapData map, Vector2Int cell)
        {
            var open = 0;
            if (IsOpen(map, cell + Vector2Int.up)) open |= OpenNorth;
            if (IsOpen(map, cell + Vector2Int.right)) open |= OpenEast;
            if (IsOpen(map, cell + Vector2Int.left)) open |= OpenWest;
            return open;
        }

        public const int OpenNorth = 1, OpenEast = 2, OpenWest = 4, OpenEdgeCombos = 8;

        /// <summary>
        /// Bu alt tuğla yüzün (ve üstündeki sıranın) süslü olup olmadığı: sancak, pencere, çatlak.
        /// Yalnızca 2 sıralık yüzlerde; soldaki hücre zar atışını kazandıysa bu hücre süslenmez (yan yana süs olmaz).
        /// </summary>
        public static bool IsFaceDecorated(MapData map, Vector2Int lowerCell)
        {
            if (PieceAt(map, lowerCell) != WallPiece.FaceLower || PieceAt(map, lowerCell + Vector2Int.up) != WallPiece.FaceUpper)
                return false;
            return Noise(lowerCell, FaceDecorSalt) < FaceDecorChance
                && Noise(lowerCell + Vector2Int.left, FaceDecorSalt) >= FaceDecorChance;
        }

        /// <summary>
        /// Zemine süs konabilir mi, konacaksa nereye. Yalnızca oda zemini; başlangıç/çıkış yanı, çıkmaz uçlar (sandık yeri),
        /// kapı/koridor ağızları ve çukur kenarları boş kalır. Yan yana iki süs olmaz.
        /// </summary>
        public static PropSpot PropSpotAt(MapData map, Vector2Int cell)
        {
            if (map.Get(cell) != CellType.Floor)
                return PropSpot.None;
            if (Chebyshev(cell, map.Start) < 2 || Chebyshev(cell, map.Exit) < 2 || map.DeadEnds.Contains(cell))
                return PropSpot.None;

            var allFloor = true;
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var type = map.Get(new Vector2Int(cell.x + dx, cell.y + dy));
                    if (type == CellType.Corridor || type == CellType.Door || type == CellType.Pit)
                        return PropSpot.None;
                    if (type != CellType.Floor)
                        allFloor = false;
                }
            }

            if (map.Get(cell + Vector2Int.up) == CellType.Wall)
            {
                if (!Wins(cell, WallPropChance))
                    return PropSpot.None;
                return Noise(cell, WallDecorSalt) < WallDecorShare ? PropSpot.WallDecor : PropSpot.AgainstWall;
            }
            return allFloor && Wins(cell, OpenPropChance) ? PropSpot.Open : PropSpot.None;
        }

        private static bool Wins(Vector2Int cell, float chance) =>
            Noise(cell, PropSalt) < chance && Noise(cell + Vector2Int.left, PropSalt) >= chance;

        private static int Chebyshev(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

        /// <summary>Hücreye bağlı sabit sayı [0,1): aynı harita her zaman aynı süslerle çizilir.</summary>
        public static float Noise(Vector2Int cell, int salt)
        {
            unchecked
            {
                var h = (uint)cell.x * 374761393u + (uint)cell.y * 668265263u + (uint)salt * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>Diziden hücreye bağlı bir eleman seçer; dizi boşsa null.</summary>
        public static T Pick<T>(T[] options, Vector2Int cell, int salt) where T : class
        {
            if (options == null || options.Length == 0)
                return null;
            return options[PickIndex(options.Length, cell, salt)];
        }

        public static int PickIndex(int count, Vector2Int cell, int salt) =>
            Mathf.Min((int)(Noise(cell, salt) * count), count - 1);
    }
}
