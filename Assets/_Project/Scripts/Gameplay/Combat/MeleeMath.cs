using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Yakın dövüş ve blok için geometri hesapları.
    /// </summary>
    public static class MeleeMath
    {
        private const float Epsilon = 0.0001f;

        /// <summary>Hedef, saldırının menzilinde ve bakılan yöndeki yay içinde mi?</summary>
        public static bool IsInArc(Vector2 origin, Vector2 facing, Vector2 target, float range, float arcDegrees)
        {
            var toTarget = target - origin;
            var distanceSq = toTarget.sqrMagnitude;

            if (distanceSq > range * range)
                return false;
            if (distanceSq < Epsilon || facing.sqrMagnitude < Epsilon)
                return true;

            return Vector2.Angle(facing, toTarget) <= arcDegrees * 0.5f;
        }

        /// <summary>
        /// Vuruş savunanın önünden mi geliyor? hitDirection saldırandan savunana doğrudur,
        /// bu yüzden savunan saldırana bakıyorsa facing ile -hitDirection aynı yöndedir.
        /// </summary>
        public static bool IsFrontal(Vector2 facing, Vector2 hitDirection, float arcDegrees)
        {
            if (hitDirection.sqrMagnitude < Epsilon || facing.sqrMagnitude < Epsilon)
                return true;

            return Vector2.Angle(facing, -hitDirection) <= arcDegrees * 0.5f;
        }

        /// <summary>Önden gelen vuruşun hasarını ve savurmasını reduction oranında azaltır.</summary>
        public static DamageInfo ApplyBlock(DamageInfo hit, Vector2 facing, float reduction, float arcDegrees)
        {
            if (!IsFrontal(facing, hit.Direction, arcDegrees))
                return hit;

            var keep = 1f - Mathf.Clamp01(reduction);
            return hit.With(Mathf.RoundToInt(hit.Amount * keep), hit.Knockback * keep);
        }
    }
}
