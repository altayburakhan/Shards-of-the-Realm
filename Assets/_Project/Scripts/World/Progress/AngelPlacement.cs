using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Ölüm meleğinin hangi bölümde ve nerede durduğu. Her normal bölümde Chance ihtimalle çıkar; üst üste
    /// GuaranteeEvery - 1 bölümde çıkmadıysa sıradakinde kesin çıkar (her 3 bölümde en az bir). Yeri: oyuncunun ve
    /// düşmanların yolunu kesmesin diye odanın kenarında, duvar dibinde bir zemin hücresi (koridor, kapı ve çukur
    /// ağzında değil; kırılabilir eşyaların, giriş, çıkış, gizli oda ve plandaki nesnelerin hücrelerinde değil),
    /// girişten orta uzaklıkta. Duvar dibinde yer yoksa girişten orta uzaklıkta herhangi bir duvar dibi.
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
        public static Vector2Int? PickCell(MapData map, SpawnPlan plan, ulong mapSeed) =>
            PickCell(map, plan, mapSeed, AngelStream, null);

        /// <summary>
        /// Aynı kuralla (oda kenarı, girişten orta uzaklık) bir hücre; stream seçimi ayırır (ör. kan sunağı), avoid bu
        /// hücreleri (ör. meleğin ve sunağın yeri) dışarıda bırakır.
        /// </summary>
        public static Vector2Int? PickCell(MapData map, SpawnPlan plan, ulong mapSeed, ulong stream,
            IEnumerable<Vector2Int> avoid)
        {
            var distance = SpawnPlanner.WalkDistances(map, map.Start);
            var blocked = new HashSet<Vector2Int> { map.Start, map.Exit };
            if (avoid != null)
                blocked.UnionWith(avoid);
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

            // Önce üst duvarın (tuğla yüzün) önü: yan duvara yaslanan nesne 3/4 bakışta duvarın üstüne binmiş gibi görünür.
            var frontPreferred = new List<Vector2Int>();
            var front = new List<Vector2Int>();
            var preferred = new List<Vector2Int>();
            var fallback = new List<Vector2Int>();
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var steps = distance[y * map.Width + x];
                    if (steps < 0 || !map.IsInterior(cell) || blocked.Contains(cell) || !IsWallSide(map, cell))
                        continue;
                    var share = farthest > 0 ? steps / (float)farthest : 0f;
                    var inShare = share >= DistanceShare.x && share <= DistanceShare.y;
                    var isFront = IsInFrontOfWall(map, cell);
                    fallback.Add(cell);
                    if (inShare)
                        preferred.Add(cell);
                    if (isFront)
                        front.Add(cell);
                    if (isFront && inShare)
                        frontPreferred.Add(cell);
                }
            }

            var pool = frontPreferred.Count > 0 ? frontPreferred
                : front.Count > 0 ? front
                : preferred.Count > 0 ? preferred
                : fallback;
            if (pool.Count == 0)
                return null;
            var random = new SeededRandom(SeedHash.Combine(mapSeed, stream, 1UL));
            return pool[random.Range(0, pool.Count)];
        }

        /// <summary>
        /// Yalnız üstü duvar (tuğla yüzün önü), sağı, solu ve altı açık: nesne duvara yaslanır ama yan duvarın ya da alt
        /// duvarın üstüne taşmaz.
        /// </summary>
        public static bool IsInFrontOfWall(MapData map, Vector2Int cell) =>
            map.Get(cell + Vector2Int.up) == CellType.Wall && map.Get(cell + Vector2Int.left) != CellType.Wall &&
            map.Get(cell + Vector2Int.right) != CellType.Wall && map.Get(cell + Vector2Int.down) != CellType.Wall;

        /// <summary>
        /// Odanın kenarı mı: oda zemini, en az bir yanı duvar, çevresinde koridor / kapı / çukur yok (geçit ağzını
        /// tıkamasın) ve duvar dibi eşyasının (kırılabilir ya da süs) yeri değil (DungeonTiling.PropSpotAt).
        /// </summary>
        public static bool IsWallSide(MapData map, Vector2Int cell)
        {
            var spot = DungeonTiling.PropSpotAt(map, cell);
            if (map.Get(cell) != CellType.Floor || spot == PropSpot.AgainstWall || spot == PropSpot.WallDecor)
                return false;
            var touchesWall = false;
            foreach (var offset in Neighbors8)
            {
                var next = cell + offset;
                if (!map.InBounds(next))
                    return false;
                var type = map.Get(next);
                if (type == CellType.Corridor || type == CellType.Door || type == CellType.Pit)
                    return false;
                if (type == CellType.Wall && (offset.x == 0 || offset.y == 0))
                    touchesWall = true;
            }
            return touchesWall;
        }
    }
}
