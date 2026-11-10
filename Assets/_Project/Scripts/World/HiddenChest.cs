using System;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Saklı Zenginlik'in görünmez sandığı: sprite'ı gizlidir, üstünden geçmek açmaz; yerini yalnızca çok soluk,
    /// ara ara yükselen bir ışık parçacığı belli eder. Tek kılıç vuruşuyla görünür olur ve açılır.
    /// Oyuncunun kılıcı "düşman" sandığı için vurulabilir (Health, Faction.Enemy, 1 can; gizli duvar gibi).
    /// </summary>
    [RequireComponent(typeof(Chest), typeof(Health))]
    public class HiddenChest : MonoBehaviour
    {
        public static readonly Color SparkleColor = new Color(1f, 0.92f, 0.6f, 0.25f);
        private const float SparklesPerSecond = 0.7f;
        private const float SparkleSize = 0.05f;

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private ParticleSystem sparkle;

        private Chest chest;

        public event Action<HiddenChest> Revealed;
        /// <summary>Herhangi bir saklı sandık bulundu (keşif ipucu).</summary>
        public static event Action<HiddenChest> AnyRevealed;

        public bool IsRevealed { get; private set; }
        /// <summary>Hazine haritası tamamlandı: yeri haritada işaretli, üstünde altın ışık sütunu.</summary>
        public bool IsMarked { get; private set; }
        public static readonly Color MarkGlowColor = new Color(1f, 0.82f, 0.35f);

        /// <summary>Hazine haritası tamamlanınca: altın ışık ve haritada işaret (sandık hâlâ kılıçla açılır).</summary>
        public void Mark()
        {
            if (IsMarked || IsRevealed)
                return;
            IsMarked = true;
            var light = new GameObject("MarkGlow").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.transform.SetParent(transform, false);
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.color = MarkGlowColor;
            light.intensity = 1.4f;
            light.pointLightOuterRadius = 2.6f;
            if (sparkle != null)
            {
                var emission = sparkle.emission;
                emission.rateOverTime = SparklesPerSecond * 6f;
                var main = sparkle.main;
                main.maxParticles = 20;
                main.startColor = new Color(1f, 0.92f, 0.6f, 0.8f);
            }
        }
        public ParticleSystem Sparkle => sparkle;

        public void Configure(SpriteRenderer renderer, ParticleSystem sparkleSystem)
        {
            spriteRenderer = renderer;
            sparkle = sparkleSystem;
        }

        /// <summary>Görünür yapar ve sandığı açar (kılıç vuruşu dışında, ör. testler).</summary>
        public void Reveal()
        {
            if (IsRevealed)
                return;

            IsRevealed = true;
            if (spriteRenderer != null)
                spriteRenderer.enabled = true;
            if (sparkle != null)
                sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SfxPlayer.Play(SfxId.SecretReveal, transform.position);
            Revealed?.Invoke(this);
            AnyRevealed?.Invoke(this);
            chest.Open();
        }

        /// <summary>
        /// Sandığın üstünde ara ara beliren, yavaşça yükselip sönen tek tük soluk sarı ışık noktası
        /// (prefab kurulurken eklenir).
        /// </summary>
        public static ParticleSystem CreateSparkle(Transform parent, Material material, int sortingOrder)
        {
            var go = new GameObject("Sparkle");
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(SparkleSize * 0.7f, SparkleSize);
            main.startColor = SparkleColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4;

            var emission = system.emission;
            emission.rateOverTime = SparklesPerSecond;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // Kutu yerel +z'ye fırlatır; -90° X dönüşüyle yukarı fırlatsın. Sandık boyunca ince bir alan.
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.scale = new Vector3(0.5f, 0.3f, 0.05f);

            // Belirip sönen: hiçbir an tam parlak değil.
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            return system;
        }

        private void Awake()
        {
            chest = GetComponent<Chest>();
            chest.OpenOnTouch = false;
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
                spriteRenderer.enabled = false;
            var health = GetComponent<Health>();
            health.Configure(1, Faction.Enemy, 0f);
            health.CountsAsKill = false;
        }

        private void OnEnable() => GetComponent<Health>().Died += Reveal;

        private void OnDisable() => GetComponent<Health>().Died -= Reveal;
    }
}
