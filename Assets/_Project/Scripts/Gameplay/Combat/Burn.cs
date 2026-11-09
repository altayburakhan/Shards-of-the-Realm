using System;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Combat
{
    /// <summary>
    /// Yanma (ateş eliti): her tickSeconds'ta damagePerTick hasar verir. Yeni yanma birikmez, süreyi yeniler (hasarı güçlü
    /// olanı tutar). Yanarken sprite turuncumsu görünür (HitFlash). Magma takımı takılıyken düşmanlar her yanma tıkında
    /// azami canlarının bir oranı kadar (en az 1) ek hasar alır.
    /// </summary>
    public class Burn : DamageOverTime
    {
        /// <summary>Düşmanların yanma tıkına eklenen azami can oranı (oyuncunun Magma takımı ayarlar; 0 = yok).</summary>
        public static float EnemyMaxHealthBonus;

        /// <summary>Canlının ateş hasarı çarpanı (Kor Kalkanı'nın köz yükleri ateş direncini düşürür; null = 1).</summary>
        public static Func<Health, float> FireVulnerability;

        public static float FireMultiplier(Health target) => FireVulnerability != null ? FireVulnerability(target) : 1f;

        public bool IsBurning => IsActive;

        public static bool IsBurningNow(Component target) =>
            target != null && target.TryGetComponent(out Burn burn) && burn.IsBurning;

        /// <summary>Yanma tıkının ek hasarı: azami canın oranı, en az 1 (oran 0 ise 0).</summary>
        public static int MaxHealthBonus(int max, float fraction) =>
            fraction <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(max * fraction));

        /// <summary>Canlıyı yakar (bileşeni yoksa ekler); extend ise sürüyorsa süreye ekler. Ölüyse null.</summary>
        public static Burn Ignite(Health target, float seconds, int damagePerSecond, GameObject from, bool extend = false)
        {
            if (target == null || target.IsDead || seconds <= 0f || damagePerSecond <= 0)
                return null;
            var burn = target.TryGetComponent(out Burn existing) ? existing : target.gameObject.AddComponent<Burn>();
            if (extend)
                burn.Extend(seconds, damagePerSecond, 1f, from);
            else
                burn.Apply(seconds, damagePerSecond, 1f, from);
            return burn;
        }

        /// <summary>Birikmiş Yanık sayısı (Kızıl Kor; yanma bitince sıfırlanır).</summary>
        public int Stacks { get; private set; }
        private int stackBase;

        /// <summary>
        /// Biriken yanık (Kızıl Kor): yanmıyorsa olağan yakar; yanıyorsa en fazla maxStacks kata kadar bir kat daha
        /// birikir (tık hasarı = tek katın hasarı × kat) ve süre tazelenir. maxStacks 1 ise Ignite gibi.
        /// </summary>
        public static Burn IgniteStacking(Health target, float seconds, int damagePerSecond, GameObject from, int maxStacks)
        {
            if (maxStacks <= 1)
                return Ignite(target, seconds, damagePerSecond, from);
            if (target == null || target.IsDead || seconds <= 0f || damagePerSecond <= 0)
                return null;
            var burn = target.TryGetComponent(out Burn existing) ? existing : target.gameObject.AddComponent<Burn>();
            if (!burn.IsBurning)
            {
                burn.Stacks = 0;
                burn.stackBase = 0;
            }
            burn.stackBase = Mathf.Max(burn.stackBase, damagePerSecond);
            burn.Stacks = Mathf.Min(maxStacks, burn.Stacks + 1);
            burn.Apply(seconds, burn.stackBase, 1f, from);
            burn.RaiseDamagePerTick(burn.stackBase * burn.Stacks);
            return burn;
        }

        protected override int TickDamage(Health target) => Mathf.RoundToInt(FireMultiplier(target) *
            (DamagePerTick + (target.Faction == Faction.Enemy ? MaxHealthBonus(target.Max, EnemyMaxHealthBonus) : 0)));

        protected override DamageKind Kind => DamageKind.Burn;

        protected override void SetTint(HitFlash hitFlash, bool on) => hitFlash.SetBurning(on);
    }
}
