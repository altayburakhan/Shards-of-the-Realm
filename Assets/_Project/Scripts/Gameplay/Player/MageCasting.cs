using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün atışları. Tuşlar 1-4 element çubuğunu (ElementQueue) doldurur; sol tık çubuktaki elementlerin büyüsünü
    /// (ElementSpell: element başına 5 hasar, baskın elementin tipi ve rengi, Ateş yakar, Su yavaşlatıp iter, Yıldırım hızlı,
    /// Toprak ağır ve zırh kırar) atar ve çubuğu boşaltır. Çubuk boşken temel büyü oku: nişan yönüne düz giden küçük mermi
    /// (Projectile, oyuncu tarafı), duvarda ya da menzil sonunda söner. Hasar, bekleme, kritik ve saldırı hızı PlayerCombat'ın değerlerinden
    /// (temeli PlayerClassLoadout verir: 4 hasar, 0,4 sn), yani Güç, Keskin Göz ve saldırı hızı yükseltmeleri işler.
    /// Atarken asa savrulur (PlayerCombat.PlayGesture). Biçimler (SHA-28) bunun üstüne kurulur. Yalnızca büyücüde açık (PlayerClassLoadout).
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

        /// <summary>Okun dokusu: kodla çizilen küçük parlak top (beyaz çekirdek, renkli iç, koyu kenar).</summary>
        public const int BoltPixels = 7;
        private const float PixelsPerUnit = 52f;
        private static Sprite boltSprite;
        private static readonly Sprite[] elementSprites = new Sprite[4];

        private PlayerCombat combat;
        private readonly ElementQueue queue = new ElementQueue();

        public float BoltSpeed => boltSpeed;
        public float BoltRange => boltRange;

        /// <summary>Element çubuğu (tuşlar 1-4 doldurur, atış boşaltır; HUD dinler).</summary>
        public ElementQueue Queue => queue;

        /// <summary>Son atılan ok (testler ve sonraki biçimler için).</summary>
        public Projectile LastBolt { get; private set; }

        /// <summary>Son atılan element büyüsü (temel okta null).</summary>
        public ElementSpell? LastSpell { get; private set; }

        public void SetGlowMaterial(Material material) => glowMaterial = material;

        private PlayerCombat Combat => combat != null ? combat : combat = GetComponent<PlayerCombat>();

        /// <summary>Çubuğa element ekler (doluysa en eskisi düşer). Kapalıyken eklemez.</summary>
        public void AddElement(MagicElement element)
        {
            if (isActiveAndEnabled)
                queue.Add(element);
        }

        /// <summary>
        /// Nişan yönüne atar: çubuk boşsa temel ok, doluysa çubuktaki elementlerin büyüsü (çubuk boşalır, bekleme
        /// element sayısıyla uzar). Bekleme dolmadıysa atmaz.
        /// </summary>
        public bool TryCastForward()
        {
            if (!isActiveAndEnabled || !Combat.TryUseAttackTimer())
                return false;
            var aim = Combat.Aim.sqrMagnitude > 0.0001f ? Combat.Aim.normalized : Vector2.down;
            var critical = Combat.RollCritical();
            var crit = critical ? Combat.CritDamageMultiplier : 1f;
            var origin = (Vector2)transform.position + aim * spawnOffset;
            var spell = queue.Build();
            LastSpell = spell;
            if (spell.HasValue)
            {
                var value = spell.Value;
                queue.Clear();
                var power = Combat.BaseAttackDamage > 0 ? Combat.AttackDamage / Combat.BaseAttackDamage : 1f;
                var damage = Mathf.RoundToInt(value.Damage(power) * crit);
                Combat.DelayAttack(Combat.AttackCooldownSeconds * (value.CooldownFactor - 1f));
                LastBolt = SpawnBolt(origin, aim, damage, critical, value.Type, value.Knockback(boltKnockback),
                    boltSpeed * value.SpeedFactor, value.Range(boltRange), value.Scale, ElementSprite(value.Dominant));
                var gameObjectRef = gameObject;
                LastBolt.Struck += (target, _) => ApplyEffects(value, target, gameObjectRef);
            }
            else
            {
                var damage = Mathf.RoundToInt(Combat.AttackDamage * crit);
                LastBolt = SpawnBolt(origin, aim, damage, critical, DamageType.Physical, boltKnockback, boltSpeed, boltRange,
                    1f, BoltSprite());
            }
            Combat.PlayGesture();
            SfxPlayer.Play(SfxId.ArrowShoot, transform.position);
            return true;
        }

        /// <summary>Elementlerin düşmana etkisi: Ateş yakar, Su yavaşlatır, Toprak zırhı (fiziksel direnci) kırar.</summary>
        public static void ApplyEffects(ElementSpell spell, Health target, GameObject source)
        {
            if (target == null || target.IsDead)
                return;
            if (spell.BurnDamagePerSecond > 0)
                Burn.Ignite(target, spell.BurnSeconds, spell.BurnDamagePerSecond, source);
            if (spell.Slow > 0f)
                Chill.Apply(target, spell.Slow, spell.SlowSeconds);
            if (spell.ArmorBreak > 0f)
                DamageResistances.On(target.gameObject).ShredFor(ElementSpell.ArmorBreakKey, DamageType.Physical,
                    spell.ArmorBreak, ElementSpell.ArmorBreakSeconds);
        }

        private Projectile SpawnBolt(Vector2 position, Vector2 direction, int damage, bool critical, DamageType type,
            float knockback, float speed, float range, float scale, Sprite sprite)
        {
            var bolt = new GameObject("MageBolt");
            bolt.transform.position = position;
            bolt.transform.localScale = Vector3.one * scale;
            var body = bolt.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = bolt.AddComponent<CircleCollider2D>();
            collider.radius = 0.1f;
            collider.isTrigger = true;
            var renderer = bolt.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;

            var projectile = bolt.AddComponent<Projectile>();
            projectile.MaxDistance = range;
            projectile.Critical = critical;
            projectile.Type = type;
            projectile.ImpactSound = SfxId.None;
            projectile.Vanished += point => Spark(point, sprite, scale);
            projectile.Launch(direction, speed, damage, knockback, Faction.Enemy, gameObject);
            return projectile;
        }

        /// <summary>Okun söndüğü yerde kısa bir parıltı: büyüyüp solan ok dokusu.</summary>
        private void Spark(Vector2 point, Sprite sprite, float scale)
        {
            if (!Application.isPlaying)
                return;
            var spark = new GameObject("MageBoltSpark");
            spark.transform.position = point;
            var renderer = spark.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            spark.AddComponent<SparkFade>().BaseScale = scale;
        }

        /// <summary>Elementin rengi (çekirdeğin çevresi; HUD yuvaları da kullanır).</summary>
        public static Color ElementColor(MagicElement element) => element switch
        {
            MagicElement.Fire => new Color(1f, 0.6f, 0.2f),
            MagicElement.Water => new Color(0.35f, 0.7f, 1f),
            MagicElement.Lightning => new Color(1f, 0.95f, 0.45f),
            _ => new Color(0.75f, 0.55f, 0.3f),
        };

        private static Color ElementEdge(MagicElement element) => element switch
        {
            MagicElement.Fire => new Color(0.85f, 0.2f, 0.08f, 0.85f),
            MagicElement.Water => new Color(0.12f, 0.3f, 0.85f, 0.85f),
            MagicElement.Lightning => new Color(0.65f, 0.5f, 1f, 0.85f),
            _ => new Color(0.4f, 0.26f, 0.12f, 0.9f),
        };

        public static Sprite BoltSprite() =>
            boltSprite != null ? boltSprite : boltSprite = DrawBolt("MageBolt", new Color(0.62f, 0.85f, 1f),
                new Color(0.45f, 0.35f, 0.95f, 0.85f));

        /// <summary>Elementin ok dokusu (baskın elementin renginde).</summary>
        public static Sprite ElementSprite(MagicElement element)
        {
            var i = (int)element;
            return elementSprites[i] != null ? elementSprites[i] :
                elementSprites[i] = DrawBolt("MageBolt_" + element, ElementColor(element), ElementEdge(element));
        }

        private static Sprite DrawBolt(string name, Color inner, Color edge)
        {
            var texture = new Texture2D(BoltPixels, BoltPixels, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var core = new Color(1f, 1f, 1f);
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
            var sprite = Sprite.Create(texture, new Rect(0, 0, BoltPixels, BoltPixels), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Parıltı: 0,15 sn'de iki katına büyür ve solar.</summary>
        private class SparkFade : MonoBehaviour
        {
            private const float Seconds = 0.15f;
            public float BaseScale = 1f;
            private float age;
            private SpriteRenderer spriteRenderer;

            private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                transform.localScale = Vector3.one * BaseScale * (1f + t);
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t);
                if (t >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
