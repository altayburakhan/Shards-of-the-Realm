using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Windows (64 bit) oyun klasörünü alır: Builds/Windows/ShardsOfTheRealm.exe ve yanındaki veri klasörü (hepsi birlikte
    /// taşınmalı). Platform Windows değilse önce ona geçer (asset'ler yeniden içe aktarılır, uzun sürer).
    /// Menü: Tools/Shards/PC Build Al.
    /// </summary>
    public static class PcBuild
    {
        public const string ExePath = "Builds/Windows/ShardsOfTheRealm.exe";

        public static bool SwitchToWindows() =>
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64
            || EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

        [MenuItem("Tools/Shards/PC Build Al")]
        public static string Build()
        {
            if (!SwitchToWindows())
                return "Platform Windows'a geçirilemedi";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ExePath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            var summary = report.summary;
            var result = summary.result + " · " + summary.totalTime.ToString(@"mm\:ss") + " · " + summary.totalErrors + " hata";
            Debug.Log("PC build: " + result + " · " + ExePath);
            return result;
        }
    }
}
