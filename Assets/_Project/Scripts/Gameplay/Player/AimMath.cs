using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Nişan ve kılıç savurma hesapları (fareye doğru saldırı, yay çizen savurma).
    /// </summary>
    public static class AimMath
    {
        private const float Epsilon = 0.0001f;

        /// <summary>from'dan target'a birim yön; çok yakınsa fallback.</summary>
        public static Vector2 DirectionTo(Vector2 from, Vector2 target, Vector2 fallback)
        {
            var delta = target - from;
            return delta.sqrMagnitude < Epsilon ? fallback : delta.normalized;
        }

        /// <summary>Yönün açısı (derece, +x = 0, saat yönünün tersi pozitif).</summary>
        public static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        public static Vector2 FromAngle(float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        /// <summary>
        /// Savurma sırasında kılıcın açısı: nişanın bir yanından (+yarım yay) öbür yanına (-yarım yay) süpürür.
        /// t: 0 (başlangıç) .. 1 (bitiş).
        /// </summary>
        public static float SwingAngle(float aimAngle, float arcDegrees, float t, bool clockwise = true) =>
            clockwise
                ? aimAngle + arcDegrees * 0.5f - arcDegrees * Mathf.Clamp01(t)
                : aimAngle - arcDegrees * 0.5f + arcDegrees * Mathf.Clamp01(t);

        /// <summary>
        /// Kılıcın fromT'den toT'ye süpürdüğü yolda bakılacak ilerleme noktaları (fromT hariç, toT dahil).
        /// Kare atlaması kılıcın düşmanın üstünden "ışınlanmasına" yol açmasın diye adımlar en fazla maxStepDegrees.
        /// </summary>
        public static void SweepSamples(float fromT, float toT, float arcDegrees, float maxStepDegrees, System.Collections.Generic.List<float> results)
        {
            results.Clear();
            fromT = Mathf.Clamp01(fromT);
            toT = Mathf.Clamp01(toT);
            if (toT <= fromT)
                return;

            var steps = Mathf.Max(1, Mathf.CeilToInt(arcDegrees * (toT - fromT) / Mathf.Max(1f, maxStepDegrees)));
            for (var i = 1; i <= steps; i++)
                results.Add(Mathf.Lerp(fromT, toT, (float)i / steps));
        }
    }
}
