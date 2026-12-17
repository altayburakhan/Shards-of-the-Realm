using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.World
{
    /// <summary>
    /// Gizli Kararlılık (soft cap'e karşı): oyuncu bir boss'la dövüşürken ölürse o boss'a karşı kalıcı bir yük kazanır
    /// (en çok MaxStacks). Yük başına boss StackBonus fazla hasar alır, oyuncu da boss'tan StackBonus az hasar alır.
    /// Boss yenilince yük silinir. Oyuncuya hiçbir yerde söylenmez (yazı, simge, ses yok): takılan oyuncu her denemede
    /// biraz daha şanslı olur, iyi oyuncunun oyunu değişmez. Yalnız run'da (DungeonRun varken) sayılır; Sandbox kaydı
    /// kirletmez. Sahneye bir şey kurmaz: boss olaylarına oyun açılırken abone olur.
    /// </summary>
    public static class BossResolve
    {
        public const int MaxStacks = 5;
        public const float StackBonus = 0.05f;

        private static BossController current;

        /// <summary>Boss'un kayıttaki kimliği: tanım asset'inin adı (çalışırken kopyalanan tanımda "(Clone)" atılır).</summary>
        public static string IdOf(BossController boss)
        {
            var definition = boss != null ? boss.Definition : null;
            return definition != null ? definition.name.Replace("(Clone)", string.Empty).Trim() : string.Empty;
        }

        public static float DamageTakenMultiplier(int stacks) => 1f + StackBonus * Mathf.Clamp(stacks, 0, MaxStacks);
        public static float DamageDealtMultiplier(int stacks) => 1f - StackBonus * Mathf.Clamp(stacks, 0, MaxStacks);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Subscribe()
        {
            BossController.Appeared -= OnAppeared;
            BossController.Appeared += OnAppeared;
            BossController.Defeated -= OnDefeated;
            BossController.Defeated += OnDefeated;
            Health.AnyDied -= OnAnyDied;
            Health.AnyDied += OnAnyDied;
        }

        private static bool InRun => Object.FindFirstObjectByType<DungeonRun>() != null;

        private static void OnAppeared(BossController boss)
        {
            current = boss;
            if (!InRun)
                return;
            var stacks = ProgressStore.Load().ResolveOf(IdOf(boss));
            if (stacks <= 0)
                return;
            // Unity'nin "sahte null"u ?? ile yakalanmaz; açık karşılaştırma gerekir.
            var weakness = boss.GetComponent<BossResolveWeakness>();
            if (weakness == null)
                weakness = boss.gameObject.AddComponent<BossResolveWeakness>();
            weakness.Multiplier = DamageTakenMultiplier(stacks);
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                var guard = player.GetComponent<BossResolveGuard>();
                if (guard == null)
                    guard = player.AddComponent<BossResolveGuard>();
                guard.Configure(boss, DamageDealtMultiplier(stacks));
            }
        }

        private static void OnDefeated(BossController boss)
        {
            if (boss == current)
                current = null;
            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent(out BossResolveGuard guard))
                Object.Destroy(guard);
            if (!InRun)
                return;
            var data = ProgressStore.Load();
            var id = IdOf(boss);
            if (data.ResolveOf(id) <= 0)
                return;
            data.SetResolve(id, 0);
            ProgressStore.Save(data);
        }

        /// <summary>Oyuncu, sahnedeki boss yaşarken öldü: o boss'a bir yük.</summary>
        private static void OnAnyDied(Health victim)
        {
            if (victim == null || victim.Faction != Faction.Player || victim.GetComponent<PlayerCombat>() == null)
                return;
            if (current == null || current.State == BossState.Dead || !InRun)
                return;
            if (current.TryGetComponent(out Health bossHealth) && bossHealth.IsDead)
                return;
            var data = ProgressStore.Load();
            var id = IdOf(current);
            var stacks = data.ResolveOf(id);
            if (stacks >= MaxStacks)
                return;
            data.SetResolve(id, stacks + 1);
            ProgressStore.Save(data);
        }
    }
}
