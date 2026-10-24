namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Zehir: her tickSeconds'ta damagePerTick hasar verir. Yeni zehir birikmez, süreyi yeniler (hasarı güçlü olanı
    /// tutar). Zehirliyken sprite yeşilimsi görünür (HitFlash).
    /// </summary>
    public class Poison : DamageOverTime
    {
        public bool IsPoisoned => IsActive;

        protected override DamageKind Kind => DamageKind.Poison;

        protected override void SetTint(HitFlash hitFlash, bool on) => hitFlash.SetPoisoned(on);
    }
}
