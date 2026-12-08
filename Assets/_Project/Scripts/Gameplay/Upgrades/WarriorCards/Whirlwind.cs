using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Kasırga (Dövüşçü, SHA-158): her N. savurma 360° döner, çevredeki herkese vurur; 3. kademede daha güçlü. Dönüşte
    /// altın bir halka parlar. N ve ek hasar kademeden (PlayerStat.WhirlEvery, WhirlDamage).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class Whirlwind : MonoBehaviour
    {
        public static readonly Color RingColor = new Color(1f, 0.85f, 0.4f);

        private PlayerCombat combat;
        private PlayerUpgrades upgrades;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            upgrades = GetComponent<PlayerUpgrades>();
        }

        private void OnEnable() => combat.Whirled += OnWhirled;

        private void OnDisable()
        {
            combat.Whirled -= OnWhirled;
            combat.WhirlEvery = 0;
        }

        private void Update()
        {
            combat.WhirlEvery = Mathf.RoundToInt(Stat(PlayerStat.WhirlEvery));
            combat.WhirlDamage = Stat(PlayerStat.WhirlDamage);
        }

        private void OnWhirled()
        {
            var effects = GetComponent<EquipmentEffects>();
            EquipmentVfx.Burst(transform.position, combat.AttackRange, RingColor, effects != null ? effects.EffectMaterial : null);
            SfxPlayer.Play(SfxId.SwordSwing, transform.position);
        }
    }
}
