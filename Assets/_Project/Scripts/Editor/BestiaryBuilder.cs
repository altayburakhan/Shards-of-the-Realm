using System.Linq;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>Canavar Ansiklopedisi dizini (SHA-212): Resources/BestiaryIndex'i düşman kataloğundan doldurur.</summary>
    public static class BestiaryBuilder
    {
        public const string IndexPath = "Assets/_Project/Resources/BestiaryIndex.asset";
        public const string EnemyPrefabFolder = "Assets/_Project/Prefabs/Enemies";

        /// <summary>
        /// Tanıtım metni olan düşmanlar (katalog sırası: ilk çıktığı bölüm) ve bosslar (canına göre), boss portresi
        /// prefab'ının çiziminden; sayfa çizimi tanıtım penceresininki.
        /// </summary>
        public static BestiaryIndex Refresh()
        {
            var index = AssetDatabase.LoadAssetAtPath<BestiaryIndex>(IndexPath);
            if (index == null)
            {
                index = ScriptableObject.CreateInstance<BestiaryIndex>();
                AssetDatabase.CreateAsset(index, IndexPath);
            }
            var catalog = EnemyCatalogEditor.GetOrCreate();
            index.enemies = catalog.enemies.Where(e => e != null && !string.IsNullOrWhiteSpace(e.EncounterText)).ToList();
            var bossPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { EnemyPrefabFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Select(p => p != null ? p.GetComponent<BossController>() : null)
                .Where(b => b != null).ToList();
            index.bosses = catalog.bosses.Where(b => b != null && !string.IsNullOrWhiteSpace(b.EncounterText))
                .Select(b =>
                {
                    var prefab = bossPrefabs.FirstOrDefault(p => p.Definition == b);
                    var body = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
                    return new BestiaryIndex.BossEntry { boss = b, portrait = body != null ? body.sprite : null };
                }).ToList();
            index.page = SandboxSceneBuilder.LoadSprite(HudBuilder.EncounterWindowPath);
            EditorUtility.SetDirty(index);
            AssetDatabase.SaveAssetIfDirty(index);
            return index;
        }
    }
}
