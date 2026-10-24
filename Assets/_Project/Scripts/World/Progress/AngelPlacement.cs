using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Ölüm meleğinin hangi bölümde ve nerede durduğu. Her normal bölümde Chance ihtimalle çıkar; üst üste
    /// GuaranteeEvery - 1 bölümde çıkmadıysa sıradakinde kesin çıkar (her 3 bölümde en az bir). Yeri: girişten orta
    /// uzaklıkta, etrafı açık bir zemin hücresi (giriş, çıkış, gizli oda ve plandaki nesnelerin hücreleri hariç).
    /// </summary>
    public static class AngelPlacement
    {
        public const float Chance = 0.35f;
        public const int GuaranteeEvery = 3;
        /// <summary>Girişe yürüme uzaklığının bu aralığında (en uzağa oranla) durur.</summary>
        public static readonly Vector2 DistanceShare = new Vector2(0.3f, 0.8f);

        public static readonly ulong AngelStream = SeedHash.FromString("angel");

        private static readonly Vector2Int[] Neighbors8 =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1),
        };

        /// <summary>roomsWithoutAngel: üst üste meleksiz geçen bölüm sayısı.</summary>
        public static bool ShouldAppear(int roomsWithoutAngel, ulong mapSeed) =>
            roomsWithoutAngel >= GuaranteeEvery - 1 ||
            new SeededRandom(SeedHash.Combine(mapSeed, AngelStream)).Chance(Chance);

        /// <summary>Meleğin hücresi; uygun hücre yoksa null.</summary>
        public static Vector2Int? PickCell(MapData map, SpawnPlan plan, ulong mapSeed)
        {
            var distance = SpawnPlanner.WalkDistances(map, map.Start);
            var blocked = new HashSet<Vector2Int> { map.Start, map.Exit };
            if (plan != null)
            {
                foreach (var point in plan.Points)
                    blocked.Add(point.Cell);
            }
            for (var i = 0; i < map.SecretRooms.Count; i++)
                blocked.UnionWith(map.SecretCells(i));

            var farthest = 0;
            foreach (var d in distance)
                farthest = Mathf.Max(farthest, d);

            var preferred = new List<Vector2Int>();
            var fallback = new List<Vector2Int>();
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var steps = distance[y * map.Width + x];
                    if (steps < 0 || !map.IsInterior(cell) || blocked.Contains(cell) || !IsOpen(map, cell))
                        continue;
                    fallback.Add(cell);
                    var share = farthest > 0 ? steps / (float)farthest : 0f;
                    if (share >= DistanceShare.x && share <= DistanceShare.y)
                        preferred.Add(cell);
                }
            }

            var pool = preferred.Count > 0 ? preferred : fallback;
            if (pool.Count == 0)
                return null;
            var random = new SeededRandom(SeedHash.Combine(mapSeed, AngelStream, 1UL));
            return pool[random.Range(0, pool.Count)];
        }

        /// <summary>Hücre ve sekiz komşusu yürünebilir mi (melek dar koridora, duvar dibine konmaz).</summary>
        private static bool IsOpen(MapData map, Vector2Int cell)
        {
            if (!map.IsWalkable(cell))
                return false;
            foreach (var offset in Neighbors8)
            {
                var next = cell + offset;
                if (!map.InBounds(next) || !map.IsWalkable(next))
                    return false;
            }
            return true;
        }
    }
}
