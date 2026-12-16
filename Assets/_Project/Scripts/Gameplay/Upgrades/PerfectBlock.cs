using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Kusursuz Blok (Muhafız): kalkan vuruştan en çok WindowSeconds önce kaldırıldıysa bloklanan vuruş çevreye bir şok
    /// dalgası yollar. Tier 1: yakındaki düşmanları iter. Tier 2: ayrıca sersemletir. Tier 3: ayrıca kılıç hasarının bir
    /// oranı kadar hasar verir ve yuvarlanma haklarını doldurur. Değerler tier'dan gelir (PlayerUpgrades değerleri).
    /// Art arda çok vuruş (ör. ok yağmuru) tek dalga çıkarsın diye kısa bir bekleme süresi vardır.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class PerfectBlock : MonoBehaviour
    {
        /// <summary>Kalkanı vuruştan en çok bu kadar sn önce kaldırmak kusursuz bloktur.</summary>
        public const float WindowSeconds = 0.2f;
        /// <summary>Şok dalgasının yarıçapı (birim).</summary>
        public const float Radius = 2f;
        /// <summary>İki dalga arası en kısa süre (sn).</summary>
        public const float CooldownSeconds = 0.5f;
        public static readonly Color WaveColor = new Color(1f, 0.9f, 0.55f);

        private readonly HashSet<Health> struck = new HashSet<Health>();
        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private PlayerDodge dodge;
        private float readyAt = float.NegativeInfinity;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        public float Knockback => Stat(PlayerStat.PerfectBlockKnockback);
        public float StunSeconds => Stat(PlayerStat.PerfectBlockStunSeconds);
        public int Damage => Mathf.RoundToInt(combat.AttackDamage * Stat(PlayerStat.PerfectBlockDamage));
        public bool ResetsDodge => Stat(PlayerStat.PerfectBlockDodgeReset) > 0f;

        /// <summary>Kalkan kaldırıldıktan bu kadar sn sonra gelen vuruş kusursuz blok mu?</summary>
        public static bool IsPerfect(float sinceBlockStarted) => sinceBlockStarted >= 0f && sinceBlockStarted <= WindowSeconds;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            upgrades = GetComponent<PlayerUpgrades>();
            dodge = GetComponent<PlayerDodge>();
        }

        private void OnEnable() => combat.Blocked += OnBlocked;

        private void OnDisable() => combat.Blocked -= OnBlocked;

        /// <summary>Blok olayı: kalkan yeni kaldırıldıysa şok dalgası (testlerde elle çağrılabilir).</summary>
        public void OnBlocked(DamageInfo hit)
        {
            if (!IsPerfect(Time.time - combat.BlockStartedAt) || Time.time < readyAt)
                return;
            readyAt = Time.time + CooldownSeconds;
            Shockwave();
        }

        /// <summary>Çevredeki düşmanları iter, sersemletir ve (varsa) hasar verir. Etkilenen düşman sayısı.</summary>
        public int Shockwave()
        {
            var knockback = Knockback;
            var stun = StunSeconds;
            var damage = Damage;
            if (knockback <= 0f && stun <= 0f && damage <= 0)
                return 0;

            var center = (Vector2)transform.position;
            struck.Clear();
            foreach (var collider in Physics2D.OverlapCircleAll(center, Radius))
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Faction != Faction.Enemy || !struck.Add(target))
                    continue;
                var away = (Vector2)target.transform.position - center;
                away = away.sqrMagnitude > 0.0001f ? away.normalized : combat.Aim;
                if (damage > 0)
                    target.TakeDamage(new DamageInfo(damage, away, 0f, gameObject));
                if (!target.IsDead && target.TryGetComponent(out Stagger stagger))
                    stagger.Apply(away * knockback, target.KnockbackSeconds, stun);
            }

            // 3. kademe: yuvarlanma hakları ve Gerilim barı dolar.
            if (ResetsDodge && dodge != null)
                dodge.RestoreCharges();
            if (ResetsDodge && TryGetComponent(out PlayerGrit grit))
                grit.Fill();
            if (Application.isPlaying)
            {
                var effects = GetComponent<EquipmentEffects>();
                EquipmentVfx.Burst(center, Radius, WaveColor, effects != null ? effects.EffectMaterial : null);
                // 3. seviye görseli (SHA-260): altın halka ve ışık patlaması.
                if (upgrades != null && upgrades.HasMastery(MasteryVisual.PerfectBurst))
                    BlockBurst.Spawn(center, Radius, effects != null ? effects.EffectMaterial : null);
                SfxPlayer.Play(SfxId.ShieldBash, center);
            }
            return struck.Count;
        }
    }
}
