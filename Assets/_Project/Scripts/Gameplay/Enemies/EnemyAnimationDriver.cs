using ShardsOfTheRealm.Gameplay.Animation;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Düşmanın yönlü karelerini sürer: animatöre baktığı yönü (8 yön) bildirir; saldırı hazırlığı başlayınca saldırı
    /// klibini o yönde bir kez oynatır. Hazırlıkta ilk kare (silah kalkık) bekler, savurma AttackFps ile hızlı akar;
    /// vuruş karesi (StrikeFrame) tam hazırlık bitip saldırı indiğinde görünür. Bekleme/koşu SpriteFrameAnimator'dadır.
    /// </summary>
    [RequireComponent(typeof(EnemyController), typeof(SpriteFrameAnimator))]
    public class EnemyAnimationDriver : MonoBehaviour
    {
        /// <summary>Saldırı klibinde vuruşun indiği kare (4 karelik klipte: kaldır, savur, vur, toparlan).</summary>
        public const int StrikeFrame = 2;
        /// <summary>Savurmanın hızı (kare/sn).</summary>
        public const float AttackFps = 12f;

        [Tooltip("Saldırı kareleri; Facing8 sırasıyla yön başına eşit sayıda.")]
        [SerializeField] private Sprite[] attack = new Sprite[0];

        private EnemyController controller;
        private SpriteFrameAnimator animator;
        private Sprite[][] attackByDirection;

        public void Configure(Sprite[] attackFrames)
        {
            attack = attackFrames ?? new Sprite[0];
            attackByDirection = null;
        }

        /// <summary>İlk karenin bekleyeceği süre: vuruş karesi hazırlık bitince görünsün (hazırlık kısaysa beklemez).</summary>
        public static float HoldSeconds(float windupSeconds) => HoldSeconds(windupSeconds, StrikeFrame);

        /// <summary>Vuruş karesi (strikeFrame) tam hazırlık bitince görünsün diye beklenecek süre.</summary>
        public static float HoldSeconds(float windupSeconds, int strikeFrame) =>
            HoldSeconds(windupSeconds, strikeFrame, AttackFps);

        /// <summary>Klip fps kare/sn ile oynuyorsa vuruş karesi tam hazırlık bitince görünsün diye beklenecek süre.</summary>
        public static float HoldSeconds(float windupSeconds, int strikeFrame, float fps) =>
            Mathf.Max(0f, windupSeconds - strikeFrame / fps);

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            animator = GetComponent<SpriteFrameAnimator>();
        }

        private void OnEnable() => GetComponent<EnemyController>().AttackStarted += OnAttackStarted;

        private void OnDisable() => GetComponent<EnemyController>().AttackStarted -= OnAttackStarted;

        private void Update()
        {
            if (!animator.IsPlayingClip)
                animator.Direction = Facing8.FromVector(controller.Facing);
        }

        /// <summary>Saldırı klibini yönünde başlatır (AttackStarted; testlerde elle çağrılabilir).</summary>
        public void OnAttackStarted(Vector2 direction, float windupSeconds)
        {
            if (attack.Length == 0)
                return;
            if (animator == null)
                animator = GetComponent<SpriteFrameAnimator>();
            attackByDirection ??= Facing8.SliceAll(attack);
            var facing = Facing8.FromVector(direction);
            animator.Direction = facing;
            animator.PlayOnce(attack.Length >= Facing8.Count ? attackByDirection[facing] : attack, AttackFps,
                HoldSeconds(windupSeconds));
        }
    }
}
