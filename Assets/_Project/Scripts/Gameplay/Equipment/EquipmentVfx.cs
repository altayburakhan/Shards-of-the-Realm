using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşya etkilerinin kısa parçacık efektleri (çalışma anında kurulur, bitince silinir): tuzak patlamasının çevreye
    /// saçılan közleri, buz dalgasının koni boyunca savrulan kristalleri. Malzeme ışıktan etkilenmeyen sprite malzemesi.
    /// </summary>
    public static class EquipmentVfx
    {
        public static readonly Color MeteorColor = new Color(1f, 0.55f, 0.25f);
        public static readonly Color MeteorCoreColor = new Color(1f, 0.9f, 0.55f);
        public static readonly Color FrostColor = new Color(0.6f, 0.9f, 1f);
        public const int SortingOrder = 20;
        private const float Lifetime = 0.45f;

        /// <summary>Merkezden her yöne radius'a kadar saçılan parçacıklar.</summary>
        public static ParticleSystem Burst(Vector2 center, float radius, Color color, Material material)
        {
            var count = Mathf.Clamp(Mathf.RoundToInt(10f + radius * 8f), 10, 60);
            var system = Create("Blast", center, color, material, radius / Lifetime, count);
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.1f;
            Play(system);
            return system;
        }

        /// <summary>Yön boyunca arc derecelik koni içinde range'e kadar savrulan parçacıklar.</summary>
        public static ParticleSystem Cone(Vector2 origin, Vector2 direction, float range, float arc, Color color, Material material)
        {
            var count = Mathf.Clamp(Mathf.RoundToInt(range * 14f), 12, 60);
            var system = Create("Cone", origin, color, material, range / Lifetime, count);
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.05f;
            shape.arc = arc;
            // Daire yayı yerel +x'ten başlar: yayın ortası yöne baksın.
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - arc / 2f;
            shape.rotation = new Vector3(0f, 0f, angle);
            Play(system);
            return system;
        }

        private static ParticleSystem Create(string name, Vector2 position, Color color, Material material, float speed, int count)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(Lifetime * 0.7f, Lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;

            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = SortingOrder;
            if (material != null)
                renderer.sharedMaterial = material;
            return system;
        }

        private static void Play(ParticleSystem system)
        {
            system.Play();
            if (Application.isPlaying)
                Object.Destroy(system.gameObject, Lifetime + 0.2f);
        }
    }
}
