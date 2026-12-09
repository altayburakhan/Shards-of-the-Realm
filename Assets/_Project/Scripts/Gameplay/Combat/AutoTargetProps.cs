using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Telefonda kendiliğinden vurulan eşyalar (fıçı, küp, vazo...): BreakableProp kendini burada kaydeder. Saldırı
    /// tuşu olmadığı için yakında düşman yoksa oyuncu bunlara kendiliğinden vurur (PlayerInputReader).
    /// </summary>
    public static class AutoTargetProps
    {
        private static readonly List<Health> Props = new List<Health>();

        public static int Count => Props.Count;

        public static void Register(Health prop)
        {
            if (prop != null && !Props.Contains(prop))
                Props.Add(prop);
        }

        public static void Unregister(Health prop) => Props.Remove(prop);

        /// <summary>Menzildeki ve görüşteki en yakın kırılmamış eşyaya yön ve uzaklık (yoksa null).</summary>
        public static Vector2? Nearest(Vector2 from, float range, out float distance)
        {
            distance = float.PositiveInfinity;
            Health best = null;
            var bestSquared = range * range;
            for (var i = Props.Count - 1; i >= 0; i--)
            {
                var prop = Props[i];
                if (prop == null || prop.IsDead || !prop.isActiveAndEnabled)
                {
                    Props.RemoveAt(i);
                    continue;
                }
                var squared = ((Vector2)prop.transform.position - from).sqrMagnitude;
                if (squared > bestSquared || squared < 0.0001f)
                    continue;
                if (!LineOfSight.IsClear(from, prop.transform.position, prop.transform))
                    continue;
                best = prop;
                bestSquared = squared;
            }
            if (best == null)
                return null;
            distance = Mathf.Sqrt(bestSquared);
            return ((Vector2)best.transform.position - from).normalized;
        }
    }
}
