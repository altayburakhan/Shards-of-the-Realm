using ShardsOfTheRealm.Gameplay.Combat;
using Unity.Cinemachine;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Vuruş hissi (SHA-191): her doğrudan vuruşta vurulanın gövdesinde bir anlık beyaz parlama ve vuruş yönüne saçılan
    /// piksel kıvılcımlar (kritikte daha çok ve turuncu), düşman ölünce dört yana dağılan mor parçalar; kamera vuruşta
    /// hafifçe teper (oyuncu vurunca az, kritik / öldürünce biraz daha, oyuncu vurulunca en çok). Düşmanın beyaz
    /// silüeti HitFlash'ta. Atmosferle birlikte kurulur (DungeonAtmosphere.TryInstall); parçacıklar üç ortak sistemden
    /// yayılır (telefon için ucuz). Ayarlar Resources/HitFeel.
    /// </summary>
    public class HitFeel : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;
        private const int SparkOrder = 30;
        private const float KickSeconds = 0.12f;

        private HitFeelSettings settings;
        private ParticleSystem sparks;
        private ParticleSystem flashes;
        private CinemachineImpulseSource impulse;

        private void Awake()
        {
            settings = Resources.Load<HitFeelSettings>(HitFeelSettings.ResourcePath);
            if (settings == null)
                settings = ScriptableObject.CreateInstance<HitFeelSettings>();
            sparks = Particles("HitSparks", AtmosphereArt.Pixel, 0.25f);
            flashes = Particles("HitFlashes", AtmosphereArt.Soft, 0f);
            impulse = gameObject.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseChannel = 1;
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDefinition.ImpulseDuration = KickSeconds;
        }

        private void OnEnable()
        {
            Health.AnyDamaged += OnDamaged;
            Health.AnyDied += OnDied;
        }

        private void OnDisable()
        {
            Health.AnyDamaged -= OnDamaged;
            Health.AnyDied -= OnDied;
        }

        private void OnDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (dealt <= 0 || target == null || hit.Kind != DamageKind.Hit)
                return;
            var point = BodyCenter(target);
            var direction = hit.Direction.sqrMagnitude > 0.0001f ? hit.Direction.normalized
                : hit.Source != null ? ((Vector2)(point - hit.Source.transform.position)).normalized : Vector2.up;
            var critical = hit.IsCritical;
            Spray(point, direction, critical ? settings.criticalSparks : settings.sparks, settings.sparkSpread,
                critical ? settings.criticalSparkColor : settings.sparkColor, 1f);
            Flash(point, settings.impactFlashSize * (critical ? 1.3f : 1f), Color.white);
            if (target.Faction == Faction.Player)
                Kick(direction, settings.hurtKick);
            else
                Kick(direction, critical ? settings.criticalKick : settings.hitKick);
        }

        private void OnDied(Health target)
        {
            // Yalnız gerçek düşman (küp, sandık, gizli duvar gibi kırılanların kendi parçaları var).
            if (target == null || target.Faction == Faction.Player || !target.CountsAsKill)
                return;
            var point = BodyCenter(target);
            Spray(point, Vector2.up, settings.deathBurst, 180f, settings.deathColor, 0.8f);
            Flash(point, settings.impactFlashSize * 1.6f, settings.deathColor);
            Kick(Random.insideUnitCircle.normalized, settings.killKick);
        }

        /// <summary>Kıvılcımlar: yön çevresinde spread derece saçılır, yavaşlayarak söner.</summary>
        private void Spray(Vector3 point, Vector2 direction, int count, float spread, Color color, float speedScale)
        {
            if (count <= 0)
                return;
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(-spread, spread);
                var velocity = Rotate(direction, angle) * (settings.sparkSpeed * speedScale * Random.Range(0.55f, 1.2f));
                emit.position = point;
                emit.velocity = velocity;
                emit.startLifetime = Random.Range(0.14f, 0.3f);
                emit.startSize = Random.Range(1.5f, 3f) / PixelsPerUnit;
                emit.startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
                sparks.Emit(emit, 1);
            }
        }

        /// <summary>Vuruş noktasında bir anlık yumuşak parlama.</summary>
        private void Flash(Vector3 point, float size, Color color)
        {
            if (size <= 0f)
                return;
            var emit = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                position = point,
                velocity = Vector3.zero,
                startLifetime = 0.08f,
                startSize = size,
                startColor = new Color(color.r, color.g, color.b, 0.85f),
            };
            flashes.Emit(emit, 1);
        }

        private void Kick(Vector2 direction, float force)
        {
            if (force > 0f && impulse != null)
                impulse.GenerateImpulseWithVelocity((Vector3)(direction * force));
        }

        private static Vector3 BodyCenter(Health target)
        {
            var renderer = target.GetComponentInChildren<SpriteRenderer>();
            var center = renderer != null ? renderer.bounds.center : target.transform.position;
            center.z = 0f;
            return center;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        /// <summary>Elle yayılan (Emit) dünya parçacıkları; damping: hızın saniyede ne kadarının söndüğü.</summary>
        private ParticleSystem Particles(string name, Texture2D texture, float damping)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            // Döngüde ve yayımı kapalı: hep oynuyor, parçacıkları Emit ekler.
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            if (damping > 0f)
            {
                var limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 0f;
                limit.dampen = damping;
            }
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = new Material(AtmosphereArt.Unlit) { mainTexture = texture };
            renderer.sortingOrder = SparkOrder;
            system.Play();
            return system;
        }
    }
}
