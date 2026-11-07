using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Kalkan Darbesi (savaşçı, her kalkanla): kalkan tutulurken saldırı tuşuna basınca biriken Gerilim'in (PlayerGrit)
    /// hepsini harcayıp kalkanla nişan yönüne vurur. Gerilim MinGrit'ten azsa olmaz. Karakter hafifçe öne atılır; vuruş
    /// animasyonun ortasında (kalkan en öndeyken) iner: önündeki dar şeritteki düşmanlar damage + harcanan Gerilim ×
    /// gritDamage hasar alır ve sersemler (Stagger'ı olanlar; boss'lara işlemez). Basınca harcanan Gerilim'in
    /// shieldFraction'ı kadar geçici kalkan puanı (şilt) gelir. Bekleme süresi vardır.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class ShieldBash : MonoBehaviour
    {
        [Tooltip("Gerilimden bağımsız taban hasar.")]
        [SerializeField] private int damage = 5;
        [Tooltip("Harcanan her Gerilim puanının verdiği hasar (1 = Gerilim kadar).")]
        [SerializeField, Min(0f)] private float gritDamage = 1f;
        [Tooltip("Darbe için gereken en az Gerilim.")]
        [SerializeField, Min(0f)] private float minGrit = 10f;
        [Tooltip("Basınca harcanan Gerilim'in bu oranı kadar geçici kalkan puanı (şilt) gelir.")]
        [SerializeField, Range(0f, 2f)] private float shieldFraction = 0.5f;
        [SerializeField, Min(0f)] private float shieldSeconds = 3f;
        [SerializeField] private float stunSeconds = 1f;
        [SerializeField] private float cooldownSeconds = 3f;
        [Tooltip("Vuruşun erişimi (birim) ve önündeki açı (derece): öne doğru dar bir şerit.")]
        [SerializeField] private float reach = 2.2f;
        [SerializeField] private float arc = 60f;
        [SerializeField] private float knockback = 3f;
        [Tooltip("Animasyonun süresi (sn); vuruş bunun hitPoint oranında iner.")]
        [SerializeField] private float duration = 0.32f;
        [SerializeField, Range(0f, 1f)] private float hitPoint = 0.5f;
        [Tooltip("Öne atılma mesafesi (birim); vuruşa kadar alınır.")]
        [SerializeField] private float lunge = 0.35f;

        private readonly List<Health> targets = new List<Health>();
        private PlayerCombat combat;
        private PlayerMovement movement;
        private PlayerEquipment equipment;
        private PlayerGrit grit;
        private EquipmentEffects effects;
        private Cooldown timer;
        private float spentGrit;
        private float elapsed = -1f;
        private bool hitDone;
        private Vector2 bashAim;

        /// <summary>Bu kadar Gerilim harcanınca verilen hasar.</summary>
        public int DamageFor(float gritSpent) => damage + Mathf.RoundToInt(Mathf.Max(0f, gritSpent) * gritDamage);
        /// <summary>Son darbenin (ya da sıradakinin) hasarı: harcanan Gerilim'le.</summary>
        public int Damage => DamageFor(spentGrit);
        public float StunSeconds => stunSeconds;
        public float MinGrit => minGrit;
        public float ShieldFraction => shieldFraction;
        /// <summary>Son darbede harcanan Gerilim.</summary>
        public float SpentGrit => spentGrit;
        public float Duration => duration;
        public float Reach => reach;
        public bool IsBashing => elapsed >= 0f && elapsed < duration;
        public float CooldownRemaining => Timer.Remaining(Time.time);

        /// <summary>Bekleme süresini kısaltır (Zincir Eldiven'in Karşı Vuruşu).</summary>
        public void ShortenCooldown(float seconds) => Timer.Shorten(seconds);
        private Cooldown Timer => timer ??= new Cooldown(cooldownSeconds);

        /// <summary>Kalkan vuruşu başladı (nişan yönü).</summary>
        public event System.Action<Vector2> Bashed;
        /// <summary>Kalkan vuruşu bir düşmana indi (hedef, verilen hasar).</summary>
        public event System.Action<Health, int> HitLanded;
        /// <summary>Darbe istendi ama Gerilim yetmedi (HUD barı yanıp söner).</summary>
        public event System.Action NotEnoughGrit;

        /// <summary>Darbe vurulabilir mi: oyuncuda Gerilim var ve elinde kalkan duruyor.</summary>
        public bool IsAvailable => grit != null &&
                                   (equipment == null || (equipment.ItemIn(EquipmentSlot.Shield) != null && !equipment.ShieldRemoved));

        /// <summary>Sonraki darbe Gerilim harcamaz (en az Gerilim'le vurulmuş sayılır; Şövalye Zırhı).</summary>
        public bool FreeNext { get; set; }

        /// <summary>Kalkan tutuluyorken, Gerilim yetiyorsa ve bekleme bittiyse vurur.</summary>
        public bool TryBash()
        {
            if (combat == null)
                Awake();
            if (!IsAvailable || !combat.IsBlocking || IsBashing || Timer.Remaining(Time.time) > 0f)
                return false;
            if (grit.Current < minGrit && !FreeNext)
            {
                SfxPlayer.Play(SfxId.UiError);
                NotEnoughGrit?.Invoke();
                return false;
            }
            Timer.TryUse(Time.time);
            if (FreeNext)
            {
                FreeNext = false;
                spentGrit = minGrit;
            }
            else
                spentGrit = grit.Spend();
            if (effects != null && shieldFraction > 0f)
                effects.AddShieldPoints(Mathf.RoundToInt(spentGrit * shieldFraction), shieldSeconds);

            bashAim = combat.Aim.sqrMagnitude > 0.0001f ? combat.Aim.normalized : Vector2.down;
            elapsed = 0f;
            hitDone = false;
            var lungeSeconds = duration * hitPoint;
            if (movement != null && lunge > 0f && lungeSeconds > 0f)
                movement.Dash(bashAim * (lunge / lungeSeconds), lungeSeconds);
            Bashed?.Invoke(bashAim);
            return true;
        }

        /// <summary>Zamanı ilerletir; vuruş anı gelince önündeki düşmanlara vurur (Update'ten; testlerde elle çağrılabilir).</summary>
        public void Tick(float deltaTime)
        {
            if (elapsed < 0f)
                return;
            elapsed += deltaTime;
            if (!hitDone && elapsed >= duration * hitPoint)
            {
                hitDone = true;
                Strike();
            }
            if (elapsed >= duration)
                elapsed = -1f;
        }

        private void Strike()
        {
            var origin = (Vector2)transform.position;
            MeleeHitScanner.FindTargets(origin, bashAim, reach, arc, Faction.Enemy, targets);
            if (targets.Count > 0)
                SfxPlayer.Play(SfxId.ShieldBash, origin);
            var bashDamage = Damage;
            var bashStun = StunSeconds;
            foreach (var target in targets)
            {
                var direction = ((Vector2)target.transform.position - origin).normalized;
                var dealt = target.TakeDamage(new DamageInfo(bashDamage, direction, knockback, gameObject));
                HitLanded?.Invoke(target, dealt);
                if (bashStun > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                    stagger.Apply(direction * knockback, 0.15f, bashStun);
            }
        }

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            movement = GetComponent<PlayerMovement>();
            equipment = GetComponent<PlayerEquipment>();
            grit = GetComponent<PlayerGrit>();
            effects = GetComponent<EquipmentEffects>();
        }

        private void OnDisable() => elapsed = -1f;

        private void Update() => Tick(Time.deltaTime);
    }
}
