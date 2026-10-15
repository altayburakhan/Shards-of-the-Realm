using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Gizem parşömeninin gizli odaları: bazı çıkmaz uçların arkasındaki kayaya 3x3 oda oyar,
    /// arada tek bir kapı hücresi (Door) bırakır. Oda ve çevresindeki halka başka hiçbir yürünebilir
    /// alana değmez; yani oda sadece kapıdan erişilebilir ve gerçekten gizlidir.
    /// </summary>
    public static class SecretRoomBuilder
    {
        public const int RoomSize = 3;

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left,
        };

        public static void Build(MapData map, GenerationSettings settings, SeededRandom random)
        {
            if (settings.secretChance <= 0f)
                return;

            foreach (var deadEnd in map.DeadEnds)
            {
                if (deadEnd == map.Start || deadEnd == map.Exit || !map.IsWalkable(deadEnd))
                    continue;
                if (!random.Chance(settings.secretChance))
                    continue;

                var directions = (Vector2Int[])Directions.Clone();
                random.Shuffle(directions);
                foreach (var direction in directions)
                {
                    if (TryCarve(map, deadEnd, direction))
                        break;
                }
            }
        }

        /// <summary>
        /// Kapı = çıkmaz uç + yön; oda kapının ardında. Kapı, oda ve odanın etrafındaki 1 hücrelik halka
        /// tamamen kaya ve harita içinde olmalı; değilse hiçbir şey oyulmaz.
        /// </summary>
        public static bool TryCarve(MapData map, Vector2Int deadEnd, Vector2Int direction)
        {
            var door = deadEnd + direction;
            var center = door + direction * 2;
            var room = new RectInt(center.x - 1, center.y - 1, RoomSize, RoomSize);

            // Odanın etrafındaki halka (kapı dahil) tamamen kaya olmalı ki oda kimseye değmesin.
            for (var y = room.yMin - 1; y < room.yMax + 1; y++)
            {
                for (var x = room.xMin - 1; x < room.xMax + 1; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!map.IsInterior(cell) || map.Get(cell) != CellType.Wall)
                        return false;
                }
            }

            // Kapının yanları da kaya olmalı (kapı başka bir koridora açılmasın).
            var side = new Vector2Int(direction.y, direction.x);
            if (map.IsWalkable(door + side) || map.IsWalkable(door - side))
                return false;

            map.Fill(room, CellType.Floor);
            map.Set(door, CellType.Door);
            map.SecretRooms.Add(room);
            map.SecretDoors.Add(door);
            return true;
        }
    }
}
