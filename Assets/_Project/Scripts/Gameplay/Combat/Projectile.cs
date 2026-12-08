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
        public float Speed => speed;
        public bool IsLaunched { get; private set; }

        /// <summary>Kime vurur (ör. düşman oku Faction.Player).</summary>
        public Faction TargetFaction => targetFaction;

        /// <summary>Uçuştaki bütün mermiler (telefondaki otomatik blok yaklaşan oku arar).</summary>
        public static readonly System.Collections.Generic.List<Projectile> Live =
            new System.Collections.Generic.List<Projectile>();

        private void OnEnable() => Live.Add(this);

        private void OnDisable() => Live.Remove(this);

        /// <summary>Bir canlıya isabet etti: (vurulan, düşülen hasar).</summary>
        public event Action<Health, int> Struck;

        /// <summary>Vuruşun hasar tipi (atan ayarlar; varsayılan fiziksel).</summary>
        public DamageType Type { get; set; } = DamageType.Physical;

        /// <summary>Düşmanları delip geçer (her birine bir kez vurur; büyücünün kristal mızrağı). Duvarda yine söner.</summary>
        public bool Pierces { get; set; }

        /// <summary>Delmeyen mermi bu kadar düşmanı daha delip geçer (Kristal Odak; 0 = ilk düşmanda söner).</summary>
        public int PierceRemaining { get; set; }

        /// <summary>Zırhı yok sayar (büyücünün Kristal'i).</summary>
        public bool IgnoresArmor { get; set; }

        private readonly System.Collections.Generic.HashSet<Health> pierced = new System.Collections.Generic.HashSet<Health>();

        /// <summary>Kalan sekme hakkı: duvara çarpınca sönmek yerine yansır (büyücünün Sekme'si).</summary>
        public int Bounces { get; set; }

        /// <summary>Her sekmede hasar bu oran kadar artar (0.15 = %15).</summary>
        public float BounceDamageBonus { get; set; }

        /// <summary>
        /// Düşmana isabetten sonra sekme hakkı varsa yeni yön ister (vurulan → sıradaki düşmana yön; null = sekmez, söner).
        /// </summary>
        public Func<Health, Vector2?> Retarget { get; set; }

        /// <summary>Değince hasar vermez, yalnızca Struck bildirir (büyücünün Gecikme rünü: patlama sonra gelir).</summary>
        public bool Harmless { get; set; }

        /// <summary>Sekti (yer): efekt için.</summary>
        public event Action<Vector2> Bounced;

        /// <summary>Bu canlıya zaten vurdu mu (sekme bir sonraki hedefi seçerken)?</summary>
        public bool HasHit(Health target) => target != null && pierced.Contains(target);

        /// <summary>Bu canlıya hiç vurmaz (ör. bölünen merminin parçaları ilk hedefe).</summary>
        public void Ignore(Health target)
        {
            if (target != null)
                pierced.Add(target);
        }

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
                // Yansıtan Kalkan: hedef mermiyi geri yollarsa hasar yok, mermi döner.
                if (health.Faction == targetFaction && !health.IsDead &&
                    health.TryGetComponent(out IProjectileReflector reflector) && reflector.TryReflect(this))
                    return false;
                if (health.Faction != targetFaction || health.IsDead || !pierced.Add(health))
                    return false;
                var dealt = Harmless ? 0 : health.TakeDamage(new DamageInfo(damage, direction, knockback, source, Critical,
                    DamageKind.Hit, IgnoresArmor, Type));
                Struck?.Invoke(health, dealt);
                if (Pierces)
                    return false;
                if (PierceRemaining > 0)
                {
                    PierceRemaining--;
                    return false;
                }
                if (Bounces > 0 && Retarget != null && Retarget(health) is Vector2 next)
                {
                    Redirect(next);
                    return false;
                }
                Vanish();
                return true;
            }

            // Canı olmayan katı şey: duvar, sütun, dikilmiş kalkan.
            if (other.isTrigger)
                return false;
            if (Bounces > 0)
            {
                Redirect(Vector2.Reflect(direction, WallNormal(other)));
                return false;
            }
            SfxPlayer.Play(ImpactSound, transform.position);
            Vanish();
            return true;
        }

        /// <summary>Mermiyi geri yollar (Yansıtan Kalkan): yeni yön, hasar, hedef taraf ve sahibi; yol baştan başlar.</summary>
        public void Reflect(Vector2 newDirection, int newDamage, Faction newTarget, GameObject newOwner, bool pierce)
        {
            pierced.Clear();
            direction = newDirection.sqrMagnitude > 0f ? newDirection.normalized : -direction;
            damage = newDamage;
            targetFaction = newTarget;
            source = newOwner;
            travelled = 0f;
            Pierces = pierce;
            Harmless = false;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (body != null)
                body.linearVelocity = direction * speed;
        }

        /// <summary>Merminin şu anki sahibi (atan; yansıyınca yansıtan).</summary>
        public GameObject Source => source;

        /// <summary>Sekme: yönü değiştirir, hakkı azalır, hasar artar, kalan yol tazelenir (menzilin yarısı).</summary>
        private void Redirect(Vector2 newDirection)
        {
            Bounces--;
            damage = Mathf.RoundToInt(damage * (1f + BounceDamageBonus));
            direction = newDirection.sqrMagnitude > 0f ? newDirection.normalized : -direction;
            travelled = Mathf.Min(travelled, maxDistance * 0.5f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (body != null)
                body.linearVelocity = direction * speed;
            Bounced?.Invoke(transform.position);
        }

        /// <summary>Çarpılan duvarın yüzeyinin normali (geri doğru ışınla); bulunamazsa geri dön.</summary>
        private Vector2 WallNormal(Collider2D wall)
        {
            Vector2 at = transform.position;
            var hits = Physics2D.RaycastAll(at - direction * 0.6f, direction, 1.2f);
            foreach (var hit in hits)
                if (hit.collider == wall && hit.normal.sqrMagnitude > 0.01f)
                    return hit.normal;
            return -direction;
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
