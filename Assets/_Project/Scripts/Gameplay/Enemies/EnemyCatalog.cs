using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Bütün düşman ayarları tek yerde (Assets/_Project/Data/DusmanAyarlari.asset): normal düşmanlar, bosslar ve elit/can
    /// artışı dengesi. Inspector'da her biri açılır kutu olarak görünür (EnemyCatalogEditor); orada değiştirilen değer asıl
    /// asset'e yazılır, oyun onu kullanır. Liste sahne kurucusunda ve Inspector açılınca kendiliğinden yenilenir.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Enemy Catalog", fileName = "DusmanAyarlari")]
    public class EnemyCatalog : ScriptableObject
    {
        public EnemyBalance balance;
        public List<EnemyDefinition> enemies = new List<EnemyDefinition>();
        public List<BossDefinition> bosses = new List<BossDefinition>();
    }
}
