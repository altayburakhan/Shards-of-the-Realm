using System;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    public enum BossAttack
    {
        Slash,
        Slam,
        Charge,
    }

    public enum BossState
    {
        Chase,
        Telegraph,
        Charging,
        Recover,
        Stunned,
        Dead,
    }

    public enum BossEvent
    {
        None,
        TelegraphStarted,
        /// <summary>Kılıç ya da yere vuruş şimdi iner.</summary>
        Strike,
        ChargeStarted,
    }

    /// <summary>
    /// Boss'un ayarları. Phase 2'de (can yarının altında) uyarı ve toparlanma süreleri enragedTimeScale ile kısalır
    /// (enragedSeconds verilmişse o süreye iner).
    /// </summary>
    [Serializable]
    public class BossTuning
    {
        public float slashReach = 2.2f;
        public float slamReach = 2.6f;
        public float slashTelegraph = 0.65f;
        public float slamTelegraph = 0.9f;
        public float chargeTelegraph = 0.75f;
        public float chargeMaxSeconds = 0.9f;
        public float recoverSeconds = 0.8f;
        public float stunSeconds = 1.2f;
        /// <summary>Kapalıysa duvara çarpan hücum sersemletmez, normal toparlanır (ör. Deli Asker öfkesizken).</summary>
        public bool stunOnWall = true;
        /// <summary>0'dan büyükse hücum için oyuncu en fazla bu kadar uzakta olmalı (yoksa her mesafeden hücum eder).</summary>
        public float chargeReach;
        /// <summary>Sırası gelen saldırı için bu kadar kovaladıysa hücuma geçer (oyuncu kaçıyorsa); 0: hiç geçmez, kovalamaya devam eder.</summary>
        public float maxChaseSeconds = 3f;
        public float enragedTimeScale = 0.7f;
        /// <summary>0'dan büyükse öfkede uyarı ve toparlanma en fazla bu kadar sürer (enragedTimeScale yerine).</summary>
        public float enragedSeconds;
        /// <summary>0'dan büyükse öfkede her hücumdan sonra (duvara çarpmasa da) bu kadar sersemler.</summary>
        public float enragedChargeStunSeconds;
        /// <summary>Açıksa saldırı sırası sabit değil, her seferinde rastgele seçilir (ör. Deli Asker).</summary>
        public bool randomOrder;

        public float TelegraphOf(BossAttack attack) => attack switch
        {
            BossAttack.Slash => slashTelegraph,
            BossAttack.Slam => slamTelegraph,
            _ => chargeTelegraph,
        };
    }

    /// <summary>
    /// Boss beyni (Unity'den bağımsız): kovala → uyar (telegraph) → saldır → toparlan döngüsü.
    /// Saldırı sırası sabittir (Kılıç, Yere Vuruş, Hücum) ya da randomOrder açıksa her saldırıdan sonra rastgele seçilir. Kılıç ve Yere Vuruş için oyuncu menzilde olmalı;
    /// oyuncu uzun süre kaçarsa sıradaki saldırı yerine Hücum yapılır. Hücum duvara çarparsa boss sersemler.
    /// </summary>
    public class BossPattern
    {
        public static readonly BossAttack[] Rotation = { BossAttack.Slash, BossAttack.Slam, BossAttack.Charge };

        private readonly BossTuning tuning;
        private readonly Random random;
        private BossAttack nextAttack;
        private float stateEndsAt;
        private float chaseStartedAt;

        /// <param name="seed">Rastgele sıra için tohum (0: her seferinde farklı).</param>
        public BossPattern(BossTuning tuning, float now = 0f, int seed = 0)
        {
            this.tuning = tuning ?? new BossTuning();
            chaseStartedAt = now;
            random = seed == 0 ? new Random() : new Random(seed);
            nextAttack = this.tuning.randomOrder ? RandomAttack() : Rotation[0];
        }

        public BossState State { get; private set; } = BossState.Chase;
        public BossAttack CurrentAttack { get; private set; }
        public BossAttack NextAttack => nextAttack;
        public bool IsEnraged { get; private set; }

        /// <summary>Şu anki uyarının toplam süresi (görselin dolma hızı için).</summary>
        public float CurrentTelegraphSeconds => Scaled(tuning.TelegraphOf(CurrentAttack));

        public bool WantsToMove => State == BossState.Chase;

        public void Enrage() => IsEnraged = true;

        public void Kill() => State = BossState.Dead;

        public BossEvent Tick(float now, float distanceToTarget, bool hasTarget)
        {
            switch (State)
            {
                case BossState.Chase:
                    if (!hasTarget)
                    {
                        chaseStartedAt = now;
                        return BossEvent.None;
                    }
                    if (InReach(NextAttack, distanceToTarget))
                        return BeginTelegraph(NextAttack, now);
                    if (tuning.maxChaseSeconds > 0f && now - chaseStartedAt >= tuning.maxChaseSeconds)
                        return BeginTelegraph(BossAttack.Charge, now);
                    return BossEvent.None;

                case BossState.Telegraph:
                    if (now < stateEndsAt)
                        return BossEvent.None;
                    if (CurrentAttack == BossAttack.Charge)
                    {
                        State = BossState.Charging;
                        stateEndsAt = now + tuning.chargeMaxSeconds;
                        return BossEvent.ChargeStarted;
                    }
                    Enter(BossState.Recover, now + Scaled(tuning.recoverSeconds));
                    return BossEvent.Strike;

                case BossState.Charging:
                    if (now >= stateEndsAt)
                        EndCharge(now, hitWall: false);
                    return BossEvent.None;

                case BossState.Recover:
                case BossState.Stunned:
                    if (now >= stateEndsAt)
                    {
                        State = BossState.Chase;
                        chaseStartedAt = now;
                    }
                    return BossEvent.None;

                default:
                    return BossEvent.None;
            }
        }

        /// <summary>
        /// Hücum bitti: duvara çarptıysa sersemler (oyuncuya vurma fırsatı; stunOnWall kapalıysa sersemlemez), yoksa normal toparlanır.
        /// Öfkede enragedChargeStunSeconds verilmişse her hücumdan sonra o kadar sersemler.
        /// </summary>
        public void EndCharge(float now, bool hitWall)
        {
            if (State != BossState.Charging)
                return;
            if (IsEnraged && tuning.enragedChargeStunSeconds > 0f)
                Enter(BossState.Stunned, now + tuning.enragedChargeStunSeconds);
            else if (hitWall && tuning.stunOnWall)
                Enter(BossState.Stunned, now + tuning.stunSeconds);
            else
                Enter(BossState.Recover, now + Scaled(tuning.recoverSeconds));
        }

        private bool InReach(BossAttack attack, float distance) => attack switch
        {
            BossAttack.Slash => distance <= tuning.slashReach,
            BossAttack.Slam => distance <= tuning.slamReach,
            _ => tuning.chargeReach <= 0f || distance <= tuning.chargeReach,
        };

        private BossEvent BeginTelegraph(BossAttack attack, float now)
        {
            CurrentAttack = attack;
            // Sıra, yapılan saldırıdan sonrakine geçer (kaçış hücumu da sırayı ilerletir).
            nextAttack = tuning.randomOrder
                ? RandomAttack()
                : Rotation[(Array.IndexOf(Rotation, attack) + 1) % Rotation.Length];
            Enter(BossState.Telegraph, now + Scaled(tuning.TelegraphOf(attack)));
            return BossEvent.TelegraphStarted;
        }

        private BossAttack RandomAttack() => Rotation[random.Next(Rotation.Length)];

        private void Enter(BossState state, float endsAt)
        {
            State = state;
            stateEndsAt = endsAt;
        }

        private float Scaled(float seconds)
        {
            if (!IsEnraged)
                return seconds;
            return tuning.enragedSeconds > 0f ? Math.Min(seconds, tuning.enragedSeconds) : seconds * tuning.enragedTimeScale;
        }
    }
}
