using System.Collections.Generic;
using System.Linq;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// "Düşman Ayarları": bütün düşmanların, bossların ve elit dengesinin Inspector'ı tek sayfada, açılır kutular halinde.
    /// Değerler asıl asset'lere (Data/Enemies, Data/Bosses, Resources/EnemyBalance) yazılır.
    /// Menü: Tools/Shards/Düşman Ayarları.
    /// </summary>
    [CustomEditor(typeof(EnemyCatalog))]
    public class EnemyCatalogEditor : Editor
    {
        public const string CatalogPath = "Assets/_Project/Data/DusmanAyarlari.asset";
        public const string EnemyFolder = "Assets/_Project/Data/Enemies";

        private readonly Dictionary<Object, Editor> editors = new Dictionary<Object, Editor>();
        private readonly HashSet<Object> open = new HashSet<Object>();
        private string filter = string.Empty;

        [MenuItem("Tools/Shards/Düşman Ayarları")]
        public static void Open()
        {
            Selection.activeObject = GetOrCreate();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        /// <summary>Kataloğu (yoksa kurar) ve içindeki listeyi projedeki asset'lerle yeniler.</summary>
        public static EnemyCatalog GetOrCreate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<EnemyCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = CreateInstance<EnemyCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            Refresh(catalog);
            return catalog;
        }

        /// <summary>Normal düşmanlar ilk çıktıkları bölüme göre, sonra bosslar; denge Resources'tan.</summary>
        public static void Refresh(EnemyCatalog catalog)
        {
            var enemies = Find<EnemyDefinition>(EnemyFolder)
                .OrderBy(e => e.firstRoom).ThenBy(e => e.displayName).ToList();
            var bosses = Find<BossDefinition>(DungeonSceneBuilder.BossDefinitionFolder).OrderBy(b => b.maxHealth).ToList();
            var balance = AssetDatabase.LoadAssetAtPath<EnemyBalance>(SandboxSceneBuilder.EnemyBalancePath);
            if (catalog.balance == balance && catalog.enemies.SequenceEqual(enemies) && catalog.bosses.SequenceEqual(bosses))
                return;
            catalog.balance = balance;
            catalog.enemies = enemies;
            catalog.bosses = bosses;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private static IEnumerable<T> Find<T>(string folder) where T : Object
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return Enumerable.Empty<T>();
            return AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null);
        }

        private void OnEnable() => Refresh((EnemyCatalog)target);

        private void OnDisable()
        {
            foreach (var editor in editors.Values)
            {
                if (editor != null)
                    DestroyImmediate(editor);
            }
            editors.Clear();
        }

        public override void OnInspectorGUI()
        {
            var catalog = (EnemyCatalog)target;
            EditorGUILayout.HelpBox(
                "Bütün düşman değerleri burada. Bir kutuyu açıp değeri değiştir; Play'e basınca oyunda geçerli olur.\n" +
                "Sahne yeniden kurulsa da bu değerler korunur.", MessageType.Info);

            filter = EditorGUILayout.TextField("Ara", filter);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Hepsini aç"))
                    OpenAll(catalog, true);
                if (GUILayout.Button("Hepsini kapat"))
                    OpenAll(catalog, false);
            }

            Section("Elitler ve bölümle can artışı");
            Draw(catalog.balance, "Denge (elit, can artışı)");

            Section("Normal düşmanlar");
            foreach (var enemy in catalog.enemies)
                Draw(enemy, enemy != null ? $"{enemy.displayName}  ·  {FirstRoomLabel(enemy.firstRoom)}  ·  can {enemy.maxHealth}" : "?");

            Section("Bosslar");
            foreach (var boss in catalog.bosses)
                Draw(boss, boss != null ? $"{boss.displayName}  ·  can {boss.maxHealth}" : "?");
        }

        private static string FirstRoomLabel(int firstRoom) =>
            firstRoom >= 99 ? "rastgele çıkmaz" : firstRoom + ". bölümden";

        private static void Section(string title)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private void OpenAll(EnemyCatalog catalog, bool value)
        {
            var all = new List<Object> { catalog.balance };
            all.AddRange(catalog.enemies);
            all.AddRange(catalog.bosses);
            foreach (var item in all.Where(i => i != null))
            {
                if (value)
                    open.Add(item);
                else
                    open.Remove(item);
            }
        }

        private void Draw(Object asset, string label)
        {
            if (asset == null)
                return;
            if (filter.Length > 0 && label.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                return;
            var isOpen = EditorGUILayout.Foldout(open.Contains(asset), label, true);
            if (isOpen)
                open.Add(asset);
            else
                open.Remove(asset);
            if (!isOpen)
                return;

            editors.TryGetValue(asset, out var editor);
            CreateCachedEditor(asset, null, ref editor);
            editors[asset] = editor;
            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                editor.OnInspectorGUI();
                if (GUILayout.Button("Dosyayı göster", GUILayout.Width(120f)))
                    EditorGUIUtility.PingObject(asset);
            }
        }
    }
}
