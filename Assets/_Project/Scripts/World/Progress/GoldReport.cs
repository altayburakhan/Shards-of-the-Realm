namespace ShardsOfTheRealm.World
{
    /// <summary>Altının geldiği yer (run sonu dökümü için).</summary>
    public enum GoldSource
    {
        Enemy,
        Elite,
        Chest,
        Room,
        Boss,
    }

    /// <summary>Biten bir run'ın altın dökümü: kaynaklara göre kazanılan, güvencede / riskte, kasaya geçen, kaybolan.</summary>
    public class GoldReport
    {
        public const int SourceCount = 5;

        public readonly int[] Earned = new int[SourceCount];
        public bool Victory;
        public int Secured;
        public int AtRisk;
        /// <summary>Kasaya geçen.</summary>
        public int Kept;
        /// <summary>Ölünce kaybolan (riskteki altının yarısı).</summary>
        public int Lost;
        /// <summary>Kasanın yeni değeri.</summary>
        public int BankAfter;

        public int EarnedFrom(GoldSource source) => Earned[(int)source];

        public int Total => Secured + AtRisk;
    }
}
