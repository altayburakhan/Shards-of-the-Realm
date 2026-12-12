using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Telefonda kendiliğinden vurulan eşyalar (fıçı, küp, vazo...): BreakableProp kendini burada kaydeder. Saldırı
    /// tuşu olmadığı için yakında düşman yoksa oyuncu bunlara kendiliğinden vurur (PlayerInputReader).
    /// Kılıçla kırılabilen tuzaklar da (IBreakable) ayrıca kaydedilir: Meteorit Kılıcı takılıyken onlara da vurulur (SHA-213).
    /// </summary>
    public static class AutoTargetProps
    {
        private static readonly List<Health> Props = new List<Health>();
        private static readonly List<Component> Traps = new List<Component>();

        public static int Count => Props.Count;

        public static void Register(Health prop)
        {
            if (prop != null && !Props.Contains(prop))
                Props.Add(prop);
        }

        public static void Unregister(Health prop) => Props.Remove(prop);

        /// <summary>Kılıçla kırılabilen tuzak (bileşeni IBreakable olmalı).</summary>
        public static void RegisterTrap(Component trap)
        {
            if (trap is IBreakable && !Traps.Contains(trap))
                Traps.Add(trap);
        }

        public static void UnregisterTrap(Component trap) => Traps.Remove(trap);

        /// <summary>Menzildeki ve görüşteki en yakın kırılmamış tuzağa yön ve uzaklık (yoksa null).</summary>
        public static Vector2? NearestTrap(Vector2 from, float range, out float distance)
        {
            distance = float.PositiveInfinity;
            Component best = null;
            var bestSquared = range * range;
            for (var i = Traps.Count - 1; i >= 0; i--)
            {
                var trap = Traps[i];
                if (trap == null || !(trap is IBreakable breakable) || breakable.IsBroken ||
                    !trap.gameObject.activeInHierarchy)
                {
                    Traps.RemoveAt(i);
                    continue;
                }
                var squared = ((Vector2)trap.transform.position - from).sqrMagnitude;
                if (squared > bestSquared || squared < 0.0001f)
                    continue;
                if (!LineOfSight.IsClear(from, trap.transform.position, trap.transform))
                    continue;
                best = trap;
                bestSquared = squared;
            }
            if (best == null)
                return null;
            distance = Mathf.Sqrt(bestSquared);
            return ((Vector2)best.transform.position - from).normalized;
        }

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
