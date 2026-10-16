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

    /// <summary>
    /// Haritadan duvar/zemin görünümünü hesaplayan saf kurallar (Tilemap'e dokunmaz, test edilebilir).
    /// Çukurlar açık sayılır: altlarında zemin vardır.
    /// </summary>
    public static class DungeonTiling
    {
        public const int North = 1, East = 2, South = 4, West = 8;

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
        public static int TopMask(MapData map, Vector2Int cell)
        {
            var mask = 0;
            if (PieceAt(map, cell + Vector2Int.up) != WallPiece.Top) mask |= North;
            if (PieceAt(map, cell + Vector2Int.right) != WallPiece.Top) mask |= East;
            if (PieceAt(map, cell + Vector2Int.down) != WallPiece.Top) mask |= South;
            if (PieceAt(map, cell + Vector2Int.left) != WallPiece.Top) mask |= West;
            return mask;
        }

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
            var index = Mathf.Min((int)(Noise(cell, salt) * options.Length), options.Length - 1);
            return options[index];
        }
    }
}
