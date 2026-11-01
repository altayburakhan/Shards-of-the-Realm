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
        /// <summary>Sınıf armalarının adları, ClassCatalog.All sırasıyla.</summary>
        public static readonly string[] ClassCrestIds = { "warrior", "mage", "ranger" };
        public static string ClassArtPath(string id) => $"Assets/_Project/Art/UI/MainMenu/class_{id}.png";
        /// <summary>Ayarlar düğmesinin çarkı (Tools/ui_art/gear_icon.py).</summary>
        public const string GearPath = "Assets/_Project/Art/UI/MainMenu/menu_gear.png";
        /// <summary>Soldaki karartmanın yatay gradyanı (64x1; solda koyu, sağda saydam). Yumuşak geçsin diye çift doğrusal.</summary>
        public const string ShadePath = "Assets/_Project/Art/UI/MainMenu/menu_shade.png";

        private static Sprite LoadShade()
        {
            var sprite = SandboxSceneBuilder.LoadSprite(ShadePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ShadePath);
            if (importer != null && importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadePath);
            }
            return sprite;
        }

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
            // Giriş sahnesi varsa oyun yine onunla açılsın (menü ikinci sırada).
            if (File.Exists(IntroSceneBuilder.ScenePath(root)))
                PutFirstInBuildSettings(IntroSceneBuilder.ScenePath(root));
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
            // 1280x720: menü düzeni bu ölçüde; piksel çizimler 1080p'de tam 3 kat.
            scaler.referenceResolution = new Vector2(SandboxSceneBuilder.ReferenceWidth * 4, SandboxSceneBuilder.ReferenceHeight * 4);
            // Yüksekliğe göre ölçeklenir: pencere 16:9'dan geniş de olsa dar da olsa dikey düzen (düğmeler) hep sığar.
            scaler.matchWidthOrHeight = 1f;

            var menuGo = new GameObject("MainMenuScreen", typeof(RectTransform));
            menuGo.transform.SetParent(canvasGo.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)menuGo.transform);
            var font = HudBuilder.PixelFont();
            // Sınıf seçilince karakter yaratma ekranı açılır; oradan zindana geçilir.
            var menu = menuGo.AddComponent<MainMenuScreen>();
            // PixelLab: alacakaranlıkta diyar manzarası (gökte parçalanan kristal) ve kristal amblemi.
            menu.SetArt(SandboxSceneBuilder.LoadSprite(BackgroundPath), SandboxSceneBuilder.LoadSprite(EmblemPath),
                HudBuilder.SlotSprite(), LoadShade());
            // PixelLab: sınıf armaları (ClassCatalog sırasıyla) ve kilitli sınıfların kilidi.
            menu.SetClassArt(System.Array.ConvertAll(ClassCrestIds, id => SandboxSceneBuilder.LoadSprite(ClassArtPath(id))),
                SandboxSceneBuilder.LoadSprite(ClassArtPath("padlock")));
            menu.Bind(CharacterCreationSceneBuilder.ScenePath(root), font);
            menu.SetCampScene(CampSceneBuilder.ScenePath(root));
            menu.SetIntroScene(IntroSceneBuilder.ScenePath(root));

            // Sağ üstte çark: ses ayarları (Esc menüsünün penceresiyle aynı çerçeve). Kararma yine en üstte kalsın.
            var settingsGo = new GameObject("MenuSettings", typeof(RectTransform));
            settingsGo.transform.SetParent(menuGo.transform, false);
            settingsGo.AddComponent<MenuSettings>().Bind(font, SandboxSceneBuilder.LoadSprite(GearPath),
                HudBuilder.HudSprite(DungeonSceneBuilder.RunEndWindowPath, DungeonSceneBuilder.RunEndWindowBorder),
                HudBuilder.SlotSprite());
            menuGo.transform.Find("Fade").SetAsLastSibling();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // Menü imleci (karakter yaratmayla aynı).
            CursorBuilder.AddMenuCursor();
            AudioBuilder.AddPlayer();
            AudioBuilder.AddMusic(AudioBuilder.MenuMusicPath);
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
