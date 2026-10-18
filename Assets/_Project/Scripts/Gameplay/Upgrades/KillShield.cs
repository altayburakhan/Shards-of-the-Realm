using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Yüzyüze: düşman öldürünce Seconds boyunca gelen hasar Reduction oranında azalır (değerler tier'dan gelir,
    /// PlayerUpgrades ayarlar). Aktifken karakter mavimsi görünür.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class KillShield : MonoBehaviour, IIncomingDamageFilter
    {
        public static readonly Color ActiveColor = new Color(0.6f, 0.8f, 1f);

        private PlayerCombat combat;
        private StatusTint tint;
        private float activeUntil = float.NegativeInfinity;

        public float Seconds { get; private set; } = 2f;
        public float Reduction { get; private set; } = 0.5f;
        public bool IsActive => Time.time < activeUntil;

        public void Configure(float seconds, float reduction)
        {
            Seconds = Mathf.Max(0f, seconds);
            Reduction = Mathf.Clamp01(reduction);
        }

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
            if (Seconds <= 0f)
                return;
            activeUntil = Time.time + Seconds;
            tint.Request(this, ActiveColor);
        }

        private void Update()
        {
            if (!IsActive)
                tint.Release(this);
        }
    }
}
