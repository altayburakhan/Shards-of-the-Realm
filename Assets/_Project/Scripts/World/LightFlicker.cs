using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Meşale titremesi: ışığın gücü ve yarıçapı Perlin gürültüsüyle hafifçe, yumuşakça oynar.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class LightFlicker : MonoBehaviour
    {
        [SerializeField] private float intensityAmount = 0.08f;
        [SerializeField] private float radiusAmount = 0.04f;
        [SerializeField] private float speed = 3f;

        private Light2D light2D;
        private float baseIntensity;
        private float baseRadius;
        private float seed;

        /// <summary>1 ± amount arası çarpan; zamanla yumuşak değişir.</summary>
        public static float Factor(float time, float seed, float amount, float speed) =>
            1f + amount * (Mathf.PerlinNoise(seed, time * speed) * 2f - 1f);

        public void Configure(float intensity, float radius, float speedValue)
        {
            intensityAmount = intensity;
            radiusAmount = radius;
            speed = speedValue;
        }

        private void Awake()
        {
            light2D = GetComponent<Light2D>();
            baseIntensity = light2D.intensity;
            baseRadius = light2D.pointLightOuterRadius;
            seed = Random.value * 100f;
        }

        /// <summary>
        /// Bütün meşalelerin (oyuncu ve duvar) yarıçap çarpanı: Karanlık kuralı daraltır (RoomRuleDirector), görüş yakın
        /// çevreyle sınırlı kalır. Normalde 1.
        /// </summary>
        public static float RadiusScale { get; set; } = 1f;

        private void Update()
        {
            light2D.intensity = baseIntensity * Factor(Time.time, seed, intensityAmount, speed);
            light2D.pointLightOuterRadius = baseRadius * RadiusScale * Factor(Time.time, seed + 37f, radiusAmount, speed);
        }
    }
}
