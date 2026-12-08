using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Player;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Telefonda büyücünün Element Yolu kartları (SHA-151; PC'de çıkmaz): sandık ve küre tekliflerinde ara sıra çıkar,
    /// seçilen yol temel okun çubuğa hangi elementleri dizeceğini belirler (MageCasting.Mobile). Koşu Gök Gürültüsü
    /// yoluyla başlar (kart olarak çıkmaz). Üçlü yollar yalnızca Simya açıkken (çubuk üçlü birleşmeye izin verirken).
    /// Kartlar oyun çalışırken kurulur (ScriptableObject varlığı yok); yazıları tr.txt / en.txt'de
    /// (upgrade.element_path_*.name / .description).
    /// </summary>
    public static class ElementPaths
    {
        public const string IdPrefix = "element_path_";
        /// <summary>Teklif ağırlığı çarpanı: her sandıkta değil, ara sıra.</summary>
        public const float OfferWeight = 0.5f;

        private static readonly (string id, MagicElement[] combo, bool triple)[] Paths =
        {
            ("steam", new[] { MagicElement.Fire, MagicElement.Water }, false),
            ("crystal", new[] { MagicElement.Earth, MagicElement.Lightning }, false),
            ("magma", new[] { MagicElement.Fire, MagicElement.Earth }, false),
            ("storm", new[] { MagicElement.Water, MagicElement.Lightning }, false),
            ("poison", new[] { MagicElement.Water, MagicElement.Earth }, false),
            ("rotflame", new[] { MagicElement.Water, MagicElement.Earth, MagicElement.Fire }, true),
            ("stormcloud", new[] { MagicElement.Fire, MagicElement.Water, MagicElement.Lightning }, true),
            ("obsidian", new[] { MagicElement.Fire, MagicElement.Earth, MagicElement.Water }, true),
            ("prism", new[] { MagicElement.Earth, MagicElement.Lightning, MagicElement.Fire }, true),
        };

        /// <summary>Koşunun başındaki yol: Ateş + Yıldırım = Gök Gürültüsü.</summary>
        public static readonly MagicElement[] DefaultCombo = { MagicElement.Fire, MagicElement.Lightning };

        private static List<UpgradeDefinition> all;
        private static readonly Dictionary<UpgradeDefinition, (MagicElement[] combo, bool triple)> Info =
            new Dictionary<UpgradeDefinition, (MagicElement[], bool)>();

        /// <summary>Bütün yol kartları (ilk istekte kurulur).</summary>
        public static IReadOnlyList<UpgradeDefinition> All
        {
            get
            {
                if (all != null)
                    return all;
                all = new List<UpgradeDefinition>();
                foreach (var (id, combo, triple) in Paths)
                {
                    var result = MageCasting.ComboResultOf(combo, true);
                    var card = UpgradeDefinition.Create(IdPrefix + id, id);
                    card.category = UpgradeCategory.Class;
                    card.classId = PlayerUpgrades.MageClassId;
                    card.maxStacks = 1;
                    card.icon = MageCasting.ElementIcon(result);
                    card.description = string.Empty;
                    all.Add(card);
                    Info[card] = (combo, triple);
                }
                return all;
            }
        }

        public static bool Is(UpgradeDefinition upgrade) =>
            upgrade != null && upgrade.id != null && upgrade.id.StartsWith(IdPrefix);

        /// <summary>Kartın dizdiği elementler (yol kartı değilse null).</summary>
        public static MagicElement[] ComboOf(UpgradeDefinition upgrade)
        {
            _ = All;
            return upgrade != null && Info.TryGetValue(upgrade, out var info) ? info.combo : null;
        }

        /// <summary>Teklifte çıkabilir mi: üçlü yol yalnızca Simya açıkken.</summary>
        public static bool CanOffer(UpgradeDefinition upgrade, bool alchemy)
        {
            _ = All;
            return !Info.TryGetValue(upgrade, out var info) || !info.triple || alchemy;
        }

        /// <summary>Sandık havuzu: telefonda yol kartları eklenir, PC'de havuz aynen.</summary>
        public static IReadOnlyList<UpgradeDefinition> WithPaths(IReadOnlyList<UpgradeDefinition> pool)
        {
            if (!Core.MobileTuning.Active)
                return pool;
            var combined = new List<UpgradeDefinition>(pool);
            combined.AddRange(All);
            return combined;
        }
    }
}
