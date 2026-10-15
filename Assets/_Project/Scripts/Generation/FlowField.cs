using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Akış alanı: hedeften (oyuncu) bütün haritaya yürüme mesafesi yayılır; her hücre için hedefe
    /// bir adım yaklaştıran komşu bulunur. Tek hesap bütün düşmanlara yeter.
    /// Çapraz adıma izin verilir ama duvar köşesinden kesilmez (iki yan hücre de boş olmalı).
    /// </summary>
    public class FlowField
    {
        // Sabit sıra: eşit mesafede hep aynı komşu seçilsin (deterministik).
        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1),
        };

        private readonly MapData map;
        private int[] distance;

        public FlowField(MapData map)
        {
            this.map = map;
        }

        public MapData Map => map;
        public Vector2Int Target { get; private set; }
        public bool HasTarget => distance != null;

        /// <summary>Hedef değişince yeniden hesaplanır. Hedef yürünemez bir hücreyse alan boşalır.</summary>
        public void Compute(Vector2Int target)
        {
            Target = target;
            distance = MapConnectivity.WalkDistances(map, target);
        }

        /// <summary>Hedefe yürüme mesafesi; ulaşılamayan / duvar / hesaplanmamış: -1.</summary>
        public int DistanceAt(Vector2Int cell)
        {
            if (distance == null || !map.InBounds(cell))
                return -1;
            return distance[cell.y * map.Width + cell.x];
        }

        /// <summary>
        /// Hedefe bir adım yaklaştıran komşu hücre. Hücre hedefin kendisiyse, ulaşılamıyorsa
        /// veya alan hesaplanmamışsa false.
        /// </summary>
        public bool TryGetNextCell(Vector2Int cell, out Vector2Int next)
        {
            next = cell;
            var current = DistanceAt(cell);
            if (current <= 0)
                return false;

            var best = current;
            foreach (var direction in Directions)
            {
                var candidate = cell + direction;
                var d = DistanceAt(candidate);
                if (d < 0 || d >= best)
                    continue;

                var diagonal = direction.x != 0 && direction.y != 0;
                if (diagonal && (!map.IsWalkable(new Vector2Int(cell.x + direction.x, cell.y)) ||
                                 !map.IsWalkable(new Vector2Int(cell.x, cell.y + direction.y))))
                    continue;

                best = d;
                next = candidate;
            }

            return next != cell;
        }
    }
}
