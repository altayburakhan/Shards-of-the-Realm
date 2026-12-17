using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Kararlılık: oyuncu o boss'tan (ve onun saldırılarından) daha az hasar alır. Görünmez.</summary>
    public class BossResolveGuard : MonoBehaviour, IIncomingDamageFilter, IOverTimeDamageFilter
    {
        private BossController boss;
        private float multiplier = 1f;

        public void Configure(BossController from, float damageMultiplier)
        {
            boss = from;
            multiplier = damageMultiplier;
        }

        private bool FromBoss(GameObject source) =>
            boss != null && source != null && (source == boss.gameObject || source.transform.IsChildOf(boss.transform));

        public DamageInfo Filter(DamageInfo hit) =>
            hit.Amount > 0 && FromBoss(hit.Source)
                ? hit.With(Mathf.Max(1, Mathf.RoundToInt(hit.Amount * multiplier)), hit.Knockback)
                : hit;

        public int FilterOverTime(int amount, DamageKind kind, GameObject source) =>
            amount > 0 && FromBoss(source) ? Mathf.Max(1, Mathf.RoundToInt(amount * multiplier)) : amount;
    }
}
