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
    }

    /// <summary>
    /// Ana yoldan ayrılan çıkmaz koridorlar açar; bazılarının ucuna küçük bir oda koyar.
    /// Dal uçları ileride sandık/ganimet yerleşimi için kullanılır.
    /// </summary>
    public static class BranchBuilder
    {
        public const int EndRoomMinSize = 3;
        public const int EndRoomMaxSize = 5;
        private const float KeepDirectionChance = 0.7f;
        /// <summary>Dallar kenara bu kadar yaklaşamaz (uçtaki oda sığsın diye).</summary>
        private const int Margin = 2;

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
                var origin = mainPath[random.Range(skip, mainPath.Count - skip)];
                var direction = random.Chance(0.5f) ? Vector2Int.up : Vector2Int.down;
                var length = random.Range(settings.branchMinLength, settings.branchMaxLength + 1);

                var pos = origin;
                for (var step = 0; step < length; step++)
                {
                    if (!random.Chance(KeepDirectionChance))
                        direction = Turn(direction, random);

                    var next = pos + direction;
                    if (!IsInsideMargin(map, next))
                    {
                        direction = -direction;
                        next = pos + direction;
                        if (!IsInsideMargin(map, next))
                            break;
                    }

                    pos = next;
                    if (map.Get(pos) == CellType.Wall)
                        map.Set(pos, CellType.Corridor);
                }

                var branch = new Branch { Origin = origin, End = pos };
                if (random.Chance(settings.branchRoomChance))
                    branch.Room = PlaceEndRoom(map, pos, random);

                branches.Add(branch);
            }

            return branches;
        }

        private static RectInt PlaceEndRoom(MapData map, Vector2Int end, SeededRandom random)
        {
            var width = random.Range(EndRoomMinSize, EndRoomMaxSize + 1);
            var height = random.Range(EndRoomMinSize, EndRoomMaxSize + 1);
            var rect = MapCarving.ClampToInterior(map, new RectInt(end.x - width / 2, end.y - height / 2, width, height));

            map.Fill(rect, CellType.Floor);
            MapCarving.CarveL(map, MapCarving.Center(rect), end, CellType.Corridor);
            return rect;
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
