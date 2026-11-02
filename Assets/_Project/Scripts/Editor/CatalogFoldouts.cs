using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Ayar sayfalarının (Düşman Ayarları, Gelişim Ayarları) ortak parçası: arama kutusu, "hepsini aç/kapat" ve her asset
    /// için içinde kendi Inspector'ı olan bir açılır kutu.
    /// </summary>
    public class CatalogFoldouts
    {
        private readonly Dictionary<Object, Editor> editors = new Dictionary<Object, Editor>();
        private readonly HashSet<Object> open = new HashSet<Object>();
        private string filter = string.Empty;

        /// <summary>Arama kutusu ve aç/kapat düğmeleri; düğmeler all'daki asset'lere uygulanır.</summary>
        public void Toolbar(IEnumerable<Object> all)
        {
            filter = EditorGUILayout.TextField("Ara", filter);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Hepsini aç"))
                    SetAll(all, true);
                if (GUILayout.Button("Hepsini kapat"))
                    SetAll(all, false);
            }
        }

        public static void Section(string title)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        public void Draw(Object asset, string label)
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
            Editor.CreateCachedEditor(asset, null, ref editor);
            editors[asset] = editor;
            using (new EditorGUI.IndentLevelScope())
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                editor.OnInspectorGUI();
                if (GUILayout.Button("Dosyayı göster", GUILayout.Width(120f)))
                    EditorGUIUtility.PingObject(asset);
            }
        }

        public void Dispose()
        {
            foreach (var editor in editors.Values)
            {
                if (editor != null)
                    Object.DestroyImmediate(editor);
            }
            editors.Clear();
        }

        private void SetAll(IEnumerable<Object> all, bool value)
        {
            foreach (var item in all.Where(i => i != null))
            {
                if (value)
                    open.Add(item);
                else
                    open.Remove(item);
            }
        }

        public static IEnumerable<T> Find<T>(string folder) where T : Object
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return Enumerable.Empty<T>();
            return AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null);
        }
    }
}
