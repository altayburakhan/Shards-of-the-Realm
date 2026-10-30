using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Mimiğin görünüşü (yönlü karesi yok, sandık çizimi): koşarken kapağı tak tak açılıp kapanır ve zıplar; saldırı
    /// hazırlığında ağzı açık kalır, ısırınca kapanır.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class MimicJaw : MonoBehaviour
    {
        private const float ChompSeconds = 0.22f;
        private const float HopHeight = 0.12f;
        private const float BiteHoldSeconds = 0.15f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite closed;
        [SerializeField] private Sprite open;

        private EnemyController controller;
        private Rigidbody2D rigidBody;
        private float openUntil;
        private Vector3 rest;

        public bool IsOpen => body != null && body.sprite == open;

        public void Configure(SpriteRenderer renderer, Sprite closedSprite, Sprite openSprite)
        {
            body = renderer;
            closed = closedSprite;
            open = openSprite;
        }

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            rigidBody = GetComponent<Rigidbody2D>();
            if (body != null)
                rest = body.transform.localPosition;
        }

        private void OnEnable() => controller.AttackStarted += OnAttackStarted;

        private void OnDisable() => controller.AttackStarted -= OnAttackStarted;

        // Hazırlık boyunca ağız açık; ısırıktan sonra kısa bir an daha.
        private void OnAttackStarted(Vector2 direction, float windup) => openUntil = Time.time + windup + BiteHoldSeconds;

        private void LateUpdate()
        {
            if (body == null)
                return;
            var moving = rigidBody != null && rigidBody.linearVelocity.sqrMagnitude > 0.01f;
            var chomp = moving && Mathf.FloorToInt(Time.time / ChompSeconds) % 2 == 0;
            body.sprite = Time.time < openUntil || chomp ? open : closed;
            var hop = moving ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI / ChompSeconds)) * HopHeight : 0f;
            body.transform.localPosition = rest + new Vector3(0f, hop, 0f);
        }
    }
}
