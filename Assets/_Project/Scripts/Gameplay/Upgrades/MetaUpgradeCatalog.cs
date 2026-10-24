using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>Kamp'taki bütün kalıcı gelişimler (yetenek ağacının düğümleri).</summary>
    [CreateAssetMenu(menuName = "Shards/Meta Upgrade Catalog", fileName = "MetaUpgradeCatalog")]
    public class MetaUpgradeCatalog : ScriptableObject
    {
        public List<MetaUpgradeDefinition> upgrades = new List<MetaUpgradeDefinition>();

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
