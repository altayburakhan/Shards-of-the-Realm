using NUnit.Framework;
using ShardsOfTheRealm.EditorTools;
using UnityEditor;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyCatalogTests
    {
        [Test]
        public void Catalog_HoldsEveryEnemyBossAndTheBalance()
        {
            var catalog = EnemyCatalogEditor.GetOrCreate();
            Assert.IsNotNull(catalog.balance, "Elit ve can artışı dengesi");
            var enemyCount = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyCatalogEditor.EnemyFolder }).Length;
            Assert.AreEqual(enemyCount, catalog.enemies.Count, "Her düşman listede");
            Assert.AreEqual(3, catalog.bosses.Count, "Deli Asker, Dev Minotor ve Lanetli Şövalye");
            for (var i = 1; i < catalog.enemies.Count; i++)
                Assert.LessOrEqual(catalog.enemies[i - 1].firstRoom, catalog.enemies[i].firstRoom, "Çıkış bölümüne göre sıralı");
        }
    }
}
