using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Bataklık Hastalığı (Bataklık takımı): her saniye damagePerTick zehir hasarı verir. Yenisi birikmez, süreyi yeniler
    /// (hasarı güçlü olanı tutar). Hastayken sprite zehir yeşiline çalar (HitFlash).
    /// </summary>
    public class Disease : DamageOverTime
    {
        public bool IsDiseased => IsActive;

        protected override DamageKind Kind => DamageKind.Poison;

        protected override void SetTint(HitFlash hitFlash, bool on) => hitFlash.SetPoisoned(on);

        public static bool IsDiseasedNow(Component target) =>
            target != null && target.TryGetComponent(out Disease disease) && disease.IsDiseased;

        /// <summary>Canlıya hastalık bulaştırır (bileşeni yoksa ekler); ölüyse null.</summary>
        public static Disease Infect(Health target, float seconds, int damagePerSecond, GameObject from)
        {
            if (target == null || target.IsDead || seconds <= 0f || damagePerSecond <= 0)
                return null;
            var disease = target.TryGetComponent(out Disease existing) ? existing : target.gameObject.AddComponent<Disease>();
            disease.Apply(seconds, damagePerSecond, 1f, from);
            return disease;
        }
    }
}
