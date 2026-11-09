using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Kamp ağacının büyücü düğümleri (SHA-39; değerleri MetaProgression yazar, 0 kapalı): Üçlü Dizilim (3+ elementli atış
    /// güçlü), Ruh Emici (tepkime can çalar), Tepkime Dalgası (tepkime çevresine dalga yollar), Işınlanma Darbesi (ışınlanma
    /// yolundakilere hasar). Duvardan Geçen Büyü PlayerCombat.AttackThroughWalls'u, Yankı süresi PlayerStat.MirrorSeconds'u,
    /// ışınlanma bekleme/kritik/patlama gelişimleri takla olaylarını kullanır.
    /// </summary>
    public partial class MageCasting
    {
        public const float ReactionWaveRadius = 1.8f;
        public const float BlinkPathWidth = 0.9f;

        /// <summary>Üçlü Dizilim: 3+ elementli atışın hasar artışı.</summary>
        public float TripleCastBonus { get; set; }
        /// <summary>Ruh Emici: tepkime hasarının can olan oranı.</summary>
        public float ReactionLifesteal { get; set; }
        /// <summary>Tepkime Dalgası: çevreye tepkime hasarının bu oranı.</summary>
        public float ReactionWave { get; set; }
        /// <summary>Işınlanma yolundakilere hasar.</summary>
        public int BlinkPathDamage { get; set; }

        private readonly List<Health> campTargets = new List<Health>();
        private Health ownHealth;

        private void CampReactionPerks(Health target, Vector2 at, int damage)
        {
            if (ReactionLifesteal > 0f)
            {
                if (ownHealth == null)
                    ownHealth = GetComponent<Health>();
                if (ownHealth != null && !ownHealth.IsDead)
                    ownHealth.Heal(Mathf.Max(1, Mathf.RoundToInt(damage * ReactionLifesteal)));
            }
            if (ReactionWave <= 0f)
                return;
            var waveDamage = Mathf.Max(1, Mathf.RoundToInt(damage * ReactionWave));
            MeleeHitScanner.FindTargets(at, Vector2.zero, ReactionWaveRadius, 360f, Faction.Enemy, campTargets);
            foreach (var other in campTargets.ToArray())
            {
                if (other == null || other == target || other.IsDead || !LineOfSight.IsClear(at, other.transform.position, other.transform))
                    continue;
                var away = ((Vector2)other.transform.position - at).normalized;
                other.TakeDamage(new DamageInfo(waveDamage, away, 3f, gameObject, false, DamageKind.Hit, false, DamageType.Physical));
            }
            ShowRing(at, ReactionWaveRadius, MagicElement.Thunder);
        }

        /// <summary>Işınlanma Darbesi: başlangıçla varış arasındaki şeritteki düşmanlara hasar.</summary>
        private void BlinkPathStrike(Vector2 from, Vector2 to)
        {
            var length = (to - from).magnitude;
            if (BlinkPathDamage <= 0 || length < 0.1f)
                return;
            var direction = (to - from) / length;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            MeleeHitScanner.FindTargetsInBox((from + to) / 2f, new Vector2(length, BlinkPathWidth), angle, Faction.Enemy, campTargets);
            foreach (var target in campTargets.ToArray())
            {
                if (target == null || target.IsDead)
                    continue;
                target.TakeDamage(new DamageInfo(BlinkPathDamage, direction, 2f, gameObject, false, DamageKind.Hit, false,
                    DamageType.Lightning));
            }
            if (campTargets.Count > 0)
                ShowBolt(from, to, 0.18f, MagicElement.Lightning);
        }
    }
}
