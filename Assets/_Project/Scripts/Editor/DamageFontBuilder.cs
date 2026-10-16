using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Press Start 2P (piksel font, OFL lisanslı) dosyasından TextMeshPro font varlığı üretir.
    /// Malzemesine siyah kontur ve aşağı-sağa gölge eklenir; hasar yazıları bu fontu kullanır.
    /// </summary>
    public static class DamageFontBuilder
    {
        public const string SourceFontPath = "Assets/_Project/Fonts/PressStart2P-Regular.ttf";
        public const string Characters = "0123456789!";

        public static string FontAssetPath(string root) => root + "/Fonts/DamageFont SDF.asset";

        /// <summary>Sağlam bir font varlığı varsa onu döner; yoksa (veya eski/bozuksa) oluşturup kaydeder.</summary>
        public static TMP_FontAsset GetOrCreate(string root)
        {
            var path = FontAssetPath(root);
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (IsUsable(existing))
                return existing;
            if (existing != null)
                AssetDatabase.DeleteAsset(path);

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (source == null)
            {
                Debug.LogError($"Hasar fontu bulunamadı: {SourceFontPath}");
                return null;
            }

            SandboxSceneBuilder.EnsureFolder(root + "/Fonts");
            // Piksel font 8 piksellik ızgaraya çizilmiş; 64 örnekleme keskin kenar verir.
            // Tek sayfalık atlas, karakterler bir kez eklenir ve Static yapılır: oyunda atlas hiç değişmez
            // (dinamik/çok sayfalı atlasın bellekte açtığı ikinci sayfa kaydedilemiyor ve hata veriyordu).
            var fontAsset = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 512, 512,
                AtlasPopulationMode.Dynamic, false);
            fontAsset.name = "DamageFont SDF";
            fontAsset.TryAddCharacters(Characters);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(fontAsset, path);
            fontAsset.atlasTexture.name = "DamageFont Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            fontAsset.material.name = "DamageFont Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            StyleMaterial(fontAsset.material);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        public static bool IsUsable(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.atlasPopulationMode != AtlasPopulationMode.Static)
                return false;
            if (fontAsset.atlasTextures == null || fontAsset.atlasTextures.Length != 1 || fontAsset.atlasTextures[0] == null)
                return false;
            foreach (var c in Characters)
            {
                if (!fontAsset.HasCharacter(c))
                    return false;
            }
            return true;
        }

        private static void StyleMaterial(Material material)
        {
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);

            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.6f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        }
    }
}
