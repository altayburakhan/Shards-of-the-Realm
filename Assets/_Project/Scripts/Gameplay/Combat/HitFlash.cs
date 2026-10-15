using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Hasar alınca sprite'ı kısa süre renklendirir.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Color flashColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private float duration = 0.1f;

        private Health health;
        private Color baseColor;
        private float flashUntil = float.NegativeInfinity;

        public bool IsFlashing => Time.time < flashUntil;

        /// <summary>Yanıp sönmeden sonra dönülecek renk (ör. elit düşmanın kırmızımsı rengi).</summary>
        public void SetBaseColor(Color color)
        {
            baseColor = color;
            if (target != null && !IsFlashing)
                target.color = color;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            if (target == null)
                target = GetComponentInChildren<SpriteRenderer>();
            if (target != null)
                baseColor = target.color;
        }

        private void OnEnable() => health.Damaged += OnDamaged;

        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo hit, int dealt)
        {
            if (dealt <= 0 || target == null)
                return;

            flashUntil = Time.time + duration;
            target.color = flashColor;
        }

        private void Update()
        {
            if (target != null && !IsFlashing && target.color == flashColor)
                target.color = baseColor;
        }
    }
}
