using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Takla Hasarı (Kamp): yuvarlanırken çarpılan her düşmana bir kez Damage hasar verir ve onu yuvarlanma yönünde iter.
    /// </summary>
    [RequireComponent(typeof(PlayerDodge))]
    public class DodgeTackle : MonoBehaviour
    {
        public const float Radius = 0.45f;
        public const float Knockback = 3f;

        [SerializeField] private int damage;

        private readonly Collider2D[] buffer = new Collider2D[16];
        private readonly List<Health> struck = new List<Health>();
        private PlayerDodge dodge;
        private Vector2 direction = Vector2.down;

        public int Damage
        {
            get => damage;
            set => damage = Mathf.Max(0, value);
        }

        /// <summary>Bu yuvarlanmada vurulanlar (her düşmana bir kez).</summary>
        public IReadOnlyList<Health> Struck => struck;

        /// <summary>Yuvarlanma başladı: yeni yuvarlanmada herkese yeniden vurulabilir.</summary>
        public void Begin(Vector2 dodgeDirection, float seconds)
        {
            struck.Clear();
            if (dodgeDirection.sqrMagnitude > 0f)
                direction = dodgeDirection.normalized;
        }

        /// <summary>Etrafındaki düşmanlara çarpar (yuvarlanırken FixedUpdate'ten; testlerde elle çağrılabilir).</summary>
        public void Strike(Vector2 position)
        {
            if (damage <= 0)
                return;
            var count = Physics2D.OverlapCircle(position, Radius, ContactFilter2D.noFilter, buffer);
            for (var i = 0; i < count; i++)
            {
                var target = buffer[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Faction != Faction.Enemy || struck.Contains(target))
                    continue;
                struck.Add(target);
                target.TakeDamage(new DamageInfo(damage, direction, Knockback, gameObject));
            }
        }

        private void Awake() => dodge = GetComponent<PlayerDodge>();

        private void OnEnable()
        {
            if (dodge == null)
                dodge = GetComponent<PlayerDodge>();
            dodge.Dodged += Begin;
        }

        private void OnDisable()
        {
            if (dodge != null)
                dodge.Dodged -= Begin;
        }

        private void FixedUpdate()
        {
            if (dodge != null && dodge.IsDodging)
                Strike(transform.position);
        }
    }
}
