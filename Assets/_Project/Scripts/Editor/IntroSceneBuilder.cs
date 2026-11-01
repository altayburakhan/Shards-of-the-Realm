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

        public const string StoryFolder = "Assets/_Project/Art/UI/Story";
        public const string StoryLightMusicPath = "Assets/_Project/Audio/Music/heavenly_loop.ogg";
        public const float StoryMusicVolume = 0.55f;

        /// <summary>Hikâye sahnelerinin metin anahtarları (tr.txt), resimlerle aynı sırada.</summary>
        public static readonly string[] StoryKeys =
        {
            Core.Localization.Loc.Key("story.1"), Core.Localization.Loc.Key("story.2"), Core.Localization.Loc.Key("story.3"),
            Core.Localization.Loc.Key("story.4"),
        };

        /// <summary>
        /// Hikâye resimleri (PixelLab, 320x180): 1 ve 2 menü arka planından düzenlendi (bütün kristal, parçalanma), 3 ve 4 aynı
        /// stilde (çarpıklaşmış zindan girişi, kapının önündeki maceracı).
        /// </summary>
        public static Sprite[] StoryPanels() =>
            Enumerable.Range(1, StoryKeys.Length).Select(i => SandboxSceneBuilder.LoadSprite($"{StoryFolder}/story_{i}.png")).ToArray();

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
            // Hikâye: amblemin üstünde ayrı katman (ilk açılışta ve menüden "Hikâye" ile oynar).
            var storyGo = new GameObject("StoryScreen", typeof(RectTransform));
            storyGo.transform.SetParent(canvasGo.transform, false);
            UiFactory.Stretch((RectTransform)storyGo.transform);
            var story = storyGo.AddComponent<StoryScreen>();
            story.Bind(StoryPanels(), StoryKeys, HudBuilder.PixelFont());
            introGo.AddComponent<IntroScreen>().Bind(LoadFrames(), HudBuilder.PixelFont(), MainMenuSceneBuilder.ScenePath(root),
                story);
            // Hikâyenin müziği: huzurlu sahnelerde aydınlık koro (isaiah658, "Heavenly Loop", CC0), parçalanma ve
            // çarpıklaşmada zindanın karanlık ortamı; amblem sessiz, menü kendi müziğini açar.
            story.SetMusic(AudioBuilder.LoadMusic(StoryLightMusicPath), AudioBuilder.LoadMusic(AudioBuilder.DungeonAmbiencePath),
                StoryMusicVolume);
            AudioBuilder.AddPlayer();
            return scene;
        }
    }
}
