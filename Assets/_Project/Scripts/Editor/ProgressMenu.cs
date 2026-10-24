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

        [MenuItem("Tools/Shards/Progress/Show Progress File")]
        public static void ShowProgressFile() => EditorUtility.RevealInFinder(ProgressStore.FilePath);
    }
}
