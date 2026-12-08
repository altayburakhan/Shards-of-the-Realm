using ShardsOfTheRealm.Core;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    public enum EnemyState
    {
        Idle,
        Chase,
        Windup,
        Recover,
        Dead,
    }

    /// <summary>
    /// Düşmanın kararları: bekle → kovala → hazırlan → vur → toparlan.
    /// Unity'den bağımsız; zaman, mesafe ve görüş dışarıdan verilir. Bekleyen düşman oyuncuyu ancak görürse fark eder
    /// (duvar arkasındakini görmez); bir kez fark edince görmese de kovalar (yalnızca çok uzaklaşınca bırakır).
    /// Avlanan düşman (Hunting) oyuncunun yerini hep bilir: görmeden, her mesafeden kovalar ve hiç bırakmaz.
    /// </summary>
    public class EnemyStateMachine
    {
        /// <summary>Oyuncu fark edilme mesafesinin bu katından uzaklaşırsa takip bırakılır.</summary>
        public const float LeashMultiplier = 1.5f;

        private readonly float aggroRange;
        private readonly float attackRange;
        private readonly float windup;
        private readonly float recovery;
        private readonly Cooldown attackTimer;
        private float stateEnteredAt;

        public EnemyStateMachine(float aggroRange, float attackRange, float windup, float recovery, float cooldown)
        {
            this.aggroRange = aggroRange;
            this.attackRange = attackRange;
            this.windup = windup;
            this.recovery = recovery;
            attackTimer = new Cooldown(cooldown);
        }

        public EnemyState State { get; private set; } = EnemyState.Idle;

        public bool WantsToMove => State == EnemyState.Chase;

        /// <summary>Hazırlık ve toparlanma sürelerinin çarpanı (saldırı yavaşlığı; 1 = normal).</summary>
        public float TimeMultiplier { get; set; } = 1f;

        /// <summary>
        /// Hedef saldırı menziline girince saldırıya hazırlanmadan önce bu kadar bekler (sn; telefonda MobileTuning). Menzilde
        /// kaldıkça bir kez işler; menzilden çıkınca yeniden başlar.
        /// </summary>
        public float EngageDelay { get; set; }

        private float inRangeSince = -1f;

        /// <summary>Oyuncunun yerini hep bilir (Tehlikeli Labirent).</summary>
        public bool Hunting { get; set; }

        /// <summary>
        /// Bir adım düşünür. Saldırı tam bu adımda isabet etmeliyse true döner.
        /// canSee: hedef görüşte mi (fark etmek için gerekir). canAttack: saldırı başlayabilir mi (ör. okçu duvara atmasın).
        /// </summary>
        public bool Tick(float now, float distanceToTarget, bool hasTarget, bool canSee = true, bool canAttack = true)
        {
            switch (State)
            {
                case EnemyState.Idle:
                    if (hasTarget && (IsHunting(now) || (canSee && distanceToTarget <= aggroRange)))
                        Enter(EnemyState.Chase, now);
                    break;

                case EnemyState.Chase:
                    if (!hasTarget || (!IsHunting(now) && distanceToTarget > aggroRange * LeashMultiplier))
                    {
                        inRangeSince = -1f;
                        Enter(EnemyState.Idle, now);
                    }
                    else if (distanceToTarget <= attackRange)
                    {
                        if (inRangeSince < 0f)
                            inRangeSince = now;
                        if (canAttack && now - inRangeSince >= EngageDelay && attackTimer.TryUse(now))
                            Enter(EnemyState.Windup, now);
                    }
                    else
                        inRangeSince = -1f;
                    break;

                case EnemyState.Windup:
                    if (now - stateEnteredAt >= windup * TimeMultiplier)
                    {
                        Enter(EnemyState.Recover, now);
                        return true;
                    }
                    break;

                case EnemyState.Recover:
                    if (now - stateEnteredAt >= recovery * TimeMultiplier)
                        Enter(hasTarget ? EnemyState.Chase : EnemyState.Idle, now);
                    break;
            }

            return false;
        }

        /// <summary>
        /// Bir şey (ör. vurulmak, savaş gürültüsü) dikkatini çekti: bekliyorsa kovalamaya başlar. seconds &gt; 0 ise o süre
        /// boyunca avlanır gibi davranır (görmeden, uzaktan da gelir, bırakmaz); süre dolunca normal menziline döner.
        /// </summary>
        public void Alert(float now, float seconds = 0f)
        {
            if (seconds > 0f)
                alertedUntil = System.Math.Max(alertedUntil, now + seconds);
            if (State == EnemyState.Idle)
                Enter(EnemyState.Chase, now);
        }

        private float alertedUntil = float.NegativeInfinity;

        /// <summary>Oyuncunun yerini şu an biliyor mu (Hunting ya da süreli uyarı)?</summary>
        public bool IsHunting(float now) => Hunting || now < alertedUntil;

        /// <summary>Sersemletilince hazırlanan saldırı iptal olur.</summary>
        public void Interrupt(float now)
        {
            if (State == EnemyState.Windup)
                Enter(EnemyState.Recover, now);
        }

        public void Kill() => State = EnemyState.Dead;

        /// <summary>Hazırlanıyorsa saldırının inmesine kalan süre (sn); hazırlanmıyorsa -1.</summary>
        public float WindupRemaining(float now) =>
            State == EnemyState.Windup ? System.Math.Max(0f, windup * TimeMultiplier - (now - stateEnteredAt)) : -1f;

        private void Enter(EnemyState state, float now)
        {
            State = state;
            stateEnteredAt = now;
        }
    }
}
