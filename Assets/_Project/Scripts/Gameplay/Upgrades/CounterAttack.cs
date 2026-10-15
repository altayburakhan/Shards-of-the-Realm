using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Karşı Saldırı: önden gelen bir vuruş bloklanınca sonraki ilk kılıç vuruşu Multiplier kat hasar verir.
    /// Hazırken karakter sarımsı görünür.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class CounterAttack : MonoBehaviour
    {
        public const float Multiplier = 2f;
        public static readonly Color ReadyColor = new Color(1f, 0.9f, 0.45f);

        private PlayerCombat combat;
        private StatusTint tint;

        public bool IsReady => combat != null && combat.PendingAttackMultiplier > 1f;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            // Unity'nin "sahte null"u ?? ile yakalanmaz; açık karşılaştırma gerekir.
            tint = GetComponent<StatusTint>();
            if (tint == null)
                tint = gameObject.AddComponent<StatusTint>();
        }

        private void OnEnable() => combat.Blocked += OnBlocked;

        private void OnDisable()
        {
            combat.Blocked -= OnBlocked;
            tint.Release(this);
        }

        private void OnBlocked()
        {
            combat.PendingAttackMultiplier = Mathf.Max(combat.PendingAttackMultiplier, Multiplier);
            tint.Request(this, ReadyColor);
        }

        private void Update()
        {
            // Vuruşta çarpan tüketilince rengi bırak.
            if (!IsReady)
                tint.Release(this);
        }
    }
}
