using System;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yuvarlanma: kısa, hızlı bir atılma; sürerken hasar alınmaz. Hareket ediliyorsa o yöne,
    /// duruluyorsa nişana (fareye) doğru. Bekleme süresi vardır. Yuvarlanırken takla animasyonu oynar
    /// (PlayerAnimationDriver, Dodged olayıyla); takla karelerinde kılıç ve kalkan görünmez (soketleri yok).
    /// Fazladan hak varsa (Elf Kalkanı) art arda o kadar takla atılır; harcanan haklar sırayla bekleme süresinde dolar.
    /// Işınlanma kipinde (büyücü; PlayerClassLoadout açar) takla yerine aynı yöne BlinkDistance kadar anlık ışınlanır:
    /// duvarın içine girilmez (yol kapalıysa en uzak boş noktaya), dokunulmazlık, haklar, bekleme ve Dodged olayı aynı
    /// (Elf Kalkanı, Kamp'ın takla dalı ve HUD ışınlanmaya da işler); takla animasyonu oynamaz.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement), typeof(Health))]
    public class PlayerDodge : MonoBehaviour
    {
        [SerializeField] private float speed = 11f;
        [SerializeField] private float duration = 0.2f;
        [Tooltip("Hasar almama süresi (yuvarlanmadan biraz uzun: çıkışta da korur).")]
        [SerializeField] private float invulnerableSeconds = 0.25f;
        [SerializeField] private float cooldown = 2f;
        [Tooltip("Işınlanma kipi (büyücü): takla yerine anlık ışınlanma.")]
        [SerializeField] private bool blink;
        [SerializeField] private float blinkDistance = 3f;
        [Tooltip("Işınlanma 'atılıyor' sayılan kısa süre (eşya etkileri için).")]
        [SerializeField] private float blinkSeconds = 0.12f;

        private PlayerMovement movement;
        private PlayerCombat combat;
        private Health health;
        private readonly System.Collections.Generic.List<float> refills = new System.Collections.Generic.List<float>();
        private float startedAt = float.NegativeInfinity;

        /// <summary>Fazladan takla hakkı (Elf Kalkanı; EquipmentEffects ayarlar).</summary>
        public int ExtraCharges { get; set; }

        public int MaxCharges => 1 + Mathf.Max(0, ExtraCharges);

        /// <summary>Şu an kullanılabilen takla hakkı.</summary>
        public int Charges
        {
            get
            {
                Refill();
                return Mathf.Max(0, MaxCharges - refills.Count);
            }
        }

        /// <summary>Hasar Görmeme (Kamp): yuvarlanmanın dokunulmazlığına eklenen süre (sn).</summary>
        public float InvulnerableBonus { get; set; }

        /// <summary>Bir yuvarlanmanın toplam dokunulmazlık süresi.</summary>
        public float InvulnerableSeconds => invulnerableSeconds + Mathf.Max(0f, InvulnerableBonus);

        /// <summary>Yuvarlanmanın en kısa bekleme süresi (gelişimler bundan aşağı indiremez).</summary>
        public const float MinCooldown = 0.3f;

        /// <summary>Bekleme süresi (sn); değişince yeni süre bir sonraki yuvarlanmadan itibaren geçerli.</summary>
        public float CooldownSeconds
        {
            get => cooldown;
            set
            {
                var clamped = Mathf.Max(MinCooldown, value);
                if (Mathf.Approximately(clamped, cooldown))
                    return;
                cooldown = clamped;
            }
        }
        /// <summary>Hak kaldıysa 0; yoksa ilk hakkın dolmasına kalan süre.</summary>
        public float CooldownRemaining => Charges > 0 ? 0f : Mathf.Max(0f, refills[0] - Time.time);
        public bool IsDodging => Time.time < startedAt + Duration;
        /// <summary>Son taklanın bittiği (ya da biteceği) an.</summary>
        public float EndsAt => startedAt + Duration;
        public float Duration => blink ? blinkSeconds : duration;

        /// <summary>Işınlanma kipi (büyücü).</summary>
        public bool Blinks
        {
            get => blink;
            set => blink = value;
        }

        public float BlinkDistance => blinkDistance * (1f + Mathf.Max(0f, DistanceBonus));

        /// <summary>Işınlandı: (kalkış, varış). Görsel efekt için.</summary>
        public event Action<Vector2, Vector2> Blinked;

        /// <summary>Yerinde duvara takılmadan gidilebilecek en uzak mesafe (radius genişliğinde gövde, en fazla max).</summary>
        public static float FreeDistance(Vector2 from, Vector2 direction, float max, float radius, Transform self)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new RaycastHit2D[16];
            var count = Physics2D.CircleCast(from, Mathf.Max(0.01f, radius), direction, filter, hits, max);
            var best = max;
            for (var i = 0; i < count; i++)
            {
                var collider = hits[i].collider;
                if (collider == null || (self != null && collider.transform.IsChildOf(self)) || !LineOfSight.Blocks(collider))
                    continue;
                best = Mathf.Min(best, hits[i].distance);
            }
            return Mathf.Max(0f, best - 0.02f);
        }

        /// <summary>Yuvarlanma başladı: yön ve süre (sn).</summary>
        public event Action<Vector2, float> Dodged;

        private void Refill()
        {
            while (refills.Count > 0 && Time.time >= refills[0])
                refills.RemoveAt(0);
        }

        /// <summary>Yuvarlanma yönü: hareket girişi varsa o, yoksa nişan.</summary>
        public static Vector2 ChooseDirection(Vector2 moveInput, Vector2 aim)
        {
            if (moveInput.sqrMagnitude > MovementMath.DefaultDeadZone * MovementMath.DefaultDeadZone)
                return moveInput.normalized;
            return aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
        }

        /// <summary>Takla mesafesi bu oranda uzun (Keten Ayakkabı; hız artar, süre aynı).</summary>
        public float DistanceBonus { get; set; }

        /// <summary>Bir yuvarlanma hakkını hemen geri verir (Gambeson'un dolgusu). Hak eksik değilse bir şey yapmaz.</summary>
        public void RefundCharge()
        {
            Refill();
            if (refills.Count > 0)
                refills.RemoveAt(refills.Count - 1);
        }

        /// <summary>Dolmakta olan hakları bu kadar sn erken doldurur (Hiçlik İpeği Çizme).</summary>
        public void ShortenCooldown(float seconds)
        {
            if (seconds <= 0f)
                return;
            for (var i = 0; i < refills.Count; i++)
                refills[i] -= seconds;
            Refill();
        }

        /// <summary>Bütün yuvarlanma haklarını hemen doldurur (Kusursuz Blok).</summary>
        public void RestoreCharges() => refills.Clear();

        /// <summary>Bekleme süresi dolduysa yuvarlanır ve true döner.</summary>
        public bool TryDodge(Vector2 moveInput)
        {
            if (IsDodging || Charges <= 0)
                return false;
            // Haklar sırayla dolar: yenisi öncekinin dolmasından sonra başlar.
            refills.Add((refills.Count > 0 ? refills[refills.Count - 1] : Time.time) + cooldown);

            var aim = combat != null ? combat.Aim : movement.Facing;
            var direction = ChooseDirection(moveInput, aim);
            if (blink)
                Teleport(direction);
            else
                movement.Dash(direction * speed * (1f + Mathf.Max(0f, DistanceBonus)), duration);
            health.GrantInvulnerability(InvulnerableSeconds);
            if (combat != null)
                combat.SetBlocking(false);

            startedAt = Time.time;
            SfxPlayer.Play(blink ? SfxId.VoidStep : SfxId.Dodge);
            Dodged?.Invoke(direction, Duration);
            return true;
        }

        /// <summary>
        /// Telefonda takla yok (SHA-227): "atılım anı". Hak varsa yer değiştirmeden takla / ışınlanma olaylarını tetikler:
        /// kısa dokunulmazlık, Dodged ve (büyücüde) yerinde Blinked; taklaya bağlı eşya, Kamp, kart ve Yankı etkileri aynen
        /// çalışır. Takla animasyonu oynamaz, IsDodging açılmaz (saldırı ve otomatik blok kesilmez).
        /// </summary>
        public bool TryPulse(Vector2 direction)
        {
            if (IsDodging || Charges <= 0)
                return false;
            refills.Add((refills.Count > 0 ? refills[refills.Count - 1] : Time.time) + cooldown);
            var aim = direction.sqrMagnitude > 0.0001f ? direction.normalized
                : combat != null ? combat.Aim : movement.Facing;
            health.GrantInvulnerability(InvulnerableSeconds);
            IsPulse = true;
            try
            {
                SfxPlayer.Play(blink ? SfxId.VoidStep : SfxId.Dodge);
                if (blink)
                    Blinked?.Invoke(transform.position, transform.position);
                Dodged?.Invoke(aim, Duration);
            }
            finally
            {
                IsPulse = false;
            }
            return true;
        }

        /// <summary>Şu an atılım anı olayları dağıtılıyor (takla animasyonu oynamasın).</summary>
        public bool IsPulse { get; private set; }

        /// <summary>Yöndeki ilk duvara kadar (en fazla BlinkDistance) anında yer değiştirir.</summary>
        private void Teleport(Vector2 direction)
        {
            Vector2 from = transform.position;
            var radius = 0.15f;
            if (TryGetComponent(out Collider2D own) && !own.isTrigger)
                radius = Mathf.Min(own.bounds.extents.x, own.bounds.extents.y);
            var to = from + direction * FreeDistance(from, direction, BlinkDistance, radius, transform);
            if (TryGetComponent(out Rigidbody2D body))
            {
                body.position = to;
                body.linearVelocity = Vector2.zero;
            }
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            Blinked?.Invoke(from, to);
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
        }

        private void OnDisable() => startedAt = float.NegativeInfinity;
    }
}
