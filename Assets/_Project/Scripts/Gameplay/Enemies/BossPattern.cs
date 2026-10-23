using System;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    public enum BossAttack
    {
        Slash,
        Slam,
        Charge,
        /// <summary>Kendi etrafında dönerek kovalar, çevresine aralıklarla vurur.</summary>
        Spin,
        /// <summary>Ayağını yere vurur; önündeki geniş sütun boyunca yer dalga dalga sarsılır.</summary>
        Stomp,
    }

    public enum BossState
    {
        Chase,
        Telegraph,
        Charging,
        Spinning,
        Stomping,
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
        /// <summary>Dönmenin bir darbesi ya da yer sarsıntısının bir dalgası şimdi iner (PulseIndex: kaçıncı, 0'dan).</summary>
        Pulse,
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
        /// <summary>0'dan büyükse her hücumdan sonra (duvara çarpmasa da) duraksama yerine bu kadar sersemler (ör. Dev Minotor).</summary>
        public float chargeStunSeconds;
        /// <summary>Açıksa saldırı sırası sabit değil, her seferinde rastgele seçilir (ör. Deli Asker).</summary>
        public bool randomOrder;
        /// <summary>Sıradaki/rastgele seçilen saldırılar (boşsa Kılıç, Yere Vuruş, Hücum).</summary>
        public BossAttack[] specials = new BossAttack[0];

        /// <summary>
        /// Açıksa kılıç (Slash) normal vuruştur: oyuncu menzildeyse hazırlık (slashTelegraph; yerde koni uyarı alanı)
        /// + basicRecoverSeconds aralığıyla sürekli vurur;
        /// specials'tan biri ise specialCooldown dolunca yapılır ve ardından recoverSeconds duraksar (ör. Dev Minotor).
        /// </summary>
        public bool slashIsBasic;
        public float basicRecoverSeconds = 0.4f;
        /// <summary>Özel saldırının duraksaması bittikten sonra sıradaki özel saldırıya kadar geçen süre (arada normal vuruş).</summary>
        public float specialCooldown = 3f;

        public float spinTelegraph = 1.5f;
        public float spinSeconds = 4f;
        public float spinTickSeconds = 0.5f;
        public float spinRadius = 2f;
        /// <summary>0'dan büyükse dönme bitince başı döner: duraksama yerine bu kadar sersemler (ör. Dev Minotor).</summary>
        public float spinStunSeconds;

        public float stompTelegraph = 1.5f;
        public int stompWaves = 4;
        public float stompWaveSeconds = 0.5f;
        public float stompLength = 8f;
        public float stompWidth = 2.5f;
        /// <summary>
        /// 0'dan büyükse sarsıntının her dalgası boss'tan uzağa bu hızla (birim/sn) ilerler ve yalnızca önünün geçtiği
        /// yere vurur (dalga dalga); 0: dalga bütün sütuna aynı anda iner.
        /// </summary>
        public float stompWaveSpeed;
        /// <summary>İlerleyen dalganın vuran şeridinin kalınlığı (birim): önünün bu kadar gerisine kadar vurur.</summary>
        public float stompWaveThickness = 1.5f;

        public float TelegraphOf(BossAttack attack) => attack switch
        {
            BossAttack.Slash => slashTelegraph,
            BossAttack.Slam => slamTelegraph,
            BossAttack.Spin => spinTelegraph,
            BossAttack.Stomp => stompTelegraph,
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
        private readonly BossAttack[] attacks;
        private BossAttack nextAttack;
        private float stateEndsAt;
        private float chaseStartedAt;
        private float nextPulseAt;
        private float specialReadyAt;

        /// <param name="seed">Rastgele sıra için tohum (0: her seferinde farklı).</param>
        public BossPattern(BossTuning tuning, float now = 0f, int seed = 0)
        {
            this.tuning = tuning ?? new BossTuning();
            chaseStartedAt = now;
            random = seed == 0 ? new Random() : new Random(seed);
            attacks = this.tuning.specials != null && this.tuning.specials.Length > 0 ? this.tuning.specials : Rotation;
            nextAttack = this.tuning.randomOrder ? RandomAttack() : attacks[0];
            specialReadyAt = now + this.tuning.specialCooldown;
        }

        public BossState State { get; private set; } = BossState.Chase;
        public BossAttack CurrentAttack { get; private set; }
        public BossAttack NextAttack => nextAttack;
        public bool IsEnraged { get; private set; }
        /// <summary>Son Pulse olayının sırası (dönmenin darbesi / sarsıntının dalgası, 0'dan).</summary>
        public int PulseIndex { get; private set; }

        /// <summary>Şu anki uyarının toplam süresi (görselin dolma hızı için).</summary>
        public float CurrentTelegraphSeconds => Scaled(tuning.TelegraphOf(CurrentAttack));

        public bool WantsToMove => State == BossState.Chase || State == BossState.Spinning;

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
                    if (tuning.slashIsBasic)
                    {
                        if (now >= specialReadyAt && InReach(NextAttack, distanceToTarget))
                            return BeginTelegraph(NextAttack, now);
                        return distanceToTarget <= tuning.slashReach ? BeginTelegraph(BossAttack.Slash, now) : BossEvent.None;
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
                    if (CurrentAttack == BossAttack.Spin || CurrentAttack == BossAttack.Stomp)
                    {
                        // İlk darbe/dalga hemen iner.
                        State = CurrentAttack == BossAttack.Spin ? BossState.Spinning : BossState.Stomping;
                        stateEndsAt = now + tuning.spinSeconds;
                        PulseIndex = 0;
                        nextPulseAt = now + (CurrentAttack == BossAttack.Spin ? tuning.spinTickSeconds : tuning.stompWaveSeconds);
                        if (CurrentAttack == BossAttack.Stomp && tuning.stompWaves <= 1)
                            Recover(now);
                        return BossEvent.Pulse;
                    }
                    if (tuning.slashIsBasic && CurrentAttack == BossAttack.Slash)
                        Enter(BossState.Recover, now + tuning.basicRecoverSeconds);
                    else
                        Recover(now);
                    return BossEvent.Strike;

                case BossState.Charging:
                    if (now >= stateEndsAt)
                        EndCharge(now, hitWall: false);
                    return BossEvent.None;

                case BossState.Spinning:
                    if (now >= stateEndsAt)
                    {
                        if (tuning.spinStunSeconds > 0f)
                            Stun(now, tuning.spinStunSeconds);
                        else
                            Recover(now);
                        return BossEvent.None;
                    }
                    if (now < nextPulseAt)
                        return BossEvent.None;
                    nextPulseAt += tuning.spinTickSeconds;
                    PulseIndex++;
                    return BossEvent.Pulse;

                case BossState.Stomping:
                    if (now < nextPulseAt)
                        return BossEvent.None;
                    nextPulseAt += tuning.stompWaveSeconds;
                    PulseIndex++;
                    if (PulseIndex >= tuning.stompWaves - 1)
                        Recover(now);
                    return BossEvent.Pulse;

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
                Stun(now, tuning.enragedChargeStunSeconds);
            else if (tuning.chargeStunSeconds > 0f)
                Stun(now, tuning.chargeStunSeconds);
            else if (hitWall && tuning.stunOnWall)
                Stun(now, tuning.stunSeconds);
            else
                Recover(now);
        }

        /// <summary>Özel saldırı bitti, sersemler (duraksama yerine); sıradaki özel saldırı sersemlemeden specialCooldown sonra.</summary>
        private void Stun(float now, float seconds)
        {
            Enter(BossState.Stunned, now + seconds);
            specialReadyAt = stateEndsAt + tuning.specialCooldown;
        }

        /// <summary>Özel saldırı bitti: duraksar; sıradaki özel saldırı duraksamadan specialCooldown sonra hazır olur.</summary>
        private void Recover(float now)
        {
            Enter(BossState.Recover, now + Scaled(tuning.recoverSeconds));
            specialReadyAt = stateEndsAt + tuning.specialCooldown;
        }

        private bool InReach(BossAttack attack, float distance) => attack switch
        {
            BossAttack.Slash => distance <= tuning.slashReach,
            BossAttack.Slam => distance <= tuning.slamReach,
            // Dönerken kovalar: her mesafeden başlar.
            BossAttack.Spin => true,
            BossAttack.Stomp => distance <= tuning.stompLength,
            _ => tuning.chargeReach <= 0f || distance <= tuning.chargeReach,
        };

        private BossEvent BeginTelegraph(BossAttack attack, float now)
        {
            CurrentAttack = attack;
            // Sıra, yapılan saldırıdan sonrakine geçer (kaçış hücumu da sırayı ilerletir; normal vuruş ilerletmez).
            if (!(tuning.slashIsBasic && attack == BossAttack.Slash))
                nextAttack = tuning.randomOrder
                    ? RandomAttack()
                    : attacks[(Array.IndexOf(attacks, attack) + 1) % attacks.Length];
            Enter(BossState.Telegraph, now + Scaled(tuning.TelegraphOf(attack)));
            return BossEvent.TelegraphStarted;
        }

        private BossAttack RandomAttack() => attacks[random.Next(attacks.Length)];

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
