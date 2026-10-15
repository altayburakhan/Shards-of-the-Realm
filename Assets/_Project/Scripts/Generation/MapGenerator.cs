using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Harita üretiminin giriş noktası: seed + ayarlar → harita.
    /// Her alt sistem kendi rastgele akışını kullanır; birinde yapılan değişiklik diğerini bozmaz
    /// (ör. oda sayısını değiştirmek ana yolun şeklini değiştirmez).
    /// </summary>
    public static class MapGenerator
    {
        /// <summary>
        /// Algoritma değişip aynı seed farklı harita üretmeye başlarsa bu sayı artırılır.
        /// 1: yalnızca ana yol. 2: odalar ve yan dallar eklendi.
        /// </summary>
        public const ulong GeneratorVersion = 2;

        public static readonly ulong TopologyStream = SeedHash.FromString("topology");
        public static readonly ulong RoomsStream = SeedHash.FromString("rooms");
        public static readonly ulong BranchesStream = SeedHash.FromString("branches");

        /// <summary>Run seed'i, oda sırası ve parşömen tarifinden haritanın seed'ini üretir.</summary>
        public static ulong ComputeMapSeed(ulong runSeed, int roomIndex, ulong recipeId) =>
            SeedHash.Combine(runSeed, (ulong)roomIndex, recipeId, GeneratorVersion);

        public static MapData Generate(ulong mapSeed, GenerationSettings settings)
        {
            settings = settings?.Clone() ?? new GenerationSettings();
            settings.Validate();

            var map = new MapData(settings.width, settings.height);

            var mainPath = MainPathBuilder.Build(map, settings, Stream(mapSeed, TopologyStream));

            map.Rooms.AddRange(RoomPlacer.Place(map, mainPath, settings, Stream(mapSeed, RoomsStream)));

            foreach (var branch in BranchBuilder.Build(map, mainPath, settings, Stream(mapSeed, BranchesStream)))
            {
                map.DeadEnds.Add(branch.End);
                if (branch.Room.HasValue)
                    map.Rooms.Add(branch.Room.Value);
            }

            return map;
        }

        private static SeededRandom Stream(ulong mapSeed, ulong stream) => new SeededRandom(SeedHash.Combine(mapSeed, stream));
    }
}
