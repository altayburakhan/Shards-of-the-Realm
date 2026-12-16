using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Bütün eşyaların listesi (Resources/EquipmentIndex; kampta kayıttaki kimlikten eşyayı bulmak için). Editörde
    /// CraftingBuilder.RefreshEquipmentIndex doldurur.
    /// </summary>
    public class EquipmentIndex : ScriptableObject
    {
        public const string ResourcePath = "EquipmentIndex";
        public List<EquipmentDefinition> items = new List<EquipmentDefinition>();

        private static EquipmentIndex loaded;
        private static Dictionary<string, EquipmentDefinition> byId;

        /// <summary>Bütün eşyalar (dizin yüklenemediyse boş).</summary>
        public static IReadOnlyList<EquipmentDefinition> All
        {
            get
            {
                Find(null);
                return loaded != null ? loaded.items : (IReadOnlyList<EquipmentDefinition>)new EquipmentDefinition[0];
            }
        }

        public static EquipmentDefinition Find(string id)
        {
            // Dizin yüklenemediyse boş sonuç önbelleğe alınmaz (sonraki çağrı yeniden dener).
            if (byId == null)
            {
                loaded = Resources.Load<EquipmentIndex>(ResourcePath);
                if (loaded == null)
                    return null;
                byId = new Dictionary<string, EquipmentDefinition>();
                foreach (var item in loaded.items)
                    if (item != null)
                        byId[item.id] = item;
            }
            return id != null && byId.TryGetValue(id, out var found) ? found : null;
        }
    }
}
