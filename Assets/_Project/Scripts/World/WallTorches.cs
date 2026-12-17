using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Her bölüm kurulunca odaların üst duvarlarına (altı oda zemini olan duvarlara) meşale asar.
    /// Meşaleler birbirinden en az Spacing hücre uzakta durur; gizli odalara ve süslü duvar yüzlerine (sancak...) konmaz.
    /// Yerleşim harita tohumuna bağlıdır: aynı harita = aynı meşaleler.
    /// </summary>
    public class WallTorches : MonoBehaviour
    {
        public const int DefaultSpacing = 3;
        public static readonly ulong TorchStream = SeedHash.FromString("torches");

        [SerializeField] private DungeonLevel level;
        [SerializeField] private GameObject torchPrefab;
        [SerializeField] private int spacing = DefaultSpacing;

        private readonly List<GameObject> spawned = new List<GameObject>();

        public int Count => spawned.Count;

        public void Configure(DungeonLevel dungeonLevel, GameObject prefab)
        {
            level = dungeonLevel;
            torchPrefab = prefab;
        }

        /// <summary>Bölgenin meşalesi (RegionContent; sonraki bölümden itibaren).</summary>
        public void SetPrefab(GameObject prefab) => torchPrefab = prefab;

        /// <summary>Meşale asılacak duvar hücreleri.</summary>
        public static List<Vector2Int> PickCells(MapData map, ulong mapSeed, int minSpacing = DefaultSpacing)
        {
            var candidates = new List<Vector2Int>();
            for (var y = 1; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var below = new Vector2Int(x, y - 1);
                    // Ocak 2 sıralık tuğla yüze oturur: ince (tek sıralık) duvarlara konmaz.
                    if (map.Get(below) == CellType.Floor && !InSecretRoom(map, below)
                        && DungeonTiling.PieceAt(map, cell) == WallPiece.FaceLower
                        && DungeonTiling.PieceAt(map, cell + Vector2Int.up) == WallPiece.FaceUpper
                        && !DungeonTiling.IsFaceDecorated(map, cell))
                        candidates.Add(cell);
                }
            }

            new SeededRandom(SeedHash.Combine(mapSeed, TorchStream)).Shuffle(candidates);
            var picked = new List<Vector2Int>();
            foreach (var cell in candidates)
            {
                if (picked.TrueForAll(p => Mathf.Max(Mathf.Abs(p.x - cell.x), Mathf.Abs(p.y - cell.y)) >= minSpacing))
                    picked.Add(cell);
            }
            return picked;
        }

        private static bool InSecretRoom(MapData map, Vector2Int cell) =>
            map.SecretRooms.Exists(r => r.Contains(cell));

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

        private void OnLevelBuilt(MapData map)
        {
            Clear();
            if (torchPrefab == null || level.Painter == null)
                return;

            foreach (var cell in PickCells(map, level.Seed, spacing))
            {
                var torch = Instantiate(torchPrefab, level.Painter.CellCenter(cell), Quaternion.identity, transform);
                MobilePerformance.TrimTorch(torch);
                spawned.Add(torch);
            }
        }

        private void Clear()
        {
            foreach (var torch in spawned)
            {
                if (torch == null)
                    continue;
                if (Application.isPlaying)
                    Destroy(torch);
                else
                    DestroyImmediate(torch);
            }
            spawned.Clear();
        }
    }
}
