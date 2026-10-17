using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Ölünce verilen bileşenleri kapatır, karakteri durdurur; istenirse bir süre sonra yok eder.
    /// destroyDelay &lt; 0 ise nesne sahnede kalır (oyuncu için).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DeathHandler : MonoBehaviour
    {
        [SerializeField] private Behaviour[] disableOnDeath = new Behaviour[0];
        [SerializeField] private float destroyDelay = -1f;
        [SerializeField] private Color corpseTint = new Color(0.4f, 0.4f, 0.4f, 0.8f);

        private Health health;

        public void Configure(float destroyAfterSeconds, params Behaviour[] behavioursToDisable)
        {
            destroyDelay = destroyAfterSeconds;
            disableOnDeath = behavioursToDisable;
        }

        private void Awake() => health = GetComponent<Health>();

        private void OnEnable() => health.Died += OnDied;

        private void OnDisable() => health.Died -= OnDied;

        private void OnDied()
        {
            foreach (var behaviour in disableOnDeath)
            {
                if (behaviour != null)
                    behaviour.enabled = false;
            }

            if (TryGetComponent(out Rigidbody2D body))
                body.linearVelocity = Vector2.zero;

            // Gövdeyle birlikte üstündeki parçalar (silah, kalkan) da solar.
            foreach (var sprite in GetComponentsInChildren<SpriteRenderer>())
                sprite.color = corpseTint;

            if (destroyDelay >= 0f)
            {
                foreach (var collider in GetComponentsInChildren<Collider2D>())
                    collider.enabled = false;
                Destroy(gameObject, destroyDelay);
            }
        }
    }
}
