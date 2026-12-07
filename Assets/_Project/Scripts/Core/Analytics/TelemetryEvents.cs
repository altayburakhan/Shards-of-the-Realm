namespace ShardsOfTheRealm.Core.Analytics
{
    /// <summary>
    /// Olay adları (SHA-126). Değiştirmeden önce Docs/Analytics/olay_sozlugu.md'ye bakın: ad değişirse BigQuery
    /// sorgularında eski ve yeni veri ayrışır. Oturum, ilk açılış ve etkileşim süresini Firebase kendisi toplar
    /// (session_start, first_open, user_engagement); burada yoktur.
    /// </summary>
    public static class TelemetryEvents
    {
        public const string RunStart = "run_start";
        public const string RunEnd = "run_end";
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string PlayerDeath = "player_death";
        public const string BossStart = "boss_start";
        public const string BossDefeated = "boss_defeated";
        public const string UpgradeChosen = "upgrade_chosen";
        public const string ScrollGained = "scroll_gained";
        public const string ItemCrafted = "item_crafted";

        public static readonly string[] All =
        {
            RunStart, RunEnd, LevelStart, LevelComplete, PlayerDeath, BossStart, BossDefeated, UpgradeChosen,
            ScrollGained, ItemCrafted,
        };
    }
}
