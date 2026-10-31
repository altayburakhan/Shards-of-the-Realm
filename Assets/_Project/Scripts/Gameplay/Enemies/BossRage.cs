using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss öfkelenince (BossController.Enraged) görünüşü değişir, oyuncu öfkeyi hemen anlasın: gövde kızıla döner ve
    /// nabız gibi atar, biraz büyür (kısa bir sıçramayla), arkasında kızıl parıltı ve ışık yanar, gövdesinden kızıl buhar ve
    /// kıvılcım yükselir. Öfkelendiği an kamera sarsılır ve buhar patlar. Ölünce hepsi söner.
    /// </summary>
    [RequireComponent(typeof(BossController))]
    public class BossRage : MonoBehaviour
    {
        public static readonly Color RageTint = new Color(1f, 0.66f, 0.6f);
        public static readonly Color PulseTint = new Color(1f, 0.42f, 0.36f);
        public static readonly Color GlowColor = new Color(1f, 0.15f, 0.1f);
        public const float PulseSpeed = 5f;
        public const float GrowScale = 1.12f;
        public const float PopSeconds = 0.35f;
        /// <summary>Sıçramanın tepesindeki ölçek (sonra GrowScale'e iner).</summary>
        public const float PopPeak = 1.2f;
        public const float GlowSize = 3.2f;
        public const float GlowAlpha = 0.45f;
        public const float LightRadius = 3.5f;
        public const float LightIntensity = 1.4f;
        public const float SteamPerSecond = 16f;
        public const float EnrageShake = 0.5f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Material particleMaterial;
        [Tooltip("Ayakların gövdenin ortasına göre yeri (parıltı ve buhar buradan).")]
        [SerializeField] private Vector2 feetOffset = new Vector2(0f, -0.6f);

        private BossController controller;
        private Health health;
        private HitFlash flash;
        private Vector3 baseScale = Vector3.one;
        private SpriteRenderer glow;
        private Light2D rageLight;
        private ParticleSystem steam;
        private float enragedAt = -1f;
        private float steamDebt;

        public bool IsRaging { get; private set; }
        public SpriteRenderer Glow => glow;
        public Light2D RageLight => rageLight;
        public ParticleSystem Steam => steam;
        /// <summary>Şimdiye kadar çıkan buhar/kıvılcım tanesi.</summary>
        public int SteamEmitted { get; private set; }

        public void Configure(SpriteRenderer bodyRenderer, Material material, Vector2 feet)
        {
            body = bodyRenderer;
            particleMaterial = material;
            feetOffset = feet;
        }

        /// <summary>0..1 arası nabız (testlerde ve renk için).</summary>
        public static float Pulse(float time) => 0.5f + 0.5f * Mathf.Sin(time * PulseSpeed);

        /// <summary>Öfkelenmeden bu yana geçen süreye göre gövde ölçeği: önce taşar, sonra GrowScale'e oturur.</summary>
        public static float ScaleAt(float since)
        {
            if (since >= PopSeconds)
                return GrowScale;
            var t = Mathf.Clamp01(since / PopSeconds);
            // Yarıya kadar PopPeak'e çıkar, sonra GrowScale'e iner.
            return t < 0.5f ? Mathf.Lerp(1f, PopPeak, t * 2f) : Mathf.Lerp(PopPeak, GrowScale, (t - 0.5f) * 2f);
        }

        private void Awake()
        {
            controller = GetComponent<BossController>();
            health = GetComponent<Health>();
            flash = GetComponent<HitFlash>();
            if (body == null)
                body = GetComponentInChildren<SpriteRenderer>();
            if (body != null)
                baseScale = body.transform.localScale;
        }

        private void OnEnable()
        {
            if (controller != null)
                controller.Enraged += Enrage;
            if (health != null)
                health.Died += Calm;
        }

        private void OnDisable()
        {
            if (controller != null)
                controller.Enraged -= Enrage;
            if (health != null)
                health.Died -= Calm;
        }

        /// <summary>Öfke görünümünü açar (BossController.Enraged; testlerde elle).</summary>
        public void Enrage()
        {
            if (IsRaging)
                return;
            IsRaging = true;
            enragedAt = Time.time;
            EnsureVisuals();
            glow.enabled = true;
            rageLight.enabled = true;
            if (TryGetComponent(out BossEffects effects))
                effects.Shake(EnrageShake);
            // Öfke anında bir buhar patlaması.
            Emit(24, 2.5f);
        }

        /// <summary>Öfke görünümünü kapatır (ölünce).</summary>
        public void Calm()
        {
            IsRaging = false;
            if (glow != null)
                glow.enabled = false;
            if (rageLight != null)
                rageLight.enabled = false;
            if (flash != null)
                flash.SetBaseColor(Color.white);
            if (body != null)
                body.transform.localScale = baseScale;
        }

        private void Update()
        {
            if (!IsRaging)
                return;
            var pulse = Pulse(Time.time);
            if (flash != null)
                flash.SetBaseColor(Color.Lerp(RageTint, PulseTint, pulse));
            else if (body != null)
                body.color = Color.Lerp(RageTint, PulseTint, pulse);
            if (body != null)
                body.transform.localScale = baseScale * ScaleAt(Time.time - enragedAt);
            if (glow != null)
            {
                var color = GlowColor;
                color.a = GlowAlpha * (0.7f + 0.3f * pulse);
                glow.color = color;
                glow.transform.localScale = Vector3.one * GlowSize * (0.95f + 0.1f * pulse);
            }
            if (rageLight != null)
                rageLight.intensity = LightIntensity * (0.75f + 0.25f * pulse);

            steamDebt += SteamPerSecond * Time.deltaTime;
            var count = Mathf.FloorToInt(steamDebt);
            steamDebt -= count;
            Emit(count, 1f);
        }

        private void EnsureVisuals()
        {
            if (glow != null)
                return;
            var order = body != null ? body.sortingOrder : 4;
            var center = (Vector3)(feetOffset * 0.5f);

            glow = new GameObject("RageGlow").AddComponent<SpriteRenderer>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = center;
            glow.sprite = EnemyElite.GlowSprite();
            glow.sortingOrder = order - 1;
            if (body != null)
                glow.sortingLayerID = body.sortingLayerID;
            if (particleMaterial != null)
                glow.sharedMaterial = particleMaterial;

            rageLight = new GameObject("RageLight").AddComponent<Light2D>();
            rageLight.transform.SetParent(transform, false);
            rageLight.transform.localPosition = center;
            rageLight.lightType = Light2D.LightType.Point;
            rageLight.color = GlowColor;
            rageLight.pointLightOuterRadius = LightRadius;
            rageLight.pointLightInnerRadius = LightRadius * 0.3f;
            rageLight.intensity = LightIntensity;

            steam = CreateSteam(order + 1);
        }

        private ParticleSystem CreateSteam(int order)
        {
            var go = new GameObject("RageSteam");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;
            var sizeOverLifetime = system.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null)
                renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = order;
            if (body != null)
                renderer.sortingLayerID = body.sortingLayerID;
            return system;
        }

        /// <summary>Gövdenin çevresinden yukarı doğru kızıl buhar ve sarı-turuncu kıvılcım.</summary>
        private void Emit(int count, float speed)
        {
            if (steam == null || count <= 0)
                return;
            var origin = (Vector2)transform.position + feetOffset * 0.3f;
            for (var i = 0; i < count; i++)
            {
                var spark = Random.value < 0.3f;
                var parameters = new ParticleSystem.EmitParams
                {
                    position = origin + new Vector2(Random.Range(-0.55f, 0.55f), Random.Range(-0.4f, 0.6f)),
                    velocity = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.6f, 1.3f)) * speed,
                    startLifetime = Random.Range(0.5f, 0.9f),
                    startSize = spark ? Random.Range(0.05f, 0.08f) : Random.Range(0.1f, 0.18f),
                    startColor = spark ? new Color(1f, 0.75f, 0.3f) : new Color(0.9f, 0.12f, 0.08f, 0.8f),
                };
                steam.Emit(parameters, 1);
                SteamEmitted++;
            }
        }
    }
}
