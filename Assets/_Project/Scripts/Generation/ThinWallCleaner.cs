using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Koridorlar odaların yanından geçerken arada bir ya da iki sıralık duvar kalabiliyor: altı da üstü de açık, dikeyde
    /// MaxThickness hücreden ince bir duvar parçası. 3/4 bakışta böyle bir parçanın üstü (taş başlığı) çizilemez; havada
    /// asılı bir tuğla kutusu gibi görünür ve yanına konan sandık duvarın üstündeymiş gibi durur. Bu hücreler açılır: yanında
    /// oda zemini varsa zemin, yoksa koridor olur.
    /// Haritanın kenarı hiç açılmaz; gizli odalar bundan sonra kurulduğu için onların duvarlarına dokunulmaz.
    /// </summary>
    public static class ThinWallCleaner
    {
        /// <summary>Bu kalınlığa kadar (dikeyde, hücre) altı ve üstü açık duvar parçaları açılır.</summary>
        public const int MaxThickness = 2;

        /// <summary>Haritadaki ince duvarları açar; açılan hücre sayısı.</summary>
        public static int Clean(MapData map)
        {
            var opened = 0;
            for (var y = 1; y < map.Height - 1; y++)
            {
                for (var x = 1; x < map.Width - 1; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!IsThin(map, cell))
                        continue;
                    map.Set(cell, TouchesFloor(map, cell) ? CellType.Floor : CellType.Corridor);
                    opened++;
                }
            }
            return opened;
        }

        /// <summary>
        /// Duvar hücresi ve içinde bulunduğu dikey duvar dizisi en fazla MaxThickness uzun, iki ucu da açık (çukur da açık
        /// sayılır: üstünde zemin çizilir). Haritanın kenarına değen dizi ince sayılmaz.
        /// </summary>
        public static bool IsThin(MapData map, Vector2Int cell)
        {
            if (!map.IsInterior(cell) || map.Get(cell) != CellType.Wall)
                return false;
            var bottom = cell;
            while (map.Get(bottom + Vector2Int.down) == CellType.Wall && cell.y - bottom.y < MaxThickness)
                bottom += Vector2Int.down;
            var top = cell;
            while (map.Get(top + Vector2Int.up) == CellType.Wall && top.y - bottom.y < MaxThickness)
                top += Vector2Int.up;
            if (top.y - bottom.y + 1 > MaxThickness)
                return false;
            var below = bottom + Vector2Int.down;
            var above = top + Vector2Int.up;
            return map.IsInterior(below) && map.IsInterior(above) &&
                   map.Get(below) != CellType.Wall && map.Get(above) != CellType.Wall;
        }

        private static bool TouchesFloor(MapData map, Vector2Int cell) =>
            map.Get(cell + Vector2Int.up) == CellType.Floor || map.Get(cell + Vector2Int.down) == CellType.Floor ||
            map.Get(cell + Vector2Int.left) == CellType.Floor || map.Get(cell + Vector2Int.right) == CellType.Floor;
    }
}
