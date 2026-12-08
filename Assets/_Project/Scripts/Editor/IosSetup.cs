using UnityEditor;
using UnityEditor.Build;
using UnityEngine.iOS;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// iOS ayarları (AndroidSetup'ın eşi): paket adı Android'le aynı, yatay ekran (iki yöne döner), tam ekran, ana ekran
    /// çizgisi gizli ve kenardan kaydırma hareketleri oyunu bölmez (sol çubuk ekran kenarına yakın), uygulama simgesi
    /// (kristal amblem). Yalnızca iOS ayarlarını değiştirir; PC ve Android'e dokunmaz. Menü: Tools/Shards/iOS Ayarları.
    /// Dokunmatik kontroller ve mobil arayüz Application.isMobilePlatform'a bakar, iOS'ta da kendiliğinden açılır.
    /// </summary>
    public static class IosSetup
    {
        public const string BundleId = AndroidSetup.PackageName;
        public const string MinimumOs = "15.0";
        public const string XcodeFolder = "Builds/iOS";

        private static readonly NamedBuildTarget Ios = NamedBuildTarget.iOS;

        [MenuItem("Tools/Shards/iOS Ayarları")]
        public static void Apply()
        {
            PlayerSettings.SetApplicationIdentifier(Ios, BundleId);
            PlayerSettings.iOS.targetOSVersionString = MinimumOs;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            // Xcode imzayı Apple hesabıyla kendisi yapar (ücretsiz hesapla da telefona kurulur, 7 gün geçerli).
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;

            // Yalnızca dik (SHA-140; Android ile aynı ortak ayar).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.statusBarHidden = true;
            // Alttaki ana ekran çizgisi soluk kalır; ekranın kenarından kaydırma ilk dokunuşta oyuna gider (çubuk sol
            // altta, takla ve saldırı sağ altta: yürürken yanlışlıkla uygulamadan çıkılmasın).
            PlayerSettings.iOS.hideHomeButton = true;
            PlayerSettings.iOS.deferSystemGesturesMode = SystemGestureDeferMode.All;

            ApplyIcon();
            AssetDatabase.SaveAssets();
        }

        private static void ApplyIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AndroidSetup.IconFolder + "/icon_full.png");
            if (icon == null)
            {
                Debug.LogWarning("iOS simgesi bulunamadı: " + AndroidSetup.IconFolder + "/icon_full.png");
                return;
            }
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(Ios))
            {
                var icons = PlayerSettings.GetPlatformIcons(Ios, kind);
                foreach (var slot in icons)
                    slot.SetTexture(icon);
                PlayerSettings.SetPlatformIcons(Ios, kind, icons);
            }
        }

        /// <summary>
        /// Xcode projesini alır (Build Settings'teki sahnelerle). Windows'ta yalnızca proje çıkar: telefona kurmak için
        /// klasör bir Mac'e taşınıp Xcode'da açılır (Unity-iPhone.xcodeproj), Apple hesabı seçilip telefona çalıştırılır.
        /// Menü: Tools/Shards/iOS Xcode Projesi Al. Çıktı: proje klasöründe Builds/iOS.
        /// </summary>
        [MenuItem("Tools/Shards/iOS Xcode Projesi Al")]
        public static string BuildXcodeProject()
        {
            if (!SwitchToIos())
                return "Platform iOS'a geçirilemedi";
            System.IO.Directory.CreateDirectory(XcodeFolder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = XcodeFolder,
                target = BuildTarget.iOS,
                options = BuildOptions.None,
            });
            var summary = report.summary;
            var result = summary.result + " · " + summary.totalTime.ToString(@"mm\:ss") + " · " + summary.totalErrors + " hata";
            Debug.Log("iOS Xcode projesi: " + result + " · " + XcodeFolder);
            return result;
        }

        /// <summary>iOS ayarlarını uygular ve etkin platformu iOS yapar (asset'ler yeniden içe aktarılır, uzun sürer).</summary>
        public static bool SwitchToIos()
        {
            Apply();
            return EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS
                || EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
        }
    }
}
