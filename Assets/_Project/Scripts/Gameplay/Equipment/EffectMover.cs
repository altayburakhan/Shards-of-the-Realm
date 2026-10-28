using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>Bir efekti (ör. Anka) sabit hızla düz bir hatta taşır, süresi bitince siler.</summary>
    public class EffectMover : MonoBehaviour
    {
        private Vector2 velocity;
        private float until;

        public static EffectMover Launch(GameObject target, Vector2 velocity, float seconds)
        {
            var mover = target.AddComponent<EffectMover>();
            mover.velocity = velocity;
            mover.until = Time.time + Mathf.Max(0.01f, seconds);
            return mover;
        }

        private void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
            if (Time.time >= until)
                Destroy(gameObject);
        }
    }
}
