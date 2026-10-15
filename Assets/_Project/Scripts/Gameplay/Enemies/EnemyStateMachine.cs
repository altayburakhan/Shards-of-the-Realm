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
    /// Unity'den bağımsız; zaman ve mesafe dışarıdan verilir.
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

        /// <summary>Bir adım düşünür. Saldırı tam bu adımda isabet etmeliyse true döner.</summary>
        public bool Tick(float now, float distanceToTarget, bool hasTarget)
        {
            switch (State)
            {
                case EnemyState.Idle:
                    if (hasTarget && distanceToTarget <= aggroRange)
                        Enter(EnemyState.Chase, now);
                    break;

                case EnemyState.Chase:
                    if (!hasTarget || distanceToTarget > aggroRange * LeashMultiplier)
                        Enter(EnemyState.Idle, now);
                    else if (distanceToTarget <= attackRange && attackTimer.TryUse(now))
                        Enter(EnemyState.Windup, now);
                    break;

                case EnemyState.Windup:
                    if (now - stateEnteredAt >= windup)
                    {
                        Enter(EnemyState.Recover, now);
                        return true;
                    }
                    break;

                case EnemyState.Recover:
                    if (now - stateEnteredAt >= recovery)
                        Enter(hasTarget ? EnemyState.Chase : EnemyState.Idle, now);
                    break;
            }

            return false;
        }

        /// <summary>Sersemletilince hazırlanan saldırı iptal olur.</summary>
        public void Interrupt(float now)
        {
            if (State == EnemyState.Windup)
                Enter(EnemyState.Recover, now);
        }

        public void Kill() => State = EnemyState.Dead;

        private void Enter(EnemyState state, float now)
        {
            State = state;
            stateEnteredAt = now;
        }
    }
}
