using System;
using System.Collections.Generic;
using System.Text;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    public enum CellType : byte
    {
        Wall = 0,
        Floor = 1,
        Corridor = 2,
        Door = 3,
        /// <summary>Çukur: üstünde yürünmez sayılır (düşmanlar kaçınır), içine düşen ölür.</summary>
        Pit = 4,
    }

    /// <summary>
    /// Üretilen haritanın verisi: hücre türleri, başlangıç ve çıkış.
    /// Unity sahnesinden bağımsızdır; Tilemap'e çizim ayrı yapılır.
    /// Koordinatlar: (0,0) sol alt, x sağa, y yukarı (Tilemap ile aynı).
    /// </summary>
    public class MapData
    {
        public const int MinSize = 3;

        private static readonly Vector2Int[] Directions4 =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left,
        };

        private readonly CellType[] cells;
        private Vector2Int start;
        private Vector2Int exit;

        public MapData(int width, int height)
        {
            if (width < MinSize || height < MinSize)
                throw new ArgumentOutOfRangeException(nameof(width), $"Harita en az {MinSize}x{MinSize} olmalı ({width}x{height})");

            Width = width;
            Height = height;
            cells = new CellType[width * height];
        }

        public int Width { get; }
        public int Height { get; }

        /// <summary>Üreticinin açtığı odalar (ana yol odaları + dal sonu odaları).</summary>
        public List<RectInt> Rooms { get; } = new List<RectInt>();

        /// <summary>Çıkmaz koridor uçları; sandık/ganimet için iyi yerler.</summary>
        public List<Vector2Int> DeadEnds { get; } = new List<Vector2Int>();

        /// <summary>Gizli odalar (Gizem); SecretDoors ile aynı sırada.</summary>
        public List<RectInt> SecretRooms { get; } = new List<RectInt>();

        /// <summary>Gizli odaların kapı hücreleri (Door). Sahnede kırılabilir duvarla kapatılır.</summary>
        public List<Vector2Int> SecretDoors { get; } = new List<Vector2Int>();

        public Vector2Int Start
        {
            get => start;
            set => start = RequireInBounds(value);
        }

        public Vector2Int Exit
        {
            get => exit;
            set => exit = RequireInBounds(value);
        }

        public bool InBounds(Vector2Int pos) => pos.x >= 0 && pos.y >= 0 && pos.x < Width && pos.y < Height;

        /// <summary>Kenardaki hücreler her zaman duvar kalmalı (oyuncu haritadan çıkamasın).</summary>
        public bool IsInterior(Vector2Int pos) => pos.x > 0 && pos.y > 0 && pos.x < Width - 1 && pos.y < Height - 1;

        /// <summary>Harita dışı her zaman Wall döner; komşu kontrollerinde sınır kontrolü gerekmez.</summary>
        public CellType Get(Vector2Int pos) => InBounds(pos) ? cells[Index(pos)] : CellType.Wall;

        public CellType Get(int x, int y) => Get(new Vector2Int(x, y));

        public void Set(Vector2Int pos, CellType type) => cells[Index(RequireInBounds(pos))] = type;

        public void Set(int x, int y, CellType type) => Set(new Vector2Int(x, y), type);

        public static bool IsWalkableType(CellType type) => type != CellType.Wall && type != CellType.Pit;

        public bool IsWalkable(Vector2Int pos) => IsWalkableType(Get(pos));

        /// <summary>
        /// Yürünebilir bir hücreye (çaprazlar dahil) komşu olan duvar. Sadece bunlar çizilir;
        /// derindeki kaya boş bırakılır. Çaprazlar sayılır ki oda köşelerinde boşluk kalmasın.
        /// </summary>
        public bool IsEdgeWall(Vector2Int pos)
        {
            if (!InBounds(pos) || Get(pos) != CellType.Wall)
                return false;

            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if ((dx != 0 || dy != 0) && IsWalkable(new Vector2Int(pos.x + dx, pos.y + dy)))
                        return true;
                }
            }
            return false;
        }

        /// <summary>Dikdörtgeni doldurur; harita dışına taşan kısım yok sayılır.</summary>
        public void Fill(RectInt rect, CellType type)
        {
            var xMin = Mathf.Max(0, rect.xMin);
            var yMin = Mathf.Max(0, rect.yMin);
            var xMax = Mathf.Min(Width, rect.xMax);
            var yMax = Mathf.Min(Height, rect.yMax);

            for (var y = yMin; y < yMax; y++)
                for (var x = xMin; x < xMax; x++)
                    cells[y * Width + x] = type;
        }

        public int Count(CellType type)
        {
            var count = 0;
            foreach (var cell in cells)
            {
                if (cell == type)
                    count++;
            }
            return count;
        }

        public int CountWalkable() => cells.Length - Count(CellType.Wall) - Count(CellType.Pit);

        /// <summary>
        /// Verilen hücreleri kaya yapılmış bir kopya (ör. kırılmamış gizli odalar çizilirken). Başlangıç, çıkış ve
        /// listeler aynen taşınır; asıl harita değişmez.
        /// </summary>
        public MapData WithWalls(IEnumerable<Vector2Int> wallCells)
        {
            var copy = new MapData(Width, Height) { start = start, exit = exit };
            Array.Copy(cells, copy.cells, cells.Length);
            copy.Rooms.AddRange(Rooms);
            copy.DeadEnds.AddRange(DeadEnds);
            copy.SecretRooms.AddRange(SecretRooms);
            copy.SecretDoors.AddRange(SecretDoors);
            foreach (var cell in wallCells)
            {
                if (InBounds(cell))
                    copy.cells[Index(cell)] = CellType.Wall;
            }
            return copy;
        }

        /// <summary>index'inci gizli odanın kapısı ve oda hücreleri.</summary>
        public IEnumerable<Vector2Int> SecretCells(int index)
        {
            yield return SecretDoors[index];
            var room = SecretRooms[index];
            for (var y = room.yMin; y < room.yMax; y++)
                for (var x = room.xMin; x < room.xMax; x++)
                    yield return new Vector2Int(x, y);
        }

        /// <summary>Harita içindeki 4 yönlü komşuları results listesine yazar (liste önce temizlenir).</summary>
        public void GetNeighbors4(Vector2Int pos, List<Vector2Int> results)
        {
            results.Clear();
            foreach (var dir in Directions4)
            {
                var next = pos + dir;
                if (InBounds(next))
                    results.Add(next);
            }
        }

        /// <summary>
        /// Haritanın parmak izi: boyut, tüm hücreler, başlangıç ve çıkış.
        /// Aynı harita her zaman aynı sayıyı verir; tek hücre değişse bile sayı değişir.
        /// </summary>
        public ulong ComputeHash()
        {
            var hash = SeedHash.Combine((ulong)Width, (ulong)Height);
            foreach (var cell in cells)
                hash = SeedHash.Combine(hash, (ulong)cell);

            return SeedHash.Combine(hash, (ulong)start.x, (ulong)start.y, (ulong)exit.x, (ulong)exit.y);
        }

        /// <summary>
        /// Hata ayıklama için metin çıktısı. Üst satır en büyük y'dir (ekrandaki gibi).
        /// # duvar, . zemin, , koridor, + kapı, S başlangıç, E çıkış
        /// </summary>
        public string ToAscii()
        {
            var builder = new StringBuilder((Width + 1) * Height);
            for (var y = Height - 1; y >= 0; y--)
            {
                for (var x = 0; x < Width; x++)
                {
                    var pos = new Vector2Int(x, y);
                    builder.Append(pos == start ? 'S' : pos == exit ? 'E' : Symbol(Get(pos)));
                }
                if (y > 0)
                    builder.Append('\n');
            }
            return builder.ToString();
        }

        private static char Symbol(CellType type)
        {
            switch (type)
            {
                case CellType.Floor: return '.';
                case CellType.Corridor: return ',';
                case CellType.Door: return '+';
                case CellType.Pit: return 'O';
                default: return '#';
            }
        }

        private int Index(Vector2Int pos) => pos.y * Width + pos.x;

        private Vector2Int RequireInBounds(Vector2Int pos)
        {
            if (!InBounds(pos))
                throw new ArgumentOutOfRangeException(nameof(pos), $"{pos} harita dışında ({Width}x{Height})");
            return pos;
        }
    }
}
