using ShardsOfTheRealm.Core.Localization;

namespace ShardsOfTheRealm.UI
{
    public readonly struct SubclassInfo
    {
        public readonly string Id;
        private readonly string nameKey;
        private readonly string descriptionKey;

        public string Name => nameKey == null ? Id : Loc.Get(nameKey);
        public string Description => descriptionKey == null ? string.Empty : Loc.Get(descriptionKey);

        /// <summary>nameKey / descriptionKey: tr.txt anahtarları (null: adı kimliği, açıklaması boş).</summary>
        public SubclassInfo(string id, string nameKey, string descriptionKey)
        {
            Id = id;
            this.nameKey = nameKey;
            this.descriptionKey = descriptionKey;
        }
    }

    /// <summary>
    /// Sınıf yükseltmelerinin alt dalları (UpgradeDefinition.subclass): ödül kartının sağ üstündeki armanın üstüne
    /// gelince adı ve ne yaptığı yazar.
    /// </summary>
    public static class SubclassCatalog
    {
        public static readonly SubclassInfo[] All =
        {
            new SubclassInfo("Fighter", Loc.Key("subclass.fighter.name"), Loc.Key("subclass.fighter.description")),
            new SubclassInfo("Sentinel", Loc.Key("subclass.sentinel.name"), Loc.Key("subclass.sentinel.description")),
            new SubclassInfo("Runesmith", Loc.Key("subclass.runesmith.name"), Loc.Key("subclass.runesmith.description")),
            new SubclassInfo("Elementalist", Loc.Key("subclass.elementalist.name"), Loc.Key("subclass.elementalist.description")),
        };

        /// <summary>Bilinmeyen alt dal için adı kimliği, açıklaması boş.</summary>
        public static SubclassInfo Find(string id)
        {
            foreach (var info in All)
            {
                if (info.Id == id)
                    return info;
            }
            return new SubclassInfo(id, null, null);
        }

        /// <summary>Ana sınıfın menüdeki adı (ör. "warrior" -> "Savaşçı"); bilinmiyorsa "Sınıf".</summary>
        public static string ClassName(string classId)
        {
            foreach (var option in ClassCatalog.All)
            {
                if (option.Id == classId)
                    return option.Name;
            }
            return Loc.Get("class.unknown");
        }
    }
}
