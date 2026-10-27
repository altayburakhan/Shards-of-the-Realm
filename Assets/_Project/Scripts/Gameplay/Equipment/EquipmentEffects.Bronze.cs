using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Bronz takımı: Bronz Kılıç'la (maviden itibaren) art arda yapılan her saldırı bir Savaş Yükü kazandırır; son saldırıdan
    /// belli süre sonra yükler sıfırlanır. Her yük kılıç hasarını artırır. Bronz Kalkan'la hasar aldıktan sonra 2 sn hasar
    /// azalır (yeniden hasar alınca süre yenilenir). Takımda her Savaş Yükü alınan hasarı sabit miktar azaltır.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Bronz Kalkan: hasar aldıktan sonra azaltmanın süresi (sn).</summary>
        public const float HurtReductionSeconds = 2f;

        private int warStacks;
        private float warStacksUntil = float.NegativeInfinity;
        private float hurtReductionUntil = float.NegativeInfinity;

        /// <summary>Şu anki Savaş Yükü (süresi geçtiyse 0).</summary>
        public int WarStacks => Time.time < warStacksUntil ? warStacks : 0;

        /// <summary>Bronz Kalkan'ın hasar sonrası azaltması sürüyor mu?</summary>
        public bool HasHurtReduction => Time.time < hurtReductionUntil && Equipment.Effect(EquipmentEffect.HurtDamageReduction) > 0f;

        private void BronzeOnAttack()
        {
            var max = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.WarStackMax));
            if (max <= 0)
                return;
            warStacks = Mathf.Min(max, WarStacks + 1);
            warStacksUntil = Time.time + Equipment.Effect(EquipmentEffect.WarStackSeconds);
        }

        private int BronzeOutgoing(int damage) =>
            damage + WarStacks * Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.WarStackDamage));

        private int BronzeFilter(int amount)
        {
            if (HasHurtReduction)
                amount = ReduceFraction(amount, Equipment.Effect(EquipmentEffect.HurtDamageReduction));
            return ReduceFlat(amount, WarStacks * Equipment.SetEffect(EquipmentEffect.SetDamageReductionPerStack));
        }

        /// <summary>Oyuncu hasar aldı: Bronz Kalkan'ın azaltması başlar (süre yenilenir).</summary>
        public void BronzeOnHurt(DamageInfo hit, int dealt)
        {
            if (dealt > 0 && Equipment.Effect(EquipmentEffect.HurtDamageReduction) > 0f)
                hurtReductionUntil = Time.time + HurtReductionSeconds;
        }
    }
}
