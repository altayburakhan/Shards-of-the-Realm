using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Telefonda savaşı kolaylaştıran yardım (SHA-133; PC'de kullanılmaz):
    /// - Otomatik nişan: parmak tuştan sürüklenmiyorsa saldırı görüşteki en yakın düşmana döner.
    /// - Otomatik blok: bir düşmanın yakın dövüş saldırısı inmek üzereyken ya da bir düşman mermisi yaklaşırken kalkan
    ///   kendiliğinden o yöne kalkar. Çoğu zaman darbeden EarlyGuardLead önce kalkar (Kusursuz Blok penceresinin, 0,2 sn,
    ///   dışında); PerfectChance olasılıkla GuardLead önce kalkıp kusursuz bloğa denk gelir (SHA-157: ara sıra, her
    ///   seferinde değil). Darbeden sonra GuardHold kadar tutulup iner. Ekranda Blok tuşu yoktur.
    /// </summary>
    public sealed class TouchCombatAssist
    {
        /// <summary>Otomatik nişanın düşman aradığı uzaklık (birim).</summary>
        public const float AimRange = 4f;
        /// <summary>Kusursuz denk gelişte kalkan darbenin inmesinden bu kadar önce kalkar (Kusursuz Blok penceresinin içinde).</summary>
        public const float GuardLead = 0.15f;
        /// <summary>Çoğu blokta kalkan darbeden bu kadar önce kalkar (pencerenin dışında: sıradan blok).</summary>
        public const float EarlyGuardLead = 0.32f;
        /// <summary>Bir bloğun kusursuz zamanlamaya denk gelme olasılığı (SHA-157).</summary>
        public const float PerfectChance = 0.3f;

        private float guardLead = GuardLead;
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

        /// <summary>Hedef: düşman ya da boss; öncelik boss 2, seçkin 1, sıradan 0.</summary>
        private static readonly List<(Transform transform, int rank)> Targets = new List<(Transform, int)>();

        /// <summary>Canlı düşmanları ve bossları toplar (bosslar EnemyController değil; SHA-150).</summary>
        private static List<(Transform transform, int rank)> CollectTargets()
        {
            Targets.Clear();
            foreach (var enemy in EnemyController.Active)
                if (IsHostile(enemy))
                    Targets.Add((enemy.transform, enemy.TryGetComponent(out EnemyElite elite) && elite.enabled ? 1 : 0));
            foreach (var boss in BossController.Active)
                if (IsHostile(boss))
                    Targets.Add((boss.transform, 2));
            return Targets;
        }

        /// <summary>Görüşteki en yakın düşmana yön (yoksa null).</summary>
        public static Vector2? NearestEnemyDirection(Vector2 from, float range) => NearestEnemyDirection(from, range, out _);

        /// <summary>Görüşteki en yakın düşmana (boss dahil) yön ve uzaklık (yoksa null; uzaklık sonsuz).</summary>
        public static Vector2? NearestEnemyDirection(Vector2 from, float range, out float distance) =>
            BestTarget(from, range, false, out distance);

        /// <summary>
        /// Büyünün hedefi (SHA-150): menzilde ve görüşte en güçlü düşman (boss, sonra seçkin, sonra sıradan); aynı
        /// güçtekilerden en yakını.
        /// </summary>
        public static Vector2? PriorityTargetDirection(Vector2 from, float range, out float distance) =>
            BestTarget(from, range, true, out distance);

        private static Vector2? BestTarget(Vector2 from, float range, bool byRank, out float distance)
        {
            distance = float.PositiveInfinity;
            var bestRank = -1;
            var bestDistance = float.PositiveInfinity;
            Vector2 bestDelta = default;
            foreach (var (target, rank) in CollectTargets())
            {
                var delta = (Vector2)target.position - from;
                var squared = delta.sqrMagnitude;
                if (squared > range * range || squared < 0.0001f)
                    continue;
                var better = byRank && rank != bestRank ? rank > bestRank : squared < bestDistance;
                if (!better)
                    continue;
                if (!LineOfSight.IsClear(from, target.position, target))
                    continue;
                bestRank = rank;
                bestDistance = squared;
                bestDelta = delta;
            }
            if (bestRank < 0)
                return null;
            distance = Mathf.Sqrt(bestDistance);
            return bestDelta.normalized;
        }

        /// <summary>Bu yarıçap içindeki canlı düşman (boss dahil) sayısı (büyücü kuşatılınca çevresine atar).</summary>
        public static int EnemiesWithin(Vector2 from, float radius)
        {
            var count = 0;
            foreach (var (target, _) in CollectTargets())
                if (((Vector2)target.position - from).sqrMagnitude <= radius * radius)
                    count++;
            return count;
        }

        /// <summary>Telefonda kendiliğinden kaçış (büyücü ışınlanma, savaşçı boss'a takla) vuruşa bu kadar kala (sn).</summary>
        public const float EvadeLead = 0.2f;

        /// <summary>Boss uyarısı bitmek üzereyse (vuruşa en çok lead sn) ve oyuncu bu kadar yakınsa tehdit (birim).</summary>
        public const float BossThreatRange = 9f;

        /// <summary>
        /// Bir boss vurmak üzere mi (uyarısının bitmesine en çok lead sn, oyuncu BossThreatRange içinde)? Öyleyse
        /// boss'a doğru yön. Boss vuruşları bloklanmaz: savaşçı takla atar, büyücü ışınlanır (SHA-150/152).
        /// </summary>
        public static bool BossAboutToHit(Vector2 from, float lead, out Vector2 direction)
        {
            direction = default;
            foreach (var boss in BossController.Active)
            {
                if (!IsHostile(boss))
                    continue;
                var remaining = boss.TelegraphRemaining;
                if (remaining < 0f || remaining > lead)
                    continue;
                var delta = (Vector2)boss.transform.position - from;
                if (delta.sqrMagnitude > BossThreatRange * BossThreatRange)
                    continue;
                direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.up;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Yakın dövüş darbesi inmek ya da mermi çarpmak üzere mi (en çok lead sn)? Öyleyse tehdidin yönü. Büyücünün
        /// kendiliğinden ışınlanması bakar.
        /// </summary>
        public static bool ThreatIncoming(Transform player, float lead, out Vector2 direction)
        {
            if (TryFindThreat(player, player.position, lead, out direction, out var landsIn) && landsIn <= lead)
                return true;
            return BossAboutToHit(player.position, lead, out direction);
        }

        private static bool IsHostile(BossController boss) =>
            boss != null && boss.isActiveAndEnabled && boss.State != BossState.Dead &&
            !(boss.TryGetComponent(out Health health) && health.IsDead);

        /// <summary>Savaşçı düşman kılıç menzilinin bu kadar fazlasına kadar yakınsa kendiliğinden savurur (birim).</summary>
        public const float AutoAttackMargin = 0.35f;
        /// <summary>Büyücü yakında düşman yokken kırılabilir eşyaya bu kadar yakınsa ok atar (birim).</summary>
        public const float PropCastRange = 2.5f;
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
            // Kalkan inikken her yeni blok için zamanlama yeniden seçilir: ara sıra kusursuz.
            if (now > guardUntil)
                guardLead = Random.value < PerfectChance ? GuardLead : EarlyGuardLead;
            if (TryFindThreat(player, from, guardLead, out var direction, out var landsIn))
            {
                guardDirection = direction;
                guardUntil = Mathf.Max(guardUntil, now + landsIn + GuardHold);
            }
            return now <= guardUntil ? guardDirection : (Vector2?)null;
        }

        /// <summary>Kalkanı hemen indirir (ör. takla atınca).</summary>
        public void Release() => guardUntil = float.NegativeInfinity;

        private static bool TryFindThreat(Transform player, Vector2 from, float lead, out Vector2 direction, out float landsIn)
        {
            direction = default;
            landsIn = float.MaxValue;
            foreach (var enemy in EnemyController.Active)
            {
                if (!IsHostile(enemy) || enemy.Target != player || enemy.Definition == null || enemy.Definition.ranged)
                    continue;
                var remaining = enemy.WindupRemaining;
                if (remaining < 0f || remaining > lead || remaining >= landsIn)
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
