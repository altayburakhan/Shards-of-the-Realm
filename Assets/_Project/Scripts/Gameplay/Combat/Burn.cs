namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Yanma (ateş eliti): her tickSeconds'ta damagePerTick hasar verir. Yeni yanma birikmez, süreyi yeniler (hasarı güçlü
    /// olanı tutar). Yanarken sprite turuncumsu görünür (HitFlash).
    /// </summary>
    public class Burn : DamageOverTime
    {
        public bool IsBurning => IsActive;

        protected override DamageKind Kind => DamageKind.Burn;

        protected override void SetTint(HitFlash hitFlash, bool on) => hitFlash.SetBurning(on);
    }
}
