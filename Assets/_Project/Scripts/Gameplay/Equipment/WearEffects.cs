using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Giysilerin (zırh, eldiven, ayakkabı) tier ve giysi takımı etkileri (Ekipman_Listesi.txt). Her takım kendi dosyasında
    /// (WearEffects.&lt;Takım&gt;.cs). Değerler PlayerEquipment.WearEffect / WearSetEffect'ten okunur. PlayerEquipment
    /// uyanınca eklenir (prefab'da olmasına gerek yok).
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public partial class WearEffects : MonoBehaviour, IIncomingDamageFilter, IOutgoingDamageModifier, IStatusDurationFilter
    {
        /// <summary>Giysinin kazandırdığı altın (Deri Eldiven); run'ın altın kasası dinler (World).</summary>
        public static event System.Action<int> GoldEarned;

        private static void EarnGold(int amount)
        {
            if (amount > 0)
                GoldEarned?.Invoke(amount);
        }

        /// <summary>Telefonda (SHA-246) Brigandin'in "eşikte takla hakları dolar" yerine azami canın bu kadarı.</summary>
        public const float MobileLastRunHeal = 0.15f;
        /// <summary>Telefonda (SHA-246) Gölge takımının "öldürünce takla hakkı" yerine azami canın bu kadarı.</summary>
        public const float MobileShadowKillHeal = 0.05f;

        /// <summary>Azami canın fraction kadarını iyileştirir.</summary>
        private void HealFraction(float fraction)
        {
            if (health != null && !health.IsDead && fraction > 0f)
                health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.Max * fraction)));
        }

        private PlayerEquipment equipment;
        private PlayerCombat combat;
        private PlayerDodge dodge;
        private PlayerUpgrades upgrades;
        private EquipmentEffects effects;
        private Health health;
        private readonly Dictionary<string, bool> groupOn = new Dictionary<string, bool>();
        private bool subscribed;

        /// <summary>Olasılıklı etkilerin zarı (0..1); testler sabit değer verebilir.</summary>
        public System.Func<float> Roll = () => Random.value;

        /// <summary>Zaman (testler elle verebilir).</summary>
        public System.Func<float> Clock = () => Time.time;

        private float Now => Clock();

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        private float Wear(EquipmentEffect effect) => Equipment.WearEffect(effect);
        private float WearSet(EquipmentEffect effect) => Equipment.WearSetEffect(effect);

        private void Awake() => Bind();

        private void Bind()
        {
            combat = GetComponent<PlayerCombat>();
            dodge = GetComponent<PlayerDodge>();
            upgrades = GetComponent<PlayerUpgrades>();
            effects = GetComponent<EquipmentEffects>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (subscribed)
                return;
            Bind();
            if (combat != null)
            {
                combat.HitLanded += OnHitLanded;
                combat.Killed += OnKilled;
                combat.Blocked += OnBlocked;
                combat.BlockAbsorbed += OnBlockAbsorbed;
            }
            Health.AnyDamaged += OnAnyDamaged;
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Evaded += OnEvaded;
            }
            if (dodge != null)
                dodge.Dodged += OnDodged;
            if (TryGetComponent(out ShieldBash bashing))
            {
                bashing.Bashed += OnBashed;
                bashing.HitLanded += OnBashHit;
            }
            MageSubscribe();
            subscribed = true;
        }

        private void OnDisable()
        {
            if (!subscribed)
                return;
            if (combat != null)
            {
                combat.HitLanded -= OnHitLanded;
                combat.Killed -= OnKilled;
                combat.Blocked -= OnBlocked;
                combat.BlockAbsorbed -= OnBlockAbsorbed;
            }
            Health.AnyDamaged -= OnAnyDamaged;
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Evaded -= OnEvaded;
            }
            if (dodge != null)
                dodge.Dodged -= OnDodged;
            if (TryGetComponent(out ShieldBash bashing))
            {
                bashing.Bashed -= OnBashed;
                bashing.HitLanded -= OnBashHit;
            }
            MageUnsubscribe();
            subscribed = false;
        }

        private void Update() => Tick();

        /// <summary>Zamana bağlı durumları ilerletir (Update'ten; testlerde elle).</summary>
        public void Tick()
        {
            if (dodge != null)
                dodge.DistanceBonus = Wear(EquipmentEffect.DodgeDistance);
            TickLinen();
            TickLeather();
            TickChain();
            TickStudded();
            TickRing();
            TickScale();
            TickBrigand();
            TickIron();
            var now = Now;
            var deltaTime = float.IsNegativeInfinity(lastTickAt) ? 0f : Mathf.Max(0f, now - lastTickAt);
            lastTickAt = now;
            TickPlate(deltaTime);
            TickKnight(deltaTime);
            TickShadow();
            TickDragon();
            TickCrystal(deltaTime);
            TickMage();
        }

        private float lastTickAt = float.NegativeInfinity;

        private GameObject lastBlockedSource;

        private void OnBlocked(DamageInfo hit)
        {
            lastBlockedSource = hit.Source;
            blockedHitSource = hit.Source;
        }

        private void OnBlockAbsorbed(int prevented, bool perfect)
        {
            FrontBlockGritBonus(prevented, perfect);
            ChainOnBlock(lastBlockedSource, perfect);
            lastBlockedSource = null;
        }

        /// <summary>Normal bölümdeki son düşman öldü (World/DungeonRun çağırır).</summary>
        public void OnRoomCleared() => LeatherOnRoomCleared();

        /// <summary>Yeni bölüm başladı (World/DungeonRun çağırır).</summary>
        public void OnRoomStarted()
        {
            LeatherOnRoomStarted();
            woundUsedThisRoom = false;
            rival = null;
            roarUsedThisRoom = false;
            lastRunUsedThisRoom = false;
        }

        public int ModifyOutgoing(Health target, int damage) =>
            Crystallize(target, Dragon(target, Shadow(target, Knight(target, Heavy(Brigand(Keen(target, HuntEmpower(CounterEmpower(target, damage)))))))));

        private void OnKilled(Health target)
        {
            LeatherOnKill();
            BrigandOnKill();
            KnightOnKill(target);
            ShadowOnKill(target);
        }

        private void OnAnyDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (target == null || target == health || dealt <= 0 || hit.Source != gameObject)
                return;
            if (hit.IsCritical && hit.Kind == DamageKind.Hit)
                LeatherOnCrit(target);
            if (target.IsDead && target.Faction == Faction.Enemy)
            {
                DragonOnEnemyDeath(target);
                MageOnKill();
            }
        }

        public DamageInfo Filter(DamageInfo hit)
        {
            if (hit.Amount <= 0)
                return hit;
            var amount = PaddingFilter(hit);
            amount = TrapFilter(hit, amount);
            amount = GritGuardFilter(amount);
            amount = PlateFilter(hit, amount);
            amount = BigHitFilter(amount);
            amount = DuelFilter(hit, amount);
            amount = ShadowFilter(amount);
            amount = BurningGuardFilter(hit, amount);
            amount = PhaseFilter(amount);
            // Kristal parçaları en son, kalan hasarı emer.
            amount = ShardFilter(amount);
            var knockback = BlockKnockback(hit) * (1f - Mathf.Clamp01(Wear(EquipmentEffect.KnockbackReduction)));
            if (WardSteadyNow)
                knockback = 0f;
            if (!Mathf.Approximately(knockback, hit.Knockback))
                return hit.With(amount, knockback);
            return amount != hit.Amount ? hit.With(amount, hit.Knockback) : hit;
        }

        private void OnHitLanded(Health target, Vector2 direction, float knockback, int dealt)
        {
            if (target == null || dealt <= 0)
                return;
            StreakOnHit(target, direction, dealt);
            CounterOnHit(target);
            OpenHole(target);
            RingOnHit(target);
            FuryOnHit(dealt);
            HeavyOnHit(target, direction);
            DragonOnHit(target);
            CrystallizeOnHit(target);
            KnightOnHit(target, direction);
        }

        private void OnDamaged(DamageInfo hit, int dealt)
        {
            if (dealt > 0)
            {
                PaddingOnHurt();
                MageOnHurt();
            }
            RingOnHurt(hit, blockedHitSource != null && blockedHitSource == hit.Source);
            if (dealt > 0)
            {
                Adapt(hit.Type);
                FuryOnHurt();
            }
            if (hit.Amount > 0 || blockedHitSource != null)
                RivetOnHurt(hit);
        }

        private void OnEvaded(DamageInfo hit)
        {
            // Telefonda takla yok: atılım anının (ve diğer dokunulmazlıkların) kaçırdığı vuruş sayılır (SHA-246).
            if (dodge != null && (dodge.IsDodging || (Core.MobileTuning.Active && health != null && health.IsInvulnerable)))
                LinenOnEvade();
        }

        private void OnDodged(Vector2 direction, float seconds)
        {
            LinenOnDodge();
            StuddedOnDodge();
            ShadowOnDodge();
            DragonOnDodge();
        }

        /// <summary>Koşula bağlı değer grubu: durum değişince açılır / kapanır (her karede yeniden hesaplanmaz).</summary>
        private void SetGroup(string key, bool on, params StatModifier[] modifiers)
        {
            groupOn.TryGetValue(key, out var was);
            if (was == on && !on)
                return;
            groupOn[key] = on;
            if (upgrades != null && upgrades.Stats != null)
                upgrades.SetTemporaryModifiers("wear:" + key, on ? modifiers : new StatModifier[0]);
        }

        /// <summary>Süreli değer eklemesi (EquipmentEffects'in süre sayacıyla).</summary>
        private void Timed(string key, StatModifier modifier, float seconds)
        {
            if (effects != null)
                effects.TemporaryStat("wear:" + key, modifier, seconds);
        }
    }
}
