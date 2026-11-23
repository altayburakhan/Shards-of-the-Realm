using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Hasar alınca sprite'ı kısa süre renklendirir; vuruşla sprite yana basılıp yaylanarak toparlanır (SHA-106) ve
    /// vuranın da vurulanın da animasyonu bir an durur (hit-stop): darbe oturur. Sersemken sprite mavimsi-gri, yanarken turuncumsu, zehirliyken yeşilimsi,
    /// yavaşken (Chill) buz mavisi görünür.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [DefaultExecutionOrder(1000)]
    public class HitFlash : MonoBehaviour
    {
        /// <summary>Vuruş anında genişlik/yükseklik çarpanı (yana basılma).</summary>
        public static readonly Vector2 PunchScale = new Vector2(1.18f, 0.84f);
        /// <summary>Basılmanın yaylanarak geçtiği süre (sn).</summary>
        public const float PunchSeconds = 0.16f;
        /// <summary>Vurulanın ve vuranın animasyonunun durduğu süre (sn).</summary>
        public const float HitStopSeconds = 0.05f;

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
        private float punchStart = float.NegativeInfinity;
        private Vector3 punchBase;
        private Vector3 punchWritten;
        private bool punching;
        private SpriteFrameAnimator animator;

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
            animator = GetComponentInChildren<SpriteFrameAnimator>();
        }

        private void OnEnable() => health.Damaged += OnDamaged;

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (punching && target != null && target.transform.localScale == punchWritten)
                target.transform.localScale = punchBase;
            punching = false;
            punchStart = float.NegativeInfinity;
        }

        private void OnDamaged(DamageInfo hit, int dealt)
        {
            if (dealt <= 0 || target == null)
                return;

            flashUntil = Time.time + duration;
            target.color = flashColor;

            // Yalnız doğrudan vuruşta (yanma, zehir gibi süreğen hasar her tikte sarsmasın).
            if (hit.Kind != DamageKind.Hit)
                return;
            // Sprite kökteyse basma (çarpışma kutusu da ölçeklenirdi).
            if (target.transform != transform)
                punchStart = Time.time;
            if (animator != null)
                animator.Freeze(HitStopSeconds);
            if (hit.Source != null && hit.Source != gameObject)
            {
                var attacker = hit.Source.GetComponentInChildren<SpriteFrameAnimator>();
                if (attacker != null)
                    attacker.Freeze(HitStopSeconds);
            }
        }

        /// <summary>
        /// Basılma: genişlik/yükseklik vuruşta PunchScale'e sıçrar, sönümlü yayla 1'e döner. Başka bir betik ölçeği
        /// değiştirdiyse (ör. elit kurulumu, hamle büyümesi) onun değeri taban alınır.
        /// </summary>
        private void LateUpdate()
        {
            if (target == null)
                return;
            var t = (Time.time - punchStart) / PunchSeconds;
            var sprite = target.transform;
            if (t >= 1f || t < 0f)
            {
                if (punching)
                {
                    if (sprite.localScale == punchWritten)
                        sprite.localScale = punchBase;
                    punching = false;
                }
                return;
            }
            if (!punching || sprite.localScale != punchWritten)
                punchBase = sprite.localScale;
            punching = true;
            var squash = PunchCurve(t);
            punchWritten = new Vector3(punchBase.x * (1f + (PunchScale.x - 1f) * squash),
                punchBase.y * (1f + (PunchScale.y - 1f) * squash), punchBase.z);
            sprite.localScale = punchWritten;
        }

        /// <summary>1'den başlayıp sönümlü salınımla 0'a inen eğri (bir kez karşı yöne taşar: yaylanma).</summary>
        public static float PunchCurve(float t)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Cos(t * Mathf.PI * 1.5f) * (1f - t) * (1f - t);
        }

        private void Update()
        {
            if (target != null && !IsFlashing && target.color == flashColor)
                target.color = RestingColor;
        }
    }
}
