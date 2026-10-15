using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Başlangıçtan (sol) çıkışa (sağ) kıvrımlı ana yolu çizer.
    /// Yürüyüş asla sola dönmez; her düz adım çıkışa yaklaştırdığı için yol her zaman çıkışa varır.
    /// </summary>
    public static class MainPathBuilder
    {
        /// <summary>Haritayı oyar, Start/Exit'i ayarlar ve yolun merkez hücrelerini döner.</summary>
        public static List<Vector2Int> Build(MapData map, GenerationSettings settings, SeededRandom random)
        {
            var margin = settings.EdgeMargin;
            var minY = margin;
            var maxY = map.Height - 1 - margin;

            var start = new Vector2Int(margin, random.Range(minY, maxY + 1));
            var exit = new Vector2Int(map.Width - 1 - margin, random.Range(minY, maxY + 1));

            var path = new List<Vector2Int> { start };
            var pos = start;
            // Güvenlik sınırı: sapma çok yüksek olsa bile sonsuza kadar yürümesin.
            var wanderBudget = map.Width * map.Height;

            while (pos != exit)
            {
                Vector2Int step;
                if (wanderBudget > 0 && random.Chance(settings.mainPathWander))
                {
                    wanderBudget--;
                    step = random.Chance(0.5f) ? Vector2Int.up : Vector2Int.down;
                    var next = pos + step;
                    if (next.y < minY || next.y > maxY)
                        step = -step;
                }
                else
                {
                    var dx = System.Math.Sign(exit.x - pos.x);
                    var dy = System.Math.Sign(exit.y - pos.y);
                    var moveX = dx != 0 && (dy == 0 || random.Chance(0.5f));
                    step = moveX ? new Vector2Int(dx, 0) : new Vector2Int(0, dy);
                }

                pos += step;
                path.Add(pos);
            }

            foreach (var cell in path)
                MapCarving.Carve(map, cell, settings.mainPathWidth, CellType.Corridor);

            map.Start = start;
            map.Exit = exit;
            return path;
        }
    }
}
