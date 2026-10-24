using System;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bir run'da toplanan altın. Toplanan altın önce risktedir; ölüm meleğiyle konuşunca güvenceye geçer.
    /// Ölünce (ya da run yarıda kalınca) güvencedekinin hepsi ve risktekinin yarısı kasaya geçer; zaferde hepsi.
    /// </summary>
    public class RunGold
    {
        public int Secured { get; private set; }
        public int AtRisk { get; private set; }
        public int Total => Secured + AtRisk;

        private readonly int[] earned = new int[GoldReport.SourceCount];

        /// <summary>Bu kaynaktan kazanılan altın.</summary>
        public int EarnedFrom(GoldSource source) => earned[(int)source];

        /// <summary>(güvencede, riskte) değişti.</summary>
        public event Action<int, int> Changed;

        /// <summary>Ölünce kasaya geçen: güvencedeki + riskteki altının yarısı (aşağı yuvarlanır).</summary>
        public static int KeptOnDeath(int secured, int atRisk) => Math.Max(0, secured) + Math.Max(0, atRisk) / 2;

        public int KeptOnDeath() => KeptOnDeath(Secured, AtRisk);

        public void Add(int amount, GoldSource source = GoldSource.Enemy)
        {
            if (amount <= 0)
                return;
            AtRisk += amount;
            earned[(int)source] += amount;
            Changed?.Invoke(Secured, AtRisk);
        }

        /// <summary>Riskteki altını güvenceye alır (ölüm meleği). Güvenceye geçen miktarı döner.</summary>
        public int SecureAll()
        {
            var moved = AtRisk;
            if (moved <= 0)
                return 0;
            Secured += moved;
            AtRisk = 0;
            Changed?.Invoke(Secured, AtRisk);
            return moved;
        }

        public void Reset()
        {
            Secured = 0;
            AtRisk = 0;
            System.Array.Clear(earned, 0, earned.Length);
            Changed?.Invoke(Secured, AtRisk);
        }
    }
}
