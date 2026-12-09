using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Zindan atmosferi (SHA-190): oyuncu meşalesi olan her sahnede (Zindan, Sandbox) kendiliğinden kurulur, sahne
    /// dosyasına dokunmaz. Üç ölçülü katman:
    /// - Derindeki kaya: harita dışındaki kaya dokusu koyulaşır, hafif mora çeker (aydınlık oda öne çıkar).
    /// - Toz zerreleri: oyuncunun meşalesinin çevresinde süzülen tek piksellik zerreler; ışıkla aydınlanır, karanlıkta kaybolur
    ///   (meşale ışığında dans eden toz).
    /// - Meşale kıvılcımları: her duvar meşalesinden arada bir yükselip sönen turuncu kıvılcımlar (kendi ışığıyla parlar).
    /// - Zemin sisi: yavaşça sürüklenen büyük, soluk mor bulutlar; ışığa girince belirir.
    /// Ayarlar Resources/Atmosphere (AtmosphereSettings); Play modunda değişince yeniden kurulur. Parçacık sayıları
    /// küçük (telefon için).
    /// </summary>
    public class DungeonAtmosphere : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;
        private const int FogOrder = 3;
        private const int EmberOrder = 9;
        private const int DustOrder = 20;
        private const float ScanSeconds = 1f;
        private const float ViewMargin = 3f;
        private const string EmbersName = "Embers";

        private static Material litMaterial;
        private static Material unlitMaterial;
        private static Texture2D pixelTexture;
        private static Texture2D fogTexture;

        private AtmosphereSettings settings;
        private ParticleSystem dust;
        private ParticleSystem fog;
        private Camera view;
        private Transform torch;
        private MaterialPropertyBlock rockBlock;
        private static readonly int RockTintId = Shader.PropertyToID("_RockTint");
        private int builtVersion = -1;
        private float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook() => SceneManager.sceneLoaded += (_, _) => TryInstall();

        /// <summary>Oyuncu meşalesi ("Torch Light") olan sahnede atmosferi kurar (zaten varsa ona döner).</summary>
        public static DungeonAtmosphere TryInstall()
        {
            var existing = FindFirstObjectByType<DungeonAtmosphere>();
            if (existing != null)
                return existing;
            var hasTorch = false;
            foreach (var light in FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.name == "Torch Light")
                {
                    hasTorch = true;
                    break;
                }
            }
            return hasTorch ? new GameObject("Atmosphere").AddComponent<DungeonAtmosphere>() : null;
        }

        private void LateUpdate()
        {
            if (builtVersion != AtmosphereSettings.Version || settings == null)
                Build();
            if (view == null)
                view = Camera.main;
            if (view != null)
                Follow(view);
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + ScanSeconds;
                ScanTorches();
            }
        }

        private void OnDestroy()
        {
            foreach (var flicker in FindObjectsByType<LightFlicker>(FindObjectsSortMode.None))
                RemoveEmbers(flicker.transform.parent);
        }

        // ---- Kurulum ----

        private void Build()
        {
            builtVersion = AtmosphereSettings.Version;
            if (settings == null)
            {
                settings = Resources.Load<AtmosphereSettings>(AtmosphereSettings.ResourcePath);
                if (settings == null)
                    settings = ScriptableObject.CreateInstance<AtmosphereSettings>();
            }
            if (dust != null)
                Destroy(dust.gameObject);
            if (fog != null)
                Destroy(fog.gameObject);
            dust = settings.dust && settings.dustCount > 0 ? BuildDust() : null;
            fog = settings.fog && settings.fogCount > 0 ? BuildFog() : null;
            // Önce kameranın yerine ve boyuna otursun, sonra önceden ısınarak başlasın (ekran baştan dolu).
            if (view == null)
                view = Camera.main;
            if (view != null)
                Follow(view);
            if (dust != null)
                dust.Play();
            if (fog != null)
                fog.Play();
            TintRock();
            // Kıvılcımlar yeni ayarla baştan.
            foreach (var flicker in FindObjectsByType<LightFlicker>(FindObjectsSortMode.None))
                RemoveEmbers(flicker.transform.parent);
            nextScan = 0f;
        }

        private ParticleSystem BuildDust()
        {
            var system = NewSystem("Dust", transform, Lit, PixelTexture, DustOrder);
            var main = system.main;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(settings.dustPixels / PixelsPerUnit,
                settings.dustPixels * 1.5f / PixelsPerUnit);
            main.startColor = settings.dustColor;
            main.maxParticles = settings.dustCount;
            var emission = system.emission;
            emission.rateOverTime = settings.dustCount / 8f;
            var drift = settings.dustDrift;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-drift, drift);
            velocity.y = new ParticleSystem.MinMaxCurve(-drift * 0.3f, drift);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = drift * 1.5f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;
            Fade(system, 0.2f, 0.8f);
            return system;
        }

        private ParticleSystem BuildFog()
        {
            var system = NewSystem("Fog", transform, Lit, FogTexture, FogOrder);
            var main = system.main;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(settings.fogSize * 0.7f, settings.fogSize * 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = settings.fogColor;
            main.maxParticles = settings.fogCount;
            var emission = system.emission;
            emission.rateOverTime = settings.fogCount / 17f;
            var drift = settings.fogDrift;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-drift, drift);
            velocity.y = new ParticleSystem.MinMaxCurve(-drift * 0.5f, drift * 0.5f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            Fade(system, 0.3f, 0.7f);
            return system;
        }

        /// <summary>Duvar meşalesinin alevinden yükselen kıvılcımlar (meşalenin çocuğu: meşaleyle birlikte gider).</summary>
        private void AddEmbers(Transform torch)
        {
            var system = NewSystem(EmbersName, torch, Unlit, PixelTexture, EmberOrder);
            system.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1f / PixelsPerUnit, 1.5f / PixelsPerUnit);
            main.startColor = settings.emberColor;
            main.maxParticles = 16;
            var emission = system.emission;
            emission.rateOverTime = settings.emberRate;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.25f, 0.08f, 0f);
            var rise = settings.emberRise;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise * 1.2f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 1.2f;
            // Turuncudan koyu kırmızıya söner.
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.25f, 0.12f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            system.Play();
        }

        private static void RemoveEmbers(Transform torch)
        {
            var embers = torch != null ? torch.Find(EmbersName) : null;
            if (embers != null)
                Destroy(embers.gameObject);
        }

        /// <summary>Yeni gelen duvar meşalelerine (oda değişince yeniden dizilir) kıvılcım ekler.</summary>
        private void ScanTorches()
        {
            if (settings == null || !settings.embers || settings.emberRate <= 0f)
                return;
            foreach (var flicker in FindObjectsByType<LightFlicker>(FindObjectsSortMode.None))
            {
                var torch = flicker.transform.parent;
                if (torch == null || !torch.name.StartsWith("WallTorch") || torch.Find(EmbersName) != null)
                    continue;
                AddEmbers(torch);
            }
        }

        /// <summary>
        /// Sis kameranın gördüğü alanda (biraz taşarak), toz oyuncunun meşalesinin çevresinde doğar (karanlık kayanın
        /// üstünde parazit gibi durmasın); parçacıklar dünyada kalır.
        /// </summary>
        private void Follow(Camera camera)
        {
            var position = camera.transform.position;
            transform.position = new Vector3(position.x, position.y, 0f);
            if (fog != null)
            {
                var height = camera.orthographic ? camera.orthographicSize * 2f : 12f;
                SetBox(fog, Vector3.zero, new Vector3(height * camera.aspect + ViewMargin * 2f, height + ViewMargin * 2f, 0f));
            }
            if (dust != null)
            {
                if (torch == null)
                    torch = FindTorch();
                var center = torch != null ? torch.position - transform.position : Vector3.zero;
                center.z = 0f;
                SetBox(dust, center, new Vector3(settings.dustArea, settings.dustArea, 0f));
            }
        }

        private static void SetBox(ParticleSystem system, Vector3 center, Vector3 size)
        {
            var shape = system.shape;
            if (shape.scale != size)
                shape.scale = size;
            if (shape.position != center)
                shape.position = center;
        }

        private static Transform FindTorch()
        {
            foreach (var light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (light.name == "Torch Light")
                    return light.transform;
            }
            return null;
        }

        /// <summary>Kaya dolgulu karo katmanlarında (duvar, köşe dolgusu) derindeki kayanın tonu.</summary>
        private void TintRock()
        {
            rockBlock ??= new MaterialPropertyBlock();
            foreach (var renderer in FindObjectsByType<UnityEngine.Tilemaps.TilemapRenderer>(FindObjectsSortMode.None))
            {
                var material = renderer.sharedMaterial;
                if (material == null || material.shader == null || material.shader.name != "Shards/RockFill")
                    continue;
                renderer.GetPropertyBlock(rockBlock);
                rockBlock.SetColor(RockTintId, settings.rockTint);
                renderer.SetPropertyBlock(rockBlock);
            }
        }

        // ---- Ortak ----

        private static ParticleSystem NewSystem(string name, Transform parent, Material material, Texture2D texture, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            var instance = new Material(material) { mainTexture = texture };
            renderer.sharedMaterial = instance;
            renderer.sortingOrder = order;
            return system;
        }

        /// <summary>Doğarken belirir, ölürken söner (fadeIn, fadeOut: ömrün oranı).</summary>
        private static void Fade(ParticleSystem system, float fadeIn, float fadeOut)
        {
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOut),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = gradient;
        }

        private static Material Lit => litMaterial != null ? litMaterial
            : litMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")) { name = "AtmosphereLit" };

        private static Material Unlit => unlitMaterial != null ? unlitMaterial
            : unlitMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")) { name = "AtmosphereUnlit" };

        private static Texture2D PixelTexture
        {
            get
            {
                if (pixelTexture != null)
                    return pixelTexture;
                pixelTexture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "AtmospherePixel" };
                var pixels = new Color[16];
                for (var i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                pixelTexture.SetPixels(pixels);
                pixelTexture.Apply();
                return pixelTexture;
            }
        }

        /// <summary>Yumuşak yuvarlak bulut (kenara doğru söner).</summary>
        private static Texture2D FogTexture
        {
            get
            {
                if (fogTexture != null)
                    return fogTexture;
                const int size = 64;
                fogTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "AtmosphereFog" };
                var center = (size - 1) * 0.5f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center);
                        var alpha = 1f - Mathf.SmoothStep(0f, 1f, d);
                        fogTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                    }
                }
                fogTexture.Apply();
                return fogTexture;
            }
        }
    }
}
