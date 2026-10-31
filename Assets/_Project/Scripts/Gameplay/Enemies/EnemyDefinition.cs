using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>Düşmanın türleri (Dusman_Listesi.txt "Tür"): eşyaların ve yükseltmelerin hedef alabileceği gruplar.</summary>
    [System.Flags]
    public enum EnemyTags
    {
        None = 0,
        Living = 1 << 0,
        Goblin = 1 << 1,
        Undead = 1 << 2,
        Animal = 1 << 3,
        Flying = 1 << 4,
        Ranged = 1 << 5,
    }

    /// <summary>
    /// Bir düşman türünün değerleri. Inspector'dan ayarlanır; kodda sabit değer tutulmaz.
    /// </summary>
    [CreateAssetMenu(menuName = "Shards/Enemy Definition", fileName = "EnemyDefinition")]
    public class EnemyDefinition : ScriptableObject
    {
        public string id = "enemy";
        public string displayName = "Enemy";
        public Sprite sprite;
        [Tooltip("Gövde rengi: aynı çizimi kullanan türleri ayırır (ör. bombacı goblin kırmızımsı).")]
        public Color tint = Color.white;

        [Tooltip("Türleri: Canlı, Goblin, Ölümsüz, Hayvan, Uçan, Menzilli.")]
        public EnemyTags tags;

        [Header("Ortaya çıkış")]
        [Tooltip("Bu bölümden (1'den sayılır) itibaren çıkar. Açılan türler arasında en son açılan en az çıkar (EnemyRoster).")]
        public int firstRoom = 1;

        [Header("Dayanıklılık")]
        public int maxHealth = 20;
        public float colliderRadius = 0.3f;

        [Header("Hareket")]
        public float moveSpeed = 2f;
        [Tooltip("Uçar: çukurlara düşmez (ör. yarasa).")]
        public bool flying;
        [Tooltip("Ölümsüz (iskeletler): Kutsal takımının etkileri bunlara işler.")]
        public bool undead;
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

        [Header("Uzaktan saldırı")]
        [Tooltip("Açıksa vuruş yerine attackRange'ten ok atar ve oyuncuya bundan fazla yaklaşmaz.")]
        public bool ranged;
        [Tooltip("Ok (Projectile bileşenli prefab). Boşsa uzaktan saldırı yapılmaz.")]
        public GameObject projectile;
        public float projectileSpeed = 7f;

        [Header("Zehir")]
        [Tooltip("Vuruşu bu kadar saniye zehirler (0: zehirlemez, ör. yarasa ısırığı).")]
        public float poisonSeconds;
        [Tooltip("Zehrin her tikte verdiği hasar.")]
        public int poisonDamage = 2;
        [Tooltip("Zehir tikleri arası süre.")]
        public float poisonTickSeconds = 0.5f;

        [Header("Tanıtım (ilk karşılaşmada çıkan pencere)")]
        [Tooltip("Ne yapar; boşsa tanıtım penceresi çıkmaz (ör. küçük balçık).")]
        [TextArea(2, 5)] public string encounterText;
        [Tooltip("Nasıl yenilir (pencerede ayrı renkte).")]
        [TextArea(1, 3)] public string encounterTip;

        [Header("Ses")]
        [Tooltip("Hasar alınca çıkardığı ses (goblin cırlaması gibi; genel inleme EnemyHurt).")]
        public SfxId hurtSound = SfxId.EnemyHurt;
        [Tooltip("Ölünce çıkardığı ses.")]
        public SfxId deathSound = SfxId.EnemyDeath;

        public bool Has(EnemyTags tag) => tag != EnemyTags.None && (tags & tag) == tag;

        /// <summary>Anlamsız değerleri düzeltir (negatif can, sıfır menzil vb.).</summary>
        public void Validate()
        {
            firstRoom = Mathf.Max(1, firstRoom);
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
            projectileSpeed = Mathf.Max(0.1f, projectileSpeed);
            poisonSeconds = Mathf.Max(0f, poisonSeconds);
            poisonDamage = Mathf.Max(0, poisonDamage);
            poisonTickSeconds = Mathf.Max(0.05f, poisonTickSeconds);
        }

        private void OnValidate() => Validate();
    }
}
