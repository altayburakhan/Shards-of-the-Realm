using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kristal takımı: Kristal Kılıç'ın vuruşları düşmanın zırhını ve kalkanını yoksayar (PlayerCombat, DamageInfo.IgnoresArmor);
    /// Kristal Kalkan %10 zırhtır (Filter). Takımda mordan itibaren bosslara verilen bütün hasar artar
    /// (Health.IncomingAmplifier).
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>
        /// Takım: bossun aldığı bütün hasar (vuruş, süreli hasar, yetenekler) SetBossDamageBonus kadar artar (en az 1).
        /// Health.IncomingAmplifier olarak bağlanır.
        /// </summary>
        public int CrystalAmplify(Health target, int damage)
        {
            var bonus = Equipment.SetEffect(EquipmentEffect.SetBossDamageBonus);
            if (bonus <= 0f || damage <= 0 || target == null || target.GetComponent<BossController>() == null)
                return damage;
            return damage + Mathf.Max(1, Mathf.RoundToInt(damage * bonus));
        }
    }
}
