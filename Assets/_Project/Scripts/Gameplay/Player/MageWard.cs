using System;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Büyücünün Kamp korumaları (SHA-90; değerleri MetaProgression yazar, 0 kapalı). Mana Kalkanı: hasar almadan
    /// WardRechargeSeconds geçince Capacity puanlık kalkan tam dolar, gelen hasarı önce o karşılar. Toprak Zırhı: Toprak
    /// içeren atıştan sonra EarthArmorSeconds boyunca EarthArmor oranında az hasar. Su Şifası: Su içeren her atış
    /// WaterMend kadar can yeniler.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class MageWard : MonoBehaviour, IIncomingDamageFilter
    {
        public const float RechargeSeconds = MetaUpgradeDefinition.WardRechargeSeconds;
        public const float EarthSeconds = MetaUpgradeDefinition.EarthArmorSeconds;

        /// <summary>Kalkanın dolunca tuttuğu puan (0: kalkan yok).</summary>
        public int Capacity { get; set; }
        public float EarthArmor { get; set; }
        public int WaterMend { get; set; }

        /// <summary>Kalkanda kalan puan.</summary>
        public int Points { get; private set; }

        /// <summary>Toprak Zırhı şu an açık mı?</summary>
        public bool EarthActive => EarthArmor > 0f && Clock() < earthUntil;

        public static Func<float> Clock = () => Time.time;

        public event Action Changed;

        private Health health;
        private MageCasting caster;
        private float lastHitAt = float.NegativeInfinity;
        private float earthUntil = -1f;

        private void Awake()
        {
            health = GetComponent<Health>();
            caster = GetComponent<MageCasting>();
        }

        private void OnEnable()
        {
            if (health == null)
                Awake();
            if (caster != null)
                caster.SpellCast += OnSpellCast;
        }

        private void OnDisable()
        {
            if (caster != null)
                caster.SpellCast -= OnSpellCast;
        }

        /// <summary>Kalkanı hemen doldurur (bölüm başı, Kristal Koza).</summary>
        public void Refill()
        {
            if (Points == Capacity)
                return;
            Points = Mathf.Max(0, Capacity);
            Changed?.Invoke();
        }

        public DamageInfo Filter(DamageInfo hit)
        {
            if (hit.Amount <= 0)
                return hit;
            lastHitAt = Clock();
            var amount = hit.Amount;
            if (EarthActive)
                amount = DamageReduction.Reduce(amount, EarthArmor);
            if (Points > 0)
            {
                var used = Mathf.Min(Points, amount);
                Points -= used;
                amount -= used;
                Changed?.Invoke();
            }
            return amount != hit.Amount ? hit.With(amount, hit.Knockback) : hit;
        }

        /// <summary>Atış: Su içeriyorsa can, Toprak içeriyorsa kısa süre zırh.</summary>
        public void OnSpellCast(ElementSpell? spell, bool around)
        {
            if (!spell.HasValue)
                return;
            if (WaterMend > 0 && Includes(spell.Value, MagicElement.Water) && health != null && !health.IsDead)
                health.Heal(WaterMend);
            if (EarthArmor > 0f && Includes(spell.Value, MagicElement.Earth))
                earthUntil = Clock() + EarthSeconds;
        }

        /// <summary>Büyüde verilen temel elementi içeren bir element var mı?</summary>
        public static bool Includes(ElementSpell spell, MagicElement baseElement)
        {
            for (var i = 0; i < ElementRecipes.ElementCount; i++)
                if (spell.CountOf((MagicElement)i) > 0 && ElementRecipes.Contains((MagicElement)i, baseElement))
                    return true;
            return false;
        }

        /// <summary>Hasar almadan RechargeSeconds geçtiyse kalkan dolar (Update'ten; testlerde elle).</summary>
        public void Tick(float now)
        {
            if (Capacity > 0 && Points < Capacity && now - lastHitAt >= RechargeSeconds)
                Refill();
        }

        private void Update() => Tick(Clock());
    }
}
