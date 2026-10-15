using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Boss odası: köşeleri kırpılmış tek büyük oda, simetrik 2x2 sütunlar (siper), oyuncu altta, boss ve çıkış üstte.
    /// Sütunlar orta sütunun dışında kalır; böylece başlangıç, boss yeri ve çıkış her zaman bağlıdır.
    /// Aynı seed her zaman aynı arenayı üretir.
    /// </summary>
    public static class BossArenaBuilder
    {
        public const int Width = 26;
        public const int Height = 22;
        public const int CornerCut = 3;
        public const int PillarSize = 2;

        /// <summary>Sütun çiftleri için alt ve üst bant (y aralıkları, üst sınır hariç).</summary>
        private static readonly Vector2Int[] PillarBands = { new Vector2Int(5, 9), new Vector2Int(11, 15) };
        private const int PillarMinX = 4;
        private const int PillarMaxX = 9; // hariç

        public static readonly ulong Stream = SeedHash.FromString("boss");

        /// <summary>Run seed'inden boss arenasının seed'i.</summary>
        public static ulong ArenaSeed(ulong runSeed) => SeedHash.Combine(runSeed, Stream);

        public static Vector2Int BossSpawn => new Vector2Int(Width / 2, Height * 2 / 3);

        public static MapData Build(ulong seed)
        {
            var map = new MapData(Width, Height);
            var interior = new RectInt(1, 1, Width - 2, Height - 2);
            map.Fill(interior, CellType.Floor);
            CutCorners(map);

            var rng = new SeededRandom(seed);
            var pairs = rng.Range(1, PillarBands.Length + 1);
            for (var i = 0; i < pairs; i++)
            {
                var band = PillarBands[i];
                var x = rng.Range(PillarMinX, PillarMaxX);
                var y = rng.Range(band.x, band.y);
                PlacePillar(map, x, y);
                PlacePillar(map, Width - PillarSize - x, y); // ayna
            }

            map.Rooms.Add(interior);
            map.Start = new Vector2Int(Width / 2, 2);
            map.Exit = new Vector2Int(Width / 2, Height - 3);
            return map;
        }

        private static void PlacePillar(MapData map, int x, int y) =>
            map.Fill(new RectInt(x, y, PillarSize, PillarSize), CellType.Wall);

        private static void CutCorners(MapData map)
        {
            for (var dx = 0; dx < CornerCut; dx++)
            {
                for (var dy = 0; dx + dy < CornerCut; dy++)
                {
                    map.Set(1 + dx, 1 + dy, CellType.Wall);
                    map.Set(Width - 2 - dx, 1 + dy, CellType.Wall);
                    map.Set(1 + dx, Height - 2 - dy, CellType.Wall);
                    map.Set(Width - 2 - dx, Height - 2 - dy, CellType.Wall);
                }
            }
        }
    }
}
