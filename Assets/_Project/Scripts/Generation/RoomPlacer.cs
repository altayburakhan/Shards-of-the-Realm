using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Ana yol boyunca aralıklarla dikdörtgen odalar açar.
    /// Her oda, merkezinden ana yola L koridorla bağlanır; kopuk oda olamaz.
    /// </summary>
    public static class RoomPlacer
    {
        public static List<RectInt> Place(MapData map, IReadOnlyList<Vector2Int> mainPath, GenerationSettings settings, SeededRandom random)
        {
            var rooms = new List<RectInt>();
            if (settings.roomCount <= 0 || mainPath.Count == 0)
                return rooms;

            var spacing = mainPath.Count / (settings.roomCount + 1);
            var jitter = spacing / 3;

            for (var i = 0; i < settings.roomCount; i++)
            {
                var anchorIndex = spacing * (i + 1) + (jitter > 0 ? random.Range(-jitter, jitter + 1) : 0);
                var anchor = mainPath[Mathf.Clamp(anchorIndex, 0, mainPath.Count - 1)];

                var width = random.Range(settings.roomMinSize, settings.roomMaxSize + 1);
                var height = random.Range(settings.roomMinSize, settings.roomMaxSize + 1);
                // Oda, bağlantı noktasını içine alacak şekilde rastgele kaydırılır.
                var rect = new RectInt(anchor.x - random.Range(0, width), anchor.y - random.Range(0, height), width, height);
                rect = MapCarving.ClampToInterior(map, rect);

                map.Fill(rect, CellType.Floor);
                MapCarving.CarveL(map, MapCarving.Center(rect), anchor, CellType.Corridor);
                rooms.Add(rect);
            }

            return rooms;
        }
    }
}
