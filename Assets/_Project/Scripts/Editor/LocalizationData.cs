using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.Generation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Veri dosyalarının (eşya, özellik, Kamp gelişimi, parşömen, sinerji, düşman, boss) oyunda görünen yazıları:
    /// her biri tr.txt'de kendi anahtarıyla durur (ör. upgrade.strength.name). Bu araç tr.txt'de olmayan anahtarları
    /// asset'teki metinle ekler, var olanlara dokunmaz (düzenlenmiş metin korunur).
    /// Menü: Tools/Shards/Diller/Eksik Veri Metinlerini Ekle.
    /// </summary>
    public static class LocalizationData
    {
        public static string TurkishPath => Path.Combine(LocalizationBuild.FolderPath, Loc.DefaultLanguage + ".txt");

        /// <summary>(bölüm başlığı, anahtar, metin) — bütün veri asset'lerinden, bölüm sırasıyla.</summary>
        public static List<(string section, string key, string text)> Collect()
        {
            var result = new List<(string, string, string)>();
            void Add<T>(string section, System.Func<T, IEnumerable<(string key, string text)>> texts, System.Func<T, string> order)
                where T : Object
            {
                var assets = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project/Data" })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                    .Where(asset => asset != null)
                    .OrderBy(order, System.StringComparer.Ordinal);
                foreach (var asset in assets)
                {
                    foreach (var (key, text) in texts(asset))
                        result.Add((section, key, text ?? string.Empty));
                }
            }

            Add<EnemyDefinition>("Düşmanlar", e => e.LocalizableTexts(), e => e.id);
            Add<BossDefinition>("Bosslar", b => b.LocalizableTexts(), b => b.name);
            Add<EquipmentDefinition>("Ekipman adları", e => e.LocalizableTexts(), e => e.id);
            Add<UpgradeDefinition>("Özellikler", u => u.LocalizableTexts(), u => u.id);
            Add<MetaUpgradeDefinition>("Kamp gelişimleri", m => m.LocalizableTexts(), m => m.id);
            Add<ScrollDefinition>("Parşömenler", s => s.LocalizableTexts(), s => s.id);
            Add<ScrollSynergy>("Sinerjiler", s => s.LocalizableTexts(), s => s.id);
            return result;
        }

        [MenuItem("Tools/Shards/Diller/Eksik Veri Metinlerini Ekle")]
        public static void AddMissingFromMenu()
        {
            var added = AddMissing();
            Debug.Log($"tr.txt: {added} veri metni eklendi.");
        }

        /// <summary>tr.txt'de olmayan veri anahtarlarını kendi bölümlerinin sonuna ekler; eklenen sayısı.</summary>
        public static int AddMissing()
        {
            var lines = File.ReadAllText(TurkishPath).Replace("\r", string.Empty).TrimEnd('\n').Split('\n').ToList();
            var existing = Loc.Parse(string.Join("\n", lines));
            var added = 0;
            foreach (var group in Collect().Where(t => !existing.ContainsKey(t.key)).GroupBy(t => t.section))
            {
                var entries = group.Select(t => $"{t.key} = {Loc.Escape(t.text)}").ToList();
                var header = lines.IndexOf("# " + group.Key);
                if (header < 0)
                {
                    lines.AddRange(new[] { string.Empty, Separator, "# " + group.Key, Separator });
                    lines.AddRange(entries);
                }
                else
                {
                    // Bölümün sonu: bir sonraki bölüm ayracından önceki boş satır (ya da dosya sonu).
                    var end = header + 2;
                    while (end < lines.Count && !(lines[end].Length == 0 && end + 1 < lines.Count && lines[end + 1] == Separator))
                        end++;
                    lines.InsertRange(end, entries);
                }
                added += entries.Count;
            }
            if (added > 0)
            {
                File.WriteAllText(TurkishPath, string.Join("\n", lines) + "\n", new System.Text.UTF8Encoding(false));
                AssetDatabase.Refresh();
                Loc.Reload();
            }
            return added;
        }

        public const string Separator = "# ------------------------------------------------------------";
    }
}
