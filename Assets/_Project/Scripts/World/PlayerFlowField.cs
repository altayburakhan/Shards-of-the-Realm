using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Oyuncuya doğru akış alanını tutar ve düşmanlara yön verir. Bölüm kurulunca alanı oluşturur,
    /// oyuncu yeni bir hücreye geçtikçe (sadece o zaman) yeniden hesaplar.
    /// </summary>
    public class PlayerFlowField : MonoBehaviour, INavigationProvider
    {
        [SerializeField] private DungeonLevel level;
        [SerializeField] private Transform player;

        private FlowField field;
        private Vector2Int lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);

        public FlowField Field => field;
        public int RecomputeCount { get; private set; }

        public void Configure(DungeonLevel dungeonLevel, Transform playerTransform)
        {
            if (isActiveAndEnabled && level != null)
                level.LevelBuilt -= Rebuild;

            level = dungeonLevel;
            player = playerTransform;

            if (isActiveAndEnabled && level != null)
                level.LevelBuilt += Rebuild;
        }

        /// <summary>Yeni harita için alanı kurar ve oyuncunun şu anki hücresine göre hesaplar.</summary>
        public void Rebuild(MapData map)
        {
            field = map != null ? new FlowField(map) : null;
            lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);
            Refresh();
        }

        public bool TryGetDirection(Vector2 worldPosition, out Vector2 direction)
        {
            direction = Vector2.zero;
            if (field == null || !field.HasTarget)
                return false;

            if (!field.TryGetNextCell(ToCell(worldPosition), out var next))
                return false;

            var toNext = (Vector2)level.Painter.CellCenter(next) - worldPosition;
            if (toNext.sqrMagnitude < 0.0001f)
                return false;

            direction = toNext.normalized;
            return true;
        }

        public bool TryGetSteps(Vector2 worldPosition, out int steps)
        {
            steps = field != null && field.HasTarget ? field.DistanceAt(ToCell(worldPosition)) : -1;
            return steps >= 0;
        }

        private void OnEnable()
        {
            if (level != null)
                level.LevelBuilt += Rebuild;
        }

        private void OnDisable()
        {
            if (level != null)
                level.LevelBuilt -= Rebuild;
        }

        private void FixedUpdate() => Refresh();

        private void Refresh()
        {
            if (field == null || player == null)
                return;

            var cell = ToCell(player.position);
            if (cell == lastPlayerCell || !field.Map.IsWalkable(cell))
                return;

            field.Compute(cell);
            lastPlayerCell = cell;
            RecomputeCount++;
        }

        private Vector2Int ToCell(Vector2 worldPosition)
        {
            var cell = level.Painter.FloorTilemap.WorldToCell(worldPosition);
            return new Vector2Int(cell.x, cell.y);
        }
    }
}
