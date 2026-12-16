using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    public static class StaggerMath
    {
        /// <summary>Savrulma hızı, süre boyunca doğrusal olarak sıfıra iner.</summary>
        public static Vector2 VelocityAt(Vector2 push, float elapsed, float pushDuration)
        {
            if (pushDuration <= 0f || elapsed < 0f || elapsed >= pushDuration)
                return Vector2.zero;

            return push * (1f - elapsed / pushDuration);
        }

        /// <summary>Savrulmada gidilen toplam yol: hız doğrusal azaldığı için hız × süre / 2.</summary>
        public static float Distance(float pushSpeed, float pushDuration) =>
            Mathf.Max(0f, pushSpeed) * Mathf.Max(0f, pushDuration) * 0.5f;
    }

    /// <summary>
    /// Geri savrulma ve sersemleme. Aktifken hareket bileşenleri hızı kendileri belirlemez.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Stagger : MonoBehaviour
    {
        private Rigidbody2D body;
        private Vector2 push;
        private float startTime;
        private float pushDuration;
        private float endTime = float.NegativeInfinity;
        private float stunUntil = float.NegativeInfinity;

        public bool IsStaggered => Time.time < endTime;

        /// <summary>Sersemleme sürüyor mu (stunSeconds > 0 ile verilen); yalnızca geri itilmede false.</summary>
        public bool IsStunned => Time.time < stunUntil;

        /// <summary>Sersemlemenin kalan süresi (sn).</summary>
        public float StunRemaining => Mathf.Max(0f, stunUntil - Time.time);

        /// <summary>Yalnız itme (sersemletmesiz) yok sayılır: telefonda oyuncu (SHA-245).</summary>
        public bool IgnoresPush { get; set; }

        public void Apply(Vector2 pushVelocity, float pushSeconds, float stunSeconds = 0f)
        {
            if (IgnoresPush && stunSeconds <= 0f)
                return;
            if (stunSeconds > 0f)
                stunSeconds *= StatusDuration.Scale(this, StatusKind.Stun);
            push = pushVelocity;
            startTime = Time.time;
            pushDuration = Mathf.Max(0f, pushSeconds);
            endTime = Mathf.Max(endTime, startTime + pushDuration + Mathf.Max(0f, stunSeconds));
            if (stunSeconds > 0f)
                stunUntil = Mathf.Max(stunUntil, endTime);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate()
        {
            if (IsStaggered)
                body.linearVelocity = StaggerMath.VelocityAt(push, Time.time - startTime, pushDuration);
        }
    }
}
