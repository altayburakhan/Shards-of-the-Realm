using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>Kalıcı ilerleme (progress.json) için editör kısayolları. Onay penceresi açmaz.</summary>
    public static class ProgressMenu
    {
        [MenuItem("Tools/Shards/Progress/Reset Progress")]
        public static void ResetProgress()
        {
            ProgressStore.Reset();
            Debug.Log($"İlerleme sıfırlandı: {ProgressStore.FilePath}");
        }

        /// <summary>Bütün bölgeleri bitirilmiş sayar (sonraki bölgeleri denemek için; SHA-272).</summary>
        [MenuItem("Tools/Shards/Progress/Unlock All Regions")]
        public static void UnlockAllRegions()
        {
            var data = ProgressStore.Load();
            foreach (var region in Regions.All)
                data.CompleteRegion(region.Id);
            ProgressStore.Save(data);
            Debug.Log("Bütün bölgeler açıldı.");
        }

        [MenuItem("Tools/Shards/Progress/Show Progress File")]
        public static void ShowProgressFile() => EditorUtility.RevealInFinder(ProgressStore.FilePath);
    }
}
