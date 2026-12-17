using System.Collections.Generic;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Bölge içerikleri (SHA-272): Data/Regions altındaki RegionContent asset'leri. Sessiz Zindan sahnenin varsayılanı
    /// olduğu için asset'i yoktur; sonraki bölgelerin asset'i yoksa kurulur, kurulu olanın elle verilen değerlerine
    /// dokunulmaz (yalnızca boş alanlar doldurulur).
    /// </summary>
    public static class RegionContentBuilder
    {
        public const string Folder = "Assets/_Project/Data/Regions";

        public static string ContentPath(string regionId) => $"{Folder}/{regionId}.asset";

        /// <summary>Bölgenin içerik asset'i; yoksa kurulur.</summary>
        public static RegionContent GetOrCreate(string regionId)
        {
            SandboxSceneBuilder.EnsureFolder(Folder);
            var path = ContentPath(regionId);
            var content = AssetDatabase.LoadAssetAtPath<RegionContent>(path);
            if (content != null)
                return content;
            content = ScriptableObject.CreateInstance<RegionContent>();
            content.regionId = regionId;
            AssetDatabase.CreateAsset(content, path);
            AssetDatabase.SaveAssetIfDirty(content);
            return content;
        }

        /// <summary>Sahneye bağlanacak bütün bölge içerikleri (Sessiz Zindan dışındakiler).</summary>
        public static List<RegionContent> BuildAll()
        {
            var result = new List<RegionContent>();
            foreach (var region in Regions.All)
            {
                if (region.Id == Regions.SilentDungeon)
                    continue;
                result.Add(GetOrCreate(region.Id));
            }
            return result;
        }
    }
}
