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

        private static readonly (GoldSource source, string label)[] Rows =
        {
            (GoldSource.Enemy, "Düşmanlar"),
            (GoldSource.Elite, "Elitler"),
            (GoldSource.Chest, "Sandıklar"),
            (GoldSource.Room, "Bölümler"),
            (GoldSource.Boss, "Boss"),
        };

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
                text.Append(label).Append("  <color=").Append(GoldColor).Append(">+")
                    .Append(report.EarnedFrom(source)).Append("</color>\n");
            }

            if (report.Lost > 0)
            {
                if (row++ >= shown)
                    return text.ToString();
                text.Append("<color=").Append(LostColor).Append(">Ölüm: riskteki altının yarısı kayboldu  -")
                    .Append(report.Lost).Append("</color>\n");
            }

            if (row >= shown)
                return text.ToString();
            var count = Mathf.Clamp01((elapsed - row * RowSeconds) / CountSeconds);
            var kept = Mathf.RoundToInt(report.Kept * count);
            var bank = report.BankAfter - report.Kept + kept;
            text.Append("Kasaya  <color=").Append(GoldColor).Append(">+").Append(kept).Append("</color>")
                .Append("     Kasa: <color=").Append(GoldColor).Append(">").Append(bank).Append("</color>");
            return text.ToString();
        }
    }
}
