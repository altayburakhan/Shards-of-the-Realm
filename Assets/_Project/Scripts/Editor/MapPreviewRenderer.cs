using System.Collections.Generic;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// MapData'yı her hücresi bir piksel olan bir resme çevirir (editör önizlemesi için).
    /// </summary>
    public static class MapPreviewRenderer
    {
        public static readonly Color32 WallColor = new Color32(40, 34, 44, 255);
        public static readonly Color32 FloorColor = new Color32(222, 196, 150, 255);
        public static readonly Color32 CorridorColor = new Color32(196, 132, 74, 255);
        public static readonly Color32 DoorColor = new Color32(120, 72, 40, 255);
        public static readonly Color32 PitColor = new Color32(10, 8, 14, 255);
        public static readonly Color32 StartColor = new Color32(70, 200, 90, 255);
        public static readonly Color32 ExitColor = new Color32(220, 60, 60, 255);
        public static readonly Color32 DeadEndColor = new Color32(250, 210, 60, 255);

        public static Color32 ColorFor(CellType type)
        {
            switch (type)
            {
                case CellType.Floor: return FloorColor;
                case CellType.Corridor: return CorridorColor;
                case CellType.Door: return DoorColor;
                case CellType.Pit: return PitColor;
                default: return WallColor;
            }
        }

        /// <summary>Başlangıç, çıkış ve çıkmaz uçlar hücre türünün rengini ezer.</summary>
        public static Color32 ColorAt(MapData map, Vector2Int pos, ICollection<Vector2Int> deadEnds = null)
        {
            if (pos == map.Start)
                return StartColor;
            if (pos == map.Exit)
                return ExitColor;
            if ((deadEnds ?? map.DeadEnds).Contains(pos))
                return DeadEndColor;
            return ColorFor(map.Get(pos));
        }

        /// <summary>Yeni bir doku oluşturur; çağıran, işi bitince Object.DestroyImmediate ile silmelidir.</summary>
        public static Texture2D Render(MapData map)
        {
            var deadEnds = new HashSet<Vector2Int>(map.DeadEnds);
            var pixels = new Color32[map.Width * map.Height];

            // Texture2D'de de (0,0) sol alttadır; harita ile aynı yön.
            for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                    pixels[y * map.Width + x] = ColorAt(map, new Vector2Int(x, y), deadEnds);

            var texture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }
    }
}
