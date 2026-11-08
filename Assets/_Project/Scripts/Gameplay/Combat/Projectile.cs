using System;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Düz giden mermi (ör. okçu goblinin oku): verilen yönde sabit hızla uçar, görseli uçuş yönüne döner.
    /// Hedef taraftan bir canlıya değerse hasar verir ve yok olur; duvara (canı olmayan katı collider) çarpınca
    /// ya da menzili bitince de yok olur. Kendi tarafındaki canlıların ve tetikleyicilerin içinden geçer.
    /// İsabet edince Struck ile kime ve ne kadar vurduğunu bildirir (ör. ateş elitinin oku yakar).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float maxDistance = 12f;

        private Rigidbody2D body;
        private Vector2 direction;
        private float speed;
        private int damage;
        private float knockback;
        private Faction targetFaction;
        private GameObject source;
        private float travelled;

        public Vector2 Direction => direction;
        public int Damage => damage;
        public bool IsLaunched { get; private set; }

        /// <summary>Bir canlıya isabet etti: (vurulan, düşülen hasar).</summary>
        public event Action<Health, int> Struck;

        /// <summary>Vuruşun hasar tipi (atan ayarlar; varsayılan fiziksel).</summary>
        public DamageType Type { get; set; } = DamageType.Physical;

        /// <summary>Düşmanları delip geçer (her birine bir kez vurur; büyücünün kristal mızrağı). Duvarda yine söner.</summary>
        public bool Pierces { get; set; }

        /// <summary>Zırhı yok sayar (büyücünün Kristal'i).</summary>
        public bool IgnoresArmor { get; set; }

        private readonly System.Collections.Generic.HashSet<Health> pierced = new System.Collections.Generic.HashSet<Health>();

        /// <summary>Kritik vuruş (hasar yazısı kırmızı ve büyük; büyücünün oku).</summary>
        public bool Critical { get; set; }

        /// <summary>Menzil (birim): bu kadar yol alınca söner.</summary>
        public float MaxDistance
        {
            get => maxDistance;
            set => maxDistance = Mathf.Max(0.1f, value);
        }

        /// <summary>Duvara çarpınca çalan ses (oyuncu büyüsünde ok sesi yerine başka ses verilebilir).</summary>
        public SfxId ImpactSound { get; set; } = SfxId.ArrowImpact;

        /// <summary>Söndüğü yer (isabet, duvar ya da menzil sonu): vuruş efekti için.</summary>
        public event Action<Vector2> Vanished;

        public void Launch(Vector2 newDirection, float newSpeed, int newDamage, float newKnockback, Faction target, GameObject owner)
        {
            direction = newDirection.sqrMagnitude > 0f ? newDirection.normalized : Vector2.down;
            speed = Mathf.Max(0f, newSpeed);
            damage = newDamage;
            knockback = newKnockback;
            targetFaction = target;
            source = owner;
            travelled = 0f;
            IsLaunched = true;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (body == null)
                body = GetComponent<Rigidbody2D>();
            body.linearVelocity = direction * speed;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.bodyType = RigidbodyType2D.Kinematic;
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void FixedUpdate()
        {
            if (!IsLaunched)
                return;
            travelled += speed * Time.fixedDeltaTime;
            if (travelled >= maxDistance)
                Vanish();
        }

        private void OnTriggerEnter2D(Collider2D other) => Hit(other);

        /// <summary>Çarpılan collider'a göre karar verir; mermi yok olmalıysa true (testlerde elle çağrılabilir).</summary>
        public bool Hit(Collider2D other)
        {
            if (!IsLaunched || other == null)
                return false;

            var health = other.GetComponentInParent<Health>();
            if (health != null)
            {
                if (health.Faction != targetFaction || health.IsDead || (Pierces && !pierced.Add(health)))
                    return false;
                var dealt = health.TakeDamage(new DamageInfo(damage, direction, knockback, source, Critical,
                    DamageKind.Hit, IgnoresArmor, Type));
                Struck?.Invoke(health, dealt);
                if (Pierces)
                    return false;
                Vanish();
                return true;
            }

            // Canı olmayan katı şey: duvar, sütun, dikilmiş kalkan.
            if (other.isTrigger)
                return false;
            SfxPlayer.Play(ImpactSound, transform.position);
            Vanish();
            return true;
        }

        private void Vanish()
        {
            IsLaunched = false;
            Vanished?.Invoke(transform.position);
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }
    }
}
