using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Pul takımı.
    /// Pul Zırh, Pul Uyumu: fiziksel olmayan bir tipten hasar alınca o tipe kısa süre direnç (turuncuda aynı anda iki
    /// tip); mordan itibaren süreli hasarlar kısa sürer. Takımda uyum sağlanan tipte saldıran düşmanlara fazla hasar.
    /// Pul Eldiven, Pul Keskinliği: kılıcın tipine zayıf düşmanlara fazla hasar; dirençlilerin direnci az işler
    /// (bağışıklık delinmez). Takımda uyum uzar; turuncuda uyum tipinde saldıranlara da işler.
    /// Pul Çizme, Kaygan Pullar: yavaşlatma ve (turuncuda) sabitlenmeler kısa sürer; Su direnci değerdedir. Takımda uyum
    /// sürerken hız.
    /// </summary>
    public partial class WearEffects
    {
        private struct Adaptation
        {
            public DamageType type;
            public float until;
        }

        private readonly List<Adaptation> adaptations = new List<Adaptation>();
        private bool shownAdapted;

        private static string AdaptKey(DamageType type) => "adapt-" + type;

        /// <summary>Şu an bu tipe uyum sağlanmış mı?</summary>
        public bool IsAdapted(DamageType type)
        {
            foreach (var adaptation in adaptations)
            {
                if (adaptation.type == type && Now < adaptation.until)
                    return true;
            }
            return false;
        }

        private void Adapt(DamageType type)
        {
            var resist = Wear(EquipmentEffect.AdaptResist);
            if (resist <= 0f || type == DamageType.Physical)
                return;
            var seconds = Wear(EquipmentEffect.AdaptSeconds) + WearSet(EquipmentEffect.WearSetAdaptSeconds);
            var slots = Mathf.Max(1, Mathf.RoundToInt(Wear(EquipmentEffect.AdaptSlots)));
            var resistances = DamageResistances.On(gameObject);
            adaptations.RemoveAll(a => Now >= a.until || a.type == type);
            while (adaptations.Count >= slots)
            {
                var oldest = 0;
                for (var i = 1; i < adaptations.Count; i++)
                {
                    if (adaptations[i].until < adaptations[oldest].until)
                        oldest = i;
                }
                resistances.ClearFor(AdaptKey(adaptations[oldest].type));
                adaptations.RemoveAt(oldest);
            }
            adaptations.Add(new Adaptation { type = type, until = Now + seconds });
            resistances.GrantFor(AdaptKey(type), type, resist, seconds);
        }

        /// <summary>Düşmanın saldırısı uyum sağlanan tipte mi?</summary>
        private bool AttacksWithAdapted(Health target) =>
            target != null && target.TryGetComponent(out EnemyController enemy) && enemy.AttackType != DamageType.Physical &&
            IsAdapted(enemy.AttackType);

        private int Keen(Health target, int damage)
        {
            if (target == null || damage <= 0)
                return damage;
            var multiplier = 1f;
            var adapted = AttacksWithAdapted(target);
            var setDamage = WearSet(EquipmentEffect.WearSetAdaptDamage);
            if (adapted && setDamage > 0f)
                multiplier *= 1f + setDamage;
            var weak = Wear(EquipmentEffect.KeenWeakBonus);
            if (weak > 0f)
            {
                var resistance = DamageResistances.Of(target, Equipment.WeaponType);
                if (resistance < 0f || (adapted && WearSet(EquipmentEffect.WearSetKeenAdapted) > 0f))
                    multiplier *= 1f + weak;
                var pierce = Wear(EquipmentEffect.KeenResistPierce);
                // Direnç r iken (1 - r) işler; r'nin pierce kadarını yok saymak için vuruşu önden büyütürüz.
                if (resistance > 0f && resistance < 1f && pierce > 0f)
                    multiplier *= (1f - resistance * (1f - Mathf.Clamp01(pierce))) / (1f - resistance);
            }
            return Mathf.Approximately(multiplier, 1f) ? damage : Mathf.RoundToInt(damage * multiplier);
        }

        public float DurationScale(StatusKind kind) => kind switch
        {
            StatusKind.OverTime => 1f - Mathf.Clamp01(Wear(EquipmentEffect.OverTimeShorten)),
            StatusKind.Slow => 1f - Mathf.Clamp01(Wear(EquipmentEffect.SlowShorten)),
            StatusKind.Root => 1f - Mathf.Clamp01(Wear(EquipmentEffect.RootShorten)),
            StatusKind.Stun => 1f - Mathf.Clamp01(Wear(EquipmentEffect.StunShorten)),
            _ => 1f,
        };

        private void TickScale()
        {
            if (adaptations.Count > 0)
                adaptations.RemoveAll(a => Now >= a.until);
            var adapted = adaptations.Count > 0;
            if (adapted == shownAdapted)
                return;
            shownAdapted = adapted;
            var speed = WearSet(EquipmentEffect.WearSetAdaptSpeed);
            SetGroup("adapt-speed", adapted && speed > 0f, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + speed));
        }
    }
}
