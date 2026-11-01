using System.IO;
using System.Linq;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Açılış sahnesi: Unity'nin "Made with Unity" ekranı kapatılır, oyun bu sahneyle açılır (build listesinde ilk sıra),
    /// kristal amblem animasyonu ve başlıktan sonra ana menüye geçer.
    /// Kareler PixelLab animate_image ile menü ambleminden üretildi: Art/UI/Intro/intro_crystal_NN.png.
    /// </summary>
    public static class IntroSceneBuilder
    {
        public const string FrameFolder = "Assets/_Project/Art/UI/Intro";

        public static string ScenePath(string root) => root + "/Scenes/Intro.unity";

        [MenuItem("Tools/Shards/Create Intro Scene")]
        private static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var path = BuildAndSave(SandboxSceneBuilder.DefaultRoot);
            Debug.Log($"Giriş sahnesi oluşturuldu: {path}");
        }

        /// <summary>Sahneyi kurar, kaydeder, build listesinin başına koyar ve Unity açılış ekranını kapatır.</summary>
        public static string BuildAndSave(string root)
        {
            var scene = Build(root);
            var scenePath = ScenePath(root);
            EditorSceneManager.SaveScene(scene, scenePath);
            MainMenuSceneBuilder.PutFirstInBuildSettings(scenePath);
            DisableUnitySplash();
            return scenePath;
        }

        public static void DisableUnitySplash()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            AssetDatabase.SaveAssets();
        }

        public static Sprite[] LoadFrames() =>
            Directory.GetFiles(FrameFolder, "intro_crystal_*.png")
                .Select(p => p.Replace('\\', '/'))
                .OrderBy(p => p)
                .Select(SandboxSceneBuilder.LoadSprite)
                .ToArray();

        /// <summary>Sahneyi kurar, kaydetmez.</summary>
        public static Scene Build(string root)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SandboxSceneBuilder.EnsureFolder(root + "/Scenes");

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SandboxSceneBuilder.ReferenceWidth * 4, SandboxSceneBuilder.ReferenceHeight * 4);
            scaler.matchWidthOrHeight = 1f;

            var introGo = new GameObject("IntroScreen", typeof(RectTransform));
            introGo.transform.SetParent(canvasGo.transform, false);
            UiFactory.Stretch((RectTransform)introGo.transform);
            introGo.AddComponent<IntroScreen>().Bind(LoadFrames(), HudBuilder.PixelFont(), MainMenuSceneBuilder.ScenePath(root));
            return scene;
        }
    }
}
