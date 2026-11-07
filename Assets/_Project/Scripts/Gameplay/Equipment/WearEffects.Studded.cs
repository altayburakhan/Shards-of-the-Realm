using System.Collections.Generic;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Çivili takımı.
    /// Çivili Deri Zırh, Perçin Dikeni: seni yakın dövüşte vuran düşman Fiziksel hasar alır; mordan itibaren bloklanan
    /// vuruşta da (yarısı, turuncuda tamamı); turuncuda düşmanın Fiziksel direnci 3 sn düşer (Zırh Delme). Takımda kanatır.
    /// Çivili Eldiven, Çivili Yumruk: her vuruş düşmana bir Delik açar (3 sn), Delik başına Fiziksel direnç düşer;
    /// Delikler dolunca kanar. Takımda geri tepme Delik başına artar.
    /// Çivili Çizme, Dikenli Taban: takla yolundaki düşmanlar hasar alır (turuncuda kanar). Takımda takla sonrası geri
    /// tepme iki katı; Çivili Eldiven de varsa taklada Delik açılır.
    /// </summary>
    public partial class WearEffects
    {
        /// <summary>Bu kadar birimden yakın vuran "yakın dövüş" sayılır (oklar uzaktan gelir).</summary>
        public const float MeleeReach = 2.5f;
        public const float ArmorPierceSeconds = 3f;
        public const float HoleSeconds = 3f;
        public const float AfterDodgeThornSeconds = 1f;
        public const float SpikeRadius = 0.6f;

        private GameObject blockedHitSource;
        private float lastDodgeAt = float.NegativeInfinity;
        private float spikeUntil = float.NegativeInfinity;
        private readonly List<Health> spiked = new List<Health>();
        private static readonly Collider2D[] SpikeHits = new Collider2D[16];

        /// <summary>Düşmandaki Delik sayısı (Çivili Yumruk).</summary>
        public class Holes : MonoBehaviour
        {
            public int count;
            public float until;

            public int Active(float now) => now < until ? count : 0;
        }

        public static int HolesOn(Component target, float now) =>
            target != null && target.TryGetComponent(out Holes holes) ? holes.Active(now) : 0;

        private bool IsMelee(DamageInfo hit) =>
            hit.Kind == DamageKind.Hit && hit.Source != null && hit.Source != gameObject &&
            ((Vector2)(hit.Source.transform.position - transform.position)).sqrMagnitude <= MeleeReach * MeleeReach;

        private void RivetOnHurt(DamageInfo hit)
        {
            var blocked = blockedHitSource != null && blockedHitSource == hit.Source;
            blockedHitSource = null;
            var thorns = Wear(EquipmentEffect.RivetThorns);
            if (thorns <= 0f || !IsMelee(hit))
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction == Faction.Player)
                return;
            thorns += WearSet(EquipmentEffect.WearSetHoleThorns) * HolesOn(attacker, Now);
            if (blocked)
                thorns *= Wear(EquipmentEffect.RivetBlockFraction);
            if (Now - lastDodgeAt <= AfterDodgeThornSeconds)
                thorns *= Mathf.Max(1f, WearSet(EquipmentEffect.WearSetSpikeThornsMultiplier));
            var damage = Mathf.RoundToInt(thorns);
            if (damage <= 0)
                return;
            attacker.TakeDamage(new DamageInfo(damage, (Vector2)(attacker.transform.position - transform.position), 0f, gameObject));
            var pierce = Wear(EquipmentEffect.RivetArmorPierce);
            if (pierce > 0f && !attacker.IsDead)
                DamageResistances.On(attacker.gameObject).ShredFor("rivet", DamageType.Physical, pierce, ArmorPierceSeconds);
            Bleed(attacker, WearSet(EquipmentEffect.WearSetRivetBleedSeconds), WearSet(EquipmentEffect.WearSetRivetBleedDamage));
        }

        private void Bleed(Health target, float seconds, float damagePerSecond)
        {
            var perTick = Mathf.RoundToInt(damagePerSecond);
            if (seconds <= 0f || perTick <= 0 || target == null || target.IsDead)
                return;
            var bleeding = target.TryGetComponent(out Bleeding existing) ? existing : target.gameObject.AddComponent<Bleeding>();
            bleeding.Apply(seconds, 1, gameObject, perTick);
        }

        /// <summary>Düşmana bir Delik açar; Delikler dolarsa kanatır.</summary>
        private void OpenHole(Health target)
        {
            var per = Wear(EquipmentEffect.HolePierce);
            var max = Mathf.RoundToInt(Wear(EquipmentEffect.HoleMax));
            if (per <= 0f || max <= 0 || target == null || target.IsDead)
                return;
            var holes = target.TryGetComponent(out Holes existing) ? existing : target.gameObject.AddComponent<Holes>();
            var before = holes.Active(Now);
            holes.count = Mathf.Min(max, before + 1);
            holes.until = Now + HoleSeconds;
            DamageResistances.On(target.gameObject).ShredFor("holes", DamageType.Physical, per * holes.count, HoleSeconds);
            if (before < max && holes.count >= max)
                Bleed(target, Wear(EquipmentEffect.HoleBleedSeconds), Wear(EquipmentEffect.HoleBleedDamage));
        }

        private void StuddedOnDodge()
        {
            lastDodgeAt = Now;
            if (Wear(EquipmentEffect.SpikeStepDamage) <= 0f)
                return;
            spiked.Clear();
            spikeUntil = Now + (dodge != null ? dodge.Duration : 0.2f);
        }

        private void TickStudded()
        {
            if (Now >= spikeUntil)
                return;
            var damage = Mathf.RoundToInt(Wear(EquipmentEffect.SpikeStepDamage));
            var count = Physics2D.OverlapCircleNonAlloc(transform.position, SpikeRadius, SpikeHits);
            for (var i = 0; i < count; i++)
            {
                var target = SpikeHits[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Faction != Faction.Enemy || spiked.Contains(target))
                    continue;
                spiked.Add(target);
                target.TakeDamage(new DamageInfo(damage, (Vector2)(target.transform.position - transform.position), 0f, gameObject));
                Bleed(target, Wear(EquipmentEffect.SpikeStepBleedSeconds), Wear(EquipmentEffect.SpikeStepBleedDamage));
                if (WearSet(EquipmentEffect.WearSetSpikeHoles) > 0f)
                    OpenHole(target);
            }
        }
    }
}
