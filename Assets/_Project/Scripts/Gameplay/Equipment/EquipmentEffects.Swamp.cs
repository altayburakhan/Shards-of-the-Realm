using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Bataklık takımı: Bataklık Kılıcı'nın (yeşilden itibaren) her saldırısı Bataklık Hastalığı bulaştırır (zehir hasarı);
    /// maviden itibaren hasta düşman ölünce hastalık yakındaki bir (mordan itibaren çevredeki her) düşmana geçer. Bataklık
    /// Kalkanı'yla başarılı blok saldırana hastalık ve bir yük işler; 3 yük biriktiren düşman yavaşlar. Takımda hastalıklı
    /// düşmanlara verilen hasar artar.
    /// </summary>
    public partial class EquipmentEffects
    {
        public const int DiseaseStacksToSlow = 3;
        public const float DefaultDiseaseSpreadRadius = 3f;

        private readonly Dictionary<Health, (int stacks, float until)> diseaseStacks = new Dictionary<Health, (int, float)>();

        public int DiseaseStacks(Health target) =>
            target != null && diseaseStacks.TryGetValue(target, out var s) && Time.time < s.until ? s.stacks : 0;

        private int DiseaseDps => Mathf.Max(1, Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.DiseaseDamage)));

        private void SwampOnHit(Health target) =>
            Disease.Infect(target, Equipment.Effect(EquipmentEffect.DiseaseSeconds),
                Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.DiseaseDamage)), gameObject);

        /// <summary>Hasta düşman öldü: hastalık yakındakilere bulaşır. Bulaştığı sayısını döner.</summary>
        public int SpreadDisease(Health dead)
        {
            var count = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.DiseaseSpreadTargets));
            if (count <= 0 || !Disease.IsDiseasedNow(dead))
                return 0;
            var radius = Equipment.Effect(EquipmentEffect.DiseaseSpreadRadius);
            if (radius <= 0f)
                radius = DefaultDiseaseSpreadRadius;
            var at = (Vector2)dead.transform.position;
            MeleeHitScanner.FindTargets(at, Vector2.right, radius, 360f, Faction.Enemy, targets);
            targets.Remove(dead);
            targets.Sort((a, b) => Vector2.Distance(a.transform.position, at).CompareTo(Vector2.Distance(b.transform.position, at)));
            var infected = 0;
            foreach (var other in targets.ToArray())
            {
                if (infected >= count)
                    break;
                if (Disease.Infect(other, Equipment.Effect(EquipmentEffect.DiseaseSeconds), DiseaseDps, gameObject) != null)
                    infected++;
            }
            return infected;
        }

        /// <summary>Bataklık Kalkanı: bloklanan saldırgana hastalık ve bir yük; 3 yükte yavaşlar.</summary>
        private void SwampOnBlock(Health attacker)
        {
            var seconds = Equipment.Effect(EquipmentEffect.BlockDiseaseSeconds);
            if (seconds <= 0f)
                return;
            Disease.Infect(attacker, seconds, DiseaseDps, gameObject);
            var stacks = DiseaseStacks(attacker) + 1;
            if (stacks >= DiseaseStacksToSlow)
            {
                diseaseStacks.Remove(attacker);
                Chill.Apply(attacker, Equipment.Effect(EquipmentEffect.DiseaseSlow), seconds);
            }
            else
                diseaseStacks[attacker] = (stacks, Time.time + seconds);
        }

        private int SwampOutgoing(Health target, int damage)
        {
            var bonus = Equipment.SetEffect(EquipmentEffect.SetDiseasedDamageBonus);
            if (bonus <= 0f || damage <= 0 || !Disease.IsDiseasedNow(target))
                return damage;
            return damage + Mathf.Max(1, Mathf.RoundToInt(damage * bonus));
        }
    }
}
