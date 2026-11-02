using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Savaş Ritmi (Dövüşçü): en az bir düşmana isabet eden her savurma bir yük ekler (en fazla RhythmMaxStacks). Her yük
    /// kılıç hasarını ve saldırı hızını artırır. Vuruş hasarı alınca ya da TimeoutSeconds boyunca isabet olmayınca yükler
    /// boşalır. Tier 3: yükler dolunca sıradaki savurma kesin kritik olur, ardından yükler boşalır.
    /// Değerler tier'dan gelir (PlayerUpgrades değerleri). Yükler doluyken karakter turuncumsu görünür.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class BattleRhythm : MonoBehaviour
    {
        public const string BuffKey = "battle_rhythm";
        /// <summary>Bu kadar sn isabet olmazsa yükler boşalır.</summary>
        public const float TimeoutSeconds = 4f;
        public static readonly Color FullColor = new Color(1f, 0.72f, 0.45f);

        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private Health health;
        private StatusTint tint;
        private int countedSwing = -1;
        private float lastHitAt = float.NegativeInfinity;
        private bool critArmed;

        public int Stacks { get; private set; }
        public bool CritArmed => critArmed;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        public int MaxStacks => Mathf.Max(0, Mathf.RoundToInt(Stat(PlayerStat.RhythmMaxStacks)));

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            upgrades = GetComponent<PlayerUpgrades>();
            health = GetComponent<Health>();
            // Unity'nin "sahte null"u ?? ile yakalanmaz; açık karşılaştırma gerekir.
            tint = GetComponent<StatusTint>();
            if (tint == null)
                tint = gameObject.AddComponent<StatusTint>();
        }

        private void OnEnable()
        {
            combat.HitLanded += OnHitLanded;
            combat.Attacked += OnAttacked;
            if (health != null)
                health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            combat.HitLanded -= OnHitLanded;
            combat.Attacked -= OnAttacked;
            if (health != null)
                health.Damaged -= OnDamaged;
            ResetStacks();
        }

        /// <summary>Kılıç bir düşmana indi: savurmanın ilk isabeti bir yük ekler.</summary>
        public void OnHitLanded(Health target, Vector2 direction, float knockback, int dealt)
        {
            if (combat.SwingIndex == countedSwing)
                return;
            countedSwing = combat.SwingIndex;
            AddStack();
        }

        /// <summary>Bir yük ekler (dolunca Tier 3'te sıradaki savurmayı kritik yapar; testlerde elle çağrılabilir).</summary>
        public void AddStack()
        {
            var max = MaxStacks;
            if (max <= 0)
                return;
            lastHitAt = Time.time;
            if (Stacks < max)
            {
                Stacks++;
                Refresh();
            }
            if (Stacks >= max && !critArmed && Stat(PlayerStat.RhythmMaxCrit) > 0f)
            {
                critArmed = true;
                combat.ForceNextCrit = true;
            }
        }

        /// <summary>Saldırı yapıldı: kurulan kritik bu savurmada harcandıysa yükler boşalır.</summary>
        public void OnAttacked(int streak)
        {
            if (critArmed && !combat.ForceNextCrit)
                ResetStacks();
        }

        /// <summary>Vuruş hasarı alındı (blokla tamamen kesilen ya da süreli hasar yükleri bozmaz).</summary>
        public void OnDamaged(DamageInfo hit, int dealt)
        {
            if (dealt > 0 && hit.Kind == DamageKind.Hit)
                ResetStacks();
        }

        public void ResetStacks()
        {
            critArmed = false;
            if (Stacks == 0)
                return;
            Stacks = 0;
            Refresh();
        }

        /// <summary>Yük başına hasar ve saldırı hızı çarpanları (yük sayısıyla doğrusal).</summary>
        public static float Multiplier(int stacks, float perStack) => 1f + Mathf.Max(0, stacks) * Mathf.Max(0f, perStack);

        private void Refresh()
        {
            if (upgrades != null)
            {
                upgrades.SetTemporaryModifiers(BuffKey, Stacks <= 0 ? null : new[]
                {
                    StatModifier.Multiply(PlayerStat.AttackDamage, Multiplier(Stacks, Stat(PlayerStat.RhythmDamagePerStack))),
                    StatModifier.Multiply(PlayerStat.AttackSpeed, Multiplier(Stacks, Stat(PlayerStat.RhythmAttackSpeedPerStack))),
                });
            }
            if (tint != null)
            {
                if (Stacks > 0 && Stacks >= MaxStacks)
                    tint.Request(this, FullColor);
                else
                    tint.Release(this);
            }
        }

        private void Update()
        {
            if (Stacks <= 0)
                return;
            // Yükseltmeler silindiyse (cheat paneli) ya da ritim koptuysa yükler boşalır.
            if (MaxStacks <= 0 || Time.time - lastHitAt > TimeoutSeconds)
                ResetStacks();
        }
    }
}
