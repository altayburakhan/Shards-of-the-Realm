using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Haritaya oyma araçları. Hiçbiri kenar hücrelerine dokunmaz (kenar her zaman duvar kalır).
    /// </summary>
    public static class MapCarving
    {
        /// <summary>Merkez hücrenin etrafına width x width kare oyar.</summary>
        public static void Carve(MapData map, Vector2Int center, int width, CellType type)
        {
            var offset = (width - 1) / 2;
            for (var y = 0; y < width; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cell = new Vector2Int(center.x - offset + x, center.y - offset + y);
                    if (map.IsInterior(cell))
                        map.Set(cell, type);
                }
            }
        }

        /// <summary>
        /// İki noktayı L şeklinde (önce yatay, sonra dikey) 1 kalınlıkta koridorla bağlar.
        /// Zaten yürünebilir hücreler olduğu gibi kalır (oda zemini koridora dönmez).
        /// </summary>
        public static void CarveL(MapData map, Vector2Int from, Vector2Int to, CellType type)
        {
            var pos = from;
            CarveIfWall(map, pos, type);

            while (pos.x != to.x)
            {
                pos.x += System.Math.Sign(to.x - pos.x);
                CarveIfWall(map, pos, type);
            }
            while (pos.y != to.y)
            {
                pos.y += System.Math.Sign(to.y - pos.y);
                CarveIfWall(map, pos, type);
            }
        }

        /// <summary>Dikdörtgeni kenarlara değmeyecek şekilde harita içine kaydırır (gerekirse küçültür).</summary>
        public static RectInt ClampToInterior(MapData map, RectInt rect)
        {
            var width = Mathf.Clamp(rect.width, 1, map.Width - 2);
            var height = Mathf.Clamp(rect.height, 1, map.Height - 2);
            var x = Mathf.Clamp(rect.x, 1, map.Width - 1 - width);
            var y = Mathf.Clamp(rect.y, 1, map.Height - 1 - height);
            return new RectInt(x, y, width, height);
        }

        public static Vector2Int Center(RectInt rect) =>
            new Vector2Int(rect.x + rect.width / 2, rect.y + rect.height / 2);

        private static void CarveIfWall(MapData map, Vector2Int pos, CellType type)
        {
            if (map.IsInterior(pos) && map.Get(pos) == CellType.Wall)
                map.Set(pos, type);
        }
    }
}
