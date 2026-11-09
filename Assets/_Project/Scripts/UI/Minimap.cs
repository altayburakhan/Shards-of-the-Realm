using System;
using System.Collections.Generic;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD'daki küçük harita (SHA-61): sağ alttaki menü şeridinin üstünde, oyuncunun çevresindeki Radius hücreyi gösterir.
    /// Büyük haritayla (GameMenu, M) aynı keşif bilgisini ve renkleri kullanır: görülmemiş yer boş kalır. Ortada oyuncu,
    /// pencerenin içindeyse çıkış, Ölüm Meleği ve yadigârlar kendi renklerinde. RefreshSeconds'ta bir yeniden çizilir.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        /// <summary>Oyuncudan her yöne gösterilen hücre sayısı.</summary>
        public const int Radius = 10;
        public const float RefreshSeconds = 0.15f;
        /// <summary>İşaretler (FindObjectsByType) daha seyrek toplanır.</summary>
        public const float MarkerSeconds = 0.5f;

        private static readonly Color32 Empty = new Color32(10, 8, 16, 210);

        private Func<MapExploration> explorationSource;
        private MapExploration exploration;
        private RawImage image;
        private Texture2D texture;
        private Func<List<(Vector3 position, Color color, bool needsExplored)>> markerSource;
        private readonly List<(Vector3 position, Color color, bool needsExplored)> markers =
            new List<(Vector3 position, Color color, bool needsExplored)>();
        private Color32[] pixels;
        private float nextRefresh;
        private float nextMarkers;

        public int Size => 2 * Radius + 1;

        public void Bind(Func<MapExploration> mapExploration, RawImage target,
            Func<List<(Vector3 position, Color color, bool needsExplored)>> markerProvider)
        {
            explorationSource = mapExploration;
            image = target;
            markerSource = markerProvider;
            texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            pixels = new Color32[Size * Size];
            image.texture = texture;
        }

        private void Update()
        {
            if (image == null || texture == null)
                return;
            exploration = explorationSource?.Invoke();
            var ready = exploration != null && exploration.Player != null && exploration.Bounds.size.x > 0;
            image.enabled = ready;
            if (!ready)
                return;
            var now = Time.unscaledTime;
            if (now >= nextMarkers)
            {
                nextMarkers = now + MarkerSeconds;
                markers.Clear();
                var found = markerSource?.Invoke();
                if (found != null)
                    markers.AddRange(found);
            }
            if (now < nextRefresh)
                return;
            nextRefresh = now + RefreshSeconds;
            Draw();
        }

        private void Draw()
        {
            var center = exploration.CellOf(exploration.Player.position);
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var cell = new Vector2Int(center.x - Radius + x, center.y - Radius + y);
                pixels[y * Size + x] = exploration.VisibleTypeOf(cell) switch
                {
                    MapExploration.MapCell.Floor => GameMenu.FloorColor,
                    MapExploration.MapCell.Wall => GameMenu.WallColor,
                    MapExploration.MapCell.Pit => GameMenu.PitColor,
                    _ => Empty,
                };
            }
            foreach (var (position, color, needsExplored) in markers)
            {
                var cell = exploration.CellOf(position);
                if (needsExplored && !exploration.IsExplored(cell))
                    continue;
                Paint(cell - center, color);
            }
            Paint(Vector2Int.zero, GameMenu.PlayerColor);
            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private void Paint(Vector2Int offset, Color color)
        {
            var x = offset.x + Radius;
            var y = offset.y + Radius;
            if (x < 0 || y < 0 || x >= Size || y >= Size)
                return;
            pixels[y * Size + x] = color;
        }

        private void OnDestroy()
        {
            if (texture != null)
                Destroy(texture);
        }
    }
}
