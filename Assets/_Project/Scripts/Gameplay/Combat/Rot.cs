using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Çürüme (Paslı takımı): her saniye damagePerTick hasar verir. Yenisi birikmez, süreyi yeniler (hasarı güçlü olanı
    /// tutar). Çürürken sprite pas rengine çalar (HitFlash).
    /// </summary>
    public class Rot : DamageOverTime
    {
        public bool IsRotting => IsActive;

        protected override DamageKind Kind => DamageKind.Rot;

        protected override void SetTint(HitFlash hitFlash, bool on) => hitFlash.SetRotting(on);

        public static bool IsRottingNow(Component target) =>
            target != null && target.TryGetComponent(out Rot rot) && rot.IsRotting;

        /// <summary>Canlıyı çürütür (bileşeni yoksa ekler); ölüyse null.</summary>
        public static Rot Infect(Health target, float seconds, int damagePerSecond, GameObject from)
        {
            if (target == null || target.IsDead || seconds <= 0f || damagePerSecond <= 0)
                return null;
            var rot = target.TryGetComponent(out Rot existing) ? existing : target.gameObject.AddComponent<Rot>();
            rot.Apply(seconds, damagePerSecond, 1f, from);
            return rot;
        }
    }
}
