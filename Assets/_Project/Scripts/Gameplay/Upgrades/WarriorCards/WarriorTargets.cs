using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>Savaşçı kartlarının (Kalkan Fırlatma, Ruh Kılıçları) hedef araması: görüşteki en yakın canlı düşman.</summary>
    public static class WarriorTargets
    {
        /// <summary>from'a range içindeki, exclude'da olmayan, görüşü açık en yakın düşman (boss dahil); yoksa null.</summary>
        public static Health Nearest(Vector2 from, float range, ICollection<Health> exclude = null)
        {
            Health best = null;
            var bestDistance = range * range;
            foreach (var enemy in EnemyController.Active)
            {
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsAlly || enemy.State == EnemyState.Dead)
                    continue;
                Consider(enemy.GetComponent<Health>(), from, exclude, ref best, ref bestDistance);
            }
            foreach (var boss in BossController.Active)
            {
                if (boss == null || !boss.isActiveAndEnabled || boss.State == BossState.Dead)
                    continue;
                Consider(boss.Health, from, exclude, ref best, ref bestDistance);
            }
            return best;
        }

        private static void Consider(Health health, Vector2 from, ICollection<Health> exclude, ref Health best,
            ref float bestDistance)
        {
            if (health == null || health.IsDead || (exclude != null && exclude.Contains(health)))
                return;
            var distance = ((Vector2)health.transform.position - from).sqrMagnitude;
            if (distance >= bestDistance || !LineOfSight.IsClear(from, health.transform.position, health.transform))
                return;
            best = health;
            bestDistance = distance;
        }
    }
}
