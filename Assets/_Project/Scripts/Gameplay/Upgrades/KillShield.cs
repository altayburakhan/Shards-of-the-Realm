using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Kana Kana: düşman öldürünce DurationSeconds boyunca gelen hasar Reduction oranında azalır.
    /// Aktifken karakter mavimsi görünür.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class KillShield : MonoBehaviour, IIncomingDamageFilter
    {
        public const float DurationSeconds = 2f;
        public const float Reduction = 0.5f;
        public static readonly Color ActiveColor = new Color(0.6f, 0.8f, 1f);

        private PlayerCombat combat;
        private StatusTint tint;
        private float activeUntil = float.NegativeInfinity;

        public bool IsActive => Time.time < activeUntil;

        public DamageInfo Filter(DamageInfo hit)
        {
            if (!IsActive)
                return hit;
            var keep = 1f - Reduction;
            return hit.With(Mathf.RoundToInt(hit.Amount * keep), hit.Knockback * keep);
        }

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            // Unity'nin "sahte null"u ?? ile yakalanmaz; açık karşılaştırma gerekir.
            tint = GetComponent<StatusTint>();
            if (tint == null)
                tint = gameObject.AddComponent<StatusTint>();
        }

        private void OnEnable() => combat.Killed += OnKilled;

        private void OnDisable()
        {
            combat.Killed -= OnKilled;
            tint.Release(this);
        }

        private void OnKilled(Health victim)
        {
            activeUntil = Time.time + DurationSeconds;
            tint.Request(this, ActiveColor);
        }

        private void Update()
        {
            if (!IsActive)
                tint.Release(this);
        }
    }
}
