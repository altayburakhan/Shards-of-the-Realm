using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kor takımı: Kor Kılıcı'nın her vuruşu ana hedefe (maviden itibaren vurulan herkese) bir köz yükü işler; 4 yükte hedef
    /// patlar (ateş hasarı; turuncuda azami canının bir oranı da), yükler sıfırlanır. Kor Kalkanı'yla (maviden itibaren) hasar
    /// alınca vurana bir köz yükü bırakılır; her yük o düşmanın ateş direncini düşürür (yanma ve köz patlaması daha çok vurur).
    /// Takımda köz patlamasından sonra kısa süre daha çok hasar verilir.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const int EmberStacksToBurst = 4;
        public const string EmberBoostKey = "ember-boost";
        public const float EmberFps = 14f;

        [Tooltip("Köz patlamasının kareleri (çapa ortada).")]
        [SerializeField] private Sprite[] emberBurstFrames = new Sprite[0];

        private readonly Dictionary<Health, int> emberStacks = new Dictionary<Health, int>();
        private int emberSwing = -1;

        public Sprite[] EmberBurstFrames => emberBurstFrames;

        public void SetEmberFrames(Sprite[] burst) => emberBurstFrames = burst ?? new Sprite[0];

        public int EmberStacks(Health target) =>
            target != null && emberStacks.TryGetValue(target, out var stacks) && !target.IsDead ? stacks : 0;

        /// <summary>Düşmanın ateş hasarı çarpanı: köz yükü başına Kor Kalkanı'nın oranı kadar artar.</summary>
        public float FireVulnerabilityOf(Health target) =>
            1f + EmberStacks(target) * Equipment.Effect(EquipmentEffect.EmberFireVulnerability);

        private void UpdateEmberSet()
        {
            Burn.FireVulnerability = Equipment.Effect(EquipmentEffect.EmberFireVulnerability) > 0f ? FireVulnerabilityOf : null;
            if (emberStacks.Count > 16)
            {
                var dead = new List<Health>();
                foreach (var pair in emberStacks)
                    if (pair.Key == null || pair.Key.IsDead)
                        dead.Add(pair.Key);
                foreach (var h in dead)
                    emberStacks.Remove(h);
            }
        }

        private void EmberOnHit(Health target)
        {
            if (Equipment.Effect(EquipmentEffect.EmberBurstDamage) <= 0f)
                return;
            // Yalnız ana hedef (savurmanın ilk vurduğu); maviden itibaren herkes.
            if (Equipment.Effect(EquipmentEffect.EmberAllTargets) <= 0f)
            {
                if (emberSwing == swingCount)
                    return;
                emberSwing = swingCount;
            }
            var stacks = EmberStacks(target) + 1;
            if (stacks >= EmberStacksToBurst)
            {
                emberStacks[target] = 0;
                EmberBurst(target);
            }
            else
                emberStacks[target] = stacks;
        }

        /// <summary>Köz patlaması: hedefe ateş hasarı (ateş direnci düşükse daha çok); takımda hasar artışı. Verilen hasar.</summary>
        public int EmberBurst(Health target)
        {
            var damage = Equipment.Effect(EquipmentEffect.EmberBurstDamage) +
                         target.Max * Equipment.Effect(EquipmentEffect.EmberBurstMaxHealth);
            var dealt = target.TakeDamageOverTime(Mathf.Max(1, Mathf.RoundToInt(damage * FireVulnerabilityOf(target))), gameObject,
                DamageKind.Burn);
            var boost = Equipment.SetEffect(EquipmentEffect.SetEmberBoost);
            if (boost > 0f)
                TemporaryStat(EmberBoostKey, StatModifier.Multiply(PlayerStat.AttackDamage, 1f + boost),
                    Equipment.SetEffect(EquipmentEffect.SetEmberBoostSeconds));
            SfxPlayer.Play(SfxId.EmberBurst, target.transform.position);
            if (emberBurstFrames.Length > 0)
                EffectFlipbook.Play(emberBurstFrames, target.transform.position, 0f, EmberFps, EffectMaterial,
                    EquipmentVfx.SortingOrder);
            return dealt;
        }

        /// <summary>Oyuncu hasar aldı: Kor Kalkanı vurana bir köz yükü bırakır (kalkanın sınırına kadar).</summary>
        public void EmberOnHurt(DamageInfo hit, int dealt)
        {
            var max = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.EmberRetaliateMax));
            if (max <= 0 || hit.Source == null)
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction != Faction.Enemy)
                return;
            emberStacks[attacker] = Mathf.Min(max, EmberStacks(attacker) + 1);
        }

        private static void ClearEmber() => Burn.FireVulnerability = null;
    }
}
