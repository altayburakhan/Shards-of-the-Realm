using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Android ayarları: yatay ekran (iki yöne döner), paket adı, IL2CPP + ARM64, çentikli ekranlarda oyun güvenli alanda,
    /// uygulama simgesi (kristal amblem). Yalnızca Android'e ait ayarları değiştirir; PC sürümüne dokunmaz (şirket ve ürün
    /// adı aynı kalır, çünkü PC'deki kayıt klasörü onlara bağlı). Menü: Tools/Shards/Android Ayarları.
    /// </summary>
    public static class AndroidSetup
    {
        public const string PackageName = "com.altayburakhan.shardsoftherealm";
        public const AndroidSdkVersions MinSdk = AndroidSdkVersions.AndroidApiLevel26;
        public const string IconFolder = "Assets/_Project/Art/UI/AppIcon";

        private static readonly NamedBuildTarget Android = NamedBuildTarget.Android;

        [MenuItem("Tools/Shards/Android Ayarları")]
        public static void Apply()
        {
            PlayerSettings.SetApplicationIdentifier(Android, PackageName);
            PlayerSettings.Android.minSdkVersion = MinSdk;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Yalnızca dik (SHA-140, hybrid-casual): telefon dik tutulur; PC yatay kalır.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Tam ekran; kamera çentiğin altına girmez, HUD ve tuşlar kesilmez.
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = false;

            ApplyIcons();
            AssetDatabase.SaveAssets();
        }

        private static void ApplyIcons()
        {
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/icon_foreground.png");
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/icon_background.png");
            if (foreground == null || background == null)
            {
                Debug.LogWarning("Android simgeleri bulunamadı: " + IconFolder);
                return;
            }

            // Uyarlanır simge: 1. katman arka plan, 2. katman ön plan.
            SetIcons(AndroidPlatformIconKind.Adaptive, background, foreground);
        }

        private static void SetIcons(PlatformIconKind kind, params Texture2D[] layers)
        {
            var icons = PlayerSettings.GetPlatformIcons(Android, kind);
            foreach (var icon in icons)
                icon.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(Android, kind, icons);
        }

        public const string ApkPath = "Builds/Android/ShardsOfTheRealm.apk";

        /// <summary>
        /// Telefona kopyalanıp kurulacak APK'yı alır (Build Settings'teki sahnelerle, hata ayıklama imzasıyla).
        /// Menü: Tools/Shards/Android APK Al. Çıktı: proje klasöründe Builds/Android.
        /// </summary>
        [MenuItem("Tools/Shards/Android APK Al")]
        public static string BuildApk()
        {
            if (!SwitchToAndroid())
                return "Platform Android'e geçirilemedi";
            EditorUserBuildSettings.buildAppBundle = false;
            ResolveAndroidDependencies();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ApkPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            var summary = report.summary;
            var result = summary.result + " · " + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB · " +
                summary.totalTime.ToString(@"mm\:ss") + " · " + summary.totalErrors + " hata";
            Debug.Log("Android APK: " + result + " · " + ApkPath);
            return result;
        }

        /// <summary>
        /// Firebase'in Android kütüphanelerini (SHA-127) Gradle şablonlarına (Assets/Plugins/Android) yazar: External
        /// Dependency Manager'ın çözücüsü pencere açmadan, eşzamanlı çalışır. Paket yoksa bir şey yapmaz.
        /// </summary>
        public static void ResolveAndroidDependencies()
        {
            System.Type resolver = null;
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                resolver = assembly.GetType("GooglePlayServices.PlayServicesResolver");
                if (resolver != null)
                    break;
            }
            var resolve = resolver?.GetMethod("ResolveSync", new[] { typeof(bool) });
            if (resolve == null)
            {
                Debug.LogWarning("Android bağımlılık çözücüsü (External Dependency Manager) bulunamadı.");
                return;
            }
            var ok = (bool)resolve.Invoke(null, new object[] { true });
            Debug.Log("Android bağımlılıkları: " + (ok ? "çözüldü" : "ÇÖZÜLEMEDİ"));
            EscapeLocalRepoPath();
        }

        private const string SettingsTemplatePath = "Assets/Plugins/Android/settingsTemplate.gradle";
        private const string LocalRepoUri = "$/file:///**DIR_UNITYPROJECT**/$.replace(\"\\\\\", \"/\")";

        /// <summary>
        /// Çözücü yerel Firebase deposunu "file:///.../Shards of the Realm/..." diye yazar; Gradle 9 boşluklu URI'yi
        /// dosyaya çeviremez ve derleme düşer. Boşluklar %20 olur. Çözücü bloğu her çalışmada yeniden yazdığı için
        /// her çözümden sonra yapılır.
        /// </summary>
        private static void EscapeLocalRepoPath()
        {
            if (!System.IO.File.Exists(SettingsTemplatePath))
                return;
            var text = System.IO.File.ReadAllText(SettingsTemplatePath);
            if (!text.Contains(LocalRepoUri) || text.Contains(LocalRepoUri + ".replace(\" \", \"%20\")"))
                return;
            System.IO.File.WriteAllText(SettingsTemplatePath, text.Replace(LocalRepoUri, LocalRepoUri + ".replace(\" \", \"%20\")"));
        }

        /// <summary>Android ayarlarını uygular ve etkin platformu Android yapar (asset'ler yeniden içe aktarılır, uzun sürer).</summary>
        public static bool SwitchToAndroid()
        {
            Apply();
            return EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android
                || EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }
    }
}
