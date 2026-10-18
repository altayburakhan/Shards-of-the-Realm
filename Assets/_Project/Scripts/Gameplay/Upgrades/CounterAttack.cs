using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Karşı Saldırı: önden gelen bir vuruş bloklanınca sonraki ilk kılıç vuruşu Multiplier kat hasar verir
    /// (Tier 3'te boss olmayan düşmanı doğrudan öldürür). Karşı vuruş birini öldürürse KillSeconds boyunca hasar
    /// alınmaz ve (Tier 3) hareket ile saldırı hızı geçici olarak artar. Değerler tier'dan gelir (PlayerUpgrades değerleri).
    /// Hazırken karakter sarımsı görünür.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class CounterAttack : MonoBehaviour
    {
        /// <summary>Tier verisi yokken (eski kayıt) kullanılan çarpan.</summary>
        public const float DefaultMultiplier = 2f;
        public const string BuffKey = "counter_attack";
        public static readonly Color ReadyColor = new Color(1f, 0.9f, 0.45f);

        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private Health health;
        private StatusTint tint;
        private float buffUntil = float.NegativeInfinity;
        private bool buffActive;

        public bool IsReady => combat != null && combat.PendingAttackMultiplier > 1f;
        public bool IsBuffActive => buffActive;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        public float Multiplier
        {
            get
            {
                var value = Stat(PlayerStat.CounterMultiplier);
                return value > 0f ? value : DefaultMultiplier;
            }
        }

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
            combat.Blocked += OnBlocked;
            combat.Killed += OnKilled;
        }

        private void OnDisable()
        {
            combat.Blocked -= OnBlocked;
            combat.Killed -= OnKilled;
            tint.Release(this);
            EndBuff();
        }

        /// <summary>Blok olayı (testlerde elle çağrılabilir).</summary>
        public void OnBlocked(DamageInfo hit)
        {
            combat.PendingAttackMultiplier = Mathf.Max(combat.PendingAttackMultiplier, Multiplier);
            if (Stat(PlayerStat.CounterExecute) > 0f)
                combat.PendingExecute = true;
            tint.Request(this, ReadyColor);
        }

        /// <summary>Karşı vuruş öldürdü: dokunulmazlık ve (varsa) geçici hız.</summary>
        public void OnKilled(Health victim)
        {
            if (!combat.SwingIsCounter)
                return;
            var seconds = Stat(PlayerStat.CounterKillSeconds);
            if (seconds <= 0f)
                return;
            if (health != null)
                health.GrantInvulnerability(seconds);

            var move = Stat(PlayerStat.CounterKillMoveSpeed);
            var speed = Stat(PlayerStat.CounterKillAttackSpeed);
            if (upgrades != null && (move > 0f || speed > 0f))
            {
                upgrades.SetTemporaryModifiers(BuffKey, new[]
                {
                    StatModifier.Add(PlayerStat.MoveSpeed, move),
                    StatModifier.Multiply(PlayerStat.AttackSpeed, 1f + speed),
                });
                buffActive = true;
                buffUntil = Time.time + seconds;
            }
        }

        private void EndBuff()
        {
            if (!buffActive)
                return;
            buffActive = false;
            if (upgrades != null)
                upgrades.SetTemporaryModifiers(BuffKey, null);
        }

        private void Update()
        {
            // Vuruşta çarpan tüketilince rengi bırak.
            if (!IsReady)
                tint.Release(this);
            if (buffActive && Time.time >= buffUntil)
                EndBuff();
        }
    }
}
