using ShardsOfTheRealm.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Player'daki EquipmentTuning bileşeninde ayar asset'inin kurallarını doğrudan gösterir: kural ekle, yön ve animasyon
    /// seç, kaymayı/açıyı değiştir; değişiklik hemen (Play modunda da) görünür ve asset'e kaydedilir.
    /// </summary>
    [CustomEditor(typeof(EquipmentTuning))]
    public class EquipmentTuningEditor : Editor
    {
        public const string AssetPath = "Assets/_Project/Data/Characters/EquipmentAdjustments.asset";

        private Editor settingsEditor;

        /// <summary>Ayar asset'i; yoksa boş olarak oluşturulur (var olana dokunulmaz).</summary>
        public static EquipmentAdjustments GetOrCreateAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<EquipmentAdjustments>(AssetPath);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<EquipmentAdjustments>();
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("adjustments"));
            serializedObject.ApplyModifiedProperties();

            var settings = ((EquipmentTuning)target).Adjustments;
            if (settings == null)
            {
                EditorGUILayout.HelpBox("Ayar asset'i yok.", MessageType.Info);
                if (GUILayout.Button("Oluştur ve bağla"))
                {
                    Undo.RecordObject(target, "Ayar asset'i");
                    ((EquipmentTuning)target).Configure(GetOrCreateAsset());
                    EditorUtility.SetDirty(target);
                }
                return;
            }

            EditorGUILayout.HelpBox(
                "Her kural seçilen yön ve animasyondaki kılıç/kalkana uygulanır (Hepsi = tümü). Kaymalar piksel, ekrana göre: " +
                "+x sağa, +y yukarı. Uyan kuralların kayma ve açıları toplanır; önde/arkada ve görünüş için alttaki kural geçerlidir. " +
                "Play modunda yapılan değişiklikler de kalır.", MessageType.None);
            CreateCachedEditor(settings, null, ref settingsEditor);
            EditorGUI.BeginChangeCheck();
            settingsEditor.OnInspectorGUI();
            if (EditorGUI.EndChangeCheck())
            {
                settings.MarkChanged();
                EditorUtility.SetDirty(settings);
            }

        }

        private void OnDisable()
        {
            if (settingsEditor != null)
                DestroyImmediate(settingsEditor);
        }
    }
}
