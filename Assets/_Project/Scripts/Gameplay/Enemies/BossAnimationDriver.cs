using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss'un yönlü karelerini sürer: animatöre baktığı yönü bildirir; savurma ve yere vuruş uyarısı başlayınca saldırı
    /// klibini nişan yönünde oynatır (uyarı boyunca balta kalkık bekler, vuruş karesi saldırı indiğinde görünür). Hücumda koşu kareleri
    /// hızla oynar (SpriteFrameAnimator koşuyu gerçek hıza göre hızlandırır).
    /// </summary>
    [RequireComponent(typeof(BossController), typeof(SpriteFrameAnimator))]
    public class BossAnimationDriver : MonoBehaviour
    {
        [Tooltip("Saldırı kareleri; Facing8 sırasıyla yön başına eşit sayıda.")]
        [SerializeField] private Sprite[] attack = new Sprite[0];

        private BossController boss;
        private SpriteFrameAnimator animator;
        private Sprite[][] attackByDirection;

        public void Configure(Sprite[] attackFrames)
        {
            attack = attackFrames ?? new Sprite[0];
            attackByDirection = null;
        }

        private void Awake()
        {
            boss = GetComponent<BossController>();
            animator = GetComponent<SpriteFrameAnimator>();
        }

        private void OnEnable() => GetComponent<BossController>().TelegraphStarted += OnTelegraphStarted;

        private void OnDisable() => GetComponent<BossController>().TelegraphStarted -= OnTelegraphStarted;

        private void Update()
        {
            if (!animator.IsPlayingClip)
                animator.Direction = Facing8.FromVector(boss.Facing);
        }

        /// <summary>Savurma ve yere vuruşta saldırı klibini başlatır (hücum koşu karesiyle oynar).</summary>
        public void OnTelegraphStarted(BossAttack attackKind)
        {
            if (attackKind == BossAttack.Charge || attack.Length == 0)
                return;
            attackByDirection ??= Facing8.SliceAll(attack);
            var facing = Facing8.FromVector(boss.Aim);
            animator.Direction = facing;
            var seconds = boss.Pattern != null ? boss.Pattern.CurrentTelegraphSeconds : 0f;
            animator.PlayOnce(attack.Length >= Facing8.Count ? attackByDirection[facing] : attack,
                EnemyAnimationDriver.AttackFps, EnemyAnimationDriver.HoldSeconds(seconds));
        }
    }
}
