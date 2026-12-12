using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Elf takımı: Elf Kılıcı saldırı hızı verir; mordan itibaren Z ile imlece doğru atılır ve yol üzerindeki düşmanlara
    /// vurur. Elf Kalkanı fazladan takla hakkı ve hareket hızı verir. Takımda her atılmadan (takla ya da Z) sonra kısa süre
    /// hareket hızı artar.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Atılma (Z): hız (birim/sn), yolun genişliği (birim), bekleme (sn).</summary>
        public const float ElfDashSpeed = 16f;
        public const float ElfDashWidth = 0.9f;
        public const float ElfDashCooldown = 5f;
        public const float ElfDashFps = 16f;
        /// <summary>İz görselinin uzunluğu (birim; 230 piksel / 52).</summary>
        public const float ElfDashArtLength = 4.4f;
        public const string DashSpeedKey = "elf-dash";

        [Tooltip("Atılmanın (Z) kareleri (sağa doğru, çapa ortada: atılmanın başladığı yer).")]
        [SerializeField] private Sprite[] elfDashFrames = new Sprite[0];

        private PlayerDodge dodge;

        public Sprite[] ElfDashFrames => elfDashFrames;

        /// <summary>Atılma sonrası hızlanma sürüyor mu?</summary>
        public bool HasDashSpeed => IsBoosted(DashSpeedKey);

        public void SetElfFrames(Sprite[] dash) => elfDashFrames = dash ?? new Sprite[0];

        private PlayerDodge Dodge => dodge != null ? dodge : dodge = GetComponent<PlayerDodge>();

        /// <summary>Takla hakkını takılı kalkana göre ayarlar (her karede).</summary>
        private void UpdateElfSet()
        {
            if (Dodge != null)
                Dodge.ExtraCharges = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ExtraDodgeCharges));
        }

        /// <summary>Takla ya da Z atılması: takımda kısa süre hareket hızı artar.</summary>
        public void OnDashed()
        {
            var boost = Equipment.SetEffect(EquipmentEffect.SetDashSpeedBoost);
            if (boost > 0f)
                TemporaryStat(DashSpeedKey, StatModifier.Multiply(PlayerStat.MoveSpeed, 1f + boost),
                    Equipment.SetEffect(EquipmentEffect.SetDashSpeedSeconds));
        }

        private void OnDodged(Vector2 direction, float seconds) => OnDashed();

        /// <summary>
        /// Atılma (Z): nişan yönünde ElfDashDistance kadar hızla atılır (duvarın önünde durur); yol üzerindeki düşmanlar
        /// hasar alır. İsabet sayısını döner.
        /// </summary>
        public int ElfDash(Vector2 aim)
        {
            var distance = Equipment.Effect(EquipmentEffect.ElfDashDistance);
            if (distance <= 0f)
                return 0;
            var origin = (Vector2)transform.position;
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var reach = ClearDistance(origin, direction, distance);
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ElfDashDamage));
            var hits = 0;
            if (damage > 0 && reach > 0f)
            {
                targets.Clear();
                MeleeHitScanner.FindTargetsInBox(origin + direction * (reach / 2f), new Vector2(reach, ElfDashWidth), angle,
                    Faction.Enemy, targets);
                foreach (var target in targets.ToArray())
                {
                    target.TakeDamage(new DamageInfo(damage, direction, 2f, gameObject));
                    hits++;
                }
            }
            // Telefonda (SHA-229) oyuncu fırlamaz: yerinde ileri giden yel kesiği (hasar şeridi ve iz aynı).
            if (!Core.MobileTuning.Active && TryGetComponent(out PlayerMovement movement) && reach > 0f)
                movement.Dash(direction * ElfDashSpeed, reach / ElfDashSpeed);
            SfxPlayer.Play(SfxId.ElfDash, origin);
            var trail = EffectFlipbook.Play(elfDashFrames, origin, angle, ElfDashFps, EffectMaterial, EquipmentVfx.SortingOrder);
            // İz en uzun atılmaya göre çizildi: kısa atılmada yolun boyuna kısalır.
            if (trail != null)
                trail.transform.localScale = new Vector3(Mathf.Clamp(reach / ElfDashArtLength, 0.2f, 1f), 1f, 1f);
            OnDashed();
            return hits;
        }
    }
}
