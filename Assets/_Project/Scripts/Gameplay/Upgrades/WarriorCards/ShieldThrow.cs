using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Kalkan Fırlatma (SHA-158): yakında (kılıç menzilinde) düşman yokken Range içindeki en yakın düşmana kalkan
    /// kendiliğinden fırlatılır, döne döne düşmandan düşmana seker ve geri döner. Kalkan yokken (duvar olarak dikili)
    /// fırlatılmaz. Hasar kılıç hasarına göre (PlayerStat.ShieldThrowDamage), sekme sayısı ShieldThrowBounces.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class ShieldThrow : MonoBehaviour
    {
        public const float Range = 5f;
        public const float BounceRange = 3f;
        public const float CooldownSeconds = 3f;
        public const float Speed = 11f;
        public const float Spin = -900f;
        public const float Knockback = 2f;
        /// <summary>Kılıç menzilinin bu kadar ötesinde düşman varsa fırlatılmaz (kılıçla vurulur).</summary>
        public const float MeleeMargin = 0.6f;

        private readonly HashSet<Health> struck = new HashSet<Health>();
        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private SpriteRenderer body;
        private float readyAt;
        private int bouncesLeft;
        private int damage;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            upgrades = GetComponent<PlayerUpgrades>();
            body = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            if (Time.time < readyAt || !combat.MeleeEnabled || !combat.CanBlock || combat.IsBlocking)
                return;
            var from = (Vector2)transform.position;
            if (WarriorTargets.Nearest(from, combat.AttackRange + MeleeMargin) != null)
                return;
            var target = WarriorTargets.Nearest(from, Range);
            if (target == null)
                return;
            Throw(target);
        }

        /// <summary>Kalkanı hedefe fırlatır (testlerde elle çağrılabilir).</summary>
        public void Throw(Health target)
        {
            readyAt = Time.time + CooldownSeconds;
            struck.Clear();
            bouncesLeft = Mathf.RoundToInt(Stat(PlayerStat.ShieldThrowBounces));
            damage = Mathf.Max(1, Mathf.RoundToInt(combat.AttackDamage * Mathf.Max(0.1f, Stat(PlayerStat.ShieldThrowDamage))));
            var art = combat.ShieldSprite != null ? combat.ShieldSprite : combat.SwordSprite;
            var blade = FlyingBlade.Launch(transform.position, art, Color.white, null, body, target, Speed, Spin, 0f, transform, OnArrived);
            // 3. seviye görseli (SHA-260): kalkanın arkasında sönen altın kopyalar.
            if (upgrades != null && upgrades.HasMastery(MasteryVisual.ShieldTrail))
            {
                var trail = blade.gameObject.AddComponent<AfterimageTrail>();
                if (TryGetComponent(out MasteryVisuals visuals))
                    trail.Material = visuals.SilhouetteMaterial;
            }
            SfxPlayer.Play(SfxId.SwordSwing, transform.position);
        }

        private Health OnArrived(Health target)
        {
            if (target != null && !target.IsDead)
            {
                struck.Add(target);
                var away = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
                target.TakeDamage(new DamageInfo(damage, away, Knockback, gameObject));
                SfxPlayer.Play(SfxId.ShieldBash, target.transform.position);
            }
            if (bouncesLeft <= 0 || target == null)
                return null;
            bouncesLeft--;
            return WarriorTargets.Nearest(target.transform.position, BounceRange, struck);
        }
    }
}
