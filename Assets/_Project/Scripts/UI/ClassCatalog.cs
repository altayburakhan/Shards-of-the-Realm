using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    public readonly struct ClassOption
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly bool Unlocked;
        /// <summary>Kartın vurgu rengi (arma arkasındaki şerit).</summary>
        public readonly Color Accent;

        /// <param name="description">Kartın üstüne gelince altta yazan açıklama.</param>
        public ClassOption(string id, string name, string description, bool unlocked, Color accent)
        {
            Id = id;
            Name = name;
            Description = description;
            Unlocked = unlocked;
            Accent = accent;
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
            new ClassOption(PlayerUpgrades.WarriorClassId, "Savaşçı",
                "Kılıç ve kalkan kuşanır. Hem saldırı hem de savunma konusunda çok başarılıdır.", true,
                new Color(0.85f, 0.3f, 0.2f)),
            new ClassOption("mage", "Büyücü", "Yakında açılacak.", false, new Color(0.3f, 0.5f, 1f)),
            new ClassOption("ranger", "Okçu", "Yakında açılacak.", false, new Color(0.35f, 0.75f, 0.3f)),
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
