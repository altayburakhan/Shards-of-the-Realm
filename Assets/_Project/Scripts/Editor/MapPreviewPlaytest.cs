using System.IO;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Map Preview'daki "Sahnede Oyna": seed ve ayarları PlaytestRequest'e yazar, Dungeon sahnesini açar ve Play'e basar.
    /// İstek dosyası kişiseldir (.gitignore'da); sahnenin kendisi değişmez.
    /// </summary>
    public static class MapPreviewPlaytest
    {
        public const string RequestPath = "Assets/_Project/Data/Debug/PlaytestRequest.asset";

        public static PlaytestRequest GetOrCreateRequest(string path = RequestPath)
        {
            var request = AssetDatabase.LoadAssetAtPath<PlaytestRequest>(path);
            if (request != null)
                return request;

            SandboxSceneBuilder.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            request = ScriptableObject.CreateInstance<PlaytestRequest>();
            AssetDatabase.CreateAsset(request, path);
            return request;
        }

        /// <summary>İsteği yazar ve diske kaydeder.</summary>
        public static PlaytestRequest Prepare(ulong mapSeed, GenerationSettings settings, string path = RequestPath)
        {
            var request = GetOrCreateRequest(path);
            request.Request(mapSeed, settings);
            EditorUtility.SetDirty(request);
            AssetDatabase.SaveAssetIfDirty(request);
            return request;
        }

        public static void PlayInDungeon(ulong mapSeed, GenerationSettings settings)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Sahnede Oyna", "Önce Play modundan çıkın.", "Tamam");
                return;
            }

            var scenePath = DungeonSceneBuilder.ScenePath(SandboxSceneBuilder.DefaultRoot);
            if (!File.Exists(scenePath))
            {
                EditorUtility.DisplayDialog("Sahnede Oyna", "Dungeon sahnesi yok. Önce Tools > Shards > Create Dungeon Scene.", "Tamam");
                return;
            }

            var scene = SceneManager.GetActiveScene();
            if (scene.path != scenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            var run = Object.FindAnyObjectByType<DungeonRun>();
            if (run == null)
            {
                EditorUtility.DisplayDialog("Sahnede Oyna", "Dungeon sahnesinde DungeonRun bulunamadı. Sahneyi yeniden oluşturun.", "Tamam");
                return;
            }

            // Sahne yeniden açıldıktan sonra yüklenmeli: OpenScene kullanılmayan asset'leri bellekten atar.
            var request = Prepare(mapSeed, settings);
            if (run.PlaytestRequest != request)
            {
                run.PlaytestRequest = request;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            EditorApplication.EnterPlaymode();
        }
    }
}
