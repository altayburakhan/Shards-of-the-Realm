using System.Collections.Generic;
using ShardsOfTheRealm.Core.Localization;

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
                case RoomRule.Darkness: return Loc.Get("rule.name.darkness");
                case RoomRule.GiantHunt: return Loc.Get("rule.name.giant_hunt");
                case RoomRule.BoneLegion: return Loc.Get("rule.name.bone_legion");
                case RoomRule.BloodMoon: return Loc.Get("rule.name.blood_moon");
                case RoomRule.GoldRush: return Loc.Get("rule.name.gold_rush");
                case RoomRule.Relics: return Loc.Get("rule.name.relics");
                case RoomRule.Mystery: return Loc.Get("rule.name.mystery");
                default: return string.Empty;
            }
        }

        /// <summary>Kuralın kısa açıklaması: ne değişir, ödülü ne.</summary>
        public static string DescriptionOf(RoomRule rule)
        {
            switch (rule)
            {
                case RoomRule.Darkness: return RuleValues.Text("rule.description.darkness");
                case RoomRule.GiantHunt: return RuleValues.Text("rule.description.giant_hunt");
                case RoomRule.BoneLegion: return RuleValues.Text("rule.description.bone_legion");
                case RoomRule.BloodMoon: return RuleValues.Text("rule.description.blood_moon");
                case RoomRule.GoldRush: return RuleValues.Text("rule.description.gold_rush");
                case RoomRule.Relics: return RuleValues.Text("rule.description.relics");
                case RoomRule.Mystery: return RuleValues.Text("rule.description.mystery");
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
