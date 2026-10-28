namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Diken kanaması (Diken Kalkanı): her saniye damagePerTick kanama hasarı verir. Yenisi birikmez, süreyi yeniler (hasarı
    /// güçlü olanı tutar). Kılıç takımlarının katlanan kanamasından (Bleeding) ayrıdır.
    /// </summary>
    public class ThornBleed : DamageOverTime
    {
        public bool IsBleeding => IsActive;

        protected override DamageKind Kind => DamageKind.Bleed;

        protected override void SetTint(HitFlash hitFlash, bool on)
        {
        }

        public static bool IsBleedingNow(UnityEngine.Component target) =>
            target != null && target.TryGetComponent(out ThornBleed bleed) && bleed.IsBleeding;

        /// <summary>Canlıyı kanatır (bileşeni yoksa ekler); ölüyse null.</summary>
        public static ThornBleed Inflict(Health target, float seconds, int damagePerSecond, UnityEngine.GameObject from)
        {
            if (target == null || target.IsDead || seconds <= 0f || damagePerSecond <= 0)
                return null;
            var bleed = target.TryGetComponent(out ThornBleed existing) ? existing : target.gameObject.AddComponent<ThornBleed>();
            bleed.Apply(seconds, damagePerSecond, 1f, from);
            return bleed;
        }
    }
}
