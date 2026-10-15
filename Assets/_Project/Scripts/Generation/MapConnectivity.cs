using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// "Buradan yürüyerek oraya gidebilir miyim?" sorusunu cevaplar (4 yönlü su doldurma / BFS).
    /// </summary>
    public static class MapConnectivity
    {
        /// <summary>from noktasından yürünerek ulaşılabilen hücreleri işaretler. Dizin: y * Width + x.</summary>
        public static bool[] FloodFill(MapData map, Vector2Int from)
        {
            var reached = new bool[map.Width * map.Height];
            if (!map.IsWalkable(from))
                return reached;

            var queue = new Queue<Vector2Int>();
            var neighbors = new List<Vector2Int>(4);
            queue.Enqueue(from);
            reached[from.y * map.Width + from.x] = true;

            while (queue.Count > 0)
            {
                map.GetNeighbors4(queue.Dequeue(), neighbors);
                foreach (var next in neighbors)
                {
                    var index = next.y * map.Width + next.x;
                    if (reached[index] || !map.IsWalkable(next))
                        continue;

                    reached[index] = true;
                    queue.Enqueue(next);
                }
            }

            return reached;
        }

        public static bool IsReachable(MapData map, Vector2Int from, Vector2Int to)
        {
            if (!map.InBounds(to))
                return false;
            return FloodFill(map, from)[to.y * map.Width + to.x];
        }

        public static int CountReachable(MapData map, Vector2Int from)
        {
            var count = 0;
            foreach (var reached in FloodFill(map, from))
            {
                if (reached)
                    count++;
            }
            return count;
        }
    }
}
