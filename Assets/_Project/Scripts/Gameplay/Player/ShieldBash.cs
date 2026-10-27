using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Kalkan vuruşu (Demir Kalkan'ın yeteneği): kalkan tutulurken saldırı tuşuna basınca kalkanla nişan yönüne vurur.
    /// Karakter hafifçe öne atılır; vuruş animasyonun ortasında (kalkan en öndeyken) iner: önündeki düşmanlar hasar alır
    /// ve sersemler. Sersemletme Stagger'ı olan düşmanlara işler (boss'lara işlemez). Bekleme süresi vardır.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class ShieldBash : MonoBehaviour
    {
        [SerializeField] private int damage = 10;
        [SerializeField] private float stunSeconds = 1f;
        [SerializeField] private float cooldownSeconds = 3f;
        [Tooltip("Vuruşun erişimi (birim) ve önündeki açı (derece).")]
        [SerializeField] private float reach = 0.9f;
        [SerializeField] private float arc = 120f;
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
        private Cooldown timer;
        private float elapsed = -1f;
        private bool hitDone;
        private Vector2 bashAim;

        /// <summary>Vuruşun hasarı: temel + kalkanın tieriyle gelen ek hasar.</summary>
        public int Damage => damage + Mathf.RoundToInt(Bonus(EquipmentEffect.BashDamage));
        /// <summary>Sersemletme süresi: temel + kalkanın tieriyle gelen ek süre.</summary>
        public float StunSeconds => stunSeconds + Bonus(EquipmentEffect.BashStunSeconds);
        public float Duration => duration;
        public float Reach => reach;
        public bool IsBashing => elapsed >= 0f && elapsed < duration;
        public float CooldownRemaining => Timer.Remaining(Time.time);
        private Cooldown Timer => timer ??= new Cooldown(cooldownSeconds);

        /// <summary>Kalkan vuruşu başladı (nişan yönü).</summary>
        public event System.Action<Vector2> Bashed;
        /// <summary>Kalkan vuruşu bir düşmana indi (hedef, verilen hasar).</summary>
        public event System.Action<Health, int> HitLanded;

        private float Bonus(EquipmentEffect effect)
        {
            if (equipment == null)
                equipment = GetComponent<PlayerEquipment>();
            return equipment != null ? equipment.Effect(effect) : 0f;
        }

        /// <summary>Takılı kalkan bu yeteneği veriyor mu?</summary>
        public bool IsAvailable => equipment != null && equipment.HasAbility(EquipmentAbility.ShieldBash);

        /// <summary>Kalkan tutuluyorken, yetenek varsa ve bekleme bittiyse vurur.</summary>
        public bool TryBash()
        {
            if (combat == null)
                Awake();
            if (!IsAvailable || !combat.IsBlocking || IsBashing || !Timer.TryUse(Time.time))
                return false;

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
        }

        private void OnDisable() => elapsed = -1f;

        private void Update() => Tick(Time.deltaTime);
    }
}
