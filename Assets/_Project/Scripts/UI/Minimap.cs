using System;
using System.Collections.Generic;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// HUD'daki küçük harita (SHA-61): sol üstte, oyuncunun çevresindeki Radius hücreyi gösterir. Büyük haritayla
    /// (GameMenu, M) aynı keşif bilgisini ve renkleri kullanır: görülmemiş yer boş kalır. Pencereye girince çıkış,
    /// Ölüm Meleği ve yadigârlar kendi renklerinde.
    /// Akıcı kayma: doku pencereden her yöne bir hücre geniş çizilir (Size + 2); her karede oyuncunun kesirli konumuna
    /// göre uvRect kaydırılır, oyuncu noktası (ayrı bir Image) hep ortada durur. Doku, oyuncu hücre değiştirince ya da
    /// RefreshSeconds'ta bir (yeni keşif) yeniden çizilir.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        /// <summary>Oyuncudan her yöne gösterilen hücre sayısı.</summary>
        public const int Radius = 10;
        public const float RefreshSeconds = 0.15f;
        /// <summary>İşaretler (FindObjectsByType) daha seyrek toplanır.</summary>
        public const float MarkerSeconds = 0.5f;
        /// <summary>Ortadaki oyuncu noktasının kenarı (canvas birimi; bir hücreden biraz büyük).</summary>
        public const float PlayerDotSize = 4f;

        /// <summary>Görülmemiş yer saydam: harita arka plansız durur.</summary>
        private static readonly Color32 Empty = new Color32(0, 0, 0, 0);

        private Func<MapExploration> explorationSource;
        private MapExploration exploration;
        private RawImage image;
        private Image playerDot;
        private Texture2D texture;
        private Func<List<(Vector3 position, Color color, bool needsExplored)>> markerSource;
        private readonly List<(Vector3 position, Color color, bool needsExplored)> markers =
            new List<(Vector3 position, Color color, bool needsExplored)>();
        private Color32[] pixels;
        private Vector2Int drawnCenter;
        private bool drawn;
        private float nextRefresh;
        private float nextMarkers;

        /// <summary>Görünen pencerenin hücre sayısı (bir kenar).</summary>
        public static int Window => 2 * Radius + 1;
        /// <summary>Çizilen dokunun hücre sayısı: pencere + her yöne bir hücre (kayarken kenar boş kalmasın).</summary>
        public static int TextureSize => Window + 2;

        public void Bind(Func<MapExploration> mapExploration, RawImage target,
            Func<List<(Vector3 position, Color color, bool needsExplored)>> markerProvider)
        {
            explorationSource = mapExploration;
            image = target;
            markerSource = markerProvider;
            texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            pixels = new Color32[TextureSize * TextureSize];
            image.texture = texture;

            playerDot = HudFactory.Fill(image.rectTransform, "Player", GameMenu.PlayerColor);
            var dot = playerDot.rectTransform;
            dot.anchorMin = dot.anchorMax = dot.pivot = new Vector2(0.5f, 0.5f);
            dot.anchoredPosition = Vector2.zero;
            dot.sizeDelta = Vector2.one * PlayerDotSize;
            playerDot.raycastTarget = false;
        }

        /// <summary>
        /// Pencerenin dokudaki yeri: kesirli oyuncu konumu pencerenin ortasında. textureOrigin dokunun sol alt hücresi.
        /// </summary>
        public static Rect UvFor(Vector2 playerCellPosition, Vector2Int textureOrigin)
        {
            var left = playerCellPosition.x - Window * 0.5f - textureOrigin.x;
            var bottom = playerCellPosition.y - Window * 0.5f - textureOrigin.y;
            return new Rect(left / TextureSize, bottom / TextureSize, (float)Window / TextureSize, (float)Window / TextureSize);
        }

        private void Update()
        {
            if (image == null || texture == null)
                return;
            exploration = explorationSource?.Invoke();
            var ready = exploration != null && exploration.Player != null && exploration.Bounds.size.x > 0;
            image.enabled = ready;
            if (playerDot != null)
                playerDot.enabled = ready;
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

            var position = exploration.CellPositionOf(exploration.Player.position);
            var center = exploration.CellOf(exploration.Player.position);
            if (!drawn || center != drawnCenter || now >= nextRefresh)
            {
                nextRefresh = now + RefreshSeconds;
                Draw(center);
            }
            image.uvRect = UvFor(position, Origin(drawnCenter));
        }

        /// <summary>Dokunun sol alt hücresi (oyuncu hücresinden Radius + 1 geride).</summary>
        private static Vector2Int Origin(Vector2Int center) => center - Vector2Int.one * (Radius + 1);

        private void Draw(Vector2Int center)
        {
            drawn = true;
            drawnCenter = center;
            var origin = Origin(center);
            for (var y = 0; y < TextureSize; y++)
            for (var x = 0; x < TextureSize; x++)
            {
                var cell = new Vector2Int(origin.x + x, origin.y + y);
                pixels[y * TextureSize + x] = exploration.VisibleTypeOf(cell) switch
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
                var x = cell.x - origin.x;
                var y = cell.y - origin.y;
                if (x >= 0 && y >= 0 && x < TextureSize && y < TextureSize)
                    pixels[y * TextureSize + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private void OnDestroy()
        {
            if (texture != null)
                Destroy(texture);
        }
    }
}
