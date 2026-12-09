using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Appearance;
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
    /// Karakter yaratma sahnesi: menüde sınıf seçildikten sonra açılır, "Maceraya Başla" zindanı yükler.
    /// Arka plan, pencere ve saç katmanları PixelLab'den (saçlar Tools/character_pipeline/hair_export.py ile).
    /// </summary>
    public static class CharacterCreationSceneBuilder
    {
        public const string BackgroundPath = "Assets/_Project/Art/UI/CharacterCreation/creation_background.png";
        public const string ShaderPath = "Assets/_Project/Art/Shaders/PaletteSwapUI.shader";
        public const string BodyFolder = "Assets/_Project/Art/Characters/Body/";
        public const string HairFolder = "Assets/_Project/Art/Characters/Hair/";

        public static string ScenePath(string root) => root + "/Scenes/CharacterCreation.unity";

        [MenuItem("Tools/Shards/Create Character Creation Scene")]
        private static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var root = SandboxSceneBuilder.DefaultRoot;
            var scenePath = ScenePath(root);
            if (File.Exists(scenePath) &&
                !EditorUtility.DisplayDialog("Karakter Yaratma", "Karakter yaratma sahnesi zaten var. Yeniden oluşturulsun mu?", "Evet", "Vazgeç"))
                return;

            var scene = Build(root);
            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath);
            Debug.Log($"Karakter yaratma sahnesi oluşturuldu: {scenePath}");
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

            // Zindan HUD'u gibi 640x360: çizimler 1 piksel = 1 birim.
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SandboxSceneBuilder.ReferenceWidth * 2, SandboxSceneBuilder.ReferenceHeight * 2);
            // Expand: 640x360'ın tamamı her oranda ekranda kalır (genişliğe göre ölçekleyince geniş pencerede üst/alt kesiliyordu).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var screenGo = new GameObject("CharacterCreationScreen", typeof(RectTransform));
            screenGo.transform.SetParent(canvasGo.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)screenGo.transform);
            var screen = screenGo.AddComponent<CharacterCreationScreen>();
            screen.SetArt(SandboxSceneBuilder.LoadSprite(BackgroundPath),
                HudBuilder.HudSprite(DungeonSceneBuilder.ScrollWindowSpritePath, CharacterCreationScreen.WindowBorder),
                HudBuilder.SlotSprite(), AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath));
            LoadIdle(out var idle, out var bob);
            LoadHair(out var styles, out var hair);
            screen.SetCharacter(idle, bob, styles, hair);
            screen.SetHairTuning(CharacterLookEditor.GetOrCreateTuning());
            screen.SetLayout(GetOrCreateLayout());
            screen.Bind(DungeonSceneBuilder.ScenePath(root), MainMenuSceneBuilder.ScenePath(root), HudBuilder.PixelFont());

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // Menü imleci (ana menüyle aynı).
            CursorBuilder.AddMenuCursor();
            AudioBuilder.AddPlayer();
            return scene;
        }

        public const string LayoutPath = "Assets/_Project/Data/UI/CreationLayout.asset";

        /// <summary>Telefon düzeni ayar asset'i; yoksa varsayılanlarla oluşturulur (var olana dokunulmaz).</summary>
        public static CreationLayout GetOrCreateLayout()
        {
            var asset = AssetDatabase.LoadAssetAtPath<CreationLayout>(LayoutPath);
            if (asset != null)
                return asset;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/UI"))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "UI");
            asset = ScriptableObject.CreateInstance<CreationLayout>();
            AssetDatabase.CreateAsset(asset, LayoutPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>
        /// Bekleme kareleri (Facing8 sırasıyla yön başına 4) ve her karede kafanın ilk kareye göre kaç piksel aşağıda olduğu
        /// (saç kafayla birlikte inip kalksın diye; en üst opak satırdan).
        /// </summary>
        public static void LoadIdle(out Sprite[] idle, out int[] bob)
        {
            var frames = CharacterCreationScreen.IdleFrames;
            idle = new Sprite[Facing8.Count * frames];
            bob = new int[idle.Length];
            for (var d = 0; d < Facing8.Count; d++)
            {
                var first = -1;
                for (var f = 0; f < frames; f++)
                {
                    var path = $"{BodyFolder}body_idle_{Facing8.Names[d]}_{f}.png";
                    idle[d * frames + f] = SandboxSceneBuilder.LoadSprite(path);
                    var top = TopRow(path);
                    if (f == 0)
                        first = top;
                    bob[d * frames + f] = top - first;
                }
            }
        }

        /// <summary>Saç katmanları: her saçlı stil için 8 yön (Facing8 sırası); dosyası olmayan stil atlanır.</summary>
        public static void LoadHair(out string[] styles, out Sprite[] sprites)
        {
            var ids = new List<string>();
            var all = new List<Sprite>();
            foreach (var style in AppearancePalette.HairStyles)
            {
                if (style.Id == AppearancePalette.BaldStyle)
                    continue;
                var frames = new Sprite[Facing8.Count];
                for (var d = 0; d < Facing8.Count; d++)
                    frames[d] = AssetDatabase.LoadAssetAtPath<Sprite>($"{HairFolder}hair_{style.Id}_{Facing8.Names[d]}.png");
                if (frames.Any(f => f == null))
                    continue;
                ids.Add(style.Id);
                all.AddRange(frames);
            }
            styles = ids.ToArray();
            sprites = all.ToArray();
        }

        /// <summary>PNG'deki en üst opak satır (yukarıdan, piksel).</summary>
        private static int TopRow(string path)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(path));
            var pixels = texture.GetPixels32();
            var top = 0;
            for (var y = texture.height - 1; y >= 0; y--)
            {
                for (var x = 0; x < texture.width; x++)
                {
                    if (pixels[y * texture.width + x].a > 0)
                    {
                        top = texture.height - 1 - y;
                        Object.DestroyImmediate(texture);
                        return top;
                    }
                }
            }
            Object.DestroyImmediate(texture);
            return top;
        }

        /// <summary>Sahneyi build listesinin sonuna ekler (menü ilk sahne kalır).</summary>
        public static void AddToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == scenePath))
                return;
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
