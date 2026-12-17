using System;
using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Core.Audio;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Enemies
{
    /// <summary>
    /// Boss: BossPattern'in kararlarını sahnede uygular. Her saldırıdan önce yerde kırmızı bir uyarı
    /// (koni / daire / çizgi) dolarak belirir; uyarı bitince saldırı iner. Hücum duvara çarparsa boss sersemler.
    /// Can yarının altına inince öfkelenir (uyarılar ve toparlanma kısalır). Geri tepme ve sersemletme işlemez.
    /// Aynı beyin her boss'u sürer (Deli Asker, Dev Minotor); adı, canı ve saldırı değerleri prefab'da ayarlanır. Yönlü kareleri varsa
    /// (SpriteFrameAnimator) aynalanmaz; yönü ve saldırı animasyonunu BossAnimationDriver verir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class BossController : MonoBehaviour
    {
        /// <summary>
        /// Boss'un sesleri. Varsayılanlar canavar kükremesi (Dev Minotor); Deli Asker kendi insan sesini kullanır.
        /// None olan çalınmaz.
        /// </summary>
        [Serializable]
        public class BossSounds
        {
            [Tooltip("Saldırı uyarısı başlarken.")]
            public SfxId telegraph = SfxId.BossTelegraph;
            [Tooltip("Kılıç / yere vuruş inerken vuruş sesine eklenen bağırış.")]
            public SfxId strikeVoice = SfxId.None;
            [Tooltip("Hücum başlarken.")]
            public SfxId charge = SfxId.BossRoar;
            [Tooltip("Hücumda duvara çarpınca çarpma sesine eklenen ses.")]
            public SfxId wallHitVoice = SfxId.None;
            [Tooltip("Can yarıya inip öfkelenince.")]
            public SfxId enrage = SfxId.BossRoar;
            [Tooltip("Ölünce (genel düşman ölüm sesinin yanında).")]
            public SfxId deathRoar = SfxId.BossRoar;
            [Tooltip("Kılıcın inme sesi (None: genel savurma).")]
            public SfxId swing = SfxId.None;
            [Tooltip("Hasar ve ölüm sesi (Health.SetVoice); None ise genel düşman sesi.")]
            public SfxId hurt = SfxId.None;
            public SfxId death = SfxId.None;
        }

        public const string DisplayName = "Deli Asker";
        public const int DefaultMaxHealth = 500;
        private const float TelegraphMinAlpha = 0.15f;
        private const float TelegraphMaxAlpha = 0.55f;
        private const float StunTiltDegrees = 20f;

        [Tooltip("Unity'den düzenlenen değerler (Data/Bosses); doluysa aşağıdakilerin yerine geçer.")]
        [SerializeField] private BossDefinition definition;
        [SerializeField] private string displayName = DisplayName;
        [SerializeField] private BossTuning tuning = new BossTuning();
        [SerializeField] private int maxHealth = DefaultMaxHealth;
        [SerializeField] private float moveSpeed = 1.6f;
        [SerializeField] private float chargeSpeed = 11f;
        [SerializeField] private int slashDamage = 20;
        [SerializeField] private int slamDamage = 25;
        [SerializeField] private int chargeDamage = 30;
        [Tooltip("Dönmenin her darbesi.")]
        [SerializeField] private int spinDamage = 20;
        [Tooltip("Yer sarsıntısının her dalgası.")]
        [SerializeField] private int stompDamage = 15;
        [Tooltip("Sarsıntı dalgasının oyuncuyu geri ittiği mesafe (birim).")]
        [SerializeField] private float stompPushDistance = 2f;
        [Tooltip("Hücum oyuncuya çarpınca oyuncuyu bu kadar sersemletir (sn).")]
        [SerializeField] private float chargeStunSeconds;
        [Tooltip("Hücum oyuncuyu ileri değil kenara iter.")]
        [SerializeField] private bool chargePushesAside;
        [SerializeField] private float slashArc = 120f;
        [SerializeField] private float knockback = 7f;
        [SerializeField] private float chargeTelegraphLength = 9f;
        [SerializeField] private float chargeTelegraphWidth = 1.4f;
        [SerializeField] private float enragedSlashArcBonus;
        [SerializeField] private float enragedSlashReach;
        [SerializeField] private float enragedChargeWidthMultiplier = 1f;
        [SerializeField] private KnightTuning knight = new KnightTuning();
        [Tooltip("Lanetli Şövalye'nin PixelLab efektleri (boşsa düz şekiller).")]
        [SerializeField] private KnightVfx knightVfx = new KnightVfx();
        [Tooltip("Fırlatılan kalkanın resmi (boşsa mor bir daire).")]
        [SerializeField] private Sprite thrownShieldSprite;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.15f, 0.1f, 1f);
        [Tooltip("Lanetli saldırıların (hayalet, kılıç yağmuru, zincir, kalkan fırlatma) uyarı rengi.")]
        [SerializeField] private Color curseColor = new Color(0.65f, 0.2f, 0.95f, 1f);
        [SerializeField] private BossSounds sounds = new BossSounds();
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteRenderer telegraph;

        private readonly List<Health> hits = new List<Health>();

        /// <summary>İlerleyen bir sarsıntı dalgası: nereden, hangi yöne, ne zaman çıktı; kime vurdu (dalga başına bir kez).</summary>
        private class StompWave
        {
            public Vector2 Origin;
            public Vector2 Direction;
            public float StartedAt;
            public readonly List<Health> Hit = new List<Health>();
        }

        private readonly List<StompWave> stompWaves = new List<StompWave>();
        private Rigidbody2D body;
        private Health health;
        private Vector2 aim = Vector2.down;
        private float telegraphStartedAt;
        private bool chargeHitPlayer;
        private bool directional;
        private bool shieldThrown;

        public event Action<BossAttack> TelegraphStarted;
        public event Action<BossAttack> AttackPerformed;
        public event Action Enraged;
        /// <summary>Dönmenin bir darbesi / sarsıntının bir dalgası indi (saldırı, kaçıncı; 0'dan).</summary>
        public event Action<BossAttack, int> Pulsed;
        /// <summary>Hücum bitti; true: duvara çarptı.</summary>
        public event Action<bool> ChargeEnded;
        /// <summary>Kalkanını fırlattı (bundan sonra kalkansız).</summary>
        public event Action ShieldThrown;

        public BossPattern Pattern { get; private set; }
        public BossTuning Tuning => tuning;
        /// <summary>Can çubuğunda yazan ad.</summary>
        public string Name => displayName;

        /// <summary>Baktığı yön: uyarı, hücum ve toparlanmada nişan yönü; kovalarken yürüdüğü yön.</summary>
        public Vector2 Facing
        {
            get
            {
                var walking = Pattern != null && Pattern.WantsToMove && body != null &&
                              body.linearVelocity.sqrMagnitude > 0.01f;
                return walking ? body.linearVelocity.normalized : aim;
            }
        }
        public BossState State => Pattern?.State ?? BossState.Chase;
        public Transform Target { get; set; }
        public Health Health => health;
        public Vector2 Aim => aim;

        private BossTechnique technique;

        /// <summary>Nişan yönü (BossTechnique: yüzü ve klibin yönü).</summary>
        public void SetAim(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                aim = direction.normalized;
        }

        /// <summary>Bölgeye özgü saldırının klibi: attack saldırısının klibini nişan yönünde seconds hazırlıkla oynatır.</summary>
        public void PlayTechniqueClip(BossAttack attack, Vector2 direction, float seconds)
        {
            SetAim(direction);
            if (TryGetComponent(out BossAnimationDriver driver))
                driver.PlayClip(attack, seconds);
        }
        public bool IsTelegraphVisible => telegraph != null && telegraph.enabled;
        /// <summary>Sersemleyince yana yatar (kendi sersemleme animasyonu olan boss'ta kapalı).</summary>
        public bool TiltWhenStunned { get; set; } = true;
        public int SlashDamage => slashDamage;
        public int SlamDamage => slamDamage;
        public int ChargeDamage => chargeDamage;
        public int SpinDamage => spinDamage;
        public int StompDamage => stompDamage;
        public float StompPushDistance => stompPushDistance;
        public float ChargeStunSeconds => chargeStunSeconds;
        public bool ChargePushesAside => chargePushesAside;

        public BossDefinition Definition => definition;
        public KnightTuning Knight => knight;
        /// <summary>Ön kalkanı hâlâ elinde mi (kalkanlı boss, fırlatmadan önce)?</summary>
        public bool HasShield => knight.frontShield && !shieldThrown;
        /// <summary>Kalkan kalkık mı: kovalarken (saldırı uyarısında, saldırırken ve toparlanırken iner).</summary>
        public bool IsGuarding => HasShield && Pattern != null && Pattern.State == BossState.Chase;
        /// <summary>Yürüme hızı: öfkede enragedSpeedMultiplier katı.</summary>
        public float CurrentMoveSpeed => moveSpeed * (IsEnraged ? knight.enragedSpeedMultiplier : 1f);

        /// <summary>Kılıç konisi (derece): öfkede enragedSlashArcBonus kadar geniş.</summary>
        public float SlashArc => slashArc + (IsEnraged ? enragedSlashArcBonus : 0f);
        /// <summary>Kılıç menzili: öfkede (verilmişse) enragedSlashReach.</summary>
        public float SlashReach => IsEnraged && enragedSlashReach > 0f ? enragedSlashReach : tuning.slashReach;
        /// <summary>Hücumun vurduğu genişlik: öfkede enragedChargeWidthMultiplier katı.</summary>
        public float ChargeWidth => chargeTelegraphWidth * (IsEnraged ? enragedChargeWidthMultiplier : 1f);
        public bool IsEnraged => Pattern != null && Pattern.IsEnraged;

        /// <summary>Prefab kurulurken: değerleri Unity'den düzenlenen asset'ten alır (uyanınca da yeniden okunur).</summary>
        public void SetDefinition(BossDefinition bossDefinition)
        {
            definition = bossDefinition;
            ApplyDefinition();
        }

        /// <summary>Kurucu için: şu anki değerleri yeni bir asset'e yazar (ilk kurulumda varsayılanlar).</summary>
        public void FillDefinition(BossDefinition target)
        {
            if (target == null)
                return;
            target.displayName = displayName;
            target.maxHealth = maxHealth;
            target.moveSpeed = moveSpeed;
            target.chargeSpeed = chargeSpeed;
            target.knockback = knockback;
            target.slashDamage = slashDamage;
            target.slamDamage = slamDamage;
            target.chargeDamage = chargeDamage;
            target.spinDamage = spinDamage;
            target.stompDamage = stompDamage;
            target.slashArc = slashArc;
            target.stompPushDistance = stompPushDistance;
            target.chargeStunSeconds = chargeStunSeconds;
            target.chargePushesAside = chargePushesAside;
            target.chargeWidth = chargeTelegraphWidth;
            target.enragedSlashArcBonus = enragedSlashArcBonus;
            target.enragedSlashReach = enragedSlashReach;
            target.enragedChargeWidthMultiplier = enragedChargeWidthMultiplier;
            target.tuning = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(tuning));
            target.knight = JsonUtility.FromJson<KnightTuning>(JsonUtility.ToJson(knight));
        }

        /// <summary>Prefab kurulurken: Lanetli Şövalye'nin değerleri (kalkan, yankı, hayaletler, kılıç yağmuru, zincir, kalkan fırlatma), fırlatılan kalkanın resmi.</summary>
        public void ConfigureKnight(KnightTuning knightTuning, Sprite shieldSprite)
        {
            knight = knightTuning ?? new KnightTuning();
            thrownShieldSprite = shieldSprite;
        }

        /// <summary>Prefab kurulurken: Lanetli Şövalye'nin PixelLab efektleri.</summary>
        public void ConfigureKnightVfx(KnightVfx vfx) => knightVfx = vfx ?? new KnightVfx();

        public KnightVfx KnightVfx => knightVfx;

        /// <summary>Prefab kurulurken: öfkede kılıç konisi, menzili ve hücum genişliği.</summary>
        public void ConfigureEnraged(float slashArcBonus, float slashReach, float chargeWidthMultiplier)
        {
            enragedSlashArcBonus = Mathf.Max(0f, slashArcBonus);
            enragedSlashReach = Mathf.Max(0f, slashReach);
            enragedChargeWidthMultiplier = Mathf.Max(0.1f, chargeWidthMultiplier);
        }

        private void ApplyDefinition()
        {
            if (definition == null)
                return;
            displayName = definition.Name;
            EnemyDamageTable.ApplyTo(gameObject, definition.name);
            maxHealth = Mathf.Max(1, definition.maxHealth);
            moveSpeed = definition.moveSpeed;
            chargeSpeed = definition.chargeSpeed;
            knockback = definition.knockback;
            slashDamage = definition.slashDamage;
            slamDamage = definition.slamDamage;
            chargeDamage = definition.chargeDamage;
            spinDamage = definition.spinDamage;
            stompDamage = definition.stompDamage;
            slashArc = definition.slashArc;
            stompPushDistance = definition.stompPushDistance;
            chargeStunSeconds = definition.chargeStunSeconds;
            chargePushesAside = definition.chargePushesAside;
            chargeTelegraphWidth = definition.chargeWidth;
            enragedSlashArcBonus = definition.enragedSlashArcBonus;
            enragedSlashReach = definition.enragedSlashReach;
            enragedChargeWidthMultiplier = definition.enragedChargeWidthMultiplier;
            knight = definition.knight ?? new KnightTuning();
            SetTuning(definition.tuning);
        }

        private void Awake()
        {
            ApplyDefinition();
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            health = GetComponent<Health>();
            health.Configure(maxHealth, Faction.Enemy, 0.1f);
            health.SetVoice(sounds.hurt, sounds.death);
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            directional = GetComponent<SpriteFrameAnimator>() != null;
            technique = GetComponent<BossTechnique>();
            if (knight.frontShield && GetComponent<BossShield>() == null)
                gameObject.AddComponent<BossShield>();
            EnsureTelegraph();
            Pattern = new BossPattern(tuning, Time.time);
        }

        /// <summary>Sahnedeki etkin bosslar (telefonda otomatik nişan ve kaçış).</summary>
        public static readonly System.Collections.Generic.List<BossController> Active = new System.Collections.Generic.List<BossController>();

        /// <summary>Uyarıdaysa vuruşa kalan süre (sn), değilse -1.</summary>
        public float TelegraphRemaining => Pattern != null && Pattern.State == BossState.Telegraph ? Pattern.StateRemaining(Time.time) : -1f;

        private void OnEnable()
        {
            health.Died += OnDied;
            health.Changed += OnHealthChanged;
            if (!Active.Contains(this))
                Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
            health.Died -= OnDied;
            health.Changed -= OnHealthChanged;
            if (body != null)
                body.linearVelocity = Vector2.zero;
            HideTelegraph();
        }

        private void Start()
        {
            Appeared?.Invoke(this);
            if (Target == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                    Target = player.transform;
            }
        }

        private void FixedUpdate()
        {
            if (Pattern.State == BossState.Dead)
                return;

            var hasTarget = Target != null && !(Target.TryGetComponent(out Health targetHealth) && targetHealth.IsDead);
            var toTarget = hasTarget ? (Vector2)Target.position - body.position : Vector2.zero;
            var wasCharging = Pattern.State == BossState.Charging;

            // Bölgeye özgü saldırı (SHA-283): sürerken düzen bekler; kovalarken sırası gelirse başlar.
            if (technique != null && (technique.Busy ||
                                      (hasTarget && Pattern.State == BossState.Chase && technique.TryBegin(Target, toTarget))))
            {
                body.linearVelocity = Vector2.zero;
                UpdateVisuals(Vector2.zero);
                return;
            }

            switch (Pattern.Tick(Time.time, toTarget.magnitude, hasTarget))
            {
                case BossEvent.TelegraphStarted:
                    if (toTarget.sqrMagnitude > 0.0001f)
                        aim = toTarget.normalized;
                    ShowTelegraph(Pattern.CurrentAttack);
                    if (Pattern.CurrentAttack == BossAttack.PhantomStrike && hasTarget)
                        SummonPhantoms(Target.position);
                    Play(sounds.telegraph);
                    TelegraphStarted?.Invoke(Pattern.CurrentAttack);
                    break;
                case BossEvent.Strike:
                    HideTelegraph();
                    Strike(Pattern.CurrentAttack);
                    // Kılıç serisi sürüyor: sıradaki vuruş için oyuncuya döner, uyarı yeniden çizilir.
                    if (Pattern.State == BossState.Telegraph)
                    {
                        if (toTarget.sqrMagnitude > 0.0001f)
                            aim = toTarget.normalized;
                        ShowTelegraph(Pattern.CurrentAttack);
                        TelegraphStarted?.Invoke(Pattern.CurrentAttack);
                    }
                    break;
                case BossEvent.ChargeStarted:
                    HideTelegraph();
                    chargeHitPlayer = false;
                    Play(sounds.charge);
                    AttackPerformed?.Invoke(Pattern.CurrentAttack);
                    break;
                case BossEvent.Pulse:
                    Pulse(Pattern.CurrentAttack, Pattern.PulseIndex);
                    break;
            }
            // Dönerken ve sarsıntı boyunca uyarı alanı görünür kalır (vuran alan); bitince kaybolur.
            if (telegraph.enabled && Pattern.State != BossState.Telegraph && Pattern.State != BossState.Spinning &&
                Pattern.State != BossState.Stomping)
                HideTelegraph();
            // Süresi doldu (duvara çarpmadan bitti).
            if (wasCharging && Pattern.State != BossState.Charging && Pattern.State != BossState.Dead)
                ChargeEnded?.Invoke(false);

            body.linearVelocity = Pattern.State switch
            {
                BossState.Chase or BossState.Spinning when toTarget.sqrMagnitude > 0.0001f => toTarget.normalized * CurrentMoveSpeed * Chill.SpeedFactorOf(this) * Root.SpeedFactorOf(this),
                BossState.Charging => aim * chargeSpeed,
                _ => Vector2.zero,
            };

            if (Pattern.State == BossState.Charging && ChargeWidth > chargeTelegraphWidth)
                CheckWideCharge();
            UpdateStompWaves(Time.time);
            UpdateVisuals(toTarget);
        }

        /// <summary>
        /// İlerleyen dalganın t anında vuran şeridi: sütun boyunca [from, to] (boss'tan uzaklık). Önü speed ile ilerler,
        /// şerit thickness kalınlığında arkasından gelir; sütunun sonunu geçince boş döner (from &gt;= to).
        /// </summary>
        public static Vector2 StompWaveBand(float elapsed, float speed, float length, float thickness)
        {
            var front = Mathf.Max(0f, elapsed) * speed;
            return new Vector2(Mathf.Clamp(front - thickness, 0f, length), Mathf.Min(front, length));
        }

        /// <summary>İlerleyen dalgalar: önünün geçtiği şeritteki oyuncuya bir kez vurur; sütunun sonuna varınca biter.</summary>
        private void UpdateStompWaves(float now)
        {
            for (var i = stompWaves.Count - 1; i >= 0; i--)
            {
                var wave = stompWaves[i];
                var band = StompWaveBand(now - wave.StartedAt, tuning.stompWaveSpeed, tuning.stompLength,
                    tuning.stompWaveThickness);
                if (band.x >= band.y)
                {
                    stompWaves.RemoveAt(i);
                    continue;
                }
                var angle = Mathf.Atan2(wave.Direction.y, wave.Direction.x) * Mathf.Rad2Deg;
                hits.Clear();
                MeleeHitScanner.FindTargetsInBox(wave.Origin + wave.Direction * ((band.x + band.y) * 0.5f),
                    new Vector2(band.y - band.x, tuning.stompWidth), angle, Faction.Player, hits);
                foreach (var target in hits)
                {
                    if (wave.Hit.Contains(target))
                        continue;
                    wave.Hit.Add(target);
                    target.TakeDamage(new DamageInfo(stompDamage, wave.Direction,
                        PushSpeed(stompPushDistance, target.KnockbackSeconds), gameObject));
                }
            }
        }

        /// <summary>Prefab kurulurken: can çubuğundaki ad ve azami can.</summary>
        public void Configure(string bossName, int bossMaxHealth)
        {
            displayName = bossName;
            maxHealth = Mathf.Max(1, bossMaxHealth);
        }

        public BossSounds Sounds => sounds;

        /// <summary>Prefab kurulurken: boss'un kendi sesleri.</summary>
        public void ConfigureSounds(BossSounds bossSounds) => sounds = bossSounds ?? new BossSounds();

        /// <summary>Prefab kurulurken: yürüme hızı ve saldırı hasarları.</summary>
        public void ConfigureCombat(float walkSpeed, int slash, int slam, int charge)
        {
            moveSpeed = Mathf.Max(0f, walkSpeed);
            slashDamage = Mathf.Max(0, slash);
            slamDamage = Mathf.Max(0, slam);
            chargeDamage = Mathf.Max(0, charge);
        }

        /// <summary>Prefab kurulurken: dönme ve sarsıntı hasarı, sarsıntının itmesi, hücumun oyuncuya etkisi.</summary>
        public void ConfigureAbilities(int spin, int stomp, float stompPush, float chargeStun, bool chargeAside)
        {
            spinDamage = Mathf.Max(0, spin);
            stompDamage = Mathf.Max(0, stomp);
            stompPushDistance = Mathf.Max(0f, stompPush);
            chargeStunSeconds = Mathf.Max(0f, chargeStun);
            chargePushesAside = chargeAside;
        }

        public float MoveSpeed => moveSpeed;

        /// <summary>Prefab kurulurken: menzil, uyarı süreleri, saldırı sırası.</summary>
        public void SetTuning(BossTuning newTuning)
        {
            tuning = newTuning ?? new BossTuning();
            Pattern = new BossPattern(tuning, Time.time);
        }

        private void Strike(BossAttack attack)
        {
            switch (attack)
            {
                case BossAttack.PhantomStrike:
                    // Hayaletler kendi zamanlarıyla geçer (SummonPhantoms); şövalye büyüyü bitirir.
                    Play(sounds.strikeVoice);
                    AttackPerformed?.Invoke(attack);
                    return;
                case BossAttack.BladeRain:
                    StartBladeRain();
                    return;
                case BossAttack.SoulChain:
                    ThrowChain();
                    return;
                case BossAttack.ShieldThrow:
                    ThrowShield();
                    return;
            }
            var origin = body.position;
            var reach = attack == BossAttack.Slash ? SlashReach : tuning.slamReach;
            var arc = attack == BossAttack.Slash ? SlashArc : 360f;
            var damage = attack == BossAttack.Slash ? slashDamage : slamDamage;

            MeleeHitScanner.FindTargets(origin, aim, reach, arc, Faction.Player, hits);
            foreach (var target in hits)
            {
                // Yere vuruşta itme yönü merkezden dışarı; kılıçta savurma yönü.
                var direction = attack == BossAttack.Slash ? aim : ((Vector2)target.transform.position - origin).normalized;
                target.TakeDamage(new DamageInfo(damage, direction, knockback, gameObject));
            }

            SfxPlayer.Play(sounds.swing != SfxId.None && attack == BossAttack.Slash ? sounds.swing : AttackSound(attack), origin);
            Play(sounds.strikeVoice);
            if (attack == BossAttack.Slash)
                SpawnEchoes(origin, aim, reach, arc);
            AttackPerformed?.Invoke(attack);
        }

        /// <summary>Yankılı Kılıç: aynı koniye echoDelay arayla hayalet yankılar iner (öfkede daha çok).</summary>
        private void SpawnEchoes(Vector2 origin, Vector2 direction, float reach, float arc)
        {
            var count = knight.Echoes(IsEnraged);
            for (var i = 1; i <= count; i++)
                SlashEcho.Create(origin, direction, reach, arc, knight.echoDelay * i, knight.echoDamage, knockback, gameObject,
                    knightVfx);
        }

        /// <summary>
        /// Hayalet Yansımalar: oyuncunun çevresinde eşit aralıklı hayaletler belirir; uyarı bitince her biri oyuncunun
        /// o anki yerinden geçip karşıya atılır.
        /// </summary>
        private void SummonPhantoms(Vector2 center)
        {
            var count = knight.Phantoms(IsEnraged);
            var points = PhantomKnight.Ring(center, count, knight.phantomDistance, UnityEngine.Random.Range(0f, 360f));
            var driver = GetComponent<BossAnimationDriver>();
            foreach (var point in points)
            {
                var end = center + (center - point);
                var direction = (end - point).normalized;
                var pose = driver != null ? driver.PoseFacing(direction) : null;
                PhantomKnight.Create(point, end, Pattern.CurrentTelegraphSeconds, knight.phantomDashSeconds,
                    knight.phantomDamage, knockback, pose, false, gameObject, knightVfx);
            }
            SfxPlayer.Play(SfxId.KnightPhantom, center, 0.6f);
        }

        /// <summary>Lanetli Kılıç Yağmuru: oyuncunun durduğu yerler sırayla işaretlenir, hayalet kılıçlar düşer.</summary>
        private void StartBladeRain()
        {
            if (Target != null)
                BladeRain.Begin(Target, health, knight.Blades(IsEnraged), knight.bladeInterval, knight.bladeFallDelay,
                    knight.bladeRadius, knight.bladeDamage, knight.hexSeconds, knight.hexBonus, knightVfx);
            Play(sounds.strikeVoice);
            AttackPerformed?.Invoke(BossAttack.BladeRain);
        }

        /// <summary>Ruh Zinciri: oyuncuya zincir fırlatır; değerse oyuncu bir süre şövalyeye bağlanır.</summary>
        private void ThrowChain()
        {
            SoulChain.Launch(transform, aim, knight.chainSpeed, tuning.chainReach, knight.chainLength, knight.chainSeconds,
                knight.chainYankDamage, knightVfx);
            SfxPlayer.Play(SfxId.EnemySwing, body.position);
            Play(sounds.strikeVoice);
            AttackPerformed?.Invoke(BossAttack.SoulChain);
        }

        /// <summary>Kalkanı fırlatır: gidip döner; bundan sonra kalkansızdır.</summary>
        private void ThrowShield()
        {
            shieldThrown = true;
            ShieldBoomerang.Launch(transform, aim, knight.throwDistance, knight.throwSpeed, knight.throwDamage, knockback,
                thrownShieldSprite);
            SfxPlayer.Play(SfxId.EnemySwing, body.position);
            Play(sounds.strikeVoice);
            AttackPerformed?.Invoke(BossAttack.ShieldThrow);
            ShieldThrown?.Invoke();
        }

        /// <summary>Saldırının inme sesi: kılıç ve dönme savurma, yere vuruş ve sarsıntı gümleme, hücum kükreme.</summary>
        public static SfxId AttackSound(BossAttack attack) => attack switch
        {
            BossAttack.Slam => SfxId.BossSlam,
            BossAttack.Stomp => SfxId.BossSlam,
            BossAttack.Charge => SfxId.BossRoar,
            _ => SfxId.EnemySwing,
        };

        /// <summary>Dönmenin bir darbesi (çevresine) ya da sarsıntının bir dalgası (önündeki sütuna) iner.</summary>
        private void Pulse(BossAttack attack, int index)
        {
            var origin = body.position;
            if (attack == BossAttack.Spin)
            {
                MeleeHitScanner.FindTargets(origin, aim, tuning.spinRadius, 360f, Faction.Player, hits);
                foreach (var target in hits)
                    target.TakeDamage(new DamageInfo(spinDamage, ((Vector2)target.transform.position - origin).normalized,
                        knockback, gameObject));
            }
            else if (tuning.stompWaveSpeed > 0f)
            {
                // Dalga boss'un önünden çıkar, sütun boyunca ilerleyerek vurur (UpdateStompWaves).
                stompWaves.Add(new StompWave { Origin = origin, Direction = aim, StartedAt = Time.time });
                telegraphStartedAt = Time.time;
            }
            else
            {
                var angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                hits.Clear();
                MeleeHitScanner.FindTargetsInBox(origin + aim * (tuning.stompLength * 0.5f),
                    new Vector2(tuning.stompLength, tuning.stompWidth), angle, Faction.Player, hits);
                foreach (var target in hits)
                    target.TakeDamage(new DamageInfo(stompDamage, aim,
                        PushSpeed(stompPushDistance, target.KnockbackSeconds), gameObject));
                // Her dalgada uyarı alanı yeniden dolar (sarsıntı görünsün).
                telegraphStartedAt = Time.time;
            }

            // Her darbe / dalga kendi sesiyle; ilki tam, sonrakiler biraz kısık.
            SfxPlayer.Play(AttackSound(attack), origin, index == 0 ? 1f : 0.6f);
            if (index == 0)
                AttackPerformed?.Invoke(attack);
            Pulsed?.Invoke(attack, index);
        }

        /// <summary>Hedefi savrulma süresinde tam bu kadar iten hız (savrulma hızı doğrusal azalır).</summary>
        public static float PushSpeed(float distance, float pushSeconds) =>
            pushSeconds > 0f ? 2f * Mathf.Max(0f, distance) / pushSeconds : 0f;

        /// <summary>Hücumun oyuncuyu ittiği yön: ileri ya da (aside) hücum çizgisinin oyuncunun bulunduğu kenarına.</summary>
        public static Vector2 ChargePushDirection(Vector2 chargeDirection, Vector2 toTarget, bool aside)
        {
            if (!aside)
                return chargeDirection;
            var side = new Vector2(-chargeDirection.y, chargeDirection.x);
            return Vector2.Dot(side, toTarget) >= 0f ? side : -side;
        }

        private void OnCollisionEnter2D(Collision2D collision) => HandleChargeContact(collision);

        private void OnCollisionStay2D(Collision2D collision) => HandleChargeContact(collision);

        private void HandleChargeContact(Collision2D collision)
        {
            if (Pattern == null || Pattern.State != BossState.Charging)
                return;

            var otherHealth = collision.collider.GetComponentInParent<Health>();
            if (otherHealth != null)
            {
                // Oyuncuya bir hücumda yalnızca bir kez vurur; düşman/diğer canlılar hücumu durdurmaz.
                if (otherHealth.Faction == Faction.Player)
                    HitWithCharge(otherHealth);
                return;
            }

            // Duvar (ya da sütun): yalnızca hücum yönünde önüne çıktıysa hücum biter ve boss sersemler.
            // (Arkasındaki duvardan uzaklaşırken sersemlemesin.)
            if (HitsHeadOn(collision, aim))
            {
                Pattern.EndCharge(Time.time, hitWall: true);
                body.linearVelocity = Vector2.zero;
                SfxPlayer.Play(SfxId.BossWallHit, body.position);
                Play(sounds.wallHitVoice);
                ChargeEnded?.Invoke(true);
            }
        }

        private void HitWithCharge(Health target)
        {
            if (chargeHitPlayer || target == null || target.IsDead)
                return;
            chargeHitPlayer = true;
            var push = ChargePushDirection(aim, (Vector2)target.transform.position - body.position, chargePushesAside);
            target.TakeDamage(new DamageInfo(chargeDamage, push, knockback * 1.5f, gameObject));
            // Sersemletme: savrulma aynı kalır, ardından oyuncu hareket edemez ve saldıramaz.
            if (chargeStunSeconds > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(push * knockback * 1.5f, target.KnockbackSeconds, chargeStunSeconds);
        }

        private static readonly Collider2D[] wideChargeHits = new Collider2D[8];

        /// <summary>Öfkede hücum gövdeden geniş vurur: ChargeWidth çapındaki dairenin içindeki oyuncuya da çarpar.</summary>
        private void CheckWideCharge()
        {
            if (chargeHitPlayer)
                return;
            // Ayakların hizasından (çarpışma dairesinin ortası).
            var center = TryGetComponent(out CircleCollider2D feet) ? (Vector2)transform.TransformPoint(feet.offset) : body.position;
            var count = Physics2D.OverlapCircleNonAlloc(center, ChargeWidth * 0.5f, wideChargeHits);
            for (var i = 0; i < count; i++)
            {
                var target = wideChargeHits[i].GetComponentInParent<Health>();
                if (target != null && target.Faction == Faction.Player)
                {
                    HitWithCharge(target);
                    return;
                }
            }
        }

        /// <summary>Temas normali hareket yönüne karşı mı (yüzeye önden çarpma)?</summary>
        public static bool IsHeadOn(Vector2 contactNormal, Vector2 moveDirection) =>
            Vector2.Dot(contactNormal, moveDirection.normalized) < -0.5f;

        private static bool HitsHeadOn(Collision2D collision, Vector2 direction)
        {
            for (var i = 0; i < collision.contactCount; i++)
            {
                if (IsHeadOn(collision.GetContact(i).normal, direction))
                    return true;
            }
            return false;
        }

        private void OnHealthChanged(int current, int max)
        {
            if (!Pattern.IsEnraged && current > 0 && current * 2 <= max)
            {
                Pattern.Enrage();
                Play(sounds.enrage);
                Enraged?.Invoke();
            }
        }

        private void Play(SfxId sound)
        {
            if (sound != SfxId.None)
                SfxPlayer.Play(sound, body.position);
        }

        /// <summary>Herhangi bir boss sahneye çıktı (run'ı olmayan sahnede boss müziği, DungeonMusic).</summary>
        public static event System.Action<BossController> Appeared;

        /// <summary>Herhangi bir boss yenildi (kristal parçası, ShardTabletScreen).</summary>
        public static event System.Action<BossController> Defeated;

        private void OnDied()
        {
            if (technique != null)
                technique.Cancel();
            Defeated?.Invoke(this);
            Play(sounds.deathRoar);
            Pattern.Kill();
            stompWaves.Clear();
            body.linearVelocity = Vector2.zero;
            HideTelegraph();
        }

        private void EnsureTelegraph()
        {
            if (telegraph != null)
                return;

            var go = new GameObject("Telegraph");
            go.transform.SetParent(transform, false);
            telegraph = go.AddComponent<SpriteRenderer>();
            // Zeminin ve duvarın üstünde, karakterlerin altında.
            telegraph.sortingOrder = 2;
            telegraph.enabled = false;
        }

        private void ShowTelegraph(BossAttack attack)
        {
            telegraphStartedAt = Time.time;
            var t = telegraph.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);

            switch (attack)
            {
                case BossAttack.Slash:
                    telegraph.sprite = TelegraphShapes.Cone(SlashArc);
                    t.localScale = Vector3.one * SlashReach;
                    break;
                case BossAttack.Slam:
                    telegraph.sprite = TelegraphShapes.Circle;
                    t.localScale = Vector3.one * tuning.slamReach * 2f;
                    break;
                case BossAttack.Spin:
                    telegraph.sprite = TelegraphShapes.Circle;
                    t.localScale = Vector3.one * tuning.spinRadius * 2f;
                    break;
                case BossAttack.Stomp:
                    telegraph.sprite = TelegraphShapes.Line;
                    t.localScale = new Vector3(tuning.stompLength, tuning.stompWidth, 1f);
                    break;
                case BossAttack.PhantomStrike:
                case BossAttack.BladeRain:
                    // Uyarıyı hayaletler ve işaretler kendileri çizer; şövalyenin çevresinde büyü halkası.
                    telegraph.sprite = TelegraphShapes.Circle;
                    t.localRotation = Quaternion.identity;
                    t.localScale = Vector3.one * 1.6f;
                    break;
                case BossAttack.SoulChain:
                    telegraph.sprite = TelegraphShapes.Line;
                    t.localScale = new Vector3(tuning.chainReach, SoulChain.HitRadius * 2f, 1f);
                    break;
                case BossAttack.ShieldThrow:
                    telegraph.sprite = TelegraphShapes.Line;
                    t.localScale = new Vector3(knight.throwDistance, ShieldBoomerang.HitRadius * 2f, 1f);
                    break;
                default:
                    telegraph.sprite = TelegraphShapes.Line;
                    t.localScale = new Vector3(chargeTelegraphLength, ChargeWidth, 1f);
                    break;
            }

            telegraph.color = WithAlpha(TelegraphColorOf(attack), TelegraphMinAlpha);
            telegraph.enabled = true;
        }

        private void HideTelegraph()
        {
            if (telegraph != null)
                telegraph.enabled = false;
        }

        private void UpdateVisuals(Vector2 toTarget)
        {
            if (telegraph.enabled)
            {
                var duration = Mathf.Max(0.01f, Pattern.CurrentTelegraphSeconds);
                var progress = Mathf.Clamp01((Time.time - telegraphStartedAt) / duration);
                telegraph.color = WithAlpha(TelegraphColorOf(Pattern.CurrentAttack), Mathf.Lerp(TelegraphMinAlpha, TelegraphMaxAlpha, progress));
            }

            if (spriteRenderer == null)
                return;

            spriteRenderer.transform.localRotation = Pattern.State == BossState.Stunned && TiltWhenStunned
                ? Quaternion.Euler(0f, 0f, StunTiltDegrees)
                : Quaternion.identity;
            if (!directional && Mathf.Abs(toTarget.x) > 0.05f && Pattern.State == BossState.Chase)
                spriteRenderer.flipX = toTarget.x < 0f;
        }

        /// <summary>Uyarı rengi: lanetli saldırılar mor, ötekiler kırmızı.</summary>
        private Color TelegraphColorOf(BossAttack attack) => attack switch
        {
            BossAttack.PhantomStrike or BossAttack.BladeRain or BossAttack.SoulChain or BossAttack.ShieldThrow => curseColor,
            _ => telegraphColor,
        };

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
