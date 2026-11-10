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

        /// <summary>
        /// Ayrıntı kutusunun anahtar öneki (ör. "class.warrior"): .role, .overview, .controls, .feature_title, .feature;
        /// kontrol ve özellik metinlerinin telefonda ".touch" eşi var. Boşsa (kilitli sınıf) yalnız açıklama yazar.
        /// </summary>
        public readonly string DetailPrefix;

        public string Name => Loc.Get(NameKey);
        /// <summary>Kartın üstüne gelince altta yazan açıklama.</summary>
        public string Description => Loc.Get(DescriptionKey);
        public bool HasDetails => !string.IsNullOrEmpty(DetailPrefix);

        /// <summary>Ayrıntı metni (part: role, overview, controls, feature_title, feature).</summary>
        public string Detail(string part, bool touch = false)
        {
            if (!HasDetails)
                return string.Empty;
            var key = DetailPrefix + "." + part;
            return touch && (part == "controls" || part == "feature") ? Loc.Get(key + ".touch") : Loc.Get(key);
        }

        public ClassOption(string id, string nameKey, string descriptionKey, bool unlocked, Color accent, string detailPrefix = null)
        {
            Id = id;
            NameKey = nameKey;
            DescriptionKey = descriptionKey;
            Unlocked = unlocked;
            Accent = accent;
            DetailPrefix = detailPrefix;
        }
    }

    /// <summary>
    /// Menüde gösterilen sınıflar ve seçilen sınıf: Savaşçı ve Büyücü açık, Okçu kilitli.
    /// Seçim sahne değişse de korunur (statik).
    /// </summary>
    public static class ClassCatalog
    {
        public static readonly ClassOption[] All =
        {
            new ClassOption(PlayerUpgrades.WarriorClassId, Loc.Key("class.warrior.name"), Loc.Key("class.warrior.description"),
                true, new Color(0.85f, 0.3f, 0.2f), "class.warrior"),
            new ClassOption(PlayerUpgrades.MageClassId, Loc.Key("class.mage.name"), Loc.Key("class.mage.description"),
                true, new Color(0.3f, 0.5f, 1f), "class.mage"),
            new ClassOption("ranger", Loc.Key("class.ranger.name"), Loc.Key("class.locked"), false, new Color(0.35f, 0.75f, 0.3f)),
        };

        /// <summary>Seçili sınıf (Core.PlayerClasses.Selected: oyuncu kurulumu da okur).</summary>
        public static string SelectedClassId
        {
            get => Core.PlayerClasses.Selected;
            private set => Core.PlayerClasses.Selected = value;
        }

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
