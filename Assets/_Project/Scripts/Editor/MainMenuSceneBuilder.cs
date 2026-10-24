using System.IO;
using System.Linq;
using ShardsOfTheRealm.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Ana menü sahnesini (kamera, Canvas, EventSystem, MainMenuScreen) kurar.
    /// Oyun bu sahneden başlasın diye build ayarlarında ilk sıraya konur.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        public const string BackgroundPath = "Assets/_Project/Art/UI/MainMenu/menu_background.png";
        public const string EmblemPath = "Assets/_Project/Art/UI/MainMenu/menu_emblem.png";

        public static string ScenePath(string root) => root + "/Scenes/MainMenu.unity";

        [MenuItem("Tools/Shards/Create Main Menu Scene")]
        private static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var root = SandboxSceneBuilder.DefaultRoot;
            var scenePath = ScenePath(root);
            if (File.Exists(scenePath) &&
                !EditorUtility.DisplayDialog("Ana Menü", "Ana menü sahnesi zaten var. Yeniden oluşturulsun mu?", "Evet", "Vazgeç"))
                return;

            var scene = Build(root);
            EditorSceneManager.SaveScene(scene, scenePath);
            PutFirstInBuildSettings(scenePath);
            Debug.Log($"Ana menü sahnesi oluşturuldu: {scenePath}");
        }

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

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SandboxSceneBuilder.ReferenceWidth * 2, SandboxSceneBuilder.ReferenceHeight * 2);

            var menuGo = new GameObject("MainMenuScreen", typeof(RectTransform));
            menuGo.transform.SetParent(canvasGo.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)menuGo.transform);
            var font = HudBuilder.PixelFont();
            // Sınıf seçilince karakter yaratma ekranı açılır; oradan zindana geçilir.
            var menu = menuGo.AddComponent<MainMenuScreen>();
            // PixelLab: alacakaranlıkta diyar manzarası (gökte parçalanan kristal) ve kristal amblemi.
            menu.SetArt(SandboxSceneBuilder.LoadSprite(BackgroundPath), SandboxSceneBuilder.LoadSprite(EmblemPath),
                HudBuilder.SlotSprite());
            menu.Bind(CharacterCreationSceneBuilder.ScenePath(root), font);
            menu.SetCampScene(CampSceneBuilder.ScenePath(root));

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // Menü imleci (karakter yaratmayla aynı).
            CursorBuilder.AddMenuCursor();
            return scene;
        }

        /// <summary>Sahneyi build listesinin başına taşır (yoksa ekler); oyun bu sahneyle açılır.</summary>
        public static void PutFirstInBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != scenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
