using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Ana yol boyunca aralıklarla dikdörtgen odalar açar: ya ana yol odanın içinden geçer ya da oda yolun hemen
    /// üstünde/altında durur. Odalar birbirine binmez: aralarında en az RoomGap hücre kaya kalır, böylece her oda ayrı
    /// bir oda gibi görünür. Her oda için birkaç boyut/konum denenir; hiçbiri sığmazsa en az çakışan seçilir (oda sayısı
    /// hep tutar). Her oda, merkezinden ana yola L koridorla bağlanır; kopuk oda olamaz.
    /// </summary>
    public static class RoomPlacer
    {
        /// <summary>İki oda arasında kalan en az kaya kalınlığı (hücre).</summary>
        public const int RoomGap = 2;
        /// <summary>Bir oda için denenen boyut/konum sayısı.</summary>
        public const int Attempts = 64;
        /// <summary>Yolun yanındaki oda ile yol arasında kalan en uzun koridor.</summary>
        private const int MaxSideDistance = 6;

        public static List<RectInt> Place(MapData map, IReadOnlyList<Vector2Int> mainPath, GenerationSettings settings, SeededRandom random)
        {
            var rooms = new List<RectInt>();
            if (settings.roomCount <= 0 || mainPath.Count == 0)
                return rooms;

            var spacing = mainPath.Count / (settings.roomCount + 1);
            var jitter = spacing / 2;

            for (var i = 0; i < settings.roomCount; i++)
            {
                var best = default(RectInt);
                var bestAnchor = default(Vector2Int);
                var bestOverlap = int.MaxValue;
                for (var attempt = 0; attempt < Attempts && bestOverlap > 0; attempt++)
                {
                    var anchorIndex = spacing * (i + 1) + (jitter > 0 ? random.Range(-jitter, jitter + 1) : 0);
                    var anchor = mainPath[Mathf.Clamp(anchorIndex, 0, mainPath.Count - 1)];
                    var width = random.Range(settings.roomMinSize, settings.roomMaxSize + 1);
                    var height = random.Range(settings.roomMinSize, settings.roomMaxSize + 1);
                    var x = anchor.x - random.Range(0, width);
                    // İlk denemeler odayı yolun üstüne koyar (yol içinden geçer), sonrakiler yolun yanına.
                    int y;
                    if (attempt < Attempts / 3)
                        y = anchor.y - random.Range(0, height);
                    else if (random.Chance(0.5f))
                        y = anchor.y + random.Range(2, MaxSideDistance + 1);
                    else
                        y = anchor.y - random.Range(2, MaxSideDistance + 1) - height;

                    var rect = MapCarving.ClampToInterior(map, new RectInt(x, y, width, height));
                    var overlap = Overlap(rect, rooms);
                    if (overlap < bestOverlap)
                    {
                        best = rect;
                        bestAnchor = anchor;
                        bestOverlap = overlap;
                    }
                }

                map.Fill(best, CellType.Floor);
                MapCarving.CarveL(map, MapCarving.Center(best), bestAnchor, CellType.Corridor);
                rooms.Add(best);
            }

            return rooms;
        }

        /// <summary>Odanın, diğer odaların RoomGap kadar genişletilmiş alanlarıyla çakışan hücre sayısı (0 = sığdı).</summary>
        public static int Overlap(RectInt rect, IEnumerable<RectInt> rooms)
        {
            var total = 0;
            foreach (var other in rooms)
            {
                var grown = new RectInt(other.xMin - RoomGap, other.yMin - RoomGap, other.width + 2 * RoomGap, other.height + 2 * RoomGap);
                var w = Mathf.Min(rect.xMax, grown.xMax) - Mathf.Max(rect.xMin, grown.xMin);
                var h = Mathf.Min(rect.yMax, grown.yMax) - Mathf.Max(rect.yMin, grown.yMin);
                if (w > 0 && h > 0)
                    total += w * h;
            }
            return total;
        }
    }
}
