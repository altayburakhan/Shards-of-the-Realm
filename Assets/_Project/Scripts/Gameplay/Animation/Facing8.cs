using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Animation
{
    /// <summary>
    /// Karakterin baktığı 8 yön. Sıra saat yönünün tersine, doğudan başlar (açı / 45°):
    /// 0 doğu, 1 kuzeydoğu, 2 kuzey, 3 kuzeybatı, 4 batı, 5 güneybatı, 6 güney, 7 güneydoğu.
    /// Kare dosyalarındaki yön adları (PixelLab) Names ile aynı sıradadır.
    /// </summary>
    public static class Facing8
    {
        public const int Count = 8;
        public const int East = 0, NorthEast = 1, North = 2, NorthWest = 3, West = 4, SouthWest = 5, South = 6, SouthEast = 7;

        public static readonly string[] Names =
        {
            "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east",
        };

        /// <summary>Yönü en yakın 8 yönden birine yuvarlar. Sıfır vektör güney (kameraya bakış) sayılır.</summary>
        public static int FromVector(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return South;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var index = Mathf.RoundToInt(angle / 45f);
            return ((index % Count) + Count) % Count;
        }

        /// <summary>diagonals kapalıysa yalnızca 4 ana yön: yatay ağır basarsa doğu/batı (eşitlikte de), değilse kuzey/güney.</summary>
        public static int FromVector(Vector2 direction, bool diagonals)
        {
            if (diagonals || direction.sqrMagnitude < 0.0001f)
                return FromVector(direction);
            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
                return direction.x >= 0f ? East : West;
            return direction.y >= 0f ? North : South;
        }

        /// <summary>Yön sırasıyla dizilmiş karelerden (yön başına eşit sayıda) bir yönün kareleri.</summary>
        public static Sprite[] Slice(Sprite[] allDirections, int direction)
        {
            if (allDirections == null || allDirections.Length < Count)
                return allDirections ?? new Sprite[0];
            var perDirection = allDirections.Length / Count;
            var result = new Sprite[perDirection];
            System.Array.Copy(allDirections, direction * perDirection, result, 0, perDirection);
            return result;
        }

        /// <summary>Her yönün karelerini bir kez ayırır (karşılaştırma için aynı dizi nesneleri kullanılsın).</summary>
        public static Sprite[][] SliceAll(Sprite[] allDirections)
        {
            var result = new Sprite[Count][];
            for (var i = 0; i < Count; i++)
                result[i] = Slice(allDirections, i);
            return result;
        }
    }
}
