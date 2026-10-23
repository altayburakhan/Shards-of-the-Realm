namespace ShardsOfTheRealm.UI
{
    public readonly struct SubclassInfo
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;

        public SubclassInfo(string id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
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
            new SubclassInfo("Fighter", "Fighter", "Saldırı ve hasar odaklı yol."),
            new SubclassInfo("Sentinel", "Sentinel", "Savunma ve karşı saldırı odaklı yol."),
        };

        /// <summary>Bilinmeyen alt dal için adı kimliği, açıklaması boş.</summary>
        public static SubclassInfo Find(string id)
        {
            foreach (var info in All)
            {
                if (info.Id == id)
                    return info;
            }
            return new SubclassInfo(id, id, string.Empty);
        }

        /// <summary>Ana sınıfın menüdeki adı (ör. "warrior" -> "Savaşçı"); bilinmiyorsa "Sınıf".</summary>
        public static string ClassName(string classId)
        {
            foreach (var option in ClassCatalog.All)
            {
                if (option.Id == classId)
                    return option.Name;
            }
            return "Sınıf";
        }
    }
}
