using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    public enum MapProblem
    {
        StartNotWalkable,
        ExitNotWalkable,
        StartIsExit,
        ExitUnreachable,
        BorderNotWall,
        IsolatedArea,
        RoomOutsideInterior,
        DeadEndNotWalkable,
        SecretRoomInvalid,
    }

    /// <summary>
    /// Üretilen haritanın oynanabilir olduğunu kontrol eder. Sorun yoksa boş liste döner.
    /// </summary>
    public static class MapValidator
    {
        public static List<MapProblem> Validate(MapData map)
        {
            var problems = new List<MapProblem>();

            if (!map.IsWalkable(map.Start))
                problems.Add(MapProblem.StartNotWalkable);
            if (!map.IsWalkable(map.Exit))
                problems.Add(MapProblem.ExitNotWalkable);
            if (map.Start == map.Exit)
                problems.Add(MapProblem.StartIsExit);

            if (!IsBorderAllWall(map))
                problems.Add(MapProblem.BorderNotWall);

            var reached = MapConnectivity.FloodFill(map, map.Start);
            if (!reached[map.Exit.y * map.Width + map.Exit.x])
                problems.Add(MapProblem.ExitUnreachable);
            if (HasUnreachableWalkable(map, reached))
                problems.Add(MapProblem.IsolatedArea);

            foreach (var room in map.Rooms)
            {
                if (room.xMin < 1 || room.yMin < 1 || room.xMax > map.Width - 1 || room.yMax > map.Height - 1)
                {
                    problems.Add(MapProblem.RoomOutsideInterior);
                    break;
                }
            }

            foreach (var deadEnd in map.DeadEnds)
            {
                if (!map.IsWalkable(deadEnd))
                {
                    problems.Add(MapProblem.DeadEndNotWalkable);
                    break;
                }
            }

            if (map.SecretRooms.Count != map.SecretDoors.Count)
            {
                problems.Add(MapProblem.SecretRoomInvalid);
            }
            else
            {
                foreach (var door in map.SecretDoors)
                {
                    if (map.Get(door) != CellType.Door)
                    {
                        problems.Add(MapProblem.SecretRoomInvalid);
                        break;
                    }
                }
            }

            return problems;
        }

        public static bool IsValid(MapData map) => Validate(map).Count == 0;

        private static bool IsBorderAllWall(MapData map)
        {
            for (var x = 0; x < map.Width; x++)
            {
                if (map.Get(x, 0) != CellType.Wall || map.Get(x, map.Height - 1) != CellType.Wall)
                    return false;
            }
            for (var y = 0; y < map.Height; y++)
            {
                if (map.Get(0, y) != CellType.Wall || map.Get(map.Width - 1, y) != CellType.Wall)
                    return false;
            }
            return true;
        }

        private static bool HasUnreachableWalkable(MapData map, bool[] reached)
        {
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    if (map.IsWalkable(new Vector2Int(x, y)) && !reached[y * map.Width + x])
                        return true;
                }
            }
            return false;
        }
    }
}
