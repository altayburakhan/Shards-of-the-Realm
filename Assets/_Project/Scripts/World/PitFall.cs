using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Çukura düşüş: karakter kontrolü kesilir, çukurun ortasına kayarken küçülüp kaybolur, sonunda ölür.
    /// </summary>
    public class PitFall : MonoBehaviour
    {
        public const float Duration = 0.45f;

        private Vector3 pitCenter;
        private Vector3 from;
        private Vector3 startScale;
        private float startTime;
        private Health health;
        private bool finished;

        /// <summary>Düşüşün t (0..1) anındaki boyut çarpanı.</summary>
        public static float ScaleAt(float t) => 1f - Mathf.Clamp01(t);

        public static PitFall Begin(GameObject target, Vector3 center)
        {
            var fall = target.AddComponent<PitFall>();
            fall.pitCenter = new Vector3(center.x, center.y, target.transform.position.z);
            return fall;
        }

        private void Start()
        {
            from = transform.position;
            startScale = transform.localScale;
            startTime = Time.time;
            health = GetComponent<Health>();
            health.GrantInvulnerability(Duration + 1f);

            if (TryGetComponent(out Rigidbody2D body))
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }

            Disable<PlayerInputReader>();
            Disable<PlayerCombat>();
            Disable<PlayerDodge>();
            Disable<PlayerMovement>();
            Disable<EnemyController>();
        }

        private void Disable<T>() where T : Behaviour
        {
            if (TryGetComponent(out T behaviour))
                behaviour.enabled = false;
        }

        private void Update()
        {
            if (finished)
                return;

            var t = (Time.time - startTime) / Duration;
            transform.position = Vector3.Lerp(from, pitCenter, Mathf.Clamp01(t * 2f));
            transform.localScale = startScale * ScaleAt(t);
            if (t < 1f)
                return;

            finished = true;
            // Ölünce düşen parşömen çukurun içine değil, kenarına düşsün.
            transform.position = from;
            health.Kill();
        }
    }
}
