using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>Crafting varlıkları (SHA-97): Resources/EquipmentIndex bütün eşyaları listeler (kampta kimlikten eşya bulmak için).</summary>
    public static class CraftingBuilder
    {
        public const string IndexPath = "Assets/_Project/Resources/EquipmentIndex.asset";
        public const string EquipmentFolder = "Assets/_Project/Data/Equipment";

        /// <summary>Eşya dizinini Data/Equipment'taki bütün eşyalarla doldurur (yoksa oluşturur).</summary>
        public static EquipmentIndex RefreshEquipmentIndex()
        {
            var index = AssetDatabase.LoadAssetAtPath<EquipmentIndex>(IndexPath);
            if (index == null)
            {
                index = ScriptableObject.CreateInstance<EquipmentIndex>();
                AssetDatabase.CreateAsset(index, IndexPath);
            }
            index.items.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:EquipmentDefinition", new[] { EquipmentFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    index.items.Add(item);
            }
            index.items.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            EditorUtility.SetDirty(index);
            AssetDatabase.SaveAssets();
            return index;
        }
    }
}
