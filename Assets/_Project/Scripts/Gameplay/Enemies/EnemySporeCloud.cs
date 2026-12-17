using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Spor Mantarı (SHA-274): ölünce yerinde zehirli spor bulutu kalır (SporeCloud). Bulutun içinde duran oyuncu ve
    /// yoldaşlar zehirlenir; düşmanlar etkilenmez. Zehrin tik hasarı mantarın o bölümdeki saldırı hasarından.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemySporeCloud : MonoBehaviour
    {
        /// <summary>Tik hasarı = saldırı hasarı × bu oran (en az 1). Taban mantarda (20 hasar) 0.5 sn'de 8.</summary>
        public const float TickDamageFraction = 0.4f;

        [SerializeField] private Sprite[] puffFrames = new Sprite[0];
        [SerializeField] private Material effectMaterial;

        private EnemyController controller;
        private Health health;

        public Sprite[] PuffFrames => puffFrames;
        public Material EffectMaterial => effectMaterial;

        public void Configure(Sprite[] puff, Material material)
        {
            puffFrames = puff ?? new Sprite[0];
            effectMaterial = material;
        }

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (health != null)
                health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Died -= OnDied;
        }

        private void OnDied()
        {
            var tick = Mathf.Max(1, Mathf.RoundToInt(controller.AttackDamage * TickDamageFraction));
            SporeCloud.Spawn(transform.position, tick, gameObject, puffFrames, effectMaterial);
        }
    }
}
