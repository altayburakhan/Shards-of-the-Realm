using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Büyü takımı: Büyü Kılıcı'nın savurması bütün çevreye vurur (PlayerCombat; açı yükseltmeleri dairenin yarıçapını
    /// büyütür) ama hasarı tiere göre %80-%120'dir; maviden itibaren Z imlece doğru düşmanların içinden geçen büyülü bir dalga
    /// gönderir (mordan itibaren yavaşlatır, turuncuda vurduklarının arkasında ikinci dalga). Büyü Kalkanı'nın bloğu her
    /// yönden gelen saldırıyı karşılar, verimi tiere göre %50-%120'dir; turuncuda bloklanan saldırgan hassaslaşır (daha çok
    /// hasar alır). Takımda dalganın her isabeti olasılıkla geçici kalkan puanı verir.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Büyü dalgası (Z): menzil ve genişlik (birim), hız (birim/sn), yavaşlık oranı, bekleme (sn).</summary>
        public const float ArcaneWaveRange = 7f;
        public const float ArcaneWaveWidth = 1.2f;
        public const float ArcaneWaveSpeed = 14f;
        public const float ArcaneWaveSlowFraction = 0.5f;
        public const float ArcaneWaveCooldown = 6f;
        /// <summary>İkinci dalga: vurulanın ne kadar arkasında ve yarıçapı (birim).</summary>
        public const float ArcaneEchoOffset = 1f;
        public const float ArcaneEchoRadius = 1f;
        public const int ArcaneShieldPoints = 5;
        public const float SensitizeSeconds = 4f;
        public const float ArcaneFps = 16f;

        [Tooltip("Büyü dalgası (Z; sağa bakan hilal, uçarken döngü; çapa solda).")]
        [SerializeField] private Sprite[] arcaneWaveFrames = new Sprite[0];
        [Tooltip("İkinci dalga (turuncu; bir kez, çapa ortada).")]
        [SerializeField] private Sprite[] arcaneEchoFrames = new Sprite[0];

        private readonly Dictionary<Health, float> sensitized = new Dictionary<Health, float>();

        public Sprite[] ArcaneWaveFrames => arcaneWaveFrames;
        public Sprite[] ArcaneEchoFrames => arcaneEchoFrames;

        public void SetArcaneFrames(Sprite[] wave, Sprite[] echo)
        {
            arcaneWaveFrames = wave ?? new Sprite[0];
            arcaneEchoFrames = echo ?? new Sprite[0];
        }

        /// <summary>Düşman hassas mı (Büyü Kalkanı'yla bloklanan saldırgan)?</summary>
        public bool IsSensitized(Health enemy) =>
            enemy != null && sensitized.TryGetValue(enemy, out var until) && Time.time < until;

        /// <summary>Hassas düşmanın aldığı bütün hasar artar (Health.IncomingAmplifier zincirinde).</summary>
        private int SensitizedAmplify(Health target, int damage)
        {
            if (!IsSensitized(target))
                return damage;
            var bonus = Equipment.Effect(EquipmentEffect.BlockSensitize);
            return bonus > 0f ? damage + Mathf.Max(1, Mathf.RoundToInt(damage * bonus)) : damage;
        }

        /// <summary>Düşmanların aldığı bütün hasarın çarpanları (Health.IncomingAmplifier): Kristal boss bonusu, hassaslık.</summary>
        public int AmplifyIncoming(Health target, int damage) => SensitizedAmplify(target, CrystalAmplify(target, damage));

        /// <summary>Turuncu Büyü Kalkanı: bloklanan saldırgan hassaslaşır.</summary>
        private void ArcaneOnBlock(Health attacker)
        {
            if (Equipment.Effect(EquipmentEffect.BlockSensitize) <= 0f)
                return;
            if (sensitized.Count > 32)
            {
                var old = new List<Health>();
                foreach (var pair in sensitized)
                    if (pair.Key == null || Time.time >= pair.Value)
                        old.Add(pair.Key);
                foreach (var health in old)
                    sensitized.Remove(health);
            }
            sensitized[attacker] = Time.time + SensitizeSeconds;
        }

        /// <summary>
        /// Büyü dalgası (Z): imlece doğru düşmanların içinden geçer (duvarda durur); her birine hasar, mordan itibaren yavaşlık,
        /// turuncuda her vurulanın arkasında ikinci dalga. Takımda her isabet olasılıkla geçici kalkan puanı verir. İsabet
        /// sayısını döner.
        /// </summary>
        public int ArcaneWave(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ArcaneWaveDamage));
            if (damage <= 0)
                return 0;
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var reach = Mathf.Max(0.5f, ClearDistance(origin, direction, ArcaneWaveRange));
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            targets.Clear();
            MeleeHitScanner.FindTargetsInBox(origin + direction * (reach / 2f), new Vector2(reach, ArcaneWaveWidth), angle,
                Faction.Enemy, targets);
            var hits = new List<Health>(targets);
            var slow = Equipment.Effect(EquipmentEffect.ArcaneWaveSlow);
            foreach (var target in hits)
            {
                target.TakeDamage(new DamageInfo(damage, direction, 2f, gameObject));
                ArcaneShieldRoll();
                if (slow > 0f && !target.IsDead)
                    Chill.Apply(target, ArcaneWaveSlowFraction, slow);
            }
            var echo = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ArcaneEchoDamage));
            if (echo > 0)
                ArcaneEchoes(hits, direction, echo);
            SfxPlayer.Play(SfxId.ArcaneWave, origin);
            if (arcaneWaveFrames.Length > 0 && Application.isPlaying)
            {
                var holder = new GameObject("ArcaneWave");
                holder.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, angle));
                // Hilal dolu karelerinde (2-5) döngüyle uçar.
                var frames = arcaneWaveFrames.Length >= 5 ? new[] { arcaneWaveFrames[1], arcaneWaveFrames[2], arcaneWaveFrames[3], arcaneWaveFrames[4] }
                    : arcaneWaveFrames;
                var wave = EffectFlipbook.PlayLoop(frames, holder.transform, ArcaneFps, reach / ArcaneWaveSpeed, EffectMaterial,
                    EquipmentVfx.SortingOrder);
                if (wave != null)
                    wave.transform.rotation = holder.transform.rotation;
                EffectMover.Launch(holder, direction * ArcaneWaveSpeed, reach / ArcaneWaveSpeed);
            }
            return hits.Count;
        }

        /// <summary>Turuncu: her vurulanın arkasında küçük ikinci dalga; altındakiler (dalga başına bir kez) hasar alır.</summary>
        private void ArcaneEchoes(List<Health> hits, Vector2 direction, int damage)
        {
            var struck = new HashSet<Health>();
            foreach (var hit in hits)
            {
                if (hit == null)
                    continue;
                var at = (Vector2)hit.transform.position + direction * ArcaneEchoOffset;
                MeleeHitScanner.FindTargets(at, direction, ArcaneEchoRadius, 360f, Faction.Enemy, targets);
                foreach (var target in targets.ToArray())
                {
                    if (!struck.Add(target))
                        continue;
                    target.TakeDamageOverTime(damage, gameObject);
                    ArcaneShieldRoll();
                }
                SfxPlayer.Play(SfxId.ArcaneEcho, at);
                if (arcaneEchoFrames.Length > 0)
                    EffectFlipbook.Play(arcaneEchoFrames, at, 0f, ArcaneFps, EffectMaterial, EquipmentVfx.SortingOrder);
            }
        }

        /// <summary>Takım: dalganın bir isabeti olasılıkla geçici kalkan puanı verir.</summary>
        private void ArcaneShieldRoll()
        {
            var chance = Equipment.SetEffect(EquipmentEffect.SetArcaneShieldChance);
            if (chance > 0f && Roll() < chance)
                AddShieldPoints(ArcaneShieldPoints);
        }
    }
}
