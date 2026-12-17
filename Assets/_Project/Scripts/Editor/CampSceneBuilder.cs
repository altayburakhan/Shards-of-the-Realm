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
    /// Kamp sahnesi: zindan girişinde kamp ateşi (PixelLab arka planı) üstünde kalıcı gelişimlerin yetenek ağacı (CampScreen).
    /// Ana menüden ve run sonu ekranından açılır; "Maceraya Başla" karakter yaratma ekranını açar.
    /// </summary>
    public static class CampSceneBuilder
    {
        public const string BackgroundPath = "Assets/_Project/Art/UI/Camp/camp_background.png";

        public static string ScenePath(string root) => root + "/Scenes/Camp.unity";

        /// <summary>Sahneyi kurar, kaydetmez (kaydetmek ve build ayarlarına eklemek için BuildAndSave).</summary>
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
            cameraGo.AddComponent<AudioListener>();

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 1280x720: menü düzeni bu ölçüde; piksel çizimler 1080p'de tam 3 kat.
            scaler.referenceResolution = new Vector2(SandboxSceneBuilder.ReferenceWidth * 4, SandboxSceneBuilder.ReferenceHeight * 4);
            // Yüksekliğe göre ölçeklenir: pencere 16:9'dan geniş de olsa dar da olsa dikey düzen (düğmeler) hep sığar.
            scaler.matchWidthOrHeight = 1f;

            var screenGo = new GameObject("CampScreen", typeof(RectTransform));
            screenGo.transform.SetParent(canvasGo.transform, false);
            SandboxSceneBuilder.Stretch((RectTransform)screenGo.transform);
            var screen = screenGo.AddComponent<CampScreen>();
            // Her sınıfın ağacı ayrı (ortak düğümler aynı kimlikle paylaşılır).
            // Kampta saklanan eşyaları kimlikten bulmak için eşya dizini (crafting).
            CraftingBuilder.RefreshEquipmentIndex();
            screen.Configure(new[] { MetaUpgradeBuilder.GetOrCreateCatalog(root), MetaUpgradeBuilder.GetOrCreateMageCatalog(root) },
                AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath) != null ? SandboxSceneBuilder.LoadSprite(BackgroundPath) : null,
                HudBuilder.SlotSprite(), HudBuilder.HudSprite(DungeonSceneBuilder.GoldIconPath),
                AssetDatabase.LoadAssetAtPath<AudioClip>(DungeonSceneBuilder.CoinSoundPath), HudBuilder.PixelFont());
            // "Maceraya Başla" karakter yaratma ekranını açar (oradan zindana geçilir).
            screen.Bind(CharacterCreationSceneBuilder.ScenePath(root), MainMenuSceneBuilder.ScenePath(root));
            // Sol üstte kristal tableti (toplanan parçalar).
            var (empty, pieces, _) = CrystalShardsBuilder.LoadTablet(World.CrystalShards.DungeonTablet);
            screen.SetTablet(empty, pieces);
            screen.SetOtherTablets(CrystalShardsBuilder.OtherTablets());

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            CursorBuilder.AddMenuCursor();
            AudioBuilder.AddPlayer();
            return scene;
        }

        /// <summary>Kurar, kaydeder ve build ayarlarına ekler (pencere açmaz).</summary>
        public static Scene BuildAndSave(string root)
        {
            var scene = Build(root);
            var path = ScenePath(root);
            EditorSceneManager.SaveScene(scene, path);
            // Sona eklenir: oyun ana menüyle açılmaya devam etsin.
            CharacterCreationSceneBuilder.AddToBuildSettings(path);
            return scene;
        }
    }
}
