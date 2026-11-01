using System;
using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>Üretimin nasıl geçtiğine dair bilgi (hata ayıklama ve testler için).</summary>
    public struct GenerationReport
    {
        /// <summary>Kaçıncı denemede geçerli harita bulundu (1 = ilk denemede).</summary>
        public int Attempts;
        /// <summary>Hiçbir deneme geçerli olmadıysa garantili düz koridor haritası kullanıldı.</summary>
        public bool UsedFallback;
    }

    /// <summary>
    /// Harita üretiminin giriş noktası: seed + ayarlar → harita.
    /// Her alt sistem kendi rastgele akışını kullanır; birinde yapılan değişiklik diğerini bozmaz
    /// (ör. oda sayısını değiştirmek ana yolun şeklini değiştirmez).
    /// Her harita MapValidator'dan geçer; geçemezse deterministik alt-seed'lerle yeniden denenir.
    /// </summary>
    public static class MapGenerator
    {
        /// <summary>
        /// Algoritma değişip aynı seed farklı harita üretmeye başlarsa bu sayı artırılır.
        /// 1: yalnızca ana yol. 2: odalar ve yan dallar eklendi. 3: odalarda çukurlar. 4: büyük, birbirine binmeyen odalar.
        /// 5: boş kayaya uzanan, hiçbir alana değmeyen, ikinci kola ayrılan dallar.
        /// 6: daha geniş harita: 2 hücrelik dallar, 3 hücrelik ana yol, büyük odalar.
        /// 7: altı ve üstü açık, en fazla 2 sıralık ince duvarlar açılır (ThinWallCleaner).
        /// </summary>
        public const ulong GeneratorVersion = 7;

        public const int MaxAttempts = 8;

        public static readonly ulong TopologyStream = SeedHash.FromString("topology");
        public static readonly ulong RoomsStream = SeedHash.FromString("rooms");
        public static readonly ulong BranchesStream = SeedHash.FromString("branches");
        public static readonly ulong RetryStream = SeedHash.FromString("retry");
        public static readonly ulong SecretsStream = SeedHash.FromString("secrets");
        public static readonly ulong PitsStream = SeedHash.FromString("pits");

        /// <summary>Run seed'i, oda sırası ve parşömen tarifinden haritanın seed'ini üretir.</summary>
        public static ulong ComputeMapSeed(ulong runSeed, int roomIndex, ulong recipeId) =>
            SeedHash.Combine(runSeed, (ulong)roomIndex, recipeId, GeneratorVersion);

        public static MapData Generate(ulong mapSeed, GenerationSettings settings) =>
            Generate(mapSeed, settings, null, out _);

        /// <param name="extraCheck">İsteğe bağlı ek kabul koşulu (testlerde yeniden denemeyi zorlamak için).</param>
        public static MapData Generate(ulong mapSeed, GenerationSettings settings, Predicate<MapData> extraCheck, out GenerationReport report)
        {
            settings = settings?.Clone() ?? new GenerationSettings();
            settings.Validate();

            for (var attempt = 0; attempt < MaxAttempts; attempt++)
            {
                // İlk deneme orijinal seed'i kullanır; böylece geçerli haritalar hiç değişmez.
                var attemptSeed = attempt == 0 ? mapSeed : SeedHash.Combine(mapSeed, RetryStream, (ulong)attempt);
                var map = Build(attemptSeed, settings);

                if (MapValidator.IsValid(map) && (extraCheck == null || extraCheck(map)))
                {
                    report = new GenerationReport { Attempts = attempt + 1 };
                    return map;
                }
            }

            report = new GenerationReport { Attempts = MaxAttempts, UsedFallback = true };
            return BuildFallback(mapSeed, settings);
        }

        private static MapData Build(ulong seed, GenerationSettings settings)
        {
            var map = new MapData(settings.width, settings.height);

            var mainPath = MainPathBuilder.Build(map, settings, Stream(seed, TopologyStream));

            map.Rooms.AddRange(RoomPlacer.Place(map, mainPath, settings, Stream(seed, RoomsStream)));

            foreach (var branch in BranchBuilder.Build(map, mainPath, settings, Stream(seed, BranchesStream)))
            {
                map.DeadEnds.Add(branch.End);
                if (branch.Room.HasValue)
                    map.Rooms.Add(branch.Room.Value);
            }

            // Koridorla oda arasında kalan tek sıralık duvarlar havada asılı görünür: açılır (gizli odalardan önce).
            ThinWallCleaner.Clean(map);

            // Gizli geçit şansı 0 iken hiç çalışmaz: normal bölümlerin haritası değişmez.
            if (settings.secretChance > 0f)
                SecretRoomBuilder.Build(map, settings, Stream(seed, SecretsStream));

            // En sonda ve kendi akışıyla: odalar/koridorlar çukurlardan etkilenmez.
            PitCarver.Carve(map, settings, Stream(seed, PitsStream));

            return map;
        }

        /// <summary>Sapmasız, odasız tek koridor: her zaman geçerlidir.</summary>
        private static MapData BuildFallback(ulong seed, GenerationSettings settings)
        {
            var simple = settings.Clone();
            simple.mainPathWander = 0f;
            simple.roomCount = 0;
            simple.branchCount = 0;
            return Build(seed, simple);
        }

        private static SeededRandom Stream(ulong seed, ulong stream) => new SeededRandom(SeedHash.Combine(seed, stream));
    }
}
