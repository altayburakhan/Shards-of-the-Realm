using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Kılıcın hasar tipinin kendi vuruş etkisi (SHA-247): tipli her kılıç, beyazından itibaren, vuruşta tipine özgü küçük
    /// bir etki uygular. Değerler vurulan hasara göre ölçeklenir (bölümle ve güçlenmeyle birlikte büyür). Eşyanın kendi
    /// etkileri (ör. Magma Kılıcı'nın yakması) bunun üstüne gelir; aynı türden daha güçlü bir etki sürüyorsa ezilmez.
    /// </summary>
    public static class WeaponTypeTraits
    {
        /// <summary>Ateş: FireSeconds boyunca saniyede vuruş hasarının FireFraction'ı kadar yanma.</summary>
        public const float FireSeconds = 2f;
        public const float FireFraction = 0.15f;
        /// <summary>Su: WaterSeconds boyunca WaterSlow oranında yavaşlatma.</summary>
        public const float WaterSlow = 0.25f;
        public const float WaterSeconds = 1.5f;
        /// <summary>Şimşek: LightningChance olasılıkla LightningRadius içindeki en yakın başka düşmana vuruşun LightningFraction'ı.</summary>
        public const float LightningChance = 0.25f;
        public const float LightningFraction = 0.6f;
        public const float LightningRadius = 3f;
        /// <summary>Ses: SoundChance olasılıkla SoundStunSeconds sersemletme.</summary>
        public const float SoundChance = 0.15f;
        public const float SoundStunSeconds = 0.5f;
        /// <summary>Çürüme: RotSeconds boyunca saniyede vuruş hasarının RotFraction'ı.</summary>
        public const float RotSeconds = 3f;
        public const float RotFraction = 0.1f;
        /// <summary>Zehir: PoisonSeconds boyunca saniyede vuruş hasarının PoisonFraction'ı.</summary>
        public const float PoisonSeconds = 4f;
        public const float PoisonFraction = 0.1f;
        /// <summary>Kan: vuruş hasarının BloodLifesteal'i kadar can.</summary>
        public const float BloodLifesteal = 0.05f;

        /// <summary>Olasılık zarı (0..1); testler sabit değer verebilir.</summary>
        public static System.Func<float> Roll = () => Random.value;

        /// <summary>Oyuncunun kılıç vuruşundan sonra (dealt: verilen hasar).</summary>
        public static void Apply(GameObject attacker, Health target, DamageType type, int dealt)
        {
            if (target == null || dealt <= 0)
                return;
            switch (type)
            {
                case DamageType.Fire:
                    if (!target.IsDead && !Burn.IsBurningNow(target))
                        Burn.Ignite(target, FireSeconds, PerSecond(dealt, FireFraction), attacker);
                    break;
                case DamageType.Water:
                    Chill.Apply(target, WaterSlow, WaterSeconds);
                    break;
                case DamageType.Lightning:
                    if (Roll() < LightningChance)
                        Arc(attacker, target, Mathf.Max(1, Mathf.RoundToInt(dealt * LightningFraction)));
                    break;
                case DamageType.Sound:
                    if (!target.IsDead && Roll() < SoundChance && target.TryGetComponent(out Stagger stagger))
                        stagger.Apply(Vector2.zero, 0f, SoundStunSeconds);
                    break;
                case DamageType.Rot:
                    if (!Rot.IsRottingNow(target))
                        Rot.Infect(target, RotSeconds, PerSecond(dealt, RotFraction), attacker);
                    break;
                case DamageType.Poison:
                    Poisoned(attacker, target, PerSecond(dealt, PoisonFraction));
                    break;
                case DamageType.Blood:
                    if (attacker != null && attacker.TryGetComponent(out Health self) && !self.IsDead)
                        self.Heal(Mathf.Max(1, Mathf.RoundToInt(dealt * BloodLifesteal)));
                    break;
            }
        }

        private static int PerSecond(int dealt, float fraction) => Mathf.Max(1, Mathf.RoundToInt(dealt * fraction));

        private static void Poisoned(GameObject attacker, Health target, int perSecond)
        {
            if (target.IsDead)
                return;
            var poison = target.TryGetComponent(out Poison existing) ? existing : target.gameObject.AddComponent<Poison>();
            if (poison.IsPoisoned && poison.DamagePerTick >= perSecond)
                return;
            poison.Apply(PoisonSeconds, perSecond, 1f, attacker);
        }

        /// <summary>Şimşek sıçraması: vurulanın yakınındaki en yakın başka düşmana.</summary>
        private static void Arc(GameObject attacker, Health from, int damage)
        {
            Vector2 origin = from.transform.position;
            Health best = null;
            var bestDistance = float.MaxValue;
            foreach (var collider in Physics2D.OverlapCircleAll(origin, LightningRadius))
            {
                var other = collider.GetComponentInParent<Health>();
                if (other == null || other == from || other.IsDead || other.Faction != Faction.Enemy)
                    continue;
                var distance = ((Vector2)other.transform.position - origin).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = other;
                }
            }
            if (best == null)
                return;
            var direction = (Vector2)best.transform.position - origin;
            best.TakeDamage(new DamageInfo(damage, direction, 0f, attacker).WithType(DamageType.Lightning));
        }
    }
}
