using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Bir düşman türünün değerleri. Inspector'dan ayarlanır; kodda sabit değer tutulmaz.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Enemy Definition", fileName = "EnemyDefinition")]
    public class EnemyDefinition : ScriptableObject
    {
        public string id = "enemy";
        public string displayName = "Enemy";
        public Sprite sprite;

        [Header("Dayanıklılık")]
        public int maxHealth = 20;
        public float colliderRadius = 0.3f;

        [Header("Hareket")]
        public float moveSpeed = 2f;
        [Tooltip("Oyuncuyu bu mesafeden fark eder.")]
        public float aggroRange = 6f;

        [Header("Saldırı")]
        public int attackDamage = 8;
        public float attackRange = 0.9f;
        [Tooltip("Vurmadan önce hazırlanma süresi (oyuncunun kaçma fırsatı).")]
        public float attackWindup = 0.4f;
        public float attackRecovery = 0.4f;
        public float attackCooldown = 1f;
        public float attackKnockback = 5f;

        /// <summary>Anlamsız değerleri düzeltir (negatif can, sıfır menzil vb.).</summary>
        public void Validate()
        {
            maxHealth = Mathf.Max(1, maxHealth);
            colliderRadius = Mathf.Max(0.05f, colliderRadius);
            moveSpeed = Mathf.Max(0f, moveSpeed);
            attackRange = Mathf.Max(0.1f, attackRange);
            aggroRange = Mathf.Max(attackRange, aggroRange);
            attackDamage = Mathf.Max(0, attackDamage);
            attackWindup = Mathf.Max(0f, attackWindup);
            attackRecovery = Mathf.Max(0f, attackRecovery);
            attackCooldown = Mathf.Max(0f, attackCooldown);
            attackKnockback = Mathf.Max(0f, attackKnockback);
        }

        private void OnValidate() => Validate();
    }
}
