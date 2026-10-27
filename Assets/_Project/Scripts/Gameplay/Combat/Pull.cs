using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Çekilme (Hiçlik takımı): süre boyunca canlı bir noktaya doğru sabit hızla kayar, noktaya stop kadar yaklaşınca durur
    /// (yürümesi sürer, çekim onu yener). Sersemleyemeyen (Stagger'ı olmayan, ör. boss) çekilmez. Yenisi eskisinin yerine geçer.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Pull : MonoBehaviour
    {
        private Vector2 point;
        private float speed;
        private float stopDistance;
        private float until = float.NegativeInfinity;
        private Rigidbody2D body;

        public bool IsPulled => Time.time < until;
        public Vector2 Point => point;

        /// <summary>Canlıyı seconds boyunca point'e doğru speed (birim/sn) ile çeker; çekilemiyorsa null.</summary>
        public static Pull Apply(Health target, Vector2 point, float seconds, float speed, float stopDistance = 0.6f)
        {
            if (target == null || target.IsDead || seconds <= 0f || speed <= 0f || !target.TryGetComponent(out Stagger _))
                return null;
            var pull = target.TryGetComponent(out Pull existing) ? existing : target.gameObject.AddComponent<Pull>();
            pull.point = point;
            pull.speed = speed;
            pull.stopDistance = Mathf.Max(0f, stopDistance);
            pull.until = Time.time + seconds;
            return pull;
        }

        /// <summary>Bir adım çeker (FixedUpdate'ten; testlerde elle çağrılabilir).</summary>
        public void Step(float deltaTime)
        {
            if (!IsPulled)
                return;
            if (body == null)
                body = GetComponent<Rigidbody2D>();
            var position = body != null ? body.position : (Vector2)transform.position;
            var toPoint = point - position;
            var distance = toPoint.magnitude;
            if (distance <= stopDistance)
                return;
            var next = position + toPoint / distance * Mathf.Min(speed * deltaTime, distance - stopDistance);
            if (body != null)
                body.position = next;
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);
    }
}
