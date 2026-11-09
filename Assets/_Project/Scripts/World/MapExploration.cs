using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Haritanın keşfedilen kısmı (M haritası): oyuncu yürüdükçe çevresindeki, görüşü duvarla kesilmeyen hücreler açılır.
    /// Hücreler zemin, duvar ve çukur tilemap'lerinden okunur (zindanda da Sandbox'ta da çalışır). Gizli odalar
    /// (MapTilePainter.IsHidden) duvarları kırılana kadar açılmaz, haritada görünmez. Bölüm yeniden kurulunca sıfırlanır.
    /// </summary>
    public class MapExploration : MonoBehaviour
    {
        public enum MapCell : byte
        {
            Unknown,
            Floor,
            Wall,
            Pit,
        }

        /// <summary>Oyuncunun görüş yarıçapı (hücre) ve tazeleme sıklığı (sn).</summary>
        public const int RevealRadius = 7;
        public const float RefreshSeconds = 0.15f;

        [SerializeField] private Tilemap floor;
        [SerializeField] private Tilemap walls;
        [SerializeField] private Tilemap pits;
        [SerializeField] private MapTilePainter painter;
        [SerializeField] private Transform player;
        [SerializeField] private DungeonLevel level;

        private BoundsInt bounds;
        private bool[] explored = new bool[0];
        private Vector3Int lastCell = new Vector3Int(int.MinValue, 0, 0);
        private float nextRefresh;

        /// <summary>Keşif her değiştiğinde artar (harita görseli yeniden çizilir).</summary>
        public int Version { get; private set; }

        public BoundsInt Bounds => bounds;
        public Transform Player => player;
        public Tilemap Floor => floor;

        public event Action Changed;

        public void Bind(Tilemap floorTiles, Tilemap wallTiles, Tilemap pitTiles, Transform playerTransform,
            MapTilePainter tilePainter = null, DungeonLevel dungeonLevel = null)
        {
            floor = floorTiles;
            walls = wallTiles;
            pits = pitTiles;
            player = playerTransform;
            painter = tilePainter;
            level = dungeonLevel;
            ResetMap();
        }

        /// <summary>Keşfi sıfırlar (yeni bölüm) ve oyuncunun çevresini açar.</summary>
        public void ResetMap()
        {
            bounds = new BoundsInt();
            var first = true;
            foreach (var map in new[] { floor, walls, pits })
            {
                if (map == null)
                    continue;
                map.CompressBounds();
                var b = map.cellBounds;
                if (b.size.x <= 0 || b.size.y <= 0)
                    continue;
                if (first)
                {
                    bounds = b;
                    first = false;
                    continue;
                }
                var min = Vector3Int.Min(bounds.min, b.min);
                var max = Vector3Int.Max(bounds.max, b.max);
                bounds.SetMinMax(new Vector3Int(min.x, min.y, 0), new Vector3Int(max.x, max.y, 1));
            }
            explored = new bool[Mathf.Max(0, bounds.size.x * bounds.size.y)];
            lastCell = new Vector3Int(int.MinValue, 0, 0);
            Version++;
            if (player != null)
                RevealAround(player.position);
            Changed?.Invoke();
        }

        /// <summary>Hücre haritanın içinde mi?</summary>
        public bool Contains(Vector2Int cell) =>
            cell.x >= bounds.xMin && cell.y >= bounds.yMin && cell.x < bounds.xMax && cell.y < bounds.yMax;

        private int Index(Vector2Int cell) => (cell.y - bounds.yMin) * bounds.size.x + (cell.x - bounds.xMin);

        public bool IsExplored(Vector2Int cell) => Contains(cell) && explored[Index(cell)];

        /// <summary>Hücrenin türü (gizli odalar ve keşfedilmemiş hücreler Unknown değil, türleri; keşfi IsExplored söyler).</summary>
        public MapCell TypeOf(Vector2Int cell)
        {
            var position = new Vector3Int(cell.x, cell.y, 0);
            if (walls != null && walls.HasTile(position))
                return MapCell.Wall;
            if (pits != null && pits.HasTile(position))
                return MapCell.Pit;
            if (floor != null && floor.HasTile(position))
                return MapCell.Floor;
            return MapCell.Unknown;
        }

        /// <summary>Haritada görünen tür: keşfedilmediyse ya da gizliyse Unknown.</summary>
        public MapCell VisibleTypeOf(Vector2Int cell) => IsExplored(cell) ? TypeOf(cell) : MapCell.Unknown;

        private bool IsHidden(Vector2Int cell) => painter != null && painter.IsHidden(cell);

        /// <summary>Dünyadaki noktanın kesirli hücre koordinatı (hücre (3,4)'ün ortası = (3.5, 4.5)); küçük harita akıcı kaysın.</summary>
        public Vector2 CellPositionOf(Vector3 world)
        {
            if (floor == null)
                return world;
            var local = floor.WorldToLocal(world);
            var size = floor.layoutGrid != null ? (Vector2)floor.layoutGrid.cellSize : Vector2.one;
            return new Vector2(local.x / size.x, local.y / size.y);
        }

        public Vector2Int CellOf(Vector3 world) => (Vector2Int)(floor != null ? floor.WorldToCell(world) : Vector3Int.FloorToInt(world));

        /// <summary>
        /// Bütün haritayı açar (Kayıp Yadigârlar: harita baştan açık); gizli odalar yine gizli kalır. Yeni açılan sayısı.
        /// </summary>
        public int RevealAll()
        {
            var opened = 0;
            for (var y = bounds.yMin; y < bounds.yMax; y++)
            for (var x = bounds.xMin; x < bounds.xMax; x++)
            {
                var cell = new Vector2Int(x, y);
                if (explored[Index(cell)] || IsHidden(cell) || TypeOf(cell) == MapCell.Unknown)
                    continue;
                explored[Index(cell)] = true;
                opened++;
            }
            if (opened > 0)
            {
                Version++;
                Changed?.Invoke();
            }
            return opened;
        }

        /// <summary>world'ün çevresinde görüşü açık hücreleri keşfeder (duvarlar görülür ama arkası görünmez). Yeni açılan sayısı.</summary>
        public int RevealAround(Vector3 world)
        {
            if (explored.Length == 0)
                return 0;
            var center = CellOf(world);
            var opened = 0;
            for (var dy = -RevealRadius; dy <= RevealRadius; dy++)
            for (var dx = -RevealRadius; dx <= RevealRadius; dx++)
            {
                if (dx * dx + dy * dy > RevealRadius * RevealRadius)
                    continue;
                var cell = new Vector2Int(center.x + dx, center.y + dy);
                if (!Contains(cell) || explored[Index(cell)] || IsHidden(cell) || !InSight(center, cell))
                    continue;
                explored[Index(cell)] = true;
                opened++;
            }
            if (opened > 0)
            {
                Version++;
                Changed?.Invoke();
            }
            return opened;
        }

        /// <summary>from'dan to'ya düz çizgide arada duvar (ya da gizli hücre) yok mu? Hedefin kendisi duvar olabilir.</summary>
        private bool InSight(Vector2Int from, Vector2Int to)
        {
            var x = from.x;
            var y = from.y;
            var dx = Mathf.Abs(to.x - x);
            var dy = -Mathf.Abs(to.y - y);
            var sx = x < to.x ? 1 : -1;
            var sy = y < to.y ? 1 : -1;
            var error = dx + dy;
            while (x != to.x || y != to.y)
            {
                var cell = new Vector2Int(x, y);
                if (cell != from && (TypeOf(cell) == MapCell.Wall || IsHidden(cell)))
                    return false;
                var e2 = 2 * error;
                if (e2 >= dy)
                {
                    error += dy;
                    x += sx;
                }
                if (e2 <= dx)
                {
                    error += dx;
                    y += sy;
                }
            }
            return true;
        }

        private void OnEnable()
        {
            if (level != null)
                level.LevelBuilt += OnLevelBuilt;
        }

        private void OnDisable()
        {
            if (level != null)
                level.LevelBuilt -= OnLevelBuilt;
        }

        private void OnLevelBuilt(Generation.MapData map) => ResetMap();

        private void Update()
        {
            if (player == null || Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            if (explored.Length == 0)
                ResetMap();
            var cell = floor != null ? floor.WorldToCell(player.position) : Vector3Int.zero;
            if (cell == lastCell)
                return;
            lastCell = cell;
            RevealAround(player.position);
        }
    }
}
