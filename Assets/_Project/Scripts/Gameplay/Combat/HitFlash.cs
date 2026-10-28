using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Hasar alınca sprite'ı kısa süre renklendirir. Sersemken sprite mavimsi-gri, yanarken turuncumsu, zehirliyken yeşilimsi,
    /// yavaşken (Chill) buz mavisi görünür.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Color flashColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private float duration = 0.1f;

        public static readonly Color StunColor = new Color(0.55f, 0.65f, 0.95f);
        private const float StunBlend = 0.6f;
        public static readonly Color PoisonColor = new Color(0.45f, 0.95f, 0.35f);
        private const float PoisonBlend = 0.5f;
        public static readonly Color RotColor = new Color(0.55f, 0.5f, 0.25f);
        private const float RotBlend = 0.5f;
        public static readonly Color BurnColor = new Color(1f, 0.55f, 0.2f);
        private const float BurnBlend = 0.45f;
        public static readonly Color ChillColor = new Color(0.55f, 0.85f, 1f);
        private const float ChillBlend = 0.5f;

        private Health health;
        private Color baseColor;
        private float flashUntil = float.NegativeInfinity;
        private bool stunned;
        private bool poisoned;
        private bool burning;
        private bool chilled;
        private bool rotting;

        public bool IsFlashing => Time.time < flashUntil;

        /// <summary>Şu an gösterilmesi gereken normal renk (sersemse mavimsi, yanıyorsa turuncumsu, zehirliyse yeşilimsi).</summary>
        public Color RestingColor => stunned ? Color.Lerp(baseColor, StunColor, StunBlend)
            : burning ? Color.Lerp(baseColor, BurnColor, BurnBlend)
            : poisoned ? Color.Lerp(baseColor, PoisonColor, PoisonBlend)
            : chilled ? Color.Lerp(baseColor, ChillColor, ChillBlend)
            : rotting ? Color.Lerp(baseColor, RotColor, RotBlend)
            : baseColor;

        /// <summary>Yanıp sönmeden sonra dönülecek renk (ör. elit düşmanın kırmızımsı rengi).</summary>
        public void SetBaseColor(Color color)
        {
            baseColor = color;
            ShowResting();
        }

        public void SetStunned(bool value)
        {
            stunned = value;
            ShowResting();
        }

        public void SetPoisoned(bool value)
        {
            poisoned = value;
            ShowResting();
        }

        public void SetBurning(bool value)
        {
            burning = value;
            ShowResting();
        }

        public void SetRotting(bool value)
        {
            rotting = value;
            ShowResting();
        }

        public void SetChilled(bool value)
        {
            chilled = value;
            ShowResting();
        }

        private void ShowResting()
        {
            if (target != null && !IsFlashing)
                target.color = RestingColor;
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
                target.color = RestingColor;
        }
    }
}
