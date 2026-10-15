using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// "Önümdeki yay şeklindeki alanda hangi düşmanlar var?" sorusunu fizik motoruna sorar.
    /// </summary>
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
    }
}
