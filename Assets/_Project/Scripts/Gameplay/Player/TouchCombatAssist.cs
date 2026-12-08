using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Telefonda savaşı kolaylaştıran yardım (SHA-133; PC'de kullanılmaz):
    /// - Otomatik nişan: parmak tuştan sürüklenmiyorsa saldırı görüşteki en yakın düşmana döner.
    /// - Otomatik blok: bir düşmanın yakın dövüş saldırısı inmek üzereyken ya da bir düşman mermisi yaklaşırken kalkan
    ///   kendiliğinden o yöne kalkar. Darbeden GuardLead önce kalktığı için Kusursuz Blok penceresine (0,2 sn) girer;
    ///   darbeden sonra GuardHold kadar tutulup iner. Ekranda Blok tuşu yoktur.
    /// </summary>
    public sealed class TouchCombatAssist
    {
        /// <summary>Otomatik nişanın düşman aradığı uzaklık (birim).</summary>
        public const float AimRange = 4f;
        /// <summary>Kalkan darbenin inmesinden bu kadar önce kalkar (Kusursuz Blok penceresinin içinde).</summary>
        public const float GuardLead = 0.15f;
        /// <summary>Darbe indikten sonra kalkan bu kadar daha tutulur (geç gelen vuruş da karşılansın).</summary>
        public const float GuardHold = 0.2f;
        /// <summary>Yakın dövüş saldırısı ancak düşman saldırı menzilinin bu kadar fazlasına kadar yakınsa karşılanır.</summary>
        public const float GuardReachMargin = 0.8f;
        /// <summary>Mermi en çok bu kadar sürede çarpacaksa kalkan kalkar (sn).</summary>
        public const float ProjectileWarnSeconds = 0.3f;
        /// <summary>Mermi oyuncunun bu kadar yakınından geçecekse tehdit sayılır (birim).</summary>
        public const float ProjectileHitRadius = 0.6f;

        private float guardUntil = float.NegativeInfinity;
        private Vector2 guardDirection;

        /// <summary>Görüşteki en yakın düşmana yön (yoksa null).</summary>
        public static Vector2? NearestEnemyDirection(Vector2 from, float range) => NearestEnemyDirection(from, range, out _);

        /// <summary>Görüşteki en yakın düşmana yön ve uzaklık (yoksa null; uzaklık sonsuz).</summary>
        public static Vector2? NearestEnemyDirection(Vector2 from, float range, out float distance)
        {
            distance = float.PositiveInfinity;
            EnemyController best = null;
            var bestDistance = range * range;
            Vector2 bestDelta = default;
            foreach (var enemy in EnemyController.Active)
            {
                if (!IsHostile(enemy))
                    continue;
                var delta = (Vector2)enemy.transform.position - from;
                var squared = delta.sqrMagnitude;
                if (squared > bestDistance || squared < 0.0001f)
                    continue;
                if (!LineOfSight.IsClear(from, enemy.transform.position, enemy.transform))
                    continue;
                best = enemy;
                bestDistance = squared;
                bestDelta = delta;
            }
            if (best == null)
                return null;
            distance = Mathf.Sqrt(bestDistance);
            return bestDelta.normalized;
        }

        /// <summary>Bu yarıçap içindeki canlı düşman sayısı (büyücü kuşatılınca çevresine atar).</summary>
        public static int EnemiesWithin(Vector2 from, float radius)
        {
            var count = 0;
            foreach (var enemy in EnemyController.Active)
                if (IsHostile(enemy) && ((Vector2)enemy.transform.position - from).sqrMagnitude <= radius * radius)
                    count++;
            return count;
        }

        /// <summary>Savaşçı düşman kılıç menzilinin bu kadar fazlasına kadar yakınsa kendiliğinden savurur (birim).</summary>
        public const float AutoAttackMargin = 0.35f;
        /// <summary>Büyücü düşman temel okun menzilinin bu oranı kadar yakınsa kendiliğinden atar.</summary>
        public const float AutoCastRangeFraction = 0.85f;
        /// <summary>Büyücünün çevresinde bu yarıçap içinde (birim) ...</summary>
        public const float SurroundRadius = 2.2f;
        /// <summary>... en az bu kadar düşman varsa (ve çubukta element varsa) çevresine atar.</summary>
        public const int SurroundCount = 3;

        /// <summary>
        /// Kalkan şu an kalkmalı mı; kalkmalıysa yönü. Her kare çağrılır: yeni bir tehdit görünce kalkanı darbe
        /// sonrasına kadar tutar.
        /// </summary>
        public Vector2? GuardDirection(Transform player)
        {
            var now = Time.time;
            var from = (Vector2)player.position;
            if (TryFindThreat(player, from, out var direction, out var landsIn))
            {
                guardDirection = direction;
                guardUntil = Mathf.Max(guardUntil, now + landsIn + GuardHold);
            }
            return now <= guardUntil ? guardDirection : (Vector2?)null;
        }

        /// <summary>Kalkanı hemen indirir (ör. takla atınca).</summary>
        public void Release() => guardUntil = float.NegativeInfinity;

        private static bool TryFindThreat(Transform player, Vector2 from, out Vector2 direction, out float landsIn)
        {
            direction = default;
            landsIn = float.MaxValue;
            foreach (var enemy in EnemyController.Active)
            {
                if (!IsHostile(enemy) || enemy.Target != player || enemy.Definition == null || enemy.Definition.ranged)
                    continue;
                var remaining = enemy.WindupRemaining;
                if (remaining < 0f || remaining > GuardLead || remaining >= landsIn)
                    continue;
                var delta = (Vector2)enemy.transform.position - from;
                var reach = enemy.Definition.attackRange + GuardReachMargin;
                if (delta.sqrMagnitude > reach * reach)
                    continue;
                direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : enemy.Facing * -1f;
                landsIn = remaining;
            }
            foreach (var projectile in Projectile.Live)
            {
                if (!IsIncoming(projectile, from, out var seconds) || seconds >= landsIn)
                    continue;
                direction = -projectile.Direction;
                landsIn = seconds;
            }
            return landsIn < float.MaxValue;
        }

        /// <summary>Oyuncuya doğru gelen ve ProjectileWarnSeconds içinde çarpacak düşman mermisi mi?</summary>
        private static bool IsIncoming(Projectile projectile, Vector2 from, out float seconds)
        {
            seconds = float.MaxValue;
            if (projectile == null || !projectile.IsLaunched || projectile.Harmless ||
                projectile.TargetFaction != Faction.Player || projectile.Speed <= 0f)
                return false;
            var toPlayer = from - (Vector2)projectile.transform.position;
            var along = Vector2.Dot(toPlayer, projectile.Direction);
            if (along <= 0f)
                return false;
            var miss = toPlayer - projectile.Direction * along;
            if (miss.sqrMagnitude > ProjectileHitRadius * ProjectileHitRadius)
                return false;
            seconds = along / projectile.Speed;
            return seconds <= ProjectileWarnSeconds;
        }

        private static bool IsHostile(EnemyController enemy) =>
            enemy != null && enemy.isActiveAndEnabled && !enemy.IsAlly && enemy.State != EnemyState.Dead &&
            !(enemy.TryGetComponent(out Health health) && health.IsDead);
    }
}
