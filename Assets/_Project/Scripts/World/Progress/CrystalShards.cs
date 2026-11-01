using ShardsOfTheRealm.Gameplay.Enemies;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Kristal Parçaları (oyunun adı): her biyomu çarpıklaştıran kristal üç parçaya bölünmüş, parçalar biyomun üç boss'unda
    /// (zindan: Deli Asker 0, Dev Minotor 1, son boss 2 - henüz yok). Boss yenilince parçası kalıcı kaydedilir (sonra ölünse
    /// de kaybolmaz), bir daha düşmez. Üç parça tableti tamamlar: sandık havuzuna yeni bir temel özellik katılır
    /// (UpgradeDefinition.requiredTablet).
    /// </summary>
    public static class CrystalShards
    {
        public const int PiecesPerTablet = 3;
        /// <summary>Zindan biyomunun tableti.</summary>
        public const string DungeonTablet = "dungeon";

        public static string Key(string tablet, int index) => tablet + ":" + index;

        /// <summary>Bu boss'un parçası var mı (tablet ve sıra)?</summary>
        public static bool HasShard(BossDefinition boss) =>
            boss != null && !string.IsNullOrEmpty(boss.shardTablet) && boss.shardIndex >= 0 && boss.shardIndex < PiecesPerTablet;

        /// <summary>Sonuç: yeni mi, tabletteki parça sayısı, tablet bu parçayla mı tamamlandı.</summary>
        public readonly struct Result
        {
            public readonly bool IsNew;
            public readonly int Count;
            public readonly bool CompletedNow;

            public Result(bool isNew, int count, bool completedNow)
            {
                IsNew = isNew;
                Count = count;
                CompletedNow = completedNow;
            }
        }

        /// <summary>Parçayı kayda ekler (yeniyse) ve kaydeder.</summary>
        public static Result Collect(string tablet, int index)
        {
            var data = ProgressStore.Load();
            var added = data.AddShard(tablet, index);
            if (added)
                ProgressStore.Save(data);
            var count = data.ShardCount(tablet);
            return new Result(added, count, added && count >= PiecesPerTablet);
        }

        public static bool IsTabletComplete(string tablet) =>
            string.IsNullOrEmpty(tablet) || ProgressStore.Load().IsTabletComplete(tablet);
    }
}
