using System.Collections.Generic;

namespace ShardsOfTheRealm.Generation
{
    /// <summary>
    /// Parşömenin sonraki bölüme getirdiği gözle görülür kural. Parşömenler birleşince kuralları da birleşir (aynısı bir kez).
    /// Değerler asset'lerde int olarak durur: yenisi sona eklenir.
    /// </summary>
    public enum RoomRule
    {
        None,
        /// <summary>Işıklar söner (yalnızca meşale ve duvar ışıkları); düşmanlar iki kat altın düşürür.</summary>
        Darkness,
        /// <summary>Az düşman ama hepsi elit; bölüm temizlenince garanti parça.</summary>
        GiantHunt,
        /// <summary>Yalnızca ölümsüzler, kalabalık; bölüm temizlenince garanti parça.</summary>
        BoneLegion,
        /// <summary>Kızıl ışık; düşmanlar daha hızlı ve sert vurur; bölüm temizlenince özellik küresi.</summary>
        BloodMoon,
        /// <summary>Süre sınırı: süre bitmeden temizlersen altın ve garanti parça.</summary>
        GoldRush,
        /// <summary>
        /// Kayıp Yadigârlar (Keşif): harita baştan açık; çıkmaz uçlarda 3 yadigâr (her biri run boyu bonus);
        /// üçü de bulununca çıkışın yanında kasa açılır.
        /// </summary>
        Relics,
        /// <summary>
        /// Bilinmeyen (Gizem): sandıklar Gizem Sandığı (ne çıkacağı belli değil); Kehanet Taşı bölüme anında rastgele bir
        /// kural getirir, temizlenince ödülü iki kat.
        /// </summary>
        Mystery,
    }

    public static class RoomRules
    {
        public static string NameOf(RoomRule rule)
        {
            switch (rule)
            {
                case RoomRule.Darkness: return "Karanlık";
                case RoomRule.GiantHunt: return "Dev Avı";
                case RoomRule.BoneLegion: return "Kemik Ordusu";
                case RoomRule.BloodMoon: return "Kan Ayı";
                case RoomRule.GoldRush: return "Altın Ateşi";
                case RoomRule.Relics: return "Kayıp Yadigârlar";
                case RoomRule.Mystery: return "Bilinmeyen";
                default: return string.Empty;
            }
        }

        /// <summary>Kuralın kısa açıklaması: ne değişir, ödülü ne.</summary>
        public static string DescriptionOf(RoomRule rule)
        {
            switch (rule)
            {
                case RoomRule.Darkness: return "Işıklar söner; düşmanlar 2 kat altın düşürür.";
                case RoomRule.GiantHunt: return "Az düşman, hepsi elit. Temizleyince garanti parça.";
                case RoomRule.BoneLegion: return "Yalnızca ölümsüzler, kalabalık. Temizleyince garanti parça.";
                case RoomRule.BloodMoon: return "Düşmanlar %25 hızlı ve sert. Temizleyince özellik küresi.";
                case RoomRule.GoldRush: return "Süre sınırı! Yetişirsen altın ve garanti parça.";
                case RoomRule.Relics: return "Harita açık. 3 yadigârı bul: her biri güç verir, üçü kasayı açar.";
                case RoomRule.Mystery: return "Sandıklar gizemli. Kehanet Taşı'na dokunursan rastgele bir kural gelir, ödülü iki kat.";
                default: return string.Empty;
            }
        }

        /// <summary>Parşömenlerin kuralları, ilk görülme sırasıyla ve tekrarsız.</summary>
        public static List<RoomRule> Collect(IReadOnlyList<ScrollDefinition> scrolls)
        {
            var rules = new List<RoomRule>();
            if (scrolls == null)
                return rules;
            foreach (var scroll in scrolls)
            {
                if (scroll == null || scroll.rules == null)
                    continue;
                foreach (var rule in scroll.rules)
                {
                    if (rule != RoomRule.None && !rules.Contains(rule))
                        rules.Add(rule);
                }
            }
            return rules;
        }

        /// <summary>"Karanlık · Kan Ayı" (kural yoksa boş).</summary>
        public static string Names(IReadOnlyList<RoomRule> rules)
        {
            if (rules == null || rules.Count == 0)
                return string.Empty;
            var names = new List<string>(rules.Count);
            foreach (var rule in rules)
                names.Add(NameOf(rule));
            return string.Join(" · ", names);
        }
    }
}
