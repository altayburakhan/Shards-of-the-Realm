using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Diken takımı: Diken Kılıcı'yla sana saldıran (vursun ya da bloklansın) düşman hasar alır, maviden itibaren yavaşlar;
    /// mordan itibaren son saldıranlarına daha çok vurursun. Diken Kalkanı saldıranı kanatır, maviden itibaren kanarken
    /// saldırısı yavaşlar. Takımda yakın dövüşle hasar alınca çevrende dikenler çıkar: saldırgana hasar ve zehir.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float ThornSlowSeconds = 2f;
        /// <summary>Saldıran düşmana verilen ek hasar, son saldırısından bu kadar sn sonrasına kadar geçerli.</summary>
        public const float ThornMarkSeconds = 5f;
        public const float ThornSpikesFps = 16f;

        [Tooltip("Takımda yakın dövüşle vurulunca çevrede çıkan dikenler (bir kez; çapa ayak hizasında).")]
        [SerializeField] private Sprite[] thornSpikeFrames = new Sprite[0];

        private readonly Dictionary<Health, float> thornAttackers = new Dictionary<Health, float>();

        public Sprite[] ThornSpikeFrames => thornSpikeFrames;

        public void SetThornFrames(Sprite[] spikes) => thornSpikeFrames = spikes ?? new Sprite[0];

        /// <summary>Bu düşman son ThornMarkSeconds içinde sana saldırdı mı?</summary>
        public bool AttackedRecently(Health enemy) =>
            enemy != null && thornAttackers.TryGetValue(enemy, out var at) && Time.time - at <= ThornMarkSeconds;

        /// <summary>
        /// Oyuncuya bir düşman saldırdı (vuruş ya da ok; bloklansa da): kılıç dikeni hasar verir ve yavaşlatır, kalkan
        /// kanatır; takımda yakın dövüşle hasar alındıysa dikenler çıkar.
        /// </summary>
        public void ThornOnHurt(DamageInfo hit, int dealt)
        {
            if (hit.Kind != DamageKind.Hit || hit.Source == null)
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction != Faction.Enemy)
                return;
            thornAttackers[attacker] = Time.time;
            if (thornAttackers.Count > 32)
                ForgetOldAttackers();

            var slow = Equipment.Effect(EquipmentEffect.ThornSlow);
            if (slow > 0f)
                Chill.Apply(attacker, slow, ThornSlowSeconds);
            var bleedSeconds = Equipment.Effect(EquipmentEffect.ThornBleedSeconds);
            if (bleedSeconds > 0f)
            {
                ThornBleed.Inflict(attacker, bleedSeconds, Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ThornBleedDamage)),
                    gameObject);
                var attackSlow = Equipment.Effect(EquipmentEffect.ThornBleedAttackSlow);
                if (attackSlow > 0f)
                    AttackSlow.Apply(attacker, attackSlow, bleedSeconds);
            }
            if (dealt > 0 && IsMelee(attacker))
                ThornSpikes(attacker);
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ThornDamage));
            if (damage > 0 && !attacker.IsDead)
                attacker.TakeDamageOverTime(damage, gameObject);
        }

        private static bool IsMelee(Health attacker) =>
            !attacker.TryGetComponent(out EnemyController enemy) || enemy.Definition == null || !enemy.Definition.ranged;

        /// <summary>Takım: dikenler saldırgana hasar verir ve onu zehirler.</summary>
        private void ThornSpikes(Health attacker)
        {
            var damage = Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetThornSpikeDamage));
            if (damage <= 0)
                return;
            attacker.TakeDamageOverTime(damage, gameObject);
            var seconds = Equipment.SetEffect(EquipmentEffect.SetThornPoisonSeconds);
            var poison = Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetThornPoisonDamage));
            if (!attacker.IsDead && seconds > 0f && poison > 0)
            {
                var effect = attacker.TryGetComponent(out Poison existing) ? existing : attacker.gameObject.AddComponent<Poison>();
                effect.Apply(seconds, poison, 1f, gameObject);
            }
            SfxPlayer.Play(SfxId.Root, transform.position);
            if (thornSpikeFrames.Length > 0)
                EffectFlipbook.Play(thornSpikeFrames, transform.position, 0f, ThornSpikesFps, EffectMaterial,
                    EquipmentVfx.SortingOrder);
        }

        /// <summary>Son saldıranlarına verilen kılıç hasarı ThornAttackerDamage kadar artar.</summary>
        private int ThornOutgoing(Health target, int damage)
        {
            var bonus = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ThornAttackerDamage));
            return bonus > 0 && damage > 0 && AttackedRecently(target) ? damage + bonus : damage;
        }

        private void ForgetOldAttackers()
        {
            var old = new List<Health>();
            foreach (var pair in thornAttackers)
                if (pair.Key == null || pair.Key.IsDead || Time.time - pair.Value > ThornMarkSeconds)
                    old.Add(pair.Key);
            foreach (var health in old)
                thornAttackers.Remove(health);
        }
    }
}
