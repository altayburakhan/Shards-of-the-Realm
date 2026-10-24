using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>Bir sınıfın Kamp'taki bütün kalıcı gelişimleri (yetenek ağacının düğümleri); her sınıfın ağacı ayrı.</summary>
    [CreateAssetMenu(menuName = "Shards/Meta Upgrade Catalog", fileName = "MetaUpgradeCatalog")]
    public class MetaUpgradeCatalog : ScriptableObject
    {
        [Tooltip("Bu ağacın sınıfı (PlayerUpgrades.WarriorClassId gibi).")]
        public string classId = PlayerUpgrades.WarriorClassId;
        public List<MetaUpgradeDefinition> upgrades = new List<MetaUpgradeDefinition>();

        /// <summary>Sınıfın kataloğu; yoksa ilki (henüz ağacı olmayan sınıf).</summary>
        public static MetaUpgradeCatalog ForClass(IReadOnlyList<MetaUpgradeCatalog> catalogs, string id)
        {
            if (catalogs == null || catalogs.Count == 0)
                return null;
            foreach (var catalog in catalogs)
            {
                if (catalog != null && catalog.classId == id)
                    return catalog;
            }
            return catalogs[0];
        }

        public MetaUpgradeDefinition Find(string id) => upgrades.Find(u => u != null && u.id == id);

        /// <summary>Bu etkiye sahip gelişimler.</summary>
        public IEnumerable<MetaUpgradeDefinition> WithEffect(MetaEffect effect)
        {
            foreach (var upgrade in upgrades)
            {
                if (upgrade != null && upgrade.effect == effect)
                    yield return upgrade;
            }
        }
    }
}
