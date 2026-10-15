using System.Collections.Generic;
using System.Text;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Run sonu ekranında gösterilen özet: sonuç, ulaşılan bölüm, öldürülen düşman, yükseltmeler ve seed.
    /// Seed hata tekrarı içindir: aynı seed aynı haritaları üretir.
    /// </summary>
    public class RunSummary
    {
        public const string VictoryTitle = "Zafer!";
        public const string DefeatTitle = "Öldün";

        public bool Victory;
        public int RoomNumber;
        public int TotalRooms;
        public int Kills;
        public bool BossReached;
        public ulong Seed;
        public readonly List<string> Upgrades = new List<string>();

        public string Title => Victory ? VictoryTitle : DefeatTitle;

        /// <summary>Aynı yükseltme birden fazla alındıysa "Güç ×2" şeklinde birleştirir, alınış sırasını korur.</summary>
        public static string FormatUpgrades(IReadOnlyList<string> names)
        {
            if (names.Count == 0)
                return "yok";

            var order = new List<string>();
            var counts = new Dictionary<string, int>();
            foreach (var name in names)
            {
                if (counts.ContainsKey(name))
                {
                    counts[name]++;
                }
                else
                {
                    counts[name] = 1;
                    order.Add(name);
                }
            }

            var text = new StringBuilder();
            foreach (var name in order)
            {
                if (text.Length > 0)
                    text.Append(", ");
                text.Append(name);
                if (counts[name] > 1)
                    text.Append(" ×").Append(counts[name]);
            }
            return text.ToString();
        }

        public string Progress => BossReached ? "Boss odası" : $"Bölüm {RoomNumber}/{TotalRooms}";

        public string Body() =>
            $"{Progress}   ·   {Kills} düşman\n" +
            $"Yükseltmeler: {FormatUpgrades(Upgrades)}\n" +
            $"Seed: {Seed}";
    }
}
