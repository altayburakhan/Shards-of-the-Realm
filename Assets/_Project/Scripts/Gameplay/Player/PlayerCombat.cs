using System.Collections.Generic;
using ShardsOfTheRealm.Core;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Animation;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Warrior savaşı: kılıç saldırısı ve kalkanla blok.
    /// Saldırılar nişan yönüne yapılır. Kılıç vuruşu, görünen kılıcın namlusunun savrulurken süpürdüğü alana iner
    /// (anında koni değil).
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerCombat : MonoBehaviour, IIncomingDamageFilter
    {
        [Header("Kılıç")]
        [SerializeField] private int attackDamage = 10;
        [SerializeField] private float attackCooldown = 0.5f;
        [SerializeField] private float attackRange = 1.1f;
        [SerializeField] private float attackArc = 120f;
        [Tooltip("Kılıç namlusunun vuruş kutusu genişliği (birim).")]
        [SerializeField] private float bladeWidth = 0.45f;
        [Tooltip("Namlunun oyuncuya en yakın noktası (birim); uç attackRange'dedir.")]
        [SerializeField] private float bladeHilt = 0.1f;
        [SerializeField] private float attackKnockback = 5f;
        [Tooltip("Bir savurmada vurulan her sonraki düşman bir öncekinden bu oranda az hasar alır (ilk vurulan tam hasar).")]
        [SerializeField, Range(0f, 1f)] private float cleaveFalloff = 0.1f;

        [Header("Kalkan")]
        [SerializeField, Range(0f, 1f)] private float blockReduction = 0.75f;
        [SerializeField] private float blockArc = 150f;
        [SerializeField] private float blockMoveMultiplier = 0.5f;

        [Header("Görseller (isteğe bağlı)")]
        [SerializeField] private SpriteRenderer swingVisual;
        [SerializeField] private SpriteRenderer shieldVisual;
        [SerializeField] private float swingVisualSeconds = 0.15f;
        [SerializeField] private float swingRadius = 0.5f;
        [Tooltip("Kılıç görseli savuruştan sonra saldırı bekleme süresi kadar (en çok bu kadar) son açıda kalır;\n" +
                 "gövdenin kılıçsız saldırı pozu da aynı süre sürer.")]
        [SerializeField] private float maxSwordVisibleSeconds = 0.45f;
        [Tooltip("Kılıcın çizim sırası: önde (karakterin üstünde) / yukarı savururken arkada.")]
        [SerializeField] private int swordFrontOrder = 6;
        [SerializeField] private int swordBehindOrder = 4;

        private readonly List<Health> swingHits = new List<Health>();
        private readonly List<Health> bladeHits = new List<Health>();
        private readonly List<IBreakable> bladeBreaks = new List<IBreakable>();
        private PlayerEquipment equipment;
        private readonly List<float> sweepSamples = new List<float>();
        private bool swingActive;
        private float swingSweptT;
        private int swingDamage;
        private bool swingCritical;
        private PlayerMovement movement;
        private Cooldown attackTimer;
        private float swingStartedAt = float.NegativeInfinity;
        private float swingAimAngle;
        private Vector2 aim;
        private bool hasAim;

        // Yükseltmelerle değişen değerler (temel değerler yukarıdaki serileştirilmiş alanlarda kalır).
        private float effectiveDamage = -1f;
        private float effectiveBlockReduction = -1f;
        private float critChance;
        private float effectiveKnockback = -1f;
        private float effectiveArc = -1f;
        private float effectiveRange = -1f;
        private float effectiveBlockMove = -1f;
        private float effectiveBlockArc = -1f;
        private float effectiveCleave = -1f;
        private bool swingExecute;

        /// <summary>Kritik vuruşta hasar çarpanı.</summary>
        public const float CritMultiplier = 2f;

        public bool IsBlocking { get; private set; }

        /// <summary>Kılıç savurma ve kalkan açık mı (büyücüde kapalı: PlayerClassLoadout). Nişan ve değerler yine işler.</summary>
        public bool MeleeEnabled { get; set; } = true;

        /// <summary>Kalkanın en son kaldırıldığı an (Kusursuz Blok).</summary>
        public float BlockStartedAt { get; private set; } = float.NegativeInfinity;

        /// <summary>Her saldırıda bir artar: aynı savurmanın vuruşlarını ayırt etmek için (Savaş Ritmi).</summary>
        public int SwingIndex { get; private set; }

        /// <summary>Önden gelen bir vuruş bloklandı (Karşı Saldırı dinler).</summary>
        public event System.Action<DamageInfo> Blocked;
        /// <summary>Kalkan bir vuruşu karşıladı: kesilen hasar ve kusursuz blok mu (kalkan vuruştan hemen önce kalktı; Gerilim).</summary>
        public event System.Action<int, bool> BlockAbsorbed;
        /// <summary>Oyuncunun vuruşu bir düşmanı öldürdü (Kana Kana dinler).</summary>
        public event System.Action<Health> Killed;
        /// <summary>Kılıç bir düşmana indi (hedef, savrulma yönü, itme kuvveti, verilen hasar).</summary>
        public event System.Action<Health, Vector2, float, int> HitLanded;
        /// <summary>Kılıç bir tuzağı kırdı (tuzağın yeri; Meteorit Kılıç'ın patlaması dinler).</summary>
        public event System.Action<Vector2> BrokeTrap;
        /// <summary>Saldırı yapıldı; değer art arda kaçıncı saldırı olduğu (Kombo: 3.).</summary>
        public event System.Action<int> Attacked;

        /// <summary>Önceki saldırının bekleme süresi bittikten sonra bu kadar içinde gelen saldırı seriyi sürdürür.</summary>
        public const float ComboWindow = 0.35f;
        /// <summary>Kombo: art arda yapılan bu sayıncı saldırı.</summary>
        public const int ComboLength = 3;

        /// <summary>Art arda kaçıncı saldırı (seri bozulunca 1'den başlar).</summary>
        public int AttackStreak { get; private set; }

        /// <summary>Bu seri numarası Kombo (art arda 3., 6., ...) mu?</summary>
        public static bool IsCombo(int streak) => streak > 0 && streak % ComboLength == 0;

        /// <summary>3. Darbe (Kamp): kombo vuruşuna (serinin her 3. saldırısı) eklenen hasar.</summary>
        public int ComboBonusDamage { get; set; }
        /// <summary>Doluysa sonraki saldırı kesin kritik (Savaş Ritmi); saldırınca boşalır.</summary>
        public bool ForceNextCrit { get; set; }

        /// <summary>
        /// Bu ana (Time.time) kadar yapılan ilk saldırı kesin kritik (Gölge Adım); saldırınca boşalır. ForceNextCrit'ten
        /// ayrı: süre dolunca yalnızca bu pencere kapanır, başka bir yerin kurduğu kritik silinmez.
        /// </summary>
        public float CritWindowEnd { get; set; } = float.NegativeInfinity;

        /// <summary>Duvar Arkası Saldırma (Kamp): açıksa kılıç duvarların arkasındaki düşmana da vurur; kapalıyken duvar engeller.</summary>
        public bool AttackThroughWalls { get; set; }

        /// <summary>Kılıç bu hedefe ulaşır mı: arada duvar (katı, sabit engel) yoksa ya da duvar arkasına vurulabiliyorsa.</summary>
        public bool CanReach(Vector2 origin, Health target)
        {
            if (AttackThroughWalls || target == null)
                return true;
            var collider = target.GetComponentInChildren<Collider2D>();
            var point = collider != null ? collider.ClosestPoint(origin) : (Vector2)target.transform.position;
            return LineOfSight.IsClear(origin, point, target.transform);
        }

        /// <summary>Yeni saldırı seriyi sürdürür mü (önceki saldırıdan beri geçen süre bekleme + pencere içinde mi)?</summary>
        public static bool ContinuesStreak(float sinceLastAttack, float cooldown) => sinceLastAttack <= cooldown + ComboWindow;

        private float lastAttackTime = float.NegativeInfinity;

        /// <summary>Sonraki kılıç vuruşunun hasar çarpanı; vuruşta tüketilir (1 = normal).</summary>
        public float PendingAttackMultiplier { get; set; } = 1f;

        /// <summary>Saldırı ve blok yönü: fare/sağ çubuk; hiç verilmediyse yürüme yönü.</summary>
        public Vector2 Aim => hasAim ? aim : movement != null ? movement.Facing : Vector2.down;

        public bool IsSwinging => Time.time < swingStartedAt + CurrentSwingSeconds;
        /// <summary>Kasırga dönüşü bu kat yavaş çizilir (360° göz kırpmasın).</summary>
        public const float WhirlSlowdown = 2.2f;
        private float CurrentSwingSeconds => SwingIsWhirl ? swingVisualSeconds * WhirlSlowdown : swingVisualSeconds;
        public float SwingVisualSeconds => swingVisualSeconds;
        public float SwingArc => HitsAllAround || SwingIsWhirl ? 360f : RawSwingArc;

        /// <summary>Kasırga: her kaçıncı savurma 360° döner (0 = yok; Whirlwind ayarlar).</summary>
        public int WhirlEvery { get; set; }
        /// <summary>Kasırga: dönen savurmanın ek hasarı (0.5 = %50).</summary>
        public float WhirlDamage { get; set; }
        /// <summary>Şu anki savurma Kasırga dönüşü mü?</summary>
        public bool SwingIsWhirl { get; private set; }
        /// <summary>Bir savurma 360° döndü (Kasırga; efekt için).</summary>
        public event System.Action Whirled;

        /// <summary>Kılıcın ve kalkanın görseli (Kalkan Fırlatma, Ruh Kılıçları kopyalar; yoksa null).</summary>
        public Sprite SwordSprite =>
            Equipment != null && Equipment.Weapon != null && Equipment.Weapon.weaponSprite != null ? Equipment.Weapon.weaponSprite
            : swingVisual != null ? swingVisual.sprite : null;
        /// <summary>Kalkanın ön görünüşü (takılı kalkandan; yoksa kalkan görseli).</summary>
        public Sprite ShieldSprite =>
            Equipment != null && Equipment.Shield != null && Equipment.Shield.shieldViews != null &&
            Equipment.Shield.shieldViews.Length > 0 && Equipment.Shield.shieldViews[0] != null ? Equipment.Shield.shieldViews[0]
            : shieldVisual != null ? shieldVisual.sprite : null;
        public Material SwordMaterial => swingVisual != null ? swingVisual.sharedMaterial : null;

        private float RawSwingArc => effectiveArc >= 0f ? effectiveArc : attackArc;

        /// <summary>Büyü Kılıcı: savurma koni yerine bütün çevreye vurur.</summary>
        public bool HitsAllAround => Equipment != null && Equipment.Effect(EquipmentEffect.ArcaneCircle) > 0f;

        /// <summary>Bütün çevreye vururken açı yükseltmeleri dairenin yarıçapını büyütür (açının artış oranının yarısı kadar).</summary>
        public const float ArcToRadius = 0.5f;

        public int BaseAttackDamage => attackDamage;
        public float CleaveFalloff
        {
            get => effectiveCleave >= 0f ? effectiveCleave : cleaveFalloff;
            set => effectiveCleave = Mathf.Clamp01(value);
        }

        /// <summary>Savurmada hitIndex'inci (0 = ilk) vurulan düşmanın hasarı: her sonraki falloff oranında azalır.</summary>
        public static int CleaveDamage(int damage, int hitIndex, float falloff) =>
            Mathf.Max(1, Mathf.RoundToInt(damage * Mathf.Pow(1f - Mathf.Clamp01(falloff), Mathf.Max(0, hitIndex))));
        public float BaseBlockReduction => blockReduction;

        /// <summary>Telefonda otomatik bloğun bir saldırıya kalkma şansı (SHA-200; PlayerUpgrades yazar).</summary>
        public float AutoBlockChance { get; set; } = Core.MobileTuning.AutoBlockBaseChance;
        /// <summary>Telefonda otomatik bloğun kusursuz denk gelme şansı (temel %30 + Kusursuz Blok; PlayerUpgrades yazar).</summary>
        public float AutoPerfectChance { get; set; } = TouchCombatAssist.PerfectChance;
        /// <summary>Telefonda otomatik kalkanın kalktığı açıya eklenen derece (Kaplumbağa Kalkanı; PlayerUpgrades yazar).</summary>
        public float AutoGuardArcBonus { get; set; }
        /// <summary>Telefonda öndeki mermiler hep karşılanır (Yansıtan Kalkan; PlayerUpgrades yazar).</summary>
        public bool AutoBlockProjectiles { get; set; }
        public float BaseKnockback => attackKnockback;
        public float BaseAttackArc => attackArc;
        public float BaseAttackRange => attackRange;
        public float BaseBlockMoveMultiplier => blockMoveMultiplier;
        public float BaseBlockArc => blockArc;
        public float BaseCleaveFalloff => cleaveFalloff;
        public float BlockArc =>
            Equipment != null && Equipment.Effect(EquipmentEffect.ArcaneBlockAll) > 0f ? 360f
                : effectiveBlockArc >= 0f ? effectiveBlockArc : blockArc;
        public float BlockStunSeconds { get; private set; }
        public float BlockReflectDamage { get; private set; }
        /// <summary>Bir sonraki savurma boss olmayan düşmanları doğrudan öldürür (Karşı Saldırı Tier 3).</summary>
        public bool PendingExecute { get; set; }
        /// <summary>
        /// Kılıç saat yönünde mi süpürüyor? Saldırı animasyonunun (iskelet) yönüne bağlı: kılıç sağ elde, sağdan sola
        /// (saat yönünün tersine) savrulur; yalnızca sağa bakışın karesi saat yönünde. Vuruş alanı ve savurma izi bunu izler.
        /// </summary>
        public static bool SweepsClockwise(int facing) => facing == Facing8.East;

        /// <summary>Şu anki savurmanın süpürme yönü.</summary>
        public bool SwingClockwise { get; private set; } = true;

        /// <summary>Şu anki savurma bloktan sonraki karşı vuruş mu?</summary>
        public bool SwingIsCounter { get; private set; }
        public float Knockback => effectiveKnockback >= 0f ? effectiveKnockback : attackKnockback;
        public float AttackRange => (effectiveRange >= 0f ? effectiveRange : attackRange) *
                                    (HitsAllAround ? 1f + ArcToRadius * Mathf.Max(0f, RawSwingArc / attackArc - 1f) : 1f) *
                                    Core.MobileTuning.WarriorRangeMultiplier;
        public float BlockMoveMultiplier => effectiveBlockMove >= 0f ? effectiveBlockMove : blockMoveMultiplier;
        public float AttackDamage => effectiveDamage >= 0f ? effectiveDamage : attackDamage;
        public float BlockReduction => Mathf.Clamp01((effectiveBlockReduction >= 0f ? effectiveBlockReduction : blockReduction) *
                                                     BlockEfficiency);

        /// <summary>Bloğun verimi (Büyü Kalkanı; yoksa 1).</summary>
        public float BlockEfficiency
        {
            get
            {
                var efficiency = Equipment != null ? Equipment.Effect(EquipmentEffect.BlockEfficiency) : 0f;
                return efficiency > 0f ? efficiency : 1f;
            }
        }

        /// <summary>Büyü Kılıcı'nın savurma hasarı çarpanı (yoksa 1).</summary>
        public float SwingDamageMultiplier
        {
            get
            {
                var multiplier = Equipment != null ? Equipment.Effect(EquipmentEffect.ArcaneSwingDamage) : 0f;
                return multiplier > 0f ? multiplier : 1f;
            }
        }
        public float CritChance => critChance;

        /// <summary>Kritik vuruşun çarpanı: genel ×2, eşyalardan (Gölge takımı) ve Kamp'tan (SHA-256) ekleme.</summary>
        public float CritDamageMultiplier =>
            CritMultiplier + MetaCritDamage + (Equipment != null ? Equipment.Effect(EquipmentEffect.CritDamageBonus) : 0f);

        /// <summary>Kamp gelişimlerinden kritik hasarı eklemesi (MetaProgression yazar).</summary>
        public float MetaCritDamage { get; set; }
        public float AttackCooldownSeconds => AttackTimer.Duration;
        public bool LastHitWasCritical { get; private set; }

        /// <summary>Yükseltmelerden gelen değerleri uygular (PlayerUpgrades çağırır).</summary>
        public void ApplyStats(float damage, float attackSpeed, float crit, float block)
        {
            effectiveDamage = Mathf.Max(0f, damage);
            effectiveBlockReduction = Mathf.Clamp01(block);
            critChance = Mathf.Clamp01(crit);
            // Saldırı hızı değişince (ör. Savaş Ritmi'nin her yükü) bekleme sıfırlanmasın: kalan süre taşınır.
            var previous = attackTimer;
            attackTimer = new Cooldown(attackCooldown / Mathf.Max(0.1f, attackSpeed));
            attackTimer.CarryRemaining(previous, Time.time);
        }
        /// <summary>İtme, savurma açısı, menzil ve blokta hareket hızı (yükseltmelerden; PlayerUpgrades çağırır).</summary>
        public void ApplyReach(float knockback, float arc, float range, float blockMove)
        {
            effectiveKnockback = Mathf.Max(0f, knockback);
            effectiveArc = Mathf.Clamp(arc, 1f, 360f);
            effectiveRange = Mathf.Max(bladeHilt + 0.05f, range);
            effectiveBlockMove = Mathf.Clamp01(blockMove);
            if (IsBlocking && movement != null)
                movement.SpeedMultiplier = BlockingSpeed;
        }

        /// <summary>Kalkan açısı, bloklanan saldırganın sersemlemesi ve ona yansıyan hasar (PlayerUpgrades çağırır).</summary>
        public void ApplyBlockEffects(float arc, float stunSeconds, float reflectDamage)
        {
            effectiveBlockArc = Mathf.Clamp(arc, 0f, 360f);
            BlockStunSeconds = Mathf.Max(0f, stunSeconds);
            BlockReflectDamage = Mathf.Max(0f, reflectDamage);
        }

        public int LastHitCount { get; private set; }
        public float AttackCooldownRemaining => AttackTimer.Remaining(Time.time);

        private Cooldown AttackTimer => attackTimer ??= new Cooldown(attackCooldown);

        public void SetVisuals(SpriteRenderer swing, SpriteRenderer shield)
        {
            swingVisual = swing;
            shieldVisual = shield;
        }

        /// <summary>Nişan (saldırı) yönünü ayarlar (sıfır yön yok sayılır). Karakterin baktığı yönü değiştirmez.</summary>
        public void SetAim(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;

            aim = direction.normalized;
            hasAim = true;
        }

        /// <summary>Saldırı yapıldıysa true (bekleme süresindeyse veya bloklarken false).</summary>
        /// <summary>
        /// Sınıfın temel saldırısı (PlayerClassLoadout, PlayerUpgrades değerleri okumadan önce): büyücüde temel okun
        /// hasarı ve beklemesi. Saldırı hızı ve Güç gibi yükseltmeler bunların üstüne işler.
        /// </summary>
        public void SetBaseAttack(int damage, float cooldownSeconds)
        {
            attackDamage = Mathf.Max(0, damage);
            attackCooldown = Mathf.Max(0.05f, cooldownSeconds);
            attackTimer = null;
        }

        /// <summary>Saldırı beklemesi dolduysa kullanır (büyücünün atışı; kılıç savurması TryAttack'te).</summary>
        public bool TryUseAttackTimer() => AttackTimer.TryUse(Time.time);

        /// <summary>Saldırı beklemesini seconds kadar uzatır (büyücünün element büyüsü daha uzun bekletir).</summary>
        public void DelayAttack(float seconds) => AttackTimer.Delay(seconds);

        /// <summary>Kritik mi: Gölge Adım gibi zorunlu kritik ya da şans. Zorunlu kritik harcanır.</summary>
        public bool RollCritical()
        {
            var critical = ForceNextCrit || Time.time <= CritWindowEnd || (critChance > 0f && Random.value < critChance);
            ForceNextCrit = false;
            CritWindowEnd = float.NegativeInfinity;
            LastHitWasCritical = critical;
            return critical;
        }

        /// <summary>Saldırı hareketini oynatır, vurmaz (büyü atarken asa savrulur).</summary>
        public void PlayGesture() => ShowSwing();

        public bool TryAttack()
        {
            if (!MeleeEnabled || IsBlocking || !AttackTimer.TryUse(Time.time))
                return false;

            SwingIsWhirl = WhirlEvery > 0 && (SwingIndex + 1) % WhirlEvery == 0;
            ShowSwing();
            LastHitWasCritical = ForceNextCrit || Time.time <= CritWindowEnd || (critChance > 0f && Random.value < critChance);
            ForceNextCrit = false;
            CritWindowEnd = float.NegativeInfinity;
            swingDamage = Mathf.RoundToInt(AttackDamage * PendingAttackMultiplier * SwingDamageMultiplier *
                                           (LastHitWasCritical ? CritDamageMultiplier : 1f));
            swingCritical = LastHitWasCritical;
            AttackStreak = ContinuesStreak(Time.time - lastAttackTime, AttackCooldownSeconds) ? AttackStreak + 1 : 1;
            if (IsCombo(AttackStreak))
                swingDamage += ComboBonusDamage;
            if (SwingIsWhirl)
                swingDamage = Mathf.RoundToInt(swingDamage * (1f + WhirlDamage));
            lastAttackTime = Time.time;
            SwingIsCounter = PendingAttackMultiplier > 1f;
            swingExecute = PendingExecute;
            PendingAttackMultiplier = 1f;
            PendingExecute = false;

            // Vuruşlar savurma boyunca, namlu düşmanın üstünden geçtiği anda iner.
            SwingIndex++;
            swingActive = true;
            swingSweptT = 0f;
            swingHits.Clear();
            LastHitCount = 0;
            SfxPlayer.Play(SfxId.SwordSwing);
            HitBladeAt(0f);
            Attacked?.Invoke(AttackStreak);
            if (SwingIsWhirl)
                Whirled?.Invoke();
            return true;
        }

        /// <summary>Kalkan elden bırakıldıysa (yere duvar olarak dikildi) blok yapılamaz.</summary>
        public bool CanBlock => Equipment == null || !Equipment.ShieldRemoved;

        /// <summary>Takılı kılıç savurmayla tuzak kırar mı (Meteorit Kılıç)?</summary>
        public bool BreaksTraps => Equipment != null && Equipment.HasAbility(EquipmentAbility.BreakTraps);

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        public void SetBlocking(bool blocking)
        {
            blocking &= CanBlock && MeleeEnabled;
            if (blocking && !IsBlocking)
                BlockStartedAt = Time.time;
            IsBlocking = blocking;
            if (movement == null)
                movement = GetComponent<PlayerMovement>();
            movement.SpeedMultiplier = blocking ? BlockingSpeed : 1f;
        }

        /// <summary>Blokta yürüme hızı; telefonda kalkan kendiliğinden kalktığı için yavaşlatmaz (SHA-245).</summary>
        private float BlockingSpeed =>
            Core.MobileTuning.Active && Core.MobileTuning.BlockKeepsFullSpeed ? 1f : BlockMoveMultiplier;

        /// <summary>Bu yönden gelen vuruşu şu an kalkanla karşılıyor mu?</summary>
        public bool Blocks(Vector2 hitDirection) => IsBlocking && MeleeMath.IsFrontal(Aim, hitDirection, BlockArc);

        public DamageInfo Filter(DamageInfo hit)
        {
            if (!Blocks(hit.Direction))
                return hit;

            RespondToBlock(hit);
            SfxPlayer.Play(SfxId.Block);
            Blocked?.Invoke(hit);
            var blocked = MeleeMath.ApplyBlock(hit, Aim, BlockReduction, BlockArc);
            BlockAbsorbed?.Invoke(hit.Amount - blocked.Amount,
                Upgrades.PerfectBlock.IsPerfect(Time.time - BlockStartedAt));
            return blocked;
        }

        /// <summary>Bloklanan saldırgan: sersemler (Sağlam Kalkan) ve/veya hasar alır (Kaplumbağa Kalkanı).</summary>
        private void RespondToBlock(DamageInfo hit)
        {
            if (hit.Source == null || (BlockStunSeconds <= 0f && BlockReflectDamage <= 0f))
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction == Faction.Player)
                return;
            var away = (Vector2)(attacker.transform.position - transform.position);
            if (BlockReflectDamage > 0f)
                attacker.TakeDamage(new DamageInfo(Mathf.RoundToInt(BlockReflectDamage), away, 0f, gameObject));
            if (BlockStunSeconds > 0f && !attacker.IsDead && attacker.TryGetComponent(out Stagger stagger))
                stagger.Apply(Vector2.zero, 0f, BlockStunSeconds);
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            equipment = GetComponent<PlayerEquipment>();
            if (swingVisual != null)
                swingVisual.enabled = false;
        }

        private void OnDisable()
        {
            swingActive = false;
            if (movement != null)
                SetBlocking(false);
            if (swingVisual != null)
                swingVisual.enabled = false;
            if (shieldVisual != null)
                shieldVisual.enabled = false;
        }

        private void Update()
        {
            UpdateSwingVisual();
            UpdateSwingHits();

            if (shieldVisual != null)
            {
                // Blokta kalkan önde durur.
                shieldVisual.enabled = IsBlocking;
                shieldVisual.transform.localPosition = Aim * 0.35f;
            }
        }

        private void UpdateSwingVisual()
        {
            if (swingVisual == null)
                return;

            var elapsed = Time.time - swingStartedAt;
            if (elapsed < 0f || elapsed >= SwordVisibleSeconds(AttackCooldownSeconds, CurrentSwingSeconds, SwingIsWhirl ? CurrentSwingSeconds : maxSwordVisibleSeconds))
            {
                swingVisual.enabled = false;
                return;
            }

            // Savuruş bitince kılıç son açıda bekler (t en çok 1).
            var t = elapsed / CurrentSwingSeconds;
            var angle = AimMath.SwingAngle(swingAimAngle, SwingArc, t, SwingClockwise);
            swingVisual.transform.localPosition = AimMath.FromAngle(angle) * swingRadius;
            // Kılıç sprite'ı yukarıyı gösterir; dışa bakması için açıdan 90 derece çıkarılır.
            swingVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
            swingVisual.sortingOrder = SwordSortingOrder(angle, swordFrontOrder, swordBehindOrder);
            swingVisual.enabled = true;
        }

        /// <summary>Kılıç görselinin ekranda kaldığı süre: saldırı bekleme süresi, savuruştan kısa ve üst sınırdan uzun olamaz.</summary>
        public static float SwordVisibleSeconds(float attackCooldown, float swingSeconds, float max) =>
            Mathf.Max(swingSeconds, Mathf.Min(attackCooldown, max));

        /// <summary>
        /// Kılıç karakterin üst tarafındayken (yukarı savuruş) arkada çizilir; 3/4 bakışta orası gövdenin arkasıdır.
        /// </summary>
        public static int SwordSortingOrder(float angleDegrees, int front, int behind) =>
            Mathf.Sin(angleDegrees * Mathf.Deg2Rad) > 0.35f ? behind : front;

        private void UpdateSwingHits()
        {
            if (!swingActive)
                return;

            var t = Mathf.Clamp01((Time.time - swingStartedAt) / CurrentSwingSeconds);
            AimMath.SweepSamples(swingSweptT, t, SwingArc, 10f, sweepSamples);
            foreach (var sample in sweepSamples)
                HitBladeAt(sample);
            swingSweptT = t;
            if (t >= 1f)
                swingActive = false;
        }

        /// <summary>Savurmanın t anındaki namlu kutusuna değen ve bu savurmada henüz vurulmamış düşmanlara vurur.</summary>
        private void HitBladeAt(float t)
        {
            var origin = (Vector2)transform.position;
            var angle = AimMath.SwingAngle(swingAimAngle, SwingArc, t, SwingClockwise);
            var direction = AimMath.FromAngle(angle);
            var length = Mathf.Max(0.05f, AttackRange - bladeHilt);
            var center = origin + direction * (bladeHilt + length * 0.5f);

            bladeHits.Clear();
            MeleeHitScanner.FindTargetsInBox(center, new Vector2(length, bladeWidth), angle, Faction.Enemy, bladeHits);
            foreach (var target in bladeHits)
            {
                if (swingHits.Contains(target) || !CanReach(origin, target))
                    continue;
                swingHits.Add(target);
                ApplyHit(target, origin, CleaveDamage(swingDamage, LastHitCount, CleaveFalloff), Knockback, 0f, swingCritical);
                LastHitCount++;
            }

            if (BreaksTraps)
            {
                MeleeHitScanner.FindBreakablesInBox(center, new Vector2(length, bladeWidth), angle, bladeBreaks);
                foreach (var breakable in bladeBreaks)
                {
                    breakable.Break();
                    if (breakable is Component component && component != null)
                        BrokeTrap?.Invoke(component.transform.position);
                }
            }
        }

        private void ApplyHit(Health target, Vector2 origin, int damage, float knockback, float stunSeconds, bool critical)
        {
            var direction = (Vector2)target.transform.position - origin;
            var wasAlive = !target.IsDead;
            // Karşı Saldırı Tier 3: boss ve elit olmayan düşman tek vuruşta ölür.
            if (swingExecute && target.GetComponent<Enemies.BossController>() == null &&
                target.GetComponent<Enemies.EnemyElite>() == null)
                damage = Mathf.Max(damage, target.Current);
            foreach (var modifier in GetComponents<IOutgoingDamageModifier>())
                damage = modifier.ModifyOutgoing(target, damage);
            var ignoresArmor = Equipment != null && Equipment.Effect(EquipmentEffect.IgnoreArmor) > 0f;
            var type = Equipment != null ? Equipment.WeaponType : DamageType.Physical;
            var dealt = target.TakeDamage(new DamageInfo(damage, direction, knockback, gameObject, critical, DamageKind.Hit,
                ignoresArmor, type));
            if (wasAlive && dealt > 0)
                SfxPlayer.Play(SfxId.SwordHit, target.transform.position);
            // Kılıcın hasar tipinin kendi vuruş etkisi (SHA-247).
            if (wasAlive)
                WeaponTypeTraits.Apply(gameObject, target, type, dealt);
            if (wasAlive)
                HitLanded?.Invoke(target, direction.normalized, knockback, dealt);
            if (wasAlive && target.IsDead && target.CountsAsKill)
                Killed?.Invoke(target);

            if (stunSeconds > 0f && !target.IsDead && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(direction.normalized * knockback, 0.15f, stunSeconds);
        }

        private void ShowSwing()
        {
            swingStartedAt = Time.time;
            swingAimAngle = AimMath.Angle(Aim);
            SwingClockwise = SweepsClockwise(Facing8.FromVector(Aim, movement == null || movement.DiagonalFacing));
            UpdateSwingVisual();
        }

        private void OnDrawGizmosSelected()
        {
            // Savurmanın başı, ortası ve sonundaki namlu kutuları.
            Gizmos.color = Color.red;
            var aimAngle = AimMath.Angle(movement != null ? Aim : Vector2.right);
            var length = AttackRange - bladeHilt;
            foreach (var t in new[] { 0f, 0.5f, 1f })
            {
                var angle = AimMath.SwingAngle(aimAngle, SwingArc, t, SwingClockwise);
                var center = (Vector2)transform.position + AimMath.FromAngle(angle) * (bladeHilt + length * 0.5f);
                Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(length, bladeWidth, 0f));
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
