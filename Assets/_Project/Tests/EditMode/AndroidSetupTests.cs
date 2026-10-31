using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;

namespace ShardsOfTheRealm.Tests
{
    public class AndroidSetupTests
    {
        [Test]
        public void ProjectSettings_AreReadyForAndroid()
        {
            var android = NamedBuildTarget.Android;
            Assert.AreEqual(AndroidSetup.PackageName, PlayerSettings.GetApplicationIdentifier(android));
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(android));
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "Play Store ARM64 ister");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait, "Yalnızca yatay");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown, "Yalnızca yatay");
            Assert.IsFalse(PlayerSettings.Android.renderOutsideSafeArea, "Çentik HUD'u kesmesin");
            foreach (var icon in PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive))
                Assert.IsNotNull(icon.GetTexture(1), "Uyarlanır simgenin ön katmanı");
        }
    }
}
