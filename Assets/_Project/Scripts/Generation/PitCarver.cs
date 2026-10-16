using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Bazı odaların içine tek hücrelik çukurlar açar.
    /// Kurallar: çukurun 8 komşusunun hepsi oda zemini olmalı (duvar, kapı, koridor, başka çukur yok).
    /// Böylece çukurun etrafından her zaman dolaşılabilir; hiçbir yol kapanmaz.
    /// Başlangıca yakın, çıkışın dibinde, oda ortasında ve çıkmaz uçlarda (sandık yerleri) çukur olmaz; gizli odalara konmaz.
    /// </summary>
    public static class PitCarver
    {
        public const int MaxPitsPerRoom = 2;
        /// <summary>Başlangıca (satranç şahı adımıyla) bundan yakın çukur olmaz.</summary>
        public const int StartSafeDistance = 4;

        public static void Carve(MapData map, GenerationSettings settings, SeededRandom random)
        {
            if (settings.pitChance <= 0f)
                return;

            var candidates = new List<Vector2Int>();
            foreach (var room in map.Rooms)
            {
                if (!random.Chance(settings.pitChance))
                    continue;

                candidates.Clear();
                var center = MapCarving.Center(room);
                foreach (var cell in room.allPositionsWithin)
                {
                    if (cell != center && CanBePit(map, cell))
                        candidates.Add(cell);
                }

                random.Shuffle(candidates);
                var wanted = random.Range(1, MaxPitsPerRoom + 1);
                foreach (var cell in candidates)
                {
                    if (wanted == 0)
                        break;
                    // Önceki çukur komşu olduysa artık uygun değildir.
                    if (!CanBePit(map, cell))
                        continue;
                    map.Set(cell, CellType.Pit);
                    wanted--;
                }
            }
        }

        public static bool CanBePit(MapData map, Vector2Int cell)
        {
            if (map.Get(cell) != CellType.Floor)
                return false;
            if (Chebyshev(cell, map.Start) < StartSafeDistance || Chebyshev(cell, map.Exit) < 2)
                return false;
            if (map.SecretRooms.Exists(r => r.Contains(cell)) || map.DeadEnds.Contains(cell))
                return false;

            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if ((dx != 0 || dy != 0) && map.Get(new Vector2Int(cell.x + dx, cell.y + dy)) != CellType.Floor)
                        return false;
                }
            }
            return true;
        }

        private static int Chebyshev(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }
}
