using System.IO;
using System.Linq;
using ShardsOfTheRealm.Core.Localization;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Dil dosyaları (Assets/StreamingAssets/Languages/*.txt) için editör adımları: build'den önce dil listesini
    /// (languages.txt; Android'de klasör listelenemez) yazar. Menü: Tools/Shards/Diller.
    /// </summary>
    public class LocalizationBuild : IPreprocessBuildWithReport
    {
        public const string FolderPath = "Assets/StreamingAssets/" + Loc.FolderName;

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => WriteIndex();

        /// <summary>Klasördeki dil kodlarını languages.txt'ye yazar.</summary>
        public static void WriteIndex()
        {
            if (!Directory.Exists(FolderPath))
                return;
            var codes = Directory.GetFiles(FolderPath, "*.txt")
                .Select(Path.GetFileName)
                .Where(name => name != Loc.IndexFileName)
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(code => code == Loc.DefaultLanguage ? "" : code);
            File.WriteAllText(Path.Combine(FolderPath, Loc.IndexFileName), string.Join("\n", codes) + "\n");
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Shards/Diller/Metinleri Yeniden Oku")]
        private static void ReloadTexts()
        {
            Loc.Reload();
            Debug.Log($"Metinler yeniden okundu ({Loc.Language}): {Loc.FilePath(Loc.Language)}");
        }

        [MenuItem("Tools/Shards/Diller/Klasörü Göster")]
        private static void ShowFolder() => EditorUtility.RevealInFinder(Loc.FilePath(Loc.DefaultLanguage));
    }
}
