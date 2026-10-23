using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Appearance;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Tools/character_pipeline/hair_anchors.py çıktısını (Data/Characters/hair_anchors.json) HairAnchors asset'ine çevirir;
    /// gövde ve saç karelerini okunabilir yapar (CharacterLook onları görünüme göre boyar).
    /// </summary>
    public static class HairAnchorsBuilder
    {
        public const string JsonPath = "Assets/_Project/Data/Characters/hair_anchors.json";
        public const string AssetPath = "Assets/_Project/Data/Characters/HairAnchors.asset";

        // "body_idle_south_0": ["south", 43.0, 32.0, 0]  ya da  "body_roll_north_2": null
        private static readonly Regex Entry = new Regex(
            "\"(?<name>[^\"]+)\"\\s*:\\s*(?:null|\\[\\s*\"(?<dir>[^\"]+)\"\\s*,\\s*(?<x>[-0-9.]+)\\s*,\\s*(?<y>[-0-9.]+)\\s*,\\s*(?<a>[-0-9.]+)\\s*\\])");

        public static HairAnchors GetOrCreate()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HairAnchors>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HairAnchors>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            asset.anchors.Clear();
            foreach (Match m in Entry.Matches(File.ReadAllText(JsonPath)))
            {
                var anchor = new HairAnchors.Anchor { body = m.Groups["name"].Value };
                if (m.Groups["dir"].Success)
                {
                    anchor.visible = true;
                    anchor.direction = System.Array.IndexOf(Facing8.Names, m.Groups["dir"].Value);
                    anchor.center = new Vector2(Parse(m.Groups["x"].Value), Parse(m.Groups["y"].Value));
                    anchor.angle = Parse(m.Groups["a"].Value);
                }
                asset.anchors.Add(anchor);
            }
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        /// <summary>Klasördeki PNG'leri okunabilir yapar (gerekirse yeniden içe aktarır).</summary>
        public static void EnsureReadable(string folder)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }
            }
        }

        private static float Parse(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    }
}
