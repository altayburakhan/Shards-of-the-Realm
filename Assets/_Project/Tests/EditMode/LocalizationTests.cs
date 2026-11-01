using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ShardsOfTheRealm.Core.Localization;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Dil dosyaları: biçim, koddaki her anahtarın Türkçe dosyada olması, diğer dillerin yer tutucu uyumu.</summary>
    public class LocalizationTests
    {
        public const string ScriptsFolder = "Assets/_Project/Scripts";

        /// <summary>Koddaki sabit anahtarlar: Loc.Get/Format/GetOr/Key("x", ...), LocalizedText.Set(..., "x").</summary>
        private static readonly Regex KeyUse = new Regex(
            @"(?:Loc\.(?:Get|Format|GetOr|Has|Key)\(\s*|LocalizedText\.Set\([^;]*?,\s*|\bL\(\s*)""([a-z0-9_.\-]+)""");

        private static Dictionary<string, string> Turkish() =>
            Loc.Parse(File.ReadAllText(Loc.FilePath(Loc.DefaultLanguage)));

        [Test]
        public void Parse_ReadsKeysCommentsEscapesAndPlaceholders()
        {
            var table = Loc.Parse("# yorum\n\nmenu.start = Başla\r\nhint = Satır 1\\nSatır 2\nbad line\nx.y=  {1} ve {0}  \n");
            Assert.AreEqual(3, table.Count);
            Assert.AreEqual("Başla", table["menu.start"]);
            Assert.AreEqual("Satır 1\nSatır 2", table["hint"]);
            Assert.AreEqual("b ve a", Loc.Fill(table["x.y"], "a", "b"));
            Assert.AreEqual("%0.5", Loc.Fill("%{0}", 0.5f), "Sayılar noktalı");
            Assert.AreEqual("{bozuk", Loc.Fill("{bozuk", 1), "Bozuk biçim metni olduğu gibi döner");
        }

        [Test]
        public void MissingKey_FallsBackToTurkish_ThenShowsKey()
        {
            var folder = Path.Combine(Path.GetTempPath(), "shards_loc_test");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "tr.txt"), "language.name = Türkçe\na = A-tr\nb = B-tr\n");
            File.WriteAllText(Path.Combine(folder, "en.txt"), "language.name = English\na = A-en\n");
            var saved = PlayerPrefs.GetString(Loc.LanguagePrefKey, string.Empty);
            Loc.FolderOverride = folder;
            try
            {
                Assert.IsTrue(Loc.SetLanguage("en"));
                Assert.AreEqual("A-en", Loc.Get("a"));
                Assert.AreEqual("B-tr", Loc.Get("b"), "Çevrilmemiş metin Türkçeden");
                Assert.AreEqual("#c", Loc.Get("c"));
                Assert.IsFalse(Loc.SetLanguage("xx"), "Olmayan dil seçilmez");
                CollectionAssert.AreEqual(new[] { "Türkçe", "English" }, Loc.Available().Select(l => l.name).ToArray());
            }
            finally
            {
                Loc.FolderOverride = null;
                PlayerPrefs.SetString(Loc.LanguagePrefKey, saved);
                Loc.Reload();
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void EveryKeyUsedInCode_IsInTheTurkishFile()
        {
            var turkish = Turkish();
            var missing = new List<string>();
            foreach (var file in Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories))
            {
                foreach (Match match in KeyUse.Matches(File.ReadAllText(file)))
                {
                    if (!turkish.ContainsKey(match.Groups[1].Value))
                        missing.Add($"{Path.GetFileName(file)}: {match.Groups[1].Value}");
                }
            }
            CollectionAssert.IsEmpty(missing.Distinct().ToList(), "tr.txt'de olmayan anahtarlar");
        }

        [Test]
        public void EveryDataText_IsInTheTurkishFile()
        {
            var turkish = Turkish();
            var missing = EditorTools.LocalizationData.Collect()
                .Where(t => !turkish.ContainsKey(t.key)).Select(t => t.key).ToList();
            CollectionAssert.IsEmpty(missing, "Tools/Shards/Diller/Eksik Veri Metinlerini Ekle ile eklenir");
        }

        [Test]
        public void TurkishFile_HasNoDuplicateKeys()
        {
            var seen = new HashSet<string>();
            var duplicates = new List<string>();
            foreach (var line in File.ReadAllLines(Loc.FilePath(Loc.DefaultLanguage)))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed[0] == '#' || !trimmed.Contains("="))
                    continue;
                var key = trimmed.Substring(0, trimmed.IndexOf('=')).Trim();
                if (!seen.Add(key))
                    duplicates.Add(key);
            }
            CollectionAssert.IsEmpty(duplicates);
        }

        /// <summary>Editör özniteliklerinin metni (Inspector'da görünür, oyunda değil).</summary>
        private static readonly Regex EditorAttribute = new Regex(
            @"\[(?:Tooltip|Header|TextArea|CreateAssetMenu|MenuItem|ContextMenu|InspectorName)\((?:[^()""]|""(?:[^""\\]|\\.)*""|\([^()]*\))*\)\]",
            RegexOptions.Singleline);

        private static readonly Regex StringLiteral = new Regex(@"\$?@?""((?:[^""\\]|\\.)*)""");
        private static readonly Regex TurkishLetter = new Regex("[çğıöşüÇĞİÖŞÜâ]");

        /// <summary>
        /// Oyun kodunda (editör kodu hariç) Türkçe harfli metin kalmadı: oyuncunun gördüğü her yazı tr.txt'den gelir.
        /// Yorumlar, editör öznitelikleri ve konsol mesajları sayılmaz.
        /// </summary>
        [Test]
        public void RuntimeCode_HasNoTurkishTextLiterals()
        {
            var found = new List<string>();
            foreach (var folder in new[] { "Core", "Gameplay", "Generation", "World", "UI" })
            {
                foreach (var file in Directory.GetFiles(Path.Combine(ScriptsFolder, folder), "*.cs", SearchOption.AllDirectories))
                {
                    var lines = EditorAttribute.Replace(File.ReadAllText(file), string.Empty).Split('\n');
                    for (var i = 0; i < lines.Length; i++)
                    {
                        var line = lines[i];
                        var trimmed = line.TrimStart();
                        if (trimmed.StartsWith("//") || line.Contains("Debug.Log") || line.Contains("Exception("))
                            continue;
                        var code = Regex.Replace(line, @"(?<!:)//.*$", string.Empty);
                        foreach (Match literal in StringLiteral.Matches(code))
                        {
                            if (TurkishLetter.IsMatch(literal.Groups[1].Value))
                                found.Add($"{Path.GetFileName(file)}: {literal.Value}");
                        }
                    }
                }
            }
            CollectionAssert.IsEmpty(found, "Bu yazılar tr.txt'ye taşınmalı (Loc.Get)");
        }

        /// <summary>Çeviriler aynı yer tutucuları kullanmalı (eksik {1} yazının yarım kalmasına yol açar).</summary>
        [Test]
        public void OtherLanguages_UseTheSamePlaceholders()
        {
            var turkish = Turkish();
            var placeholder = new Regex(@"\{\d+\}");
            var problems = new List<string>();
            foreach (var file in Directory.GetFiles(Path.GetDirectoryName(Loc.FilePath(Loc.DefaultLanguage)), "*.txt"))
            {
                var code = Path.GetFileNameWithoutExtension(file);
                if (code == Loc.DefaultLanguage || Path.GetFileName(file) == Loc.IndexFileName)
                    continue;
                foreach (var pair in Loc.Parse(File.ReadAllText(file)))
                {
                    if (!turkish.TryGetValue(pair.Key, out var source))
                    {
                        problems.Add($"{code}: Türkçede olmayan anahtar {pair.Key}");
                        continue;
                    }
                    var expected = placeholder.Matches(source).Select(m => m.Value).Distinct().OrderBy(v => v);
                    var actual = placeholder.Matches(pair.Value).Select(m => m.Value).Distinct().OrderBy(v => v);
                    if (!expected.SequenceEqual(actual))
                        problems.Add($"{code}: {pair.Key} yer tutucuları farklı");
                }
            }
            CollectionAssert.IsEmpty(problems);
        }
    }
}
