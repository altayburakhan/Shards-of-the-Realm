namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>Kendine gelen mermiyi geri yollayabilen (ör. Yansıtan Kalkan). Yolladıysa true: mermi hasar vermez.</summary>
    public interface IProjectileReflector
    {
        bool TryReflect(Projectile projectile);
    }
}
