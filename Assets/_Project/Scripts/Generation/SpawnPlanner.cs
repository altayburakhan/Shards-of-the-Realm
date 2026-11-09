using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Generation
{
    public enum SpawnKind
    {
        Enemy,
        Chest,
        Trap,
        /// <summary>Yerde duran, üstünden geçince alınan parşömen.</summary>
        Scroll,
    }

    /// <summary>Haritada bir hücreye konacak bir nesne.</summary>
    public struct SpawnPoint
    {
        public SpawnKind Kind;
        public Vector2Int Cell;
        /// <summary>Düşman türü sırası (0 = ilk tür). Sahne tarafı kendi listesine göre yorumlar.</summary>
        public int Variant;
        /// <summary>Elit düşmanın elementi (elit değilse None).</summary>
        public EliteElement Element;
        public bool Elite => Element != EliteElement.None;
        /// <summary>Bir sandığı koruyan düşman (Korunan Hazine).</summary>
        public bool Guard;
        /// <summary>Görünmez, kılıçla açılan sandık (Saklı Zenginlik).</summary>
        public bool Hidden;
    }

    public class SpawnPlan
    {
        public List<SpawnPoint> Points { get; } = new List<SpawnPoint>();

        public int Count(SpawnKind kind)
        {
            var count = 0;
            foreach (var point in Points)
            {
                if (point.Kind == kind)
                    count++;
            }
            return count;
        }

        public IEnumerable<SpawnPoint> OfKind(SpawnKind kind)
        {
            foreach (var point in Points)
            {
                if (point.Kind == kind)
                    yield return point;
            }
        }
    }

    /// <summary>
    /// Haritaya düşman, sandık ve tuzak yerleşimini planlar (sahneye bir şey koymaz).
    /// Kurallar: başlangıca yürüme mesafesiyle SafeDistance'tan yakın düşman yok; hiçbir şey duvara,
    /// başlangıca, çıkışa veya başka bir nesnenin üstüne konmaz. Her bölümde 1 sandık kesin (gizli oda sandıkları
    /// ayrı); chestChance 2. sandığın olasılığıdır. Sandıklar önce çıkmaz uçlara, yoksa odaların ortasına.
    /// </summary>
    public static class SpawnPlanner
    {
        /// <summary>Başlangıçtan yürüyerek bu kadar adımdan yakın düşman konmaz.</summary>
        public const int SafeDistance = 6;
        /// <summary>Tuzaklar başlangıca bundan yakın olmaz.</summary>
        public const int TrapSafeDistance = 3;
        /// <summary>Normal koşullarda bölümdeki sandık sayısı (gizli oda sandıkları hariç).</summary>
        public const int GuaranteedChests = 1;
        /// <summary>Her bölümde bir düşmanın elit olma olasılığı (Resources/EnemyBalance.asset).</summary>
        public static float BaseEliteChance => EnemyBalance.Current.eliteChance;
        /// <summary>Tehlikeli Gizem etkinken bir düşmanın elit olma olasılığı.</summary>
        public const float EliteChance = 0.2f;
        public const int EliteElementCount = 4;
        public const int MinGroundScrolls = 1;
        public const int MaxGroundScrolls = 2;
        public const int DefaultEnemyVariants = 2;

        public static readonly ulong SpawnStream = SeedHash.FromString("spawn");

        private static readonly Vector2Int[] Neighbors8 =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1),
        };

        /// <summary>Harita seed'inden türetilen kendi rastgele akışıyla planlar.</summary>
        /// <param name="variantWeights">Düşman türlerinin çıkma ağırlıkları (Variant sırasıyla; 0 = çıkmaz). Boşsa türler eşit olasılıklı.</param>
        public static SpawnPlan Plan(MapData map, ulong mapSeed, GenerationSettings settings,
            IReadOnlyList<ScrollSynergy> activeSynergies = null, int enemyVariants = DefaultEnemyVariants,
            IReadOnlyList<float> variantWeights = null, float minEliteChance = 0f) =>
            Plan(map, settings, activeSynergies, new SeededRandom(SeedHash.Combine(mapSeed, SpawnStream)), enemyVariants,
                variantWeights, minEliteChance);

        public static SpawnPlan Plan(MapData map, GenerationSettings settings, IReadOnlyList<ScrollSynergy> activeSynergies,
            SeededRandom random, int enemyVariants = DefaultEnemyVariants, IReadOnlyList<float> variantWeights = null,
            float minEliteChance = 0f)
        {
            settings = settings?.Clone() ?? new GenerationSettings();
            settings.Validate();
            var variants = new VariantPicker(Mathf.Max(1, enemyVariants), variantWeights);

            var plan = new SpawnPlan();
            var distance = WalkDistances(map, map.Start);
            var occupied = new HashSet<Vector2Int> { map.Start, map.Exit };
            // Gizli odalara ve kapılarına düşman/tuzak konmaz (sandık hariç; o aşağıda garanti konur).
            var secret = SecretCells(map);

            var guarded = HasFeature(activeSynergies, SynergyFeature.GuardedChests);
            var elite = HasFeature(activeSynergies, SynergyFeature.EliteEnemies);
            var hiddenChest = HasFeature(activeSynergies, SynergyFeature.HiddenChest);

            PlaceSecretChests(map, plan, occupied);
            occupied.UnionWith(secret);
            PlaceChests(map, settings, random, plan, occupied);
            PlaceEnemies(map, settings, random, plan, occupied, distance, variants);
            // Korunan Hazine: sandıkların muhafızlarını (elit, sandık kilidi) SpawnDirector koyar.
            PlaceTraps(map, settings, random, plan, occupied, distance);
            // En sonda: önceki yerleşimlerin rastgele akışı değişmesin.
            PlaceScrolls(map, random, plan, occupied, distance);
            if (hiddenChest)
                PlaceHiddenChest(map, random, plan, occupied, distance);
            // minEliteChance: bölüm kuralı (Dev Avı'nda hepsi elit).
            AssignElites(plan, random, Mathf.Max(elite ? EliteChance : BaseEliteChance, minEliteChance));

            return plan;
        }

        /// <summary>Her düşman chance olasılıkla elit olur; elementi dördünden biri (eşit olasılıklı).</summary>
        private static void AssignElites(SpawnPlan plan, SeededRandom random, float chance)
        {
            for (var i = 0; i < plan.Points.Count; i++)
            {
                var point = plan.Points[i];
                if (point.Kind != SpawnKind.Enemy || !random.Chance(chance))
                    continue;
                point.Element = (EliteElement)(1 + random.Range(0, EliteElementCount));
                plan.Points[i] = point;
            }
        }

        /// <summary>Başlangıçtan her hücreye yürüme mesafesi (adım). Ulaşılamayan / duvar: -1.</summary>
        public static int[] WalkDistances(MapData map, Vector2Int from) => MapConnectivity.WalkDistances(map, from);

        /// <summary>Her gizli odanın ortasına garanti sandık.</summary>
        private static void PlaceSecretChests(MapData map, SpawnPlan plan, HashSet<Vector2Int> occupied)
        {
            foreach (var room in map.SecretRooms)
                TryAdd(map, plan, occupied, new SpawnPoint { Kind = SpawnKind.Chest, Cell = MapCarving.Center(room) });
        }

        private static HashSet<Vector2Int> SecretCells(MapData map)
        {
            var cells = new HashSet<Vector2Int>(map.SecretDoors);
            foreach (var room in map.SecretRooms)
            {
                foreach (var cell in room.allPositionsWithin)
                    cells.Add(cell);
            }
            return cells;
        }

        /// <summary>Bölümün sandık sayısı: 1 kesin, chestChance olasılıkla 1 tane daha.</summary>
        public static int ChestCount(GenerationSettings settings, SeededRandom random) =>
            GuaranteedChests + (random.Chance(settings.chestChance) ? 1 : 0);

        private static void PlaceChests(MapData map, GenerationSettings settings, SeededRandom random,
            SpawnPlan plan, HashSet<Vector2Int> occupied)
        {
            var count = ChestCount(settings, random);
            // Yerler karışık sırayla denenir: önce çıkmaz uçlar (keşfe ödül), sonra odaların ortası.
            var deadEnds = new List<Vector2Int>(map.DeadEnds);
            random.Shuffle(deadEnds);
            var rooms = new List<Vector2Int>();
            foreach (var room in map.Rooms)
                rooms.Add(MapCarving.Center(room));
            random.Shuffle(rooms);

            deadEnds.AddRange(rooms);
            var placed = 0;
            foreach (var cell in deadEnds)
            {
                if (placed >= count)
                    break;
                if (TryAdd(map, plan, occupied, new SpawnPoint { Kind = SpawnKind.Chest, Cell = cell }))
                    placed++;
            }
        }

        /// <summary>
        /// Düşmanlar: sayı yoğunluktan (enemyDensity). Çoğu packMinSize-packMaxSize kişilik sürüler hâlinde, önce
        /// odalara (oda zemini), odalar dolarsa koridorlara; sürü ortaları birbirinden en az packSpacing uzak, üyeler
        /// ortanın çevresine, mümkünse birbirine bitişik olmadan. loneEnemyShare kadarı koridorlarda tek başına. Kural
        /// her düşmanda aynı: başlangıca SafeDistance'tan yakın değil, dolu hücreye konmaz.
        /// </summary>
        private static void PlaceEnemies(MapData map, GenerationSettings settings, SeededRandom random, SpawnPlan plan,
            HashSet<Vector2Int> occupied, int[] distance, VariantPicker variants)
        {
            var target = Mathf.RoundToInt(map.CountWalkable() * settings.enemyDensity / 100f);
            if (target <= 0)
                return;

            bool Safe(Vector2Int cell) =>
                map.InBounds(cell) && distance[cell.y * map.Width + cell.x] >= SafeDistance && !occupied.Contains(cell) &&
                map.IsWalkable(cell);

            var roomCells = new List<Vector2Int>();
            var corridorCells = new List<Vector2Int>();
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!Safe(cell))
                        continue;
                    (map.Get(cell) == CellType.Floor ? roomCells : corridorCells).Add(cell);
                }
            }
            random.Shuffle(roomCells);
            random.Shuffle(corridorCells);

            var lone = Mathf.Min(target, Mathf.RoundToInt(target * settings.loneEnemyShare));
            var placed = 0;
            var centers = new List<Vector2Int>();
            var packTarget = target - lone;

            bool TryPack(Vector2Int center)
            {
                if (placed >= packTarget || !Safe(center) || TooClose(center, centers, settings.packSpacing))
                    return false;
                var size = Mathf.Min(packTarget - placed, random.Range(settings.packMinSize, settings.packMaxSize + 1));
                var members = PackCells(center, size, Safe, random);
                if (members.Count == 0)
                    return false;
                centers.Add(center);
                foreach (var cell in members)
                {
                    if (TryAdd(map, plan, occupied, Enemy(cell, random, variants, false)))
                        placed++;
                }
                return true;
            }

            // Odalara sırayla: her turda her odaya bir sürü (sığdıkça), böylece hiçbir oda boş ya da tıka basa kalmaz.
            var rooms = new List<List<Vector2Int>>();
            foreach (var rect in map.Rooms)
            {
                var cells = roomCells.FindAll(rect.Contains);
                if (cells.Count > 0)
                    rooms.Add(cells);
            }
            random.Shuffle(rooms);
            var progress = true;
            while (placed < packTarget && progress)
            {
                progress = false;
                foreach (var cells in rooms)
                {
                    foreach (var center in cells)
                    {
                        if (TryPack(center))
                        {
                            progress = true;
                            break;
                        }
                    }
                }
            }
            // Odalar dolduysa kalan sürüler odaların dışındaki zeminlere ve koridorlara.
            foreach (var center in Concat(roomCells, corridorCells))
            {
                if (placed >= packTarget)
                    break;
                TryPack(center);
            }

            // Tek başına dolaşanlar koridorlarda (yer kalmadıysa odalarda); sürüler yer bulamadıysa kalanlar da buraya.
            foreach (var cell in Concat(corridorCells, roomCells))
            {
                if (placed >= target)
                    break;
                if (Safe(cell) && TryAdd(map, plan, occupied, Enemy(cell, random, variants, false)))
                    placed++;
            }
        }

        /// <summary>Sürünün yarıçapı: üyeler ortadan en çok bu kadar hücre uzakta.</summary>
        public const int PackRadius = 2;

        /// <summary>Sürü üyelerinin hücreleri: ortaya yakından uzağa, önce birbirine bitişik olmayanlar.</summary>
        private static List<Vector2Int> PackCells(Vector2Int center, int size, System.Func<Vector2Int, bool> safe,
            SeededRandom random)
        {
            var around = new List<Vector2Int>();
            for (var dy = -PackRadius; dy <= PackRadius; dy++)
            {
                for (var dx = -PackRadius; dx <= PackRadius; dx++)
                {
                    var cell = center + new Vector2Int(dx, dy);
                    if (safe(cell))
                        around.Add(cell);
                }
            }
            random.Shuffle(around);
            around.Sort((a, b) => Chebyshev(a, center).CompareTo(Chebyshev(b, center)));

            var chosen = new List<Vector2Int>();
            foreach (var spread in new[] { true, false })
            {
                foreach (var cell in around)
                {
                    if (chosen.Count >= size)
                        return chosen;
                    if (chosen.Contains(cell) || spread && chosen.Exists(other => Chebyshev(other, cell) <= 1))
                        continue;
                    chosen.Add(cell);
                }
            }
            return chosen;
        }

        private static bool TooClose(Vector2Int cell, List<Vector2Int> centers, int spacing) =>
            centers.Exists(other => Chebyshev(other, cell) < spacing);

        private static int Chebyshev(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

        private static IEnumerable<Vector2Int> Concat(List<Vector2Int> first, List<Vector2Int> second)
        {
            foreach (var cell in first)
                yield return cell;
            foreach (var cell in second)
                yield return cell;
        }

        private static void PlaceTraps(MapData map, GenerationSettings settings, SeededRandom random, SpawnPlan plan,
            HashSet<Vector2Int> occupied, int[] distance)
        {
            if (settings.trapChance <= 0f)
                return;

            var deadEnds = new HashSet<Vector2Int>(map.DeadEnds);
            var traps = new HashSet<Vector2Int>();
            var reachable = -1;
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (map.Get(cell) != CellType.Corridor || deadEnds.Contains(cell))
                        continue;
                    if (distance[y * map.Width + x] < TrapSafeDistance)
                        continue;
                    if (!random.Chance(settings.trapChance) || occupied.Contains(cell))
                        continue;
                    // Tuzak yolu tamamen kesmesin: tuzağa basmadan ulaşılan hücre sayısı yalnız tuzağın kendi hücresi
                    // kadar azalmalı (dar tünelin ağzını boydan boya kapatan diken olmasın).
                    if (reachable < 0)
                        reachable = CountReachableAvoiding(map, traps);
                    traps.Add(cell);
                    var after = CountReachableAvoiding(map, traps);
                    if (after != reachable - 1)
                    {
                        traps.Remove(cell);
                        continue;
                    }
                    reachable = after;
                    TryAdd(map, plan, occupied, new SpawnPoint { Kind = SpawnKind.Trap, Cell = cell });
                }
            }
        }

        /// <summary>Başlangıçtan tuzaklara basmadan (4 yönlü) yürünerek ulaşılan hücre sayısı.</summary>
        private static int CountReachableAvoiding(MapData map, HashSet<Vector2Int> traps)
        {
            if (!map.IsWalkable(map.Start) || traps.Contains(map.Start))
                return 0;
            var seen = new bool[map.Width * map.Height];
            var queue = new Queue<Vector2Int>();
            var neighbors = new List<Vector2Int>(4);
            queue.Enqueue(map.Start);
            seen[map.Start.y * map.Width + map.Start.x] = true;
            var count = 0;
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                count++;
                map.GetNeighbors4(cell, neighbors);
                foreach (var next in neighbors)
                {
                    var index = next.y * map.Width + next.x;
                    if (seen[index] || !map.IsWalkable(next) || traps.Contains(next))
                        continue;
                    seen[index] = true;
                    queue.Enqueue(next);
                }
            }
            return count;
        }

        /// <summary>Başlangıçtan uzak, boş yürünebilir hücrelere 1-2 parşömen.</summary>
        private static void PlaceScrolls(MapData map, SeededRandom random, SpawnPlan plan,
            HashSet<Vector2Int> occupied, int[] distance)
        {
            var candidates = new List<Vector2Int>();
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (distance[y * map.Width + x] >= SafeDistance && !occupied.Contains(cell))
                        candidates.Add(cell);
                }
            }

            random.Shuffle(candidates);
            var count = random.Range(MinGroundScrolls, MaxGroundScrolls + 1);
            for (var i = 0; i < candidates.Count && i < count; i++)
                TryAdd(map, plan, occupied, new SpawnPoint { Kind = SpawnKind.Scroll, Cell = candidates[i] });
        }

        /// <summary>
        /// Görünmez sandık: başlangıçtan en uzak hücrenin yarı mesafesinden (en az SafeDistance) uzak, boş bir hücreye.
        /// </summary>
        private static void PlaceHiddenChest(MapData map, SeededRandom random, SpawnPlan plan,
            HashSet<Vector2Int> occupied, int[] distance)
        {
            var farthest = 0;
            foreach (var d in distance)
                farthest = Mathf.Max(farthest, d);
            var minDistance = Mathf.Max(SafeDistance, farthest / 2);

            var candidates = new List<Vector2Int>();
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (distance[y * map.Width + x] >= minDistance && !occupied.Contains(cell))
                        candidates.Add(cell);
                }
            }
            if (candidates.Count == 0)
                return;
            TryAdd(map, plan, occupied,
                new SpawnPoint { Kind = SpawnKind.Chest, Cell = candidates[random.Range(0, candidates.Count)], Hidden = true });
        }

        /// <summary>Düşman türü seçer: ağırlık yoksa eşit olasılıklı (eski davranış, aynı rastgele akış), varsa ağırlıklı.</summary>
        private readonly struct VariantPicker
        {
            private readonly int count;
            private readonly IReadOnlyList<float> weights;

            public VariantPicker(int count, IReadOnlyList<float> weights)
            {
                this.count = count;
                this.weights = weights;
            }

            public int Pick(SeededRandom random) =>
                weights == null || weights.Count == 0 ? random.Range(0, count) : EnemyRoster.PickWeighted(weights, random.NextFloat());
        }

        private static SpawnPoint Enemy(Vector2Int cell, SeededRandom random, VariantPicker variants, bool guard) =>
            new SpawnPoint
            {
                Kind = SpawnKind.Enemy,
                Cell = cell,
                Variant = variants.Pick(random),
                Guard = guard,
            };

        private static bool TryAdd(MapData map, SpawnPlan plan, HashSet<Vector2Int> occupied, SpawnPoint point)
        {
            if (!map.IsWalkable(point.Cell) || occupied.Contains(point.Cell))
                return false;

            occupied.Add(point.Cell);
            plan.Points.Add(point);
            return true;
        }

        /// <summary>Etkin sinerjilerden biri bu özelliği veriyor mu?</summary>
        public static bool HasFeature(IReadOnlyList<ScrollSynergy> synergies, SynergyFeature feature)
        {
            if (synergies == null)
                return false;
            foreach (var synergy in synergies)
            {
                if (synergy != null && synergy.feature == feature)
                    return true;
            }
            return false;
        }
    }
}
