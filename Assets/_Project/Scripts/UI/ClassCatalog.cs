using ShardsOfTheRealm.Gameplay.Upgrades;

namespace ShardsOfTheRealm.UI
{
    public readonly struct ClassOption
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly bool Unlocked;

        public ClassOption(string id, string name, string description, bool unlocked)
        {
            Id = id;
            Name = name;
            Description = description;
            Unlocked = unlocked;
        }
    }

    /// <summary>
    /// Menüde gösterilen sınıflar ve seçilen sınıf. Şimdilik yalnızca Warrior açık.
    /// Seçim sahne değişse de korunur (statik).
    /// </summary>
    public static class ClassCatalog
    {
        public static readonly ClassOption[] All =
        {
            new ClassOption(PlayerUpgrades.WarriorClassId, "Savaşçı", "Kılıç ve kalkan.\nBlok, Kalkan Darbesi.", true),
            new ClassOption("mage", "Büyücü", "Yakında", false),
            new ClassOption("ranger", "Okçu", "Yakında", false),
        };

        public static string SelectedClassId { get; private set; } = PlayerUpgrades.WarriorClassId;

        /// <summary>Kilitli ya da bilinmeyen sınıf seçilemez.</summary>
        public static bool Select(string id)
        {
            foreach (var option in All)
            {
                if (option.Id == id && option.Unlocked)
                {
                    SelectedClassId = id;
                    return true;
                }
            }
            return false;
        }
    }
}
