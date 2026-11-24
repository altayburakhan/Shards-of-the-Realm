using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Press Start 2P (piksel font, OFL lisanslı) dosyasından TextMeshPro font varlığı üretir.
    /// Malzemesine siyah kontur ve aşağı-sağa gölge eklenir; hasar yazıları bu fontu kullanır.
    /// Yerdeki eşyaların "[E] Al: ..." yazısı aynı malzemeyle, ince arayüz fontundan (UiFontPath) ayrı bir varlık kullanır.
    /// </summary>
    public static class DamageFontBuilder
    {
        public const string SourceFontPath = "Assets/_Project/Fonts/PressStart2P-Regular.ttf";
        /// <summary>
        /// Arayüz gövde yazıları: Pixelify Sans'ın (OFL) büyütülmüş kopyası (UiFonts.Body); küçük harfleri eski Tiny5-UI boyunda,
        /// bu yüzden puntolar değişmeden kullanılır.
        /// </summary>
        public const string UiFontPath = "Assets/_Project/Resources/Fonts/PixelifySans-UI.ttf";
        /// <summary>Başlık ve logo fontu: Jacquard 12'nin (OFL) kopyası (UiFonts.Title); 16 puntoda tek piksel.</summary>
        public const string TitleFontPath = "Assets/_Project/Resources/Fonts/Jacquard12-UI.ttf";
        public const string Characters = "0123456789!+-";
        public const string PromptCharacters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~çÇğĞıİöÖşŞüÜ";

        public static string FontAssetPath(string root) => root + "/Fonts/DamageFont SDF.asset";
        public static string PromptFontAssetPath(string root) => root + "/Fonts/UiPromptFont SDF.asset";

        /// <summary>Sağlam bir font varlığı varsa onu döner; yoksa (veya eski/bozuksa) oluşturup kaydeder.</summary>
        public static TMP_FontAsset GetOrCreate(string root) =>
            GetOrCreate(root, FontAssetPath(root), "DamageFont", Characters, 512, SourceFontPath);

        /// <summary>Eşya ipuçları için harfli font (ince arayüz fontu, aynı kontur).</summary>
        public static TMP_FontAsset GetOrCreatePrompt(string root) =>
            GetOrCreate(root, PromptFontAssetPath(root), "UiPromptFont", PromptCharacters, 1024, UiFontPath);

        private static TMP_FontAsset GetOrCreate(string root, string path, string name, string characters, int atlasSize,
            string sourcePath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (IsUsable(existing, characters))
                return existing;
            if (existing != null)
                AssetDatabase.DeleteAsset(path);

            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                Debug.LogError($"Font bulunamadı: {sourcePath}");
                return null;
            }

            SandboxSceneBuilder.EnsureFolder(root + "/Fonts");
            // Piksel font 8 piksellik ızgaraya çizilmiş; 64 örnekleme keskin kenar verir.
            // Tek sayfalık atlas, karakterler bir kez eklenir ve Static yapılır: oyunda atlas hiç değişmez
            // (dinamik/çok sayfalı atlasın bellekte açtığı ikinci sayfa kaydedilemiyor ve hata veriyordu).
            var fontAsset = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, atlasSize, atlasSize,
                AtlasPopulationMode.Dynamic, false);
            fontAsset.name = name + " SDF";
            if (!fontAsset.TryAddCharacters(characters, out var missing))
                Debug.LogWarning($"{name}: fontta olmayan karakterler: {missing}");
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(fontAsset, path);
            fontAsset.atlasTexture.name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            fontAsset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            StyleMaterial(fontAsset.material);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        public static bool IsUsable(TMP_FontAsset fontAsset) => IsUsable(fontAsset, Characters);

        public static bool IsUsable(TMP_FontAsset fontAsset, string characters)
        {
            if (fontAsset == null || fontAsset.atlasPopulationMode != AtlasPopulationMode.Static)
                return false;
            if (fontAsset.atlasTextures == null || fontAsset.atlasTextures.Length != 1 || fontAsset.atlasTextures[0] == null)
                return false;
            foreach (var c in characters)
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
