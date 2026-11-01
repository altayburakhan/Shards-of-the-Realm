using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    public readonly struct ClassOption
    {
        public readonly string Id;
        /// <summary>Adın ve açıklamanın tr.txt anahtarları.</summary>
        public readonly string NameKey;
        public readonly string DescriptionKey;
        public readonly bool Unlocked;
        /// <summary>Kartın vurgu rengi (arma arkasındaki şerit).</summary>
        public readonly Color Accent;

        public string Name => Loc.Get(NameKey);
        /// <summary>Kartın üstüne gelince altta yazan açıklama.</summary>
        public string Description => Loc.Get(DescriptionKey);

        public ClassOption(string id, string nameKey, string descriptionKey, bool unlocked, Color accent)
        {
            Id = id;
            NameKey = nameKey;
            DescriptionKey = descriptionKey;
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
            new ClassOption(PlayerUpgrades.WarriorClassId, Loc.Key("class.warrior.name"), Loc.Key("class.warrior.description"),
                true, new Color(0.85f, 0.3f, 0.2f)),
            new ClassOption("mage", Loc.Key("class.mage.name"), Loc.Key("class.locked"), false, new Color(0.3f, 0.5f, 1f)),
            new ClassOption("ranger", Loc.Key("class.ranger.name"), Loc.Key("class.locked"), false, new Color(0.35f, 0.75f, 0.3f)),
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
