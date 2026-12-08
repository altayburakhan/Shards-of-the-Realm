using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Yansıtan Kalkan (Muhafız, SHA-158): kalkanla karşılanan mermi hasar vermez, atanın üstüne geri döner (atan
    /// yoksa geldiği yöne). Geri dönen merminin hasarı ilk hasarına göre (PlayerStat.ReflectDamage); 3. kademede
    /// düşmanları deler (ReflectPierce).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class ReflectShield : MonoBehaviour, IProjectileReflector
    {
        public static readonly Color SparkColor = new Color(1f, 0.9f, 0.55f);
        public const float SparkRadius = 0.5f;

        private PlayerCombat combat;
        private PlayerUpgrades upgrades;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            upgrades = GetComponent<PlayerUpgrades>();
        }

        public bool TryReflect(Projectile projectile)
        {
            if (!isActiveAndEnabled || projectile == null || !combat.Blocks(projectile.Direction))
                return false;
            var attacker = projectile.Source != null ? projectile.Source.GetComponentInParent<Health>() : null;
            var back = attacker != null && !attacker.IsDead
                ? (Vector2)(attacker.transform.position - projectile.transform.position)
                : -projectile.Direction;
            var damage = Mathf.Max(1, Mathf.RoundToInt(projectile.Damage * Mathf.Max(0.1f, Stat(PlayerStat.ReflectDamage))));
            projectile.Reflect(back, damage, Faction.Enemy, gameObject, Stat(PlayerStat.ReflectPierce) > 0f);
            SfxPlayer.Play(SfxId.Block, projectile.transform.position);
            var effects = GetComponent<EquipmentEffects>();
            EquipmentVfx.Burst(projectile.transform.position, SparkRadius, SparkColor, effects != null ? effects.EffectMaterial : null);
            return true;
        }
    }
}
