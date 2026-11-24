using System.Collections;
using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Yeni asa ve odak takımları (SHA-113; Ekipman_Listesi.txt "ASALAR"). Element güçlendiren dört takımın
    /// (MageCasting.Gear) yanında kendine özgü mekanikleri olanlar:
    /// - Buz: Su hasarı veren büyüler Buzlanma yükü ekler, 3 yükte düşman donar (Chill.AddFrost); Buz Kalbi çözülme
    ///   hasarı verir; takımda donan düşman kalkan puanı verir.
    /// - Kan: büyü hasarının bir kısmı can olur; Kan Kadehi canın yarının altındayken büyüleri güçlendirir; takımda
    ///   büyüyle öldürmek can verir.
    /// - Kemik: büyüyle ölen düşmandan ruh çıkar, en yakın düşmana uçar; Kafatası ruhu güçlendirir; takımda ruh can verir.
    /// - Hiçlik: her n. element büyüsünün ilk değdiği yerde girdap açılır, düşmanları içine çeker; Hiçlik Küresi girdaba
    ///   hasar verdirir; takımda girdap kapanırken patlar.
    /// - Kadim: çubuğa yuva ekler, dolu çubukla atışı güçlendirir; Kadim Tomar üçlü türetmeyi açar ve güçlendirir; takımda
    ///   dolu çubukla atışın ek beklemesi kısalır (SyncBar ve Cast'te).
    /// </summary>
    public partial class MageCasting
    {
        /// <summary>Kan Kadehi: can bu oranın altındayken.</summary>
        public const float LowHealthThreshold = 0.5f;
        /// <summary>Ruhun temel hasarı (Güç'le ölçeklenir; Kafatası ekler).</summary>
        public const int SoulBaseDamage = 5;
        public const float SoulRange = 7f;
        public const float SoulSpeed = 7f;
        public const float VortexRadius = 2.2f;
        public const float VortexSeconds = 1.5f;
        public const float VortexPullSpeed = 3.5f;
        private const float VortexTick = 0.1f;

        private float lifestealCarry;
        private int vortexCasts;
        private bool vortexArmed;
        private EquipmentEffects gearEffects;
        private readonly List<Health> staffTargets = new List<Health>();

        private Health OwnHealth => ownHealth != null ? ownHealth : ownHealth = GetComponent<Health>();
        private EquipmentEffects GearEffects => gearEffects != null ? gearEffects : gearEffects = GetComponent<EquipmentEffects>();

        /// <summary>Asa + odak takımı bonusu (ikisi aynı takımdansa).</summary>
        public float SetGearEffect(EquipmentEffect effect) => Gear != null ? Gear.SetEffect(effect) : 0f;

        /// <summary>Asa ve odağın element büyüsüne çarpanı: Kan Kadehi (düşük can) ve Kadim Tomar (üçlü element).</summary>
        public float StaffSpellMultiplier(ElementSpell spell)
        {
            var bonus = 0f;
            var health = OwnHealth;
            if (health != null && health.Max > 0 && health.Current < health.Max * LowHealthThreshold)
                bonus += GearEffect(EquipmentEffect.FocusLowHealthPower);
            if (spell.HasTriple)
                bonus += GearEffect(EquipmentEffect.FocusTripleDamage);
            return 1f + bonus;
        }

        /// <summary>Element büyüsü atıldı: Hiçlik Asası sayar, sırası gelince sonraki isabette girdap açılır.</summary>
        private void StaffOnCast()
        {
            var every = Mathf.RoundToInt(GearEffect(EquipmentEffect.StaffVortexEvery));
            if (every <= 0)
            {
                vortexCasts = 0;
                vortexArmed = false;
                return;
            }
            vortexCasts++;
            if (vortexCasts % every == 0)
                vortexArmed = true;
        }

        /// <summary>Büyücünün verdiği hasar: buzlanma, can çalma, ruh, girdap ve takımın öldürme canı.</summary>
        private void OnStaffDamaged(Health target, DamageInfo hit, int dealt)
        {
            if (!isActiveAndEnabled || target == null || hit.Source != gameObject || target.Faction != Faction.Enemy ||
                dealt <= 0)
                return;
            var directHit = hit.Kind == DamageKind.Hit;
            if (directHit)
            {
                Lifesteal(dealt);
                if (vortexArmed)
                {
                    vortexArmed = false;
                    if (Application.isPlaying)
                        StartCoroutine(Vortex(target.transform.position));
                }
                if (!target.IsDead && hit.Type == DamageType.Water)
                    Frost(target);
            }
            if (!target.IsDead || !target.CountsAsKill)
                return;
            HealSelf(Mathf.RoundToInt(SetGearEffect(EquipmentEffect.SetKillHeal)));
            var chance = GearEffect(EquipmentEffect.StaffSoulChance);
            if (chance > 0f && Random.value < chance)
                ReleaseSoul(target.transform.position, target);
        }

        private void HealSelf(int amount)
        {
            if (amount > 0 && OwnHealth != null && !OwnHealth.IsDead)
                OwnHealth.Heal(amount);
        }

        /// <summary>Kan Asası: hasarın bir oranı can olur (küsurat birikir).</summary>
        private void Lifesteal(int dealt)
        {
            var rate = GearEffect(EquipmentEffect.StaffLifesteal);
            if (rate <= 0f)
                return;
            lifestealCarry += dealt * rate;
            var whole = Mathf.FloorToInt(lifestealCarry);
            if (whole <= 0)
                return;
            lifestealCarry -= whole;
            HealSelf(whole);
        }

        /// <summary>Buz Asası: Buzlanma yükü; donarsa takım kalkan puanı verir.</summary>
        private void Frost(Health target)
        {
            var freeze = GearEffect(EquipmentEffect.StaffFrostFreeze);
            if (freeze <= 0f)
                return;
            var chill = Chill.On(target);
            if (chill == null)
                return;
            var thaw = Mathf.RoundToInt(GearEffect(EquipmentEffect.FocusThawDamage));
            if (chill.AddFrost(freeze, thaw, gameObject) && chill.IsFrozen)
            {
                var ward = Mathf.RoundToInt(SetGearEffect(EquipmentEffect.SetFrozenWard));
                if (ward > 0 && GearEffects != null)
                    GearEffects.AddShieldPoints(ward);
                Spark((Vector2)target.transform.position + Vector2.up * 0.5f, ElementIcon(MagicElement.Water), 0.9f);
            }
        }

        /// <summary>Kemik Asa: ölen düşmandan ruh çıkar, en yakın canlı düşmana uçar.</summary>
        private void ReleaseSoul(Vector2 at, Health dead)
        {
            HealSelf(Mathf.RoundToInt(SetGearEffect(EquipmentEffect.SetSoulHeal)));
            if (!Application.isPlaying)
                return;
            MeleeHitScanner.FindTargets(at, Vector2.right, SoulRange, 360f, Faction.Enemy, staffTargets);
            Health nearest = null;
            var best = float.MaxValue;
            foreach (var other in staffTargets)
            {
                if (other == null || other == dead || other.IsDead)
                    continue;
                var distance = ((Vector2)other.transform.position - at).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = other;
                }
            }
            Spark(at + Vector2.up * 0.3f, ElementSprite(MagicElement.Steam), 1f);
            if (nearest == null)
                return;
            var power = Combat.BaseAttackDamage > 0 ? Combat.AttackDamage / Combat.BaseAttackDamage : 1f;
            var damage = Mathf.Max(1, Mathf.RoundToInt((SoulBaseDamage + GearEffect(EquipmentEffect.FocusSoulDamage)) * power));
            var direction = ((Vector2)nearest.transform.position - at).normalized;
            SpawnBolt(at, direction, damage, false, DamageType.Rot, 0f, SoulSpeed, SoulRange + 1f, 1.2f,
                ElementSprite(MagicElement.Steam), null);
            SfxPlayer.Play(SfxId.ArcaneEcho, at);
        }

        /// <summary>Hiçlik Asası: girdap düşmanları merkezine çeker; Küre hasar verdirir, takımda kapanırken patlar.</summary>
        private IEnumerator Vortex(Vector2 at)
        {
            var holder = new GameObject("MageVortex");
            holder.transform.position = at;
            var effects = GearEffects;
            if (effects != null && effects.RiftFrames.Length > 0)
                EffectFlipbook.PlayLoop(effects.RiftFrames, holder.transform, EquipmentEffects.RiftFps, VortexSeconds,
                    effects.EffectMaterial, EquipmentVfx.SortingOrder);
            SfxPlayer.Play(SfxId.ArcaneEcho, at);
            var perSecond = GearEffect(EquipmentEffect.FocusVortexDamage);
            var carry = 0f;
            var elapsed = 0f;
            while (elapsed < VortexSeconds)
            {
                MeleeHitScanner.FindTargets(at, Vector2.right, VortexRadius, 360f, Faction.Enemy, staffTargets);
                carry += perSecond * VortexTick;
                var tickDamage = Mathf.FloorToInt(carry);
                carry -= tickDamage;
                foreach (var target in staffTargets.ToArray())
                {
                    if (target == null || target.IsDead)
                        continue;
                    var toCenter = at - (Vector2)target.transform.position;
                    if (toCenter.sqrMagnitude > 0.04f && target.TryGetComponent(out Stagger stagger))
                        stagger.Apply(toCenter.normalized * VortexPullSpeed, VortexTick * 1.5f);
                    if (tickDamage > 0)
                        target.TakeDamageOverTime(tickDamage, gameObject, DamageKind.Rot);
                }
                elapsed += VortexTick;
                yield return new WaitForSeconds(VortexTick);
            }
            var burst = Mathf.RoundToInt(SetGearEffect(EquipmentEffect.SetVortexBurst));
            if (burst > 0)
            {
                MeleeHitScanner.FindTargets(at, Vector2.right, VortexRadius, 360f, Faction.Enemy, staffTargets);
                foreach (var target in staffTargets.ToArray())
                    if (target != null && !target.IsDead)
                        target.TakeDamageOverTime(burst, gameObject, DamageKind.Rot);
                if (effects != null && effects.RiftFrames.Length > 0)
                    EffectFlipbook.Play(effects.RiftFrames, at, 0f, EquipmentEffects.RiftFps * 2f, effects.EffectMaterial,
                        EquipmentVfx.SortingOrder);
            }
            Destroy(holder);
        }
    }
}
