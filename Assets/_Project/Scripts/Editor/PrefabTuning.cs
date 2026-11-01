using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Yeniden kurulan prefab'ın Unity'den düzenlenmiş ayarlarını korur: kurulumdan önce eski prefab'daki bileşenlerin
    /// sayı, açık/kapalı, renk ve vektör alanlarını okur (Capture), yeni prefab'da aynı nesne yolunda, aynı türdeki bileşenin
    /// aynı alanına geri yazar (Apply). Nesne başvuruları ve listeler kurulumdan gelir.
    /// </summary>
    public static class PrefabTuning
    {
        public sealed class Snapshot
        {
            internal readonly Dictionary<string, object> Values = new Dictionary<string, object>();
            public int Count => Values.Count;
        }

        /// <summary>Prefab varsa ayarlarını okur; yoksa boş.</summary>
        public static Snapshot Capture(string prefabPath)
        {
            var snapshot = new Snapshot();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return snapshot;
            foreach (var (key, property) in Properties(prefab))
            {
                var value = Read(property);
                if (value != null)
                    snapshot.Values[key] = value;
            }
            return snapshot;
        }

        /// <summary>Okunan ayarları yeni nesneye (prefab kaydedilmeden önceki kök) yazar; değişen alan sayısı.</summary>
        public static int Apply(Snapshot snapshot, GameObject root)
        {
            if (snapshot == null || snapshot.Count == 0)
                return 0;
            var changed = 0;
            var dirty = new HashSet<SerializedObject>();
            foreach (var (key, property) in Properties(root))
            {
                if (!snapshot.Values.TryGetValue(key, out var value) || Equals(Read(property), value))
                    continue;
                Write(property, value);
                dirty.Add(property.serializedObject);
                changed++;
            }
            foreach (var serialized in dirty)
                serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        /// <summary>Kökün ve çocuklarının bileşen alanları: anahtar "yol|tür#sıra|alan yolu".</summary>
        private static IEnumerable<(string key, SerializedProperty property)> Properties(GameObject root)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                var path = AnimationUtility.CalculateTransformPath(transform, root.transform);
                var seen = new Dictionary<System.Type, int>();
                foreach (var component in transform.GetComponents<MonoBehaviour>())
                {
                    if (component == null)
                        continue;
                    var type = component.GetType();
                    seen.TryGetValue(type, out var index);
                    seen[type] = index + 1;
                    var serialized = new SerializedObject(component);
                    var iterator = serialized.GetIterator();
                    var enter = true;
                    while (iterator.NextVisible(enter))
                    {
                        enter = iterator.propertyType == SerializedPropertyType.Generic && !iterator.isArray;
                        if (iterator.name == "m_Script")
                            continue;
                        yield return ($"{path}|{type.FullName}#{index}|{iterator.propertyPath}", iterator.Copy());
                    }
                }
            }
        }

        private static object Read(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Float: return property.floatValue;
                case SerializedPropertyType.Integer: return property.intValue;
                case SerializedPropertyType.Boolean: return property.boolValue;
                case SerializedPropertyType.Enum: return property.intValue;
                case SerializedPropertyType.Color: return property.colorValue;
                case SerializedPropertyType.Vector2: return property.vector2Value;
                case SerializedPropertyType.Vector3: return property.vector3Value;
                default: return null;
            }
        }

        private static void Write(SerializedProperty property, object value)
        {
            switch (value)
            {
                case float f: property.floatValue = f; break;
                case int i: property.intValue = i; break;
                case bool b: property.boolValue = b; break;
                case Color c: property.colorValue = c; break;
                case Vector2 v2: property.vector2Value = v2; break;
                case Vector3 v3: property.vector3Value = v3; break;
            }
        }
    }
}
