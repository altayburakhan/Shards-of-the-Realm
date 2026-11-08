using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün atışları. Tuşlar 1-4 element çubuğunu (ElementQueue) doldurur; sol tık çubuktaki elementlerin büyüsünü
    /// (ElementSpell: element başına 5 hasar, baskın elementin tipi ve rengi, Ateş yakar, Su yavaşlatıp iter, Yıldırım hızlı,
    /// Toprak ağır ve zırh kırar) atar ve çubuğu boşaltır. Biçim (SpellShape): sol tık ileri (Toprak varsa kaya, yoksa Yıldırım varsa delip geçen ışın,
    /// yoksa koni püskürtme), sağ tık çevrene dışa iten halka; element sayısı boyu büyütür. Çubuk boşken temel büyü oku: nişan yönüne düz giden küçük mermi
    /// (Projectile, oyuncu tarafı), duvarda ya da menzil sonunda söner. Hasar, bekleme, kritik ve saldırı hızı PlayerCombat'ın değerlerinden
    /// (temeli PlayerClassLoadout verir: 4 hasar, 0,4 sn), yani Güç, Keskin Göz ve saldırı hızı yükseltmeleri işler.
    /// Atarken asa savrulur (PlayerCombat.PlayGesture). Yalnızca büyücüde açık (PlayerClassLoadout).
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

        /// <summary>Son atışın biçimi.</summary>
        public SpellForm? LastForm { get; private set; }

        /// <summary>Son biçimli atışın (püskürtme, ışın, halka) vurduğu düşmanlar (testler).</summary>
        public System.Collections.Generic.IReadOnlyList<Health> LastHits => hits;

        private readonly System.Collections.Generic.List<Health> hits = new System.Collections.Generic.List<Health>();

        /// <summary>Sol tık: ileri atar (boş çubukta temel ok; Toprak kaya, Yıldırım ışın, yoksa püskürtme).</summary>
        public bool TryCastForward() => TryCast(false);

        /// <summary>Sağ tık: çubuktaki elementleri çevrene halka olarak atar (boş çubukta hiçbir şey).</summary>
        public bool TryCastAround() => TryCast(true);

        /// <summary>
        /// Atar: çubuktaki elementlerin büyüsü (çubuk boşalır, bekleme element sayısıyla uzar) ya da temel ok. Bekleme
        /// dolmadıysa ya da atılacak bir şey yoksa atmaz.
        /// </summary>
        public bool TryCast(bool around)
        {
            if (!isActiveAndEnabled)
                return false;
            var spell = queue.Build();
            var form = SpellShape.For(spell, around);
            if (!form.HasValue || !Combat.TryUseAttackTimer())
                return false;
            var aim = Combat.Aim.sqrMagnitude > 0.0001f ? Combat.Aim.normalized : Vector2.down;
            var critical = Combat.RollCritical();
            var crit = critical ? Combat.CritDamageMultiplier : 1f;
            var origin = (Vector2)transform.position + aim * spawnOffset;
            LastSpell = spell;
            LastForm = form;
            hits.Clear();
            if (spell.HasValue)
            {
                var value = spell.Value;
                queue.Clear();
                var power = Combat.BaseAttackDamage > 0 ? Combat.AttackDamage / Combat.BaseAttackDamage : 1f;
                var damage = Mathf.RoundToInt(value.Damage(power) * crit);
                Combat.DelayAttack(Combat.AttackCooldownSeconds * (value.CooldownFactor - 1f));
                switch (form.Value)
                {
                    case SpellForm.Boulder:
                        LastBolt = SpawnBolt(origin, aim, damage, critical, value.Type, value.Knockback(boltKnockback),
                            boltSpeed * value.SpeedFactor, value.Range(boltRange), value.Scale, ElementSprite(value.Dominant));
                        var source = gameObject;
                        LastBolt.Struck += (target, _) => ApplyEffects(value, target, source);
                        break;
                    case SpellForm.Beam:
                        CastBeam(origin, aim, value, damage, critical);
                        break;
                    case SpellForm.Spray:
                        CastSpray(origin, aim, value, damage, critical);
                        break;
                    default:
                        CastRing(value, damage, critical);
                        break;
                }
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

        /// <summary>Koni püskürtme: önündeki yayın içindeki (duvar arkası değil) bütün düşmanlara anında vurur.</summary>
        private void CastSpray(Vector2 origin, Vector2 aim, ElementSpell spell, int damage, bool critical)
        {
            var length = SpellShape.SprayLength(spell);
            var arc = SpellShape.SprayArcDegrees(spell);
            MeleeHitScanner.FindTargets(transform.position, aim, length, arc, Faction.Enemy, hits);
            Strike(spell, damage, critical, aim, false);
            // Geçici görsel: koni boyunca saçılan element kürecikleri.
            var sprite = ElementSprite(spell.Dominant);
            var motes = 6 + 3 * spell.Count;
            for (var i = 0; i < motes; i++)
            {
                var angle = Mathf.Lerp(-arc / 2f, arc / 2f, motes == 1 ? 0.5f : i / (motes - 1f)) + Random.Range(-5f, 5f);
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, angle) * aim);
                Mote(origin, dir * length * Random.Range(0.7f, 1f), sprite, 0.22f, 0.8f, 1.6f);
            }
        }

        /// <summary>Işın: nişan yönünde ilk duvara kadar uzanan, yolundaki bütün düşmanları delip geçen anlık çizgi.</summary>
        private void CastBeam(Vector2 origin, Vector2 aim, ElementSpell spell, int damage, bool critical)
        {
            var length = WallDistance(origin, aim, SpellShape.BeamReach(spell));
            var width = SpellShape.BeamThickness(spell);
            var center = origin + aim * (length / 2f);
            var angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            MeleeHitScanner.FindTargetsInBox(center, new Vector2(length, width), angle, Faction.Enemy, hits);
            Strike(spell, damage, critical, aim, false);
            Line(origin, origin + aim * length, width, ElementColor(spell.Dominant));
        }

        /// <summary>Halka: oyuncunun çevresindeki bütün düşmanlara vurur ve onları dışa iter.</summary>
        private void CastRing(ElementSpell spell, int damage, bool critical)
        {
            var radius = SpellShape.RingReach(spell);
            Vector2 center = transform.position;
            MeleeHitScanner.FindTargets(center, Vector2.zero, radius, 360f, Faction.Enemy, hits);
            Strike(spell, damage, critical, Vector2.zero, true);
            var sprite = ElementSprite(spell.Dominant);
            var motes = 14 + 4 * spell.Count;
            for (var i = 0; i < motes; i++)
            {
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, i * 360f / motes) * Vector2.right);
                Mote(center + dir * 0.3f, dir * (radius - 0.3f), sprite, 0.25f, 1f, 1.4f);
            }
        }

        /// <summary>hits'teki düşmanlara vurur (duvar arkasındakiler hariç); outward ise itme oyuncudan dışa doğru.</summary>
        private void Strike(ElementSpell spell, int damage, bool critical, Vector2 direction, bool outward)
        {
            Vector2 from = transform.position;
            var knockback = spell.Knockback(boltKnockback);
            for (var i = hits.Count - 1; i >= 0; i--)
            {
                var target = hits[i];
                Vector2 at = target.transform.position;
                if (!LineOfSight.IsClear(from, at, target.transform))
                {
                    hits.RemoveAt(i);
                    continue;
                }
                var push = outward || direction.sqrMagnitude < 0.0001f ? (at - from).normalized : direction;
                target.TakeDamage(new DamageInfo(damage, push, knockback, gameObject, critical).WithType(spell.Type));
                ApplyEffects(spell, target, gameObject);
            }
        }

        /// <summary>Nişan yönünde ilk duvara olan uzaklık (en fazla max).</summary>
        private static float WallDistance(Vector2 origin, Vector2 direction, float max)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var results = new RaycastHit2D[16];
            var count = Physics2D.Raycast(origin, direction, filter, results, max);
            var best = max;
            for (var i = 0; i < count; i++)
            {
                var collider = results[i].collider;
                if (collider == null || collider.GetComponentInParent<Health>() != null || !LineOfSight.Blocks(collider))
                    continue;
                best = Mathf.Min(best, results[i].distance);
            }
            return best;
        }

        /// <summary>Geçici görsel: verilen yol boyunca ilerleyip büyüyen ve solan element küreciği.</summary>
        private void Mote(Vector2 from, Vector2 travel, Sprite sprite, float seconds, float startScale, float endScale)
        {
            if (!Application.isPlaying)
                return;
            var mote = new GameObject("MageMote");
            mote.transform.position = from;
            var renderer = mote.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (glowMaterial != null)
                renderer.sharedMaterial = glowMaterial;
            var fx = mote.AddComponent<MoteFly>();
            fx.Velocity = travel / seconds;
            fx.Seconds = seconds;
            fx.StartScale = startScale;
            fx.EndScale = endScale;
        }

        /// <summary>Geçici görsel: kısa süre görünüp incelerek sönen ışın çizgisi.</summary>
        private void Line(Vector2 from, Vector2 to, float width, Color color)
        {
            if (!Application.isPlaying)
                return;
            var go = new GameObject("MageBeam");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.numCapVertices = 2;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            line.sharedMaterial = glowMaterial != null ? glowMaterial : shader != null ? new Material(shader) : null;
            line.sortingOrder = sortingOrder;
            var fade = go.AddComponent<BeamFade>();
            fade.Width = width;
            fade.Color = color;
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

        /// <summary>Kürecik: sabit hızla ilerler, büyür ve solar.</summary>
        private class MoteFly : MonoBehaviour
        {
            public Vector2 Velocity;
            public float Seconds = 0.2f;
            public float StartScale = 1f;
            public float EndScale = 1.5f;
            private float age;
            private SpriteRenderer spriteRenderer;

            private void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                transform.position += (Vector3)(Velocity * Time.deltaTime);
                transform.localScale = Vector3.one * Mathf.Lerp(StartScale, EndScale, t);
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t * t);
                if (t >= 1f)
                    Destroy(gameObject);
            }
        }

        /// <summary>Işın çizgisi: 0,18 sn'de incelir ve solar (beyaz çekirdek rengine doğru açılır).</summary>
        private class BeamFade : MonoBehaviour
        {
            private const float Seconds = 0.18f;
            public float Width = 0.3f;
            public Color Color = Color.white;
            private float age;
            private LineRenderer line;

            private void Awake() => line = GetComponent<LineRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                var t = Mathf.Clamp01(age / Seconds);
                var w = Width * (1f - 0.7f * t);
                line.startWidth = line.endWidth = w;
                var c = Color.Lerp(Color.white, Color, 0.6f + 0.4f * t);
                c.a = 1f - t;
                line.startColor = line.endColor = c;
                if (t >= 1f)
                    Destroy(gameObject);
            }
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
