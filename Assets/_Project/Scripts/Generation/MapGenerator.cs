using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Harita üretiminin giriş noktası: seed + ayarlar → harita.
    /// Her alt sistem kendi rastgele akışını kullanır; birinde yapılan değişiklik diğerini bozmaz.
    /// </summary>
    public static class MapGenerator
    {
        /// <summary>Algoritma değişip aynı seed farklı harita üretmeye başlarsa bu sayı artırılır.</summary>
        public const ulong GeneratorVersion = 1;

        public static readonly ulong TopologyStream = SeedHash.FromString("topology");

        /// <summary>Run seed'i, oda sırası ve parşömen tarifinden haritanın seed'ini üretir.</summary>
        public static ulong ComputeMapSeed(ulong runSeed, int roomIndex, ulong recipeId) =>
            SeedHash.Combine(runSeed, (ulong)roomIndex, recipeId, GeneratorVersion);

        public static MapData Generate(ulong mapSeed, GenerationSettings settings)
        {
            settings = settings?.Clone() ?? new GenerationSettings();
            settings.Validate();

            var map = new MapData(settings.width, settings.height);
            var topology = new SeededRandom(SeedHash.Combine(mapSeed, TopologyStream));

            MainPathBuilder.Build(map, settings, topology);

            return map;
        }
    }
}
