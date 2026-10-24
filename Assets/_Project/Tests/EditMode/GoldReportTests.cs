using NUnit.Framework;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;

namespace ShardsOfTheRealm.Tests
{
    public class GoldReportTests
    {
        private static GoldReport Report(bool victory)
        {
            var report = new GoldReport { Victory = victory, Secured = 30, AtRisk = 21 };
            report.Earned[(int)GoldSource.Enemy] = 25;
            report.Earned[(int)GoldSource.Elite] = 8;
            report.Earned[(int)GoldSource.Chest] = 10;
            report.Earned[(int)GoldSource.Room] = 8;
            report.Kept = victory ? 51 : RunGold.KeptOnDeath(30, 21);
            report.Lost = report.Total - report.Kept;
            report.BankAfter = 200 + report.Kept;
            return report;
        }

        [Test]
        public void Breakdown_RowsOpenOneByOne_ThenBankCountsUp()
        {
            var report = Report(false);
            StringAssert.Contains("Düşmanlar", GoldBreakdown.Text(report, 0f));
            StringAssert.DoesNotContain("Elitler", GoldBreakdown.Text(report, 0f), "Satırlar tek tek açılır");

            var done = GoldBreakdown.Text(report, GoldBreakdown.Duration(report) + 1f);
            StringAssert.Contains("Elitler", done);
            StringAssert.Contains("Boss", done);
            StringAssert.Contains("kayboldu  -11", done, "21'in yarısı (aşağı) kalır, 11 kaybolur");
            StringAssert.Contains($"+{report.Kept}<", done);
            StringAssert.Contains($">{report.BankAfter}<", done);
        }

        [Test]
        public void Rows_OpenOneByOne_TotalCountsAfterThem()
        {
            var report = Report(false);
            Assert.AreEqual(GoldBreakdown.Rows.Length + 1, GoldBreakdown.ListedRows(report), "Ölünce kayıp satırı da var");
            Assert.AreEqual(GoldBreakdown.Rows.Length, GoldBreakdown.ListedRows(Report(true)));
            Assert.AreEqual(1, GoldBreakdown.RowsShown(0f));
            Assert.AreEqual(3, GoldBreakdown.RowsShown(GoldBreakdown.RowSeconds * 2.5f));

            var start = GoldBreakdown.ListedRows(report) * GoldBreakdown.RowSeconds;
            Assert.AreEqual(0, GoldBreakdown.CountedTotal(report, start).kept, "Satırlar bitmeden sayılmaz");
            var (kept, bank) = GoldBreakdown.CountedTotal(report, start + GoldBreakdown.CountSeconds);
            Assert.AreEqual(report.Kept, kept);
            Assert.AreEqual(report.BankAfter, bank);
        }

        [Test]
        public void Victory_LosesNothing()
        {
            var done = GoldBreakdown.Text(Report(true), 10f);
            StringAssert.DoesNotContain("kayboldu", done);
            StringAssert.Contains("+51<", done);
        }

        [Test]
        public void Gold_TracksEarnedBySource()
        {
            var gold = new RunGold();
            gold.Add(3, GoldSource.Enemy);
            gold.Add(7, GoldSource.Elite);
            gold.Add(10, GoldSource.Chest);
            gold.Add(2, GoldSource.Enemy);
            Assert.AreEqual(5, gold.EarnedFrom(GoldSource.Enemy));
            Assert.AreEqual(7, gold.EarnedFrom(GoldSource.Elite));
            Assert.AreEqual(10, gold.EarnedFrom(GoldSource.Chest));
            gold.Reset();
            Assert.AreEqual(0, gold.EarnedFrom(GoldSource.Chest));
        }
    }
}
