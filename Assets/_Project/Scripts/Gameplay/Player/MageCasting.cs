using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün atışları. Şimdilik temel büyü oku: sol tıkla nişan yönüne düz giden küçük mermi (Projectile, oyuncu
    /// tarafı), duvarda ya da menzil sonunda söner. Hasar, bekleme, kritik ve saldırı hızı PlayerCombat'ın değerlerinden
    /// (temeli PlayerClassLoadout verir: 4 hasar, 0,4 sn), yani Güç, Keskin Göz ve saldırı hızı yükseltmeleri işler.
    /// Atarken asa savrulur (PlayerCombat.PlayGesture). Element çubuğu ve biçimler sonraki adımlarda (SHA-27, SHA-28)
    /// bunun üstüne kurulur. Yalnızca büyücüde açık (PlayerClassLoadout).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class MageCasting : MonoBehaviour
    {
        [Tooltip("Okun hızı (birim/sn).")]
        [SerializeField] private float boltSpeed = 10f;
        [Tooltip("Okun menzili (birim).")]
        [SerializeField] private float boltRange = 7f;
        [SerializeField] private float boltKnockback = 1f;
        [Tooltip("Ok oyuncunun merkezinden bu kadar önde doğar (birim).")]
        [SerializeField] private float spawnOffset = 0.45f;
        [Tooltip("Ok ve vuruş parıltısı ışıktan etkilenmesin (unlit).")]
        [SerializeField] private Material glowMaterial;
        [SerializeField] private int sortingOrder = 6;

        /// <summary>Okun dokusu: kodla çizilen küçük parlak top (beyaz çekirdek, açık mavi, mor kenar).</summary>
        public const int BoltPixels = 7;
        private const float PixelsPerUnit = 52f;
        private static Sprite boltSprite;

        private PlayerCombat combat;

        public float BoltSpeed => boltSpeed;
        public float BoltRange => boltRange;

        /// <summary>Son atılan ok (testler ve sonraki biçimler için).</summary>
        public Projectile LastBolt { get; private set; }

        public void SetGlowMaterial(Material material) => glowMaterial = material;

        private PlayerCombat Combat => combat != null ? combat : combat = GetComponent<PlayerCombat>();

        /// <summary>Nişan yönüne temel ok atar; bekleme dolmadıysa atmaz.</summary>
        public bool TryCastForward()
        {
            if (!isActiveAndEnabled || !Combat.TryUseAttackTimer())
                return false;
            var aim = Combat.Aim.sqrMagnitude > 0.0001f ? Combat.Aim.normalized : Vector2.down;
            var critical = Combat.RollCritical();
            var damage = Mathf.RoundToInt(Combat.AttackDamage * (critical ? Combat.CritDamageMultiplier : 1f));
            LastBolt = SpawnBolt((Vector2)transform.position + aim * spawnOffset, aim, damage, critical);
            Combat.PlayGesture();
            SfxPlayer.Play(SfxId.ArrowShoot, transform.position);
            return true;
        }

        private Projectile SpawnBolt(Vector2 position, Vector2 direction, int damage, bool critical)
        {
            var bolt = new GameObject("MageBolt");
            bolt.transform.position = position;
            var body = bolt.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = bolt.AddComponent<CircleCollider2D>();
            collider.radius = 0.1f;
            collider.isTrigger = true;
            var renderer = bolt.AddComponent<SpriteRenderer>();
            renderer.sprite = BoltSprite();
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;

            var projectile = bolt.AddComponent<Projectile>();
            projectile.MaxDistance = boltRange;
            projectile.Critical = critical;
            projectile.Type = DamageType.Physical;
            projectile.ImpactSound = SfxId.None;
            projectile.Vanished += point => Spark(point);
            projectile.Launch(direction, boltSpeed, damage, boltKnockback, Faction.Enemy, gameObject);
            return projectile;
        }

        /// <summary>Okun söndüğü yerde kısa bir parıltı: büyüyüp solan ok dokusu.</summary>
        private void Spark(Vector2 point)
        {
            if (!Application.isPlaying)
                return;
            var spark = new GameObject("MageBoltSpark");
            spark.transform.position = point;
            var renderer = spark.AddComponent<SpriteRenderer>();
            renderer.sprite = BoltSprite();
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            spark.AddComponent<SparkFade>();
        }

        public static Sprite BoltSprite()
        {
            if (boltSprite != null)
                return boltSprite;
            var texture = new Texture2D(BoltPixels, BoltPixels, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var core = new Color(1f, 1f, 1f);
            var inner = new Color(0.62f, 0.85f, 1f);
            var edge = new Color(0.45f, 0.35f, 0.95f, 0.85f);
            var c = (BoltPixels - 1) / 2f;
            for (var y = 0; y < BoltPixels; y++)
            {
                for (var x = 0; x < BoltPixels; x++)
                {
                    var d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    texture.SetPixel(x, y, d <= 1f ? core : d <= 2f ? inner : d <= 3.1f ? edge : Color.clear);
                }
            }
            texture.Apply();
            boltSprite = Sprite.Create(texture, new Rect(0, 0, BoltPixels, BoltPixels), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            boltSprite.name = "MageBolt";
            return boltSprite;
        }

        /// <summary>Parıltı: 0,15 sn'de iki katına büyür ve solar.</summary>
        private class SparkFade : MonoBehaviour
        {
            private const float Seconds = 0.15f;
            private float age;
            private SpriteRenderer spriteRenderer;

            private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                transform.localScale = Vector3.one * (1f + t);
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t);
                if (t >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
