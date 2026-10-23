using ShardsOfTheRealm.Gameplay.Appearance;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Player'daki CharacterLook bileşeninde saç ayar asset'ini doğrudan gösterir: kaymayı değiştir, hemen (Play modunda da)
    /// görünür ve asset'e kaydedilir.
    /// </summary>
    [CustomEditor(typeof(CharacterLook))]
    public class CharacterLookEditor : Editor
    {
        public const string TuningPath = "Assets/_Project/Data/Characters/HairTuning.asset";

        private Editor tuningEditor;

        /// <summary>Saç ayar asset'i; yoksa varsayılanlarla oluşturulur (var olana dokunulmaz).</summary>
        public static HairTuning GetOrCreateTuning()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HairTuning>(TuningPath);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<HairTuning>();
            AssetDatabase.CreateAsset(asset, TuningPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var tuning = ((CharacterLook)target).Tuning;
            if (tuning == null)
                return;
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Saç ince ayarı (piksel, ekrana göre: +x sağa, +y yukarı). Play modunda yapılan değişiklikler de kalır.",
                MessageType.None);
            CreateCachedEditor(tuning, null, ref tuningEditor);
            EditorGUI.BeginChangeCheck();
            tuningEditor.OnInspectorGUI();
            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(tuning);
        }

        private void OnDisable()
        {
            if (tuningEditor != null)
                DestroyImmediate(tuningEditor);
        }
    }
}
