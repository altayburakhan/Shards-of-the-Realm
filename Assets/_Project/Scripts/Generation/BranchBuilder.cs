using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    public struct Branch
    {
        public Vector2Int Origin;
        public Vector2Int End;
        /// <summary>Dal sonunda oda yoksa null.</summary>
        public RectInt? Room;
        /// <summary>Başka bir dalın ortasından ayrılan ikinci kol mu?</summary>
        public bool IsFork;
    }

    /// <summary>
    /// Ana yoldan ayrılan çıkmaz koridorlar açar. Dal, ana yolun daha çok boş kaya olan tarafına (yukarı/aşağı) uzanır ve
    /// yürürken başka hiçbir açık alana değmez (arada en az 1 hücre kaya kalır); böylece ayrı bir yol gibi okunur.
    /// Yeterince uzun dalların ortasından dik bir ikinci kol ayrılır (küçük labirent hissi). Uçlara, başka alana
    /// değmiyorsa küçük oda konur. Dal uçları sandık/ganimet ve gizli geçitler için kullanılır.
    /// </summary>
    public static class BranchBuilder
    {
        public const int EndRoomMinSize = 3;
        public const int EndRoomMaxSize = 6;
        /// <summary>Dal koridorunun kalınlığı: izin her hücresi sağına ve yukarısına doğru Width x Width blok oyar.</summary>
        public const int Width = 2;
        /// <summary>Dalın ortasından ikinci kol çıkma olasılığı.</summary>
        public const float ForkChance = 0.75f;
        /// <summary>İkinci kol çıkabilmesi için dalın en az uzunluğu.</summary>
        public const int MinLengthForFork = 6;
        private const float KeepDirectionChance = 0.75f;
        /// <summary>Dallar kenara bu kadar yaklaşamaz (uçtaki oda sığsın diye).</summary>
        private const int Margin = 2;
        /// <summary>Bir dal için denenen başlangıç noktası sayısı.</summary>
        private const int OriginAttempts = 8;

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left,
        };

        public static List<Branch> Build(MapData map, IReadOnlyList<Vector2Int> mainPath, GenerationSettings settings, SeededRandom random)
        {
            var branches = new List<Branch>();
            if (settings.branchCount <= 0 || mainPath.Count < 3)
                return branches;

            // Başlangıç ve çıkışın hemen yanından dal çıkmasın.
            var skip = Mathf.Max(1, mainPath.Count / 10);

            for (var i = 0; i < settings.branchCount; i++)
            {
                var length = random.Range(settings.branchMinLength, settings.branchMaxLength + 1);

                // En uzun yürünebilen başlangıç seçilir; dal hiç uzayamasa bile sayı tutsun diye en iyisi alınır.
                List<Vector2Int> best = null;
                var bestOrigin = mainPath[skip];
                var bestDirection = Vector2Int.up;
                for (var attempt = 0; attempt < OriginAttempts && (best == null || best.Count < length); attempt++)
                {
                    var origin = mainPath[random.Range(skip, mainPath.Count - skip)];
                    var direction = OpenerSide(map, origin, random);
                    var trail = Walk(map, origin, direction, length, random);
                    if (best == null || trail.Count > best.Count)
                    {
                        best = trail;
                        bestOrigin = origin;
                        bestDirection = direction;
                    }
                }

                Carve(map, best);
                var end = best.Count > 0 ? best[best.Count - 1] : bestOrigin;
                branches.Add(new Branch { Origin = bestOrigin, End = end, Room = EndRoom(map, best, settings, random) });

                if (best.Count >= MinLengthForFork && random.Chance(ForkChance))
                    AddFork(map, best, bestDirection, settings, random, branches);
            }

            return branches;
        }

        /// <summary>Dalın ortasından dik bir kol çıkarır (kol yürüyemezse eklenmez).</summary>
        private static void AddFork(MapData map, List<Vector2Int> trail, Vector2Int direction, GenerationSettings settings,
            SeededRandom random, List<Branch> branches)
        {
            var forkAt = trail[random.Range(trail.Count / 3, 2 * trail.Count / 3 + 1)];
            var side = new Vector2Int(direction.y, direction.x);
            if (random.Chance(0.5f))
                side = -side;
            var length = Mathf.Max(settings.branchMinLength, settings.branchMaxLength / 2);
            var fork = Walk(map, forkAt, side, length, random);
            if (fork.Count < 2)
                return;

            Carve(map, fork);
            branches.Add(new Branch
            {
                Origin = forkAt,
                End = fork[fork.Count - 1],
                Room = EndRoom(map, fork, settings, random),
                IsFork = true,
            });
        }

        /// <summary>Ana yolun hangi yanında (yukarı/aşağı) daha çok boş kaya varsa o yön; eşitse rastgele.</summary>
        private static Vector2Int OpenerSide(MapData map, Vector2Int origin, SeededRandom random)
        {
            var up = FreeDistance(map, origin, Vector2Int.up);
            var down = FreeDistance(map, origin, Vector2Int.down);
            if (up == down)
                return random.Chance(0.5f) ? Vector2Int.up : Vector2Int.down;
            return up > down ? Vector2Int.up : Vector2Int.down;
        }

        private static int FreeDistance(MapData map, Vector2Int origin, Vector2Int direction)
        {
            var pos = origin;
            while (map.IsWalkable(pos + direction))
                pos += direction;
            var free = 0;
            while (IsInsideMargin(map, pos + direction) && map.Get(pos + direction) == CellType.Wall)
            {
                pos += direction;
                free++;
            }
            return free;
        }

        /// <summary>
        /// Dalın oyulacak hücrelerini planlar (haritayı değiştirmez). Önce açık alandan (ana yoldan) çıkılır; sonra her adım
        /// yalnızca, kendi izi dışında hiçbir açık hücreye değmeyen kayaya atılır. Yol kalmazsa erken biter.
        /// </summary>
        private static List<Vector2Int> Walk(MapData map, Vector2Int origin, Vector2Int direction, int length, SeededRandom random)
        {
            var trail = new List<Vector2Int>();
            var planned = new HashSet<Vector2Int>();
            var pos = origin;
            // Ana yolun genişliği içinde kalan hücreler zaten açık: kenarına kadar yürünür.
            for (var guard = 0; guard < GenerationSettings.MaxPathWidth && map.IsWalkable(pos + direction); guard++)
                pos += direction;

            var exit = pos;
            var outward = direction;
            for (var step = 0; step < length; step++)
            {
                if (step > 0 && !random.Chance(KeepDirectionChance))
                    direction = Turn(direction, random);

                var side = Turn(direction, random);
                var options = new[] { direction, side, -side };
                var previous = trail.Count >= 2 ? trail[trail.Count - 2] : exit;
                var moved = false;
                foreach (var option in options)
                {
                    // İkinci adım da dümdüz uzaklaşır: blok, çıktığı koridorun kenarına yaslanıp onu boylamaz.
                    if (step == 1 && option != outward)
                        continue;
                    var next = pos + option;
                    // İlk adım ana yola bitişiktir; sonrakiler hiçbir açık alana değmemeli.
                    if (step == 0 ? IsBlockCarvable(map, next) : IsFree(map, next, pos, previous, planned))
                    {
                        pos = next;
                        direction = option;
                        trail.Add(pos);
                        foreach (var cell in Block(pos))
                            planned.Add(cell);
                        moved = true;
                        break;
                    }
                }
                if (!moved)
                    break;
            }
            return trail;
        }

        private static bool IsCarvable(MapData map, Vector2Int cell) =>
            IsInsideMargin(map, cell) && map.Get(cell) == CellType.Wall;

        /// <summary>
        /// Hücrenin bloğu kaya ve bloğun çevresinde hiçbir hücre açık ya da planlanmış değil: dal ne başka alana ne de
        /// kendine değer. Geldiği hücrenin bloğu ve onun bir hücrelik çevresi ile ondan önceki hücrenin bloğu sayılmaz:
        /// o çevre, geldiği blok konurken zaten denetlendi (ilk adımda çıkılan koridor da oradadır).
        /// </summary>
        private static bool IsFree(MapData map, Vector2Int cell, Vector2Int from, Vector2Int previous, HashSet<Vector2Int> planned)
        {
            var own = new HashSet<Vector2Int>(Block(from));
            own.UnionWith(Block(previous));
            var block = new HashSet<Vector2Int>(Block(cell));
            // Sağa/yukarı adımda blok bir öncekiyle üst üste biner; o hücreler sayılmaz.
            foreach (var c in block)
            {
                if (!own.Contains(c) && (!IsCarvable(map, c) || planned.Contains(c)))
                    return false;
            }
            var checkedBefore = new HashSet<Vector2Int>(own);
            foreach (var c in Block(from))
                for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                        checkedBefore.Add(new Vector2Int(c.x + dx, c.y + dy));
            for (var dy = -1; dy <= Width; dy++)
            {
                for (var dx = -1; dx <= Width; dx++)
                {
                    var n = new Vector2Int(cell.x + dx, cell.y + dy);
                    if (block.Contains(n) || checkedBefore.Contains(n))
                        continue;
                    if (map.IsWalkable(n) || planned.Contains(n))
                        return false;
                }
            }
            return true;
        }

        private static void Carve(MapData map, List<Vector2Int> trail)
        {
            foreach (var cell in BlockCells(trail))
            {
                if (map.Get(cell) == CellType.Wall)
                    map.Set(cell, CellType.Corridor);
            }
        }

        /// <summary>İzin bir hücresinin oyduğu blok (hücre sol alt köşesi).</summary>
        private static IEnumerable<Vector2Int> Block(Vector2Int cell)
        {
            for (var y = 0; y < Width; y++)
                for (var x = 0; x < Width; x++)
                    yield return new Vector2Int(cell.x + x, cell.y + y);
        }

        private static HashSet<Vector2Int> BlockCells(IEnumerable<Vector2Int> trail)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var cell in trail)
                cells.UnionWith(Block(cell));
            return cells;
        }

        /// <summary>Bloğun her hücresi ya oyulabilir kaya ya da zaten açık (ana yola bitişik ilk adım).</summary>
        private static bool IsBlockCarvable(MapData map, Vector2Int cell)
        {
            foreach (var c in Block(cell))
            {
                if (!IsInsideMargin(map, c) || (map.Get(c) != CellType.Wall && !map.IsWalkable(c)))
                    return false;
            }
            return IsCarvable(map, cell);
        }

        /// <summary>Dal ucuna küçük oda; oda (ve 1 hücre çevresi) dalın kendi izi dışında açık alana değiyorsa konmaz.</summary>
        private static RectInt? EndRoom(MapData map, List<Vector2Int> trail, GenerationSettings settings, SeededRandom random)
        {
            if (trail.Count == 0 || !random.Chance(settings.branchRoomChance))
                return null;

            var end = trail[trail.Count - 1];
            var own = BlockCells(trail);
            var width = random.Range(EndRoomMinSize, EndRoomMaxSize + 1);
            var height = random.Range(EndRoomMinSize, EndRoomMaxSize + 1);
            // Önce istenen boyut, sığmazsa en küçüğü denenir.
            foreach (var size in new[] { new Vector2Int(width, height), Vector2Int.one * EndRoomMinSize })
            {
                var rect = MapCarving.ClampToInterior(map, new RectInt(end.x - size.x / 2, end.y - size.y / 2, size.x, size.y));
                if (!Touches(map, rect, own))
                {
                    map.Fill(rect, CellType.Floor);
                    MapCarving.CarveL(map, MapCarving.Center(rect), end, CellType.Corridor);
                    return rect;
                }
            }
            return null;
        }

        private static bool Touches(MapData map, RectInt rect, HashSet<Vector2Int> own)
        {
            for (var y = rect.yMin - 1; y <= rect.yMax; y++)
            {
                for (var x = rect.xMin - 1; x <= rect.xMax; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!own.Contains(cell) && map.IsWalkable(cell))
                        return true;
                }
            }
            return false;
        }

        private static Vector2Int Turn(Vector2Int direction, SeededRandom random)
        {
            // Sola veya sağa 90 derece döner (geri dönmez).
            var index = System.Array.IndexOf(Directions, direction);
            var turn = random.Chance(0.5f) ? 1 : 3;
            return Directions[(index + turn) % 4];
        }

        private static bool IsInsideMargin(MapData map, Vector2Int pos) =>
            pos.x >= Margin && pos.y >= Margin && pos.x < map.Width - Margin && pos.y < map.Height - Margin;
    }
}
