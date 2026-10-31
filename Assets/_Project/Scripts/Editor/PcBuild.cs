using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Windows (64 bit) oyun klasörünü alır: Builds/Windows/ShardsOfTheRealm.exe ve yanındaki veri klasörü (hepsi birlikte
    /// taşınmalı). Platform Windows değilse önce ona geçer (asset'ler yeniden içe aktarılır, uzun sürer). Simge telefondakiyle
    /// aynı kristal amblem (koyu kare zemin).
    /// Menü: Tools/Shards/PC Build Al.
    /// </summary>
    public static class PcBuild
    {
        public const string ExePath = "Builds/Windows/ShardsOfTheRealm.exe";
        public const string IconPath = AndroidSetup.IconFolder + "/icon_full.png";

        /// <summary>exe'nin ve pencerenin simgesi: her boyuta aynı doku (Unity küçültür).</summary>
        public static bool ApplyIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null)
            {
                Debug.LogWarning("PC simgesi bulunamadı: " + IconPath);
                return false;
            }
            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (var i = 0; i < icons.Length; i++)
                icons[i] = icon;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool SwitchToWindows() =>
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64
            || EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

        [MenuItem("Tools/Shards/PC Build Al")]
        public static string Build()
        {
            if (!SwitchToWindows())
                return "Platform Windows'a geçirilemedi";
            ApplyIcon();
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
