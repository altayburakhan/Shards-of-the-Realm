using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Balçık: 8 yönlü kareleri varsa (SpriteFrameAnimator) zıplaması ve saldırısı karelerde; yoksa (tek çizim) yürürken
    /// kodla zıplar, yere inişte ezilip yukarıda uzar, saldırı hazırlığında şişer.
    /// splitPrefab doluysa (büyük balçık) ölünce yerinde SplitCount küçük balçığa bölünür; küçükler iki yana savrulur
    /// ve hemen kovalar; çıktıktan sonra SplitGraceSeconds hasar almazlar. Bölünenler bölümün düşman sayısına katılmaz.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemySlime : MonoBehaviour
    {
        public const int SplitCount = 2;
        public const float SplitSpread = 0.45f;
        /// <summary>Küçük balçıklar çıktıktan sonra bu kadar hasar almaz: büyüğü öldüren vuruş / patlama onları da vurmasın.</summary>
        public const float SplitGraceSeconds = 0.15f;
        private const float HopSeconds = 0.35f;
        private const float HopHeight = 0.1f;
        private const float Squash = 0.18f;

        [SerializeField] private GameObject splitPrefab;

        /// <summary>Bölünmeyle çıkan her küçük balçık (meydan okuma dalgası onları da sayar).</summary>
        public event System.Action<GameObject> Spawned;
        [SerializeField] private SpriteRenderer body;

        private EnemyController controller;
        private Health health;
        private Rigidbody2D rigidBody;
        private Vector3 rest;
        private Vector3 restScale = Vector3.one;
        private bool animated;

        public GameObject SplitPrefab => splitPrefab;

        public void Configure(GameObject split, SpriteRenderer renderer)
        {
            splitPrefab = split;
            body = renderer;
        }

        private Health OwnHealth => health != null ? health : health = GetComponent<Health>();
        private EnemyController Controller => controller != null ? controller : controller = GetComponent<EnemyController>();

        private void Awake()
        {
            rigidBody = GetComponent<Rigidbody2D>();
            animated = GetComponent<Animation.SpriteFrameAnimator>() != null;
            if (body != null)
            {
                rest = body.transform.localPosition;
                restScale = body.transform.localScale;
            }
        }

        private void OnEnable()
        {
            if (OwnHealth != null)
                OwnHealth.Died += OnDied;
        }

        private void OnDisable()
        {
            if (OwnHealth != null)
                OwnHealth.Died -= OnDied;
        }

        /// <summary>Yerinde küçük balçıklara bölünür (splitPrefab yoksa bölünmez); kaç tane çıktı?</summary>
        public int Split()
        {
            if (splitPrefab == null)
                return 0;
            var center = (Vector2)transform.position;
            for (var i = 0; i < SplitCount; i++)
            {
                var side = i % 2 == 0 ? Vector2.left : Vector2.right;
                var at = center + side * SplitSpread;
                if (Physics2D.OverlapCircle(at, 0.15f) != null)
                    at = center;
                var child = Instantiate(splitPrefab, at, Quaternion.identity, transform.parent);
                child.SetActive(true);
                if (child.TryGetComponent(out Health childHealth))
                    childHealth.GrantInvulnerability(SplitGraceSeconds);
                if (child.TryGetComponent(out EnemyController brain))
                {
                    brain.Navigation = Controller.Navigation;
                    brain.Hunt();
                }
                Spawned?.Invoke(child);
            }
            return SplitCount;
        }

        private void OnDied() => Split();

        // Zıplama: havadayken uzar, yere inince ezilir; hazırlıkta (saldırıdan önce) şişer.
        private void LateUpdate()
        {
            if (animated || body == null || OwnHealth == null || OwnHealth.IsDead)
                return;
            var moving = rigidBody != null && rigidBody.linearVelocity.sqrMagnitude > 0.01f;
            var phase = moving ? Mathf.Repeat(Time.time / HopSeconds, 1f) : 0f;
            var height = Mathf.Sin(phase * Mathf.PI);
            var stretch = moving ? (height - 0.5f) * 2f * Squash : 0f;
            if (Controller.State == EnemyState.Windup)
                stretch = -Squash;
            body.transform.localPosition = rest + new Vector3(0f, height * HopHeight, 0f);
            body.transform.localScale = new Vector3(restScale.x * (1f - stretch), restScale.y * (1f + stretch), restScale.z);
        }
    }
}
