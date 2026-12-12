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
        /// <summary>Yol kartlarının alt sınıfı (UpgradeDefinition.subclass).</summary>
        public const string Subclass = "Elementalist";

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
        public const string DefaultPath = "thunder";

        public const string AlchemyId = "alchemy";

        /// <summary>Simya alınınca yol üçlüsüne yükselir (SHA-155); Gök Gürültüsü'nün üçlüsü yok.</summary>
        private static readonly Dictionary<string, string> Triples = new Dictionary<string, string>
        {
            { "steam", "stormcloud" }, { "poison", "rotflame" }, { "magma", "obsidian" }, { "crystal", "prism" },
        };

        /// <summary>
        /// Telefonda element kartları yolu da seçer (SHA-155): kartın işe yaradığı yollar; ilki kartın götürdüğü yol.
        /// Yol zaten bunlardan biriyse değişmez.
        /// </summary>
        private static readonly Dictionary<string, string[]> ElementCards = new Dictionary<string, string[]>
        {
            { "crimson_ember", new[] { "magma", "obsidian", "rotflame" } },
            { "storm_heart", new[] { "storm", "stormcloud" } },
            { "swamp_spirit", new[] { "poison", "rotflame" } },
        };

        /// <summary>Yolun elementleri (bilinmiyorsa null).</summary>
        public static MagicElement[] ComboOfPath(string path)
        {
            if (path == DefaultPath)
                return DefaultCombo;
            foreach (var (id, combo, _) in Paths)
                if (id == path)
                    return combo;
            return null;
        }

        /// <summary>Yolun üçlüsü (yoksa null; zaten üçlüyse kendisi).</summary>
        public static string TripleOf(string path)
        {
            if (path != null && Triples.TryGetValue(path, out var triple))
                return triple;
            return path != null && Triples.ContainsValue(path) ? path : null;
        }

        /// <summary>Kartın yol kimliği ("element_path_steam" → "steam"; yol kartı değilse null).</summary>
        public static string PathIdOf(UpgradeDefinition upgrade) => Is(upgrade) ? upgrade.id.Substring(IdPrefix.Length) : null;

        /// <summary>
        /// Telefonda bu kart alınınca yol ne olur (SHA-151/155): yol kartı kendi yoluna; element kartı (Kızıl Kor, Fırtına
        /// Kalbi, Bataklık Ruhu) işe yaradığı yola (zaten oradaysa aynen; Simya açıksa üçlüsüne); Simya yolu üçlüsüne.
        /// Değişmiyorsa null.
        /// </summary>
        public static string NextPath(UpgradeDefinition upgrade, string current, bool triples)
        {
            if (upgrade == null)
                return null;
            var own = PathIdOf(upgrade);
            if (own != null)
                return own;
            if (upgrade.id == AlchemyId)
            {
                var triple = TripleOf(current);
                return triple != current ? triple : null;
            }
            if (!ElementCards.TryGetValue(upgrade.id, out var fits))
                return null;
            if (System.Array.IndexOf(fits, current) >= 0)
                return null;
            return triples ? TripleOf(fits[0]) ?? fits[0] : fits[0];
        }

        /// <summary>Telefonda kartın açıklamasına eklenen yol satırı (yoksa boş).</summary>
        public static string MobileNote(UpgradeDefinition upgrade)
        {
            if (!Core.MobileTuning.Active || upgrade == null)
                return string.Empty;
            if (upgrade.id == AlchemyId)
                return Core.Localization.Loc.Get("mobile.path_note.alchemy");
            return ElementCards.TryGetValue(upgrade.id, out var fits)
                ? Core.Localization.Loc.Format("mobile.path_note.element", Core.Localization.Loc.Get($"upgrade.{IdPrefix}{fits[0]}.name"))
                : string.Empty;
        }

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
                    // Element birleşimi Elementçi'nin işi: kartta onun arması görünür (SHA-216).
                    card.subclass = Subclass;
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

        /// <summary>
        /// Teklifte çıkabilir mi: üçlü yol yalnızca Simya açıkken; seçili yol zaten çıkmaz; telefonda Simya yalnızca yolun
        /// üçlüsü varken (Gök Gürültüsü'nde değil; SHA-155). path: büyücünün seçili yolu (büyücü değilse null).
        /// </summary>
        public static bool CanOffer(UpgradeDefinition upgrade, bool alchemy, string path)
        {
            _ = All;
            if (upgrade == null)
                return false;
            if (Info.TryGetValue(upgrade, out var info))
                return (!info.triple || alchemy) && PathIdOf(upgrade) != path;
            if (upgrade.id == AlchemyId && Core.MobileTuning.Active && path != null)
                return TripleOf(path) != null;
            return true;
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
