using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Gelisim_Listesi.txt'deki her şey tek yerde (Assets/_Project/Data/GelisimAyarlari.asset): kamp gelişimleri,
    /// parşömenler, sinerjiler ve özellikler. Inspector'da her biri açılır kutu olarak görünür (ProgressionCatalogEditor);
    /// orada değiştirilen değer asıl asset'e yazılır, oyun onu kullanır. Liste Inspector açılınca kendiliğinden yenilenir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Progression Catalog", fileName = "GelisimAyarlari")]
    public class ProgressionCatalog : ScriptableObject
    {
        public List<MetaUpgradeDefinition> campUpgrades = new List<MetaUpgradeDefinition>();
        public List<ScrollDefinition> scrolls = new List<ScrollDefinition>();
        public List<ScrollSynergy> synergies = new List<ScrollSynergy>();
        public List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();
    }
}
