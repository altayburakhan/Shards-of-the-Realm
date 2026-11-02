using System.Collections.Generic;
using System.Linq;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// "Düşman Ayarları": bütün düşmanların, bossların ve elit dengesinin Inspector'ı tek sayfada, açılır kutular halinde.
    /// Değerler asıl asset'lere (Data/Enemies, Data/Bosses, Resources/EnemyBalance) yazılır.
    /// Menü: Tools/Shards/Düşman Ayarları.
    /// </summary>
    [CustomEditor(typeof(EnemyCatalog))]
    public class EnemyCatalogEditor : Editor
    {
        public const string CatalogPath = "Assets/_Project/Data/DusmanAyarlari.asset";
        public const string EnemyFolder = "Assets/_Project/Data/Enemies";

        private readonly CatalogFoldouts foldouts = new CatalogFoldouts();

        [MenuItem("Tools/Shards/Düşman Ayarları")]
        public static void Open()
        {
            Selection.activeObject = GetOrCreate();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        /// <summary>Kataloğu (yoksa kurar) ve içindeki listeyi projedeki asset'lerle yeniler.</summary>
        public static EnemyCatalog GetOrCreate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<EnemyCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = CreateInstance<EnemyCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            Refresh(catalog);
            return catalog;
        }

        /// <summary>Normal düşmanlar ilk çıktıkları bölüme göre, sonra bosslar; denge Resources'tan.</summary>
        public static void Refresh(EnemyCatalog catalog)
        {
            var enemies = CatalogFoldouts.Find<EnemyDefinition>(EnemyFolder)
                .OrderBy(e => e.firstRoom).ThenBy(e => e.displayName).ToList();
            var bosses = CatalogFoldouts.Find<BossDefinition>(DungeonSceneBuilder.BossDefinitionFolder).OrderBy(b => b.maxHealth).ToList();
            var balance = AssetDatabase.LoadAssetAtPath<EnemyBalance>(SandboxSceneBuilder.EnemyBalancePath);
            if (catalog.balance == balance && catalog.enemies.SequenceEqual(enemies) && catalog.bosses.SequenceEqual(bosses))
                return;
            catalog.balance = balance;
            catalog.enemies = enemies;
            catalog.bosses = bosses;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private void OnEnable() => Refresh((EnemyCatalog)target);

        private void OnDisable() => foldouts.Dispose();

        public override void OnInspectorGUI()
        {
            var catalog = (EnemyCatalog)target;
            EditorGUILayout.HelpBox(
                "Bütün düşman değerleri burada. Bir kutuyu açıp değeri değiştir; Play'e basınca oyunda geçerli olur.\n" +
                "Sahne yeniden kurulsa da bu değerler korunur.", MessageType.Info);

            var all = new List<Object> { catalog.balance };
            all.AddRange(catalog.enemies);
            all.AddRange(catalog.bosses);
            foldouts.Toolbar(all);

            CatalogFoldouts.Section("Elitler ve bölümle can artışı");
            foldouts.Draw(catalog.balance, "Denge (elit, can artışı)");

            CatalogFoldouts.Section("Normal düşmanlar");
            foreach (var enemy in catalog.enemies)
                foldouts.Draw(enemy, enemy != null ? $"{enemy.displayName}  ·  {FirstRoomLabel(enemy.firstRoom)}  ·  can {enemy.maxHealth}" : "?");

            CatalogFoldouts.Section("Bosslar");
            foreach (var boss in catalog.bosses)
                foldouts.Draw(boss, boss != null ? $"{boss.displayName}  ·  can {boss.maxHealth}" : "?");
        }

        private static string FirstRoomLabel(int firstRoom) =>
            firstRoom >= 99 ? "rastgele çıkmaz" : firstRoom + ". bölümden";
    }
}
