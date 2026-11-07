using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Levha takımı.
    /// Levha Zırh, Sarsılmaz: savrulma az (mordan itibaren hiç); büyük tek vuruşların hasarı azalır; sersemletmeler kısa;
    /// bedel olarak Yıldırım zayıflığı (değer). Turuncuda Kale Duruşu: yerinde durdukça Zırh birikir, yürüyünce söner.
    /// Takımda zayıflık kalkar, Kale Duruşu büyür.
    /// Levha Eldiven, Ağır El: her birkaç savurmada bir Ağır Darbe (ek hasar, fazla itme, sersemletme; turuncuda duvara
    /// çarpan ek hasar). Takımda Kale Duruşu doluyken her savurma Ağır Darbe; yerinde dururken daha sert.
    /// Levha Çizme, Sarsıntı: takla bitince çevreye hasar (yavaşlatma, turuncuda sersemletme). Takımda takla Kale
    /// Duruşu'nu sıfırlamaz.
    /// </summary>
    public partial class WearEffects
    {
        public const int BigHitThreshold = 20;
        public const float BulwarkFadeSeconds = 2f;
        public const float QuakeRadius = 1.5f;
        public const float QuakeSlowSeconds = 1f;
        public const float HeavyPush = 4f;
        public const float WallCheckDistance = 0.7f;

        private float bulwark;
        private int shownBulwark = -1;
        private float shownPlateLightning = -1f;
        private bool wasDodging;
        private int heavyCounter;
        private int heavySwing = -1;
        private int countedSwing = -1;
        private static readonly Collider2D[] QuakeHits = new Collider2D[24];

        public float Bulwark => bulwark;

        private float BulwarkCap => Wear(EquipmentEffect.BulwarkMax) + WearSet(EquipmentEffect.WearSetBulwarkMax);

        private bool StandingStill =>
            TryGetComponent(out PlayerMovement movement) && movement.MoveInput.sqrMagnitude < 0.01f &&
            (dodge == null || !dodge.IsDodging);

        private int BigHitFilter(int amount)
        {
            var reduction = Wear(EquipmentEffect.BigHitReduction);
            return reduction > 0f && amount > BigHitThreshold ? EquipmentEffects.ReduceFlat(amount, reduction) : amount;
        }

        /// <summary>Bu savurma Ağır Darbe mi (savurma başına bir kez sayılır).</summary>
        private bool IsHeavySwing()
        {
            var every = Mathf.RoundToInt(Wear(EquipmentEffect.HeavyEvery));
            if (every <= 0 || combat == null)
                return false;
            var swing = combat.SwingIndex;
            if (swing != countedSwing)
            {
                countedSwing = swing;
                var always = WearSet(EquipmentEffect.WearSetBulwarkHeavy) > 0f && BulwarkCap > 0f && bulwark >= BulwarkCap - 0.01f;
                if (always || ++heavyCounter >= every)
                {
                    heavyCounter = 0;
                    heavySwing = swing;
                }
            }
            return heavySwing == swing;
        }

        private int Heavy(int damage)
        {
            if (!IsHeavySwing())
                return damage;
            var bonus = Wear(EquipmentEffect.HeavyDamage);
            if (StandingStill)
                bonus += WearSet(EquipmentEffect.WearSetStillHeavyDamage);
            return Mathf.RoundToInt(damage * (1f + bonus));
        }

        private void HeavyOnHit(Health target, Vector2 direction)
        {
            if (combat == null || heavySwing != combat.SwingIndex || target == null || target.IsDead)
                return;
            if (target.TryGetComponent(out Stagger stagger))
                stagger.Apply(direction.normalized * HeavyPush, 0.15f, Wear(EquipmentEffect.HeavyStun));
            var wall = Mathf.RoundToInt(Wear(EquipmentEffect.HeavyWallDamage));
            if (wall > 0 && HitsWall(target, direction))
                target.TakeDamage(new DamageInfo(wall, direction, 0f, gameObject));
        }

        /// <summary>Hedefin itildiği yönde hemen arkasında duvar (canı olmayan katı çarpıştırıcı) var mı?</summary>
        private static bool HitsWall(Health target, Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return false;
            foreach (var hit in Physics2D.RaycastAll(target.transform.position, direction.normalized, WallCheckDistance))
            {
                if (hit.collider == null || hit.collider.isTrigger || hit.collider.GetComponentInParent<Health>() != null)
                    continue;
                return true;
            }
            return false;
        }

        private void Quake()
        {
            var damage = Mathf.RoundToInt(Wear(EquipmentEffect.QuakeDamage));
            if (damage <= 0)
                return;
            Vector2 origin = transform.position;
            var slow = Wear(EquipmentEffect.QuakeSlow);
            var stun = Wear(EquipmentEffect.QuakeStun);
            var count = Physics2D.OverlapCircleNonAlloc(origin, QuakeRadius, QuakeHits);
            for (var i = 0; i < count; i++)
            {
                var target = QuakeHits[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Faction != Faction.Enemy)
                    continue;
                target.TakeDamage(new DamageInfo(damage, (Vector2)target.transform.position - origin, 0f, gameObject));
                if (slow > 0f)
                    Chill.Apply(target, slow, QuakeSlowSeconds);
                Stun(target, stun);
            }
        }

        private void TickPlate(float deltaTime)
        {
            // Takla bitti: Sarsıntı; Kale Duruşu (takım yoksa) sıfırlanır.
            var dodging = dodge != null && dodge.IsDodging;
            if (wasDodging && !dodging)
            {
                Quake();
                bulwark *= Mathf.Clamp01(WearSet(EquipmentEffect.WearSetBulwarkKeep));
            }
            wasDodging = dodging;

            var cap = BulwarkCap;
            var perSecond = Wear(EquipmentEffect.BulwarkPerSecond);
            if (perSecond > 0f && cap > 0f)
                bulwark = StandingStill
                    ? Mathf.Min(cap, bulwark + perSecond * deltaTime)
                    : Mathf.Max(0f, bulwark - cap / BulwarkFadeSeconds * deltaTime);
            else
                bulwark = 0f;
            var shown = Mathf.FloorToInt(bulwark);
            if (shown != shownBulwark)
            {
                shownBulwark = shown;
                SetGroup("bulwark", shown > 0, StatModifier.Add(PlayerStat.Armor, shown));
            }

            var lightning = WearSet(EquipmentEffect.WearSetPlateLightning);
            if (!Mathf.Approximately(lightning, shownPlateLightning))
            {
                shownPlateLightning = lightning;
                SetGroup("plate-lightning", lightning > 0f, StatModifier.Add(PlayerStat.LightningResistance, lightning));
            }
        }
    }
}
