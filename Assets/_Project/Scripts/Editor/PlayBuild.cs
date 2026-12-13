using System.Collections.Generic;
using System.IO;
using Unity.Android.Types;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Google Play'e yüklenecek AAB (SHA-234). Menü: Tools/Shards/Android AAB Al (Play). Çıktı: Builds/Android/
    /// ShardsOfTheRealm-v{sürüm}-{kod}.aab. Yükleme anahtarı proje kökündeki Keystore klasöründe (git'e girmez):
    /// shards-upload.keystore ve şifrelerin olduğu keystore.properties. Her AAB'de sürüm kodu bir artar (Play aynı kodu
    /// ikinci kez kabul etmez); derleme düşerse kod geri alınır. Yerel semboller pakete girer (Play'in çökme raporları
    /// okunur olsun). İmza ayarı yalnız derleme süresince açık kalır: telefona APK alırken (Android APK Al) hata ayıklama
    /// imzası kullanılmaya devam eder.
    /// </summary>
    public static class PlayBuild
    {
        public const string KeystoreFolder = "Keystore";
        public const string KeystoreFile = KeystoreFolder + "/shards-upload.keystore";
        public const string PropertiesFile = KeystoreFolder + "/keystore.properties";
        public const string OutputFolder = "Builds/Android";

        [MenuItem("Tools/Shards/Android AAB Al (Play)")]
        public static string BuildAab()
        {
            var keys = ReadProperties(PropertiesFile);
            if (!File.Exists(KeystoreFile) || keys == null || !keys.ContainsKey("storePassword") || !keys.ContainsKey("keyAlias"))
            {
                var missing = "Yükleme anahtarı bulunamadı: " + KeystoreFile + " ve " + PropertiesFile;
                Debug.LogError(missing);
                return missing;
            }
            if (!AndroidSetup.SwitchToAndroid())
                return "Platform Android'e geçirilemedi";
            AndroidSetup.ResolveAndroidDependencies();

            var previousCode = PlayerSettings.Android.bundleVersionCode;
            var code = previousCode + 1;
            PlayerSettings.Android.bundleVersionCode = code;
            var path = $"{OutputFolder}/ShardsOfTheRealm-v{PlayerSettings.bundleVersion}-{code}.aab";

            var previousSymbols = UserBuildSettings.DebugSymbols.level;
            var previousFormat = UserBuildSettings.DebugSymbols.format;
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
            UserBuildSettings.DebugSymbols.level = DebugSymbolLevel.SymbolTable;
            UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.IncludeInBundle;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(KeystoreFile);
            PlayerSettings.Android.keystorePass = keys["storePassword"];
            PlayerSettings.Android.keyaliasName = keys["keyAlias"];
            PlayerSettings.Android.keyaliasPass = keys.TryGetValue("keyPassword", out var keyPass) ? keyPass : keys["storePassword"];

            string result;
            try
            {
                Directory.CreateDirectory(OutputFolder);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                    locationPathName = path,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });
                var summary = report.summary;
                var ok = summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
                if (!ok)
                    PlayerSettings.Android.bundleVersionCode = previousCode;
                result = summary.result + " · sürüm " + PlayerSettings.bundleVersion + " (" + (ok ? code : previousCode) + ") · " +
                    (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB · " + summary.totalTime.ToString(@"mm\:ss") +
                    " · " + summary.totalErrors + " hata" + (ok ? " · " + path : "");
            }
            finally
            {
                // Şifreler ProjectSettings'e yazılmasın, APK hata ayıklama imzasına dönsün.
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
                EditorUserBuildSettings.buildAppBundle = false;
                UserBuildSettings.DebugSymbols.level = previousSymbols;
                UserBuildSettings.DebugSymbols.format = previousFormat;
                AssetDatabase.SaveAssets();
            }
            Debug.Log("Android AAB: " + result);
            return result;
        }

        private static Dictionary<string, string> ReadProperties(string path)
        {
            if (!File.Exists(path))
                return null;
            var values = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(path))
            {
                var at = line.IndexOf('=');
                if (at > 0 && !line.TrimStart().StartsWith("#"))
                    values[line.Substring(0, at).Trim()] = line.Substring(at + 1).Trim();
            }
            return values;
        }
    }
}
