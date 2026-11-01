using ShardsOfTheRealm.Core.Localization;
using System.Text;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Run sonu ekranındaki altın dökümü (saf hesap): kaynak satırları tek tek açılır, ölünce kaybolan altın kırmızı,
    /// en altta kasaya geçen altın ve yeni kasa sayarak dolar.
    /// </summary>
    public static class GoldBreakdown
    {
        public const float RowSeconds = 0.22f;
        public const float CountSeconds = 0.7f;
        public const string GoldColor = "#FFD45A";
        public const string LostColor = "#FF6A5A";

        public static readonly (GoldSource source, string label)[] Rows =
        {
            (GoldSource.Enemy, Loc.Key("runend.row.enemies")),
            (GoldSource.Elite, Loc.Key("runend.row.elites")),
            (GoldSource.Chest, Loc.Key("runend.row.chests")),
            (GoldSource.Room, Loc.Key("runend.row.rooms")),
            (GoldSource.Boss, Loc.Key("runend.row.boss")),
        };

        /// <summary>Ekranda açılmış satır sayısı (kaynak satırları, varsa kayıp satırı; toplam en son).</summary>
        public static int RowsShown(float elapsed) => Mathf.FloorToInt(Mathf.Max(0f, elapsed) / RowSeconds) + 1;

        /// <summary>Kaynak ve kayıp satırlarının sayısı (toplam satırı hariç).</summary>
        public static int ListedRows(GoldReport report) => Rows.Length + (report != null && report.Lost > 0 ? 1 : 0);

        /// <summary>Toplam satırında o an yazan (kasaya geçen, yeni kasa); satırlar açıldıktan sonra sayarak dolar.</summary>
        public static (int kept, int bank) CountedTotal(GoldReport report, float elapsed)
        {
            if (report == null)
                return (0, 0);
            var start = ListedRows(report) * RowSeconds;
            var t = Mathf.Clamp01((elapsed - start) / CountSeconds);
            var kept = Mathf.RoundToInt(report.Kept * t);
            return (kept, report.BankAfter - report.Kept + kept);
        }

        /// <summary>Bütün satırların açılıp sayının dolması için geçen süre.</summary>
        public static float Duration(GoldReport report) =>
            (Rows.Length + (report != null && report.Lost > 0 ? 1 : 0)) * RowSeconds + CountSeconds;

        /// <summary>Ekran açıldıktan elapsed saniye sonra görünen döküm.</summary>
        public static string Text(GoldReport report, float elapsed)
        {
            if (report == null)
                return string.Empty;

            var text = new StringBuilder();
            var shown = Mathf.FloorToInt(elapsed / RowSeconds) + 1;
            var row = 0;
            foreach (var (source, label) in Rows)
            {
                if (row++ >= shown)
                    return text.ToString();
                text.Append(Loc.Get(label)).Append("  <color=").Append(GoldColor).Append(">+")
                    .Append(report.EarnedFrom(source)).Append("</color>\n");
            }

            if (report.Lost > 0)
            {
                if (row++ >= shown)
                    return text.ToString();
                text.Append("<color=").Append(LostColor).Append('>').Append(Loc.Get("runend.lost_half")).Append("  -")
                    .Append(report.Lost).Append("</color>\n");
            }

            if (row >= shown)
                return text.ToString();
            var count = Mathf.Clamp01((elapsed - row * RowSeconds) / CountSeconds);
            var kept = Mathf.RoundToInt(report.Kept * count);
            var bank = report.BankAfter - report.Kept + kept;
            text.Append(Loc.Get("runend.row.total")).Append("  <color=").Append(GoldColor).Append(">+").Append(kept).Append("</color>     ")
                .Append(Loc.Format("runend.bank", $"<color={GoldColor}>{bank}</color>"));
            return text.ToString();
        }
    }
}
