using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// "Önümdeki yay şeklindeki alanda hangi düşmanlar var?" sorusunu fizik motoruna sorar.
    /// </summary>
    /// <summary>Kılıçla kırılabilen nesne (ör. Meteorit Kılıç ile tuzak).</summary>
    public interface IBreakable
    {
        bool IsBroken { get; }
        void Break();
    }

    /// <summary>Patlamaya tepki veren nesne (ör. turuncu Meteorit Kalkan duvarı): true dönerse kendisi de patlar.</summary>
    public interface IBlastReactive
    {
        bool ReactToBlast();
    }

    public static class MeleeHitScanner
    {
        private static readonly Collider2D[] Buffer = new Collider2D[32];

        public static int FindTargets(Vector2 origin, Vector2 facing, float range, float arcDegrees,
            Faction targetFaction, List<Health> results)
        {
            results.Clear();
            var count = Physics2D.OverlapCircle(origin, range, ContactFilter2D.noFilter, Buffer);

            for (var i = 0; i < count; i++)
            {
                var collider = Buffer[i];
                var health = collider.GetComponentInParent<Health>();
                if (health == null || health.IsDead || health.Faction != targetFaction || results.Contains(health))
                    continue;

                if (MeleeMath.IsInArc(origin, facing, collider.ClosestPoint(origin), range, arcDegrees))
                    results.Add(health);
            }

            return results.Count;
        }

        /// <summary>Döndürülmüş dikdörtgenle (ör. kılıcın namlusu) çakışan hedefler; results'a eklenir, temizlenmez.</summary>
        public static void FindTargetsInBox(Vector2 center, Vector2 size, float angleDegrees, Faction targetFaction,
            List<Health> results)
        {
            var count = Physics2D.OverlapBox(center, size, angleDegrees, ContactFilter2D.noFilter, Buffer);
            for (var i = 0; i < count; i++)
            {
                var health = Buffer[i].GetComponentInParent<Health>();
                if (health != null && !health.IsDead && health.Faction == targetFaction && !results.Contains(health))
                    results.Add(health);
            }
        }

        /// <summary>Döndürülmüş dikdörtgenle çakışan, henüz kırılmamış kırılabilir nesneler (results temizlenir).</summary>
        public static int FindBreakablesInBox(Vector2 center, Vector2 size, float angleDegrees, List<IBreakable> results)
        {
            results.Clear();
            var count = Physics2D.OverlapBox(center, size, angleDegrees, ContactFilter2D.noFilter, Buffer);
            for (var i = 0; i < count; i++)
            {
                var breakable = Buffer[i].GetComponentInParent<IBreakable>();
                if (breakable != null && !breakable.IsBroken && !results.Contains(breakable))
                    results.Add(breakable);
            }
            return results.Count;
        }
    }
}
