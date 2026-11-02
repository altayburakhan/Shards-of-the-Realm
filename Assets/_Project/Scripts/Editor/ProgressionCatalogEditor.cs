using System.Collections.Generic;
using System.Linq;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// "Gelişim Ayarları": Gelisim_Listesi.txt'deki kamp gelişimleri, parşömenler, sinerjiler ve özellikler tek sayfada,
    /// açılır kutular halinde. Değerler asıl asset'lere (Data/MetaUpgrades, Data/Scrolls, Data/Synergies, Data/Upgrades)
    /// yazılır. Menü: Tools/Shards/Gelişim Ayarları.
    /// </summary>
    [CustomEditor(typeof(ProgressionCatalog))]
    public class ProgressionCatalogEditor : Editor
    {
        public const string CatalogPath = "Assets/_Project/Data/GelisimAyarlari.asset";

        private readonly CatalogFoldouts foldouts = new CatalogFoldouts();

        [MenuItem("Tools/Shards/Gelişim Ayarları")]
        public static void Open()
        {
            Selection.activeObject = GetOrCreate();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        /// <summary>Kataloğu (yoksa kurar) ve içindeki listeleri projedeki asset'lerle yeniler.</summary>
        public static ProgressionCatalog GetOrCreate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = CreateInstance<ProgressionCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            Refresh(catalog);
            return catalog;
        }

        /// <summary>
        /// Kamp gelişimleri ağaçtaki sırayla (Gelisim_Listesi.txt numaraları); parşömenler önce başlangıçtakiler;
        /// özellikler önce genel, sonra sınıf dalları.
        /// </summary>
        public static void Refresh(ProgressionCatalog catalog)
        {
            var tree = AssetDatabase.LoadAssetAtPath<MetaUpgradeCatalog>(MetaUpgradeBuilder.CatalogPath(SandboxSceneBuilder.DefaultRoot));
            var camp = tree != null ? tree.upgrades.Where(u => u != null).ToList() : new List<MetaUpgradeDefinition>();
            var starting = DungeonSceneBuilder.StartingScrollIds.ToList();
            var scrolls = CatalogFoldouts.Find<ScrollDefinition>(DungeonSceneBuilder.ScrollFolder)
                .OrderBy(s => starting.Contains(s.id) ? starting.IndexOf(s.id) : starting.Count)
                .ThenBy(s => s.id).ToList();
            var synergies = CatalogFoldouts.Find<ScrollSynergy>(DungeonSceneBuilder.SynergyFolder).OrderBy(s => s.id).ToList();
            var upgrades = CatalogFoldouts.Find<UpgradeDefinition>(DungeonSceneBuilder.UpgradeFolder)
                .OrderBy(u => u.category).ThenBy(u => u.subclass).ThenBy(u => u.id).ToList();
            if (catalog.campUpgrades.SequenceEqual(camp) && catalog.scrolls.SequenceEqual(scrolls) &&
                catalog.synergies.SequenceEqual(synergies) && catalog.upgrades.SequenceEqual(upgrades))
                return;
            catalog.campUpgrades = camp;
            catalog.scrolls = scrolls;
            catalog.synergies = synergies;
            catalog.upgrades = upgrades;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private void OnEnable() => Refresh((ProgressionCatalog)target);

        private void OnDisable() => foldouts.Dispose();

        public override void OnInspectorGUI()
        {
            var catalog = (ProgressionCatalog)target;
            EditorGUILayout.HelpBox(
                "Kamp gelişimleri, parşömenler, sinerjiler ve özellikler burada. Bir kutuyu açıp değeri değiştir; Play'e " +
                "basınca oyunda geçerli olur. Sahne yeniden kurulsa da bu değerler korunur.\n" +
                "Oyunda görünen yazılar dil dosyasından gelir (StreamingAssets/Languages/tr.txt, en.txt): değeri " +
                "değiştirince oradaki açıklamayı da düzelt.", MessageType.Info);

            var all = new List<Object>();
            all.AddRange(catalog.campUpgrades);
            all.AddRange(catalog.scrolls);
            all.AddRange(catalog.synergies);
            all.AddRange(catalog.upgrades);
            foldouts.Toolbar(all);

            CatalogFoldouts.Section("Kamp gelişimleri (kalıcı, kasadaki altınla)");
            for (var i = 0; i < catalog.campUpgrades.Count; i++)
            {
                var meta = catalog.campUpgrades[i];
                if (meta != null)
                    foldouts.Draw(meta, $"{i + 1}. {meta.displayName}  ·  {meta.MaxLevel} seviye  ·  toplam {meta.costs.Sum()} altın");
            }

            CatalogFoldouts.Section("Parşömenler");
            foreach (var scroll in catalog.scrolls)
            {
                if (scroll != null)
                    foldouts.Draw(scroll, $"{scroll.displayName}  ·  {ScrollKind(scroll)}");
            }

            CatalogFoldouts.Section("Sinerjiler");
            foreach (var synergy in catalog.synergies)
            {
                if (synergy != null)
                    foldouts.Draw(synergy, $"{synergy.displayName}  ·  {string.Join(" + ", synergy.requiredScrollIds)}");
            }

            CatalogFoldouts.Section("Özellikler");
            foreach (var upgrade in catalog.upgrades)
            {
                if (upgrade != null)
                    foldouts.Draw(upgrade, $"{upgrade.displayName}  ·  {UpgradeKind(upgrade)}");
            }
        }

        private static string ScrollKind(ScrollDefinition scroll) =>
            DungeonSceneBuilder.StartingScrollIds.Contains(scroll.id) ? "başlangıç" : "kural";

        private static string UpgradeKind(UpgradeDefinition upgrade)
        {
            switch (upgrade.subclass)
            {
                case WarriorUpgradesBuilder.Fighter: return "Savaşçı: Dövüşçü";
                case WarriorUpgradesBuilder.Sentinel: return "Savaşçı: Muhafız";
            }
            return upgrade.category == UpgradeCategory.General ? "genel" : upgrade.category.ToString();
        }
    }
}
