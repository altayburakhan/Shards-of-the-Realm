using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Hasar alınca sprite'ı kısa süre renklendirir; vuruşla sprite yana basılıp yaylanarak toparlanır (SpriteJuice, SHA-106) ve
    /// vuranın da vurulanın da animasyonu bir an durur (hit-stop): darbe oturur. Sersemken sprite mavimsi-gri, yanarken turuncumsu, zehirliyken yeşilimsi,
    /// yavaşken (Chill) buz mavisi görünür.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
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
        private SpriteFrameAnimator animator;
        private SpriteJuice juice;

        /// <summary>
        /// Düşman vurulunca ilk an bembeyaz parlar (SHA-191): sprite'ın siluetini çizen ikinci bir görsel (beyaz), sonra
        /// kırmızıya döner. Oyuncuda yok (kırmızı yanıp sönme hasar aldığını anlatır).
        /// </summary>
        public const float WhiteSeconds = 0.06f;
        public const string SilhouetteMaterialPath = "Materials/HitSilhouette";
        private static Material silhouetteMaterial;
        private static bool silhouetteLoaded;
        private SpriteRenderer whiteOverlay;
        private float whiteUntil = float.NegativeInfinity;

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
            // Basılma ve nefes; sprite kökteyse yok (çarpışma kutusu da ölçeklenirdi).
            if (target != null && target.transform != transform)
            {
                juice = GetComponent<SpriteJuice>();
                if (juice == null)
                    juice = gameObject.AddComponent<SpriteJuice>();
                juice.Configure(target, animator);
            }
        }

        private void OnEnable() => health.Damaged += OnDamaged;

        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo hit, int dealt)
        {
            if (dealt <= 0 || target == null)
                return;

            flashUntil = Time.time + duration;
            target.color = flashColor;

            // Yalnız doğrudan vuruşta (yanma, zehir gibi süreğen hasar her tikte sarsmasın).
            if (hit.Kind != DamageKind.Hit)
                return;
            if (health.Faction != Faction.Player)
                whiteUntil = Time.time + WhiteSeconds;
            if (juice != null)
                juice.Punch();
            if (animator != null)
                animator.Freeze(HitStopSeconds);
            if (hit.Source != null && hit.Source != gameObject)
            {
                var attacker = hit.Source.GetComponentInChildren<SpriteFrameAnimator>();
                if (attacker != null)
                    attacker.Freeze(HitStopSeconds);
            }
        }

        private void Update()
        {
            if (target != null && !IsFlashing && target.color == flashColor)
                target.color = RestingColor;
        }

        private void LateUpdate()
        {
            var white = Time.time < whiteUntil && target != null;
            if (!white)
            {
                if (whiteOverlay != null && whiteOverlay.enabled)
                    whiteOverlay.enabled = false;
                return;
            }
            if (whiteOverlay == null && !CreateWhiteOverlay())
                return;
            whiteOverlay.sprite = target.sprite;
            whiteOverlay.flipX = target.flipX;
            whiteOverlay.flipY = target.flipY;
            whiteOverlay.sortingLayerID = target.sortingLayerID;
            whiteOverlay.sortingOrder = target.sortingOrder + 1;
            whiteOverlay.enabled = true;
        }

        private bool CreateWhiteOverlay()
        {
            if (!silhouetteLoaded)
            {
                silhouetteLoaded = true;
                silhouetteMaterial = Resources.Load<Material>(SilhouetteMaterialPath);
            }
            if (silhouetteMaterial == null)
                return false;
            var go = new GameObject("WhiteFlash");
            go.transform.SetParent(target.transform, false);
            whiteOverlay = go.AddComponent<SpriteRenderer>();
            whiteOverlay.sharedMaterial = silhouetteMaterial;
            whiteOverlay.color = new Color(1f, 1f, 1f, 0.92f);
            return true;
        }
    }
}
