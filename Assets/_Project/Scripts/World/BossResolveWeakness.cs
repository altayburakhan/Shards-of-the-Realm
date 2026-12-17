using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>Kararlılık: boss'un aldığı hasar artar (vuruş ve süreli hasar). Görünmez.</summary>
    public class BossResolveWeakness : MonoBehaviour, IIncomingDamageFilter, IOverTimeDamageFilter
    {
        public float Multiplier { get; set; } = 1f;

        public DamageInfo Filter(DamageInfo hit) =>
            hit.Amount > 0 ? hit.With(Mathf.RoundToInt(hit.Amount * Multiplier), hit.Knockback) : hit;

        public int FilterOverTime(int amount, DamageKind kind, GameObject source) =>
            amount > 0 ? Mathf.RoundToInt(amount * Multiplier) : amount;
    }
}
