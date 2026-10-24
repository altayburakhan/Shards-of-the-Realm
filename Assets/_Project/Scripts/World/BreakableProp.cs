using System;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Duvar dibindeki fıçı, küp, testi: kılıçla (ya da kalkan vuruşuyla) tek vuruşta kırılır. Gizli duvar gibi
    /// "düşman" sayılır ama öldürme sayılmaz (Health, Faction.Enemy, 1 can). Kırılınca parçaları saçılır, yerinde
    /// kırıntı kalır, sesini çalar ve GoldChance ihtimalle GoldMin-GoldMax altın düşürür (SpawnDirector savurur).
    /// İçinden geçilir (tetikleyici): yolu kapatmaz.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Collider2D))]
    public class BreakableProp : MonoBehaviour
    {
        public const float GoldChance = 0.3f;
        public const int GoldMin = 1;
        public const int GoldMax = 3;
        public static readonly ulong GoldStream = SeedHash.FromString("breakable-gold");

        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Kırılınca yerinde kalan kırıntı (boşsa nesne kaybolur).")]
        [SerializeField] private Sprite rubbleSprite;
        [Tooltip("Kırıntının boyu (eşyanın boyuna göre; kırıntı resmi büyük).")]
        [SerializeField] private float rubbleScale = 0.55f;
        [SerializeField] private ParticleSystem debris;
        [SerializeField] private SfxId breakSound = SfxId.Breakable;

        public event Action<BreakableProp> Broken;

        public bool IsBroken { get; private set; }
        public SfxId BreakSound => breakSound;

        public void Configure(SpriteRenderer renderer, Sprite rubble, float rubbleSize, ParticleSystem pieces, SfxId sound)
        {
            spriteRenderer = renderer;
            rubbleSprite = rubble;
            rubbleScale = rubbleSize;
            debris = pieces;
            breakSound = sound;
        }

        /// <summary>Kırılınca düşen altın (aynı seed hep aynı): GoldChance ihtimalle GoldMin-GoldMax, yoksa 0.</summary>
        public static int GoldFor(ulong seed)
        {
            var random = new SeededRandom(SeedHash.Combine(seed, GoldStream));
            return random.NextFloat() < GoldChance ? random.Range(GoldMin, GoldMax + 1) : 0;
        }

        /// <summary>Kırar (kılıç vuruşu Health üzerinden buraya gelir; testlerde elle çağrılabilir).</summary>
        public void Break()
        {
            if (IsBroken)
                return;
            IsBroken = true;

            SfxPlayer.Play(breakSound, transform.position);
            if (debris != null)
            {
                // Parçalar nesneden bağımsız uçsun (kırıntı kalırken de sürsün).
                debris.transform.SetParent(transform.parent, true);
                debris.Play();
                if (Application.isPlaying)
                    Destroy(debris.gameObject, debris.main.startLifetime.constantMax + 0.2f);
            }
            foreach (var collider in GetComponents<Collider2D>())
                collider.enabled = false;
            if (spriteRenderer != null && rubbleSprite != null)
            {
                spriteRenderer.sprite = rubbleSprite;
                spriteRenderer.transform.localScale = Vector3.one * rubbleScale;
            }
            else if (spriteRenderer != null)
                spriteRenderer.enabled = false;

            Broken?.Invoke(this);
        }

        private void Awake()
        {
            var health = GetComponent<Health>();
            health.Configure(1, Faction.Enemy, 0f);
            health.CountsAsKill = false;
        }

        private void OnEnable() => GetComponent<Health>().Died += Break;

        private void OnDisable() => GetComponent<Health>().Died -= Break;

        /// <summary>Kırılma parçacıkları: kısa bir patlamayla yukarı-yana saçılıp düşen küçük kareler.</summary>
        public static ParticleSystem CreateDebris(Transform parent, Material material, Color color, int sortingOrder)
        {
            var go = new GameObject("Debris");
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, color * 0.7f + new Color(0f, 0f, 0f, 0.3f));
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 16;

            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10, 14) });

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            // Koni yerel +z'ye açılır; -90° X ile yukarı doğru geniş bir yelpaze.
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.angle = 60f;
            shape.radius = 0.2f;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            return system;
        }
    }
}
