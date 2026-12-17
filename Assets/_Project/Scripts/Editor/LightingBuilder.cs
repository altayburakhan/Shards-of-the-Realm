using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Zindan ışığı ve görüntü efektleri:
    /// - Her yer loş ve mavimsi (tamamen kararmaz); karakterin üstünde sıcak, yumuşak kenarlı, titreyen meşale.
    /// - Duvarlar gölge düşürür: ışık duvarın arkasına geçmez.
    /// - Duvar meşaleleri; sandık, parşömen ve çıkışta hafif parıltı.
    /// - Son işlem (post-processing): parlak yerler hafifçe parlar (bloom), köşeler kararır (vignette), renk ayarı.
    /// </summary>
    public static class LightingBuilder
    {
        public const float AmbientIntensity = 0.32f;
        /// <summary>Mor taş zindana uyan morumsu "ay ışığı".</summary>
        public static readonly Color AmbientColor = new Color(0.68f, 0.66f, 0.8f);
        /// <summary>Duvarların ötesindeki boşluk: neredeyse siyah, hafif mor (karanlığa karışsın).</summary>
        public static readonly Color VoidColor = new Color(0.03f, 0.03f, 0.035f);
        public static readonly Color VignetteColor = new Color(0.04f, 0.03f, 0.05f);
        /// <summary>Genel renge çok hafif lavanta tonu.</summary>
        public static readonly Color ColorFilter = new Color(1f, 0.96f, 1.04f);

        public const float TorchIntensity = 1.1f;
        public const float TorchInnerRadius = 0.8f;
        public const float TorchOuterRadius = 7.5f;
        /// <summary>0 = sert kenar, 1 = çok yumuşak geçiş.</summary>
        public const float TorchFalloff = 0.75f;
        public static readonly Color TorchColor = new Color(1f, 0.82f, 0.6f);
        public const float ShadowIntensity = 0.9f;

        /// <summary>
        /// Duvar meşalesi, 5 kare (32x64, saydam: tuğla yüzün iki sırasının üstüne biner; Tools/world_art/wall_torch.py).
        /// </summary>
        public const string WallTorchFramesFolder = "Assets/_Project/Art/Biomes/Dungeon/";
        public const int WallTorchFrameCount = 5;
        public const float WallTorchFps = 10f;

        public static string WallTorchFramePath(int index) => $"{WallTorchFramesFolder}torch_{index}.png";
        public static readonly Color WallTorchColor = new Color(1f, 0.65f, 0.35f);
        public static readonly Color ChestGlowColor = new Color(1f, 0.85f, 0.45f);
        public static readonly Color ExitGlowColor = new Color(0.45f, 0.85f, 1f);

        public const string UnlitMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        public static Material UnlitMaterial() => AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);

        /// <summary>Usta Savaşçı son tier'ı: kılıç elini saran küçük sarı ışık.</summary>
        public static readonly Color HandLightColor = new Color(1f, 0.85f, 0.4f);
        public const float HandLightRadius = 0.3f;
        public const float HandLightIntensity = 0.8f;

        public const string SilhouetteShaderName = "Shards/SpriteSilhouette";
        public const string SilhouetteMaterialPath = "Assets/_Project/Art/Shaders/SpriteSilhouette.mat";

        /// <summary>Sprite'ın yalnızca siluetini renkle çizen malzeme (Kan Tutkusu aurası); yoksa oluşturulur.</summary>
        public static Material SilhouetteMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SilhouetteMaterialPath);
            if (material != null)
                return material;
            var shader = Shader.Find(SilhouetteShaderName);
            if (shader == null)
                return null;
            material = new Material(shader) { name = "SpriteSilhouette" };
            AssetDatabase.CreateAsset(material, SilhouetteMaterialPath);
            return material;
        }

        public const string TierAuraShaderName = "Shards/SpriteTierAura";
        public const string TierAuraMaterialPath = "Assets/_Project/Resources/TierAura.mat";

        /// <summary>Eşya tier efektinin malzemesi (TierGlow Resources'tan yükler); yoksa oluşturulur.</summary>
        public static Material TierAuraMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TierAuraMaterialPath);
            if (material != null)
                return material;
            var shader = Shader.Find(TierAuraShaderName);
            if (shader == null)
                return null;
            material = new Material(shader) { name = "TierAura" };
            AssetDatabase.CreateAsset(material, TierAuraMaterialPath);
            return material;
        }

        public const string TierEffectsPath = "Assets/_Project/Resources/TierEffects.asset";
        public const string TierEffectsFolder = "Assets/_Project/Art/Characters/Effects/TierGlow";

        /// <summary>
        /// Tier efektlerinin PixelLab kareleri (TierGlow Resources'tan yükler): yoksa oluşturulur, kareler her seferinde
        /// klasörden yeniden okunur.
        /// </summary>
        public static Gameplay.Equipment.TierEffects TierEffects()
        {
            var effects = AssetDatabase.LoadAssetAtPath<Gameplay.Equipment.TierEffects>(TierEffectsPath);
            if (effects == null)
            {
                effects = ScriptableObject.CreateInstance<Gameplay.Equipment.TierEffects>();
                AssetDatabase.CreateAsset(effects, TierEffectsPath);
            }
            effects.glint = TierFrames("tier_glint");
            effects.sparkles = TierFrames("tier_sparkles");
            effects.embers = TierFrames("tier_embers");
            effects.material = UnlitMaterial();
            EditorUtility.SetDirty(effects);
            return effects;
        }

        private static Sprite[] TierFrames(string prefix)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (var i = 0; ; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TierEffectsFolder}/{prefix}_{i}.png");
                if (sprite == null)
                    break;
                frames.Add(sprite);
            }
            return frames.ToArray();
        }

        public static string WallTorchPrefabPath(string root) => root + "/Prefabs/WallTorch.prefab";
        public static string PostProcessProfilePath(string root) => root + "/Settings/DungeonPostProcess.asset";

        public static Light2D BuildAmbient()
        {
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = AmbientIntensity;
            light.color = AmbientColor;
            return light;
        }

        public static Light2D AddTorch(GameObject player)
        {
            var light = AddGlow(player.transform, "Torch Light", TorchColor, TorchOuterRadius, TorchIntensity, Vector2.zero, true);
            light.pointLightInnerRadius = TorchInnerRadius;
            light.falloffIntensity = TorchFalloff;
            light.gameObject.AddComponent<LightFlicker>();
            return light;
        }

        /// <summary>Küçük, yumuşak bir nokta ışık (parıltı).</summary>
        public static Light2D AddGlow(Transform parent, string name, Color color, float radius, float intensity,
            Vector2 offset, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = 0.7f;
            light.shadowsEnabled = shadows;
            light.shadowIntensity = ShadowIntensity;
            light.shadowSoftness = 0.3f;
            return light;
        }

        /// <summary>
        /// Duvar katmanını gölge düşüren yapar. Gölgenin şekli birleşik duvar çarpışmasından alınır;
        /// duvarın kendisi aydınlanır (yüzü görünsün), arkası kararır.
        /// </summary>
        public static ShadowCaster2D AddWallShadows(GameObject walls)
        {
            var caster = walls.AddComponent<ShadowCaster2D>();
            caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            // Kaynağı seçen özellik Unity'de dışarıya açık değil; Inspector'daki "Casting Source" ayarının aynısı.
            var source = typeof(ShadowCaster2D).GetProperty("shadowShape2DComponent",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            var composite = walls.GetComponent<CompositeCollider2D>();
            if (source != null && composite != null)
                source.SetValue(caster, composite, null);
            return caster;
        }

        /// <summary>
        /// Duvar meşalesi: tuğla yüzün üstüne binen animasyonlu görsel ve altındaki zemini aydınlatan titreyen ışık.
        /// Görsel ışıktan etkilenir (demir ve tahta karanlıkta parlamasın); alevi kendi ışığı aydınlatır.
        /// </summary>
        public static GameObject CreateWallTorchPrefab(string path) =>
            CreateWallTorchPrefab(path, WallTorchFramePath, WallTorchColor);

        /// <summary>Biyomun meşalesi: kareleri ve ışığının rengi (tapınakta yeşil ruh ateşi, SHA-273).</summary>
        public static GameObject CreateWallTorchPrefab(string path, System.Func<int, string> framePath, Color lightColor)
        {
            var torch = new GameObject("WallTorch");

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(torch.transform, false);
            // Prefab alt yüz hücresinin ortasına konur; 2 sıralık görsel yarım hücre yukarıda ortalanır.
            visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 2;
            var frames = new Sprite[WallTorchFrameCount];
            for (var i = 0; i < frames.Length; i++)
                frames[i] = SandboxSceneBuilder.LoadSprite(framePath(i));
            visual.AddComponent<SpriteLoop>().Configure(renderer, frames, WallTorchFps);

            // Işık duvarın hemen altında: duvarın içinden değil, odanın içinden yayılsın.
            var light = AddGlow(torch.transform, "Light", lightColor, 6f, 1.5f, new Vector2(0f, -0.6f), true);
            light.gameObject.AddComponent<LightFlicker>().Configure(0.12f, 0.05f, 4f);

            return SandboxSceneBuilder.SavePrefab(torch, path);
        }

        public static void AddWallTorches(DungeonLevel level, string root)
        {
            var prefab = CreateWallTorchPrefab(WallTorchPrefabPath(root));
            var holder = new GameObject("WallTorches");
            holder.transform.SetParent(level.transform, false);
            holder.AddComponent<WallTorches>().Configure(level, prefab);
        }

        /// <summary>Kameraya son işlem efektlerini açar ve sahneye genel bir Volume koyar.</summary>
        public static Volume BuildPostProcessing(Camera camera, string root)
        {
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = GetOrCreateProfile(PostProcessProfilePath(root));
            return volume;
        }

        public static VolumeProfile GetOrCreateProfile(string path)
        {
            // Var olan dosya korunur (sahnedeki bağlantı kopmasın); içindeki efektler baştan kurulur.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null)
            {
                foreach (var old in profile.components)
                    Object.DestroyImmediate(old, true);
                profile.components.Clear();
            }
            else
            {
                SandboxSceneBuilder.EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            // Parlak yerler (alev, açık renkler) etrafa hafifçe taşar.
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.75f);
            bloom.intensity.Override(0.8f);
            bloom.scatter.Override(0.65f);

            // Ekran köşeleri kararır, göz ortaya çekilir.
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(VignetteColor);

            // Biraz daha kontrast ve doygunluk, hafif lavanta tonu.
            var color = profile.Add<ColorAdjustments>();
            color.contrast.Override(12f);
            color.saturation.Override(8f);
            color.colorFilter.Override(ColorFilter);

            foreach (var component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
