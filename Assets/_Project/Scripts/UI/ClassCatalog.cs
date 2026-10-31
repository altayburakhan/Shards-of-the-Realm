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
        /// <summary>Kartta madde madde yazan özellikler (kilitliyse gösterilmez).</summary>
        public readonly string[] Features;
        /// <summary>Kartın vurgu rengi (arma arkasındaki şerit).</summary>
        public readonly Color Accent;

        public ClassOption(string id, string name, string description, bool unlocked, string[] features, Color accent)
        {
            Id = id;
            Name = name;
            Description = description;
            Unlocked = unlocked;
            Features = features ?? new string[0];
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
            new ClassOption(PlayerUpgrades.WarriorClassId, "Savaşçı", "Kılıç ve kalkan.\nBlok, Yuvarlanma.", true,
                new[] { "Kılıç, kalkan", "Blok", "Yuvarlanma" }, new Color(0.85f, 0.3f, 0.2f)),
            new ClassOption("mage", "Büyücü", "Yakında", false, null, new Color(0.3f, 0.5f, 1f)),
            new ClassOption("ranger", "Okçu", "Yakında", false, null, new Color(0.35f, 0.75f, 0.3f)),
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
