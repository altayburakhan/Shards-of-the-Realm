using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    /// <summary>
    /// Ruh Kılıçları (SHA-158): kılıçla öldürülen düşmanın yerinden hayalet kılıç(lar) yükselir ve en yakın düşmana
    /// uçar. Hasar kılıç hasarına göre (PlayerStat.SpiritSwordDamage), sayı SpiritSwordCount. Hayalet kılıcın öldürdüğü
    /// düşmandan yeni kılıç çıkmaz (zincir sonsuza gitmesin).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class SpiritSwords : MonoBehaviour
    {
        public const float Range = 6f;
        public const float Speed = 13f;
        public const float RiseSeconds = 0.25f;
        public const float Spread = 0.35f;
        public const float Knockback = 1f;
        public static readonly Color GhostColor = new Color(0.6f, 1f, 1f, 0.95f);
        /// <summary>Hayalet kılıç görseli (Resources; PixelLab, sağ üste çapraz bakar).</summary>
        public const string GhostSpritePath = "Effects/spirit_sword";
        public const float GhostArtAngle = 45f;

        private static Sprite ghostSprite;

        private static Material ghostMaterial;

        /// <summary>Işıktan etkilenmeyen malzeme: hayalet kılıç karanlıkta da parlasın.</summary>
        private static Material GhostMaterial()
        {
            if (ghostMaterial != null)
                return ghostMaterial;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            return ghostMaterial = shader != null ? new Material(shader) : null;
        }

        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private SpriteRenderer body;

        private float Stat(PlayerStat stat) => upgrades != null && upgrades.Stats != null ? upgrades.Stats.Get(stat) : 0f;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            upgrades = GetComponent<PlayerUpgrades>();
            body = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable() => combat.Killed += OnKilled;

        private void OnDisable() => combat.Killed -= OnKilled;

        private void OnKilled(Health dead)
        {
            if (dead == null)
                return;
            var count = Mathf.Max(1, Mathf.RoundToInt(Stat(PlayerStat.SpiritSwordCount)));
            var damage = Mathf.Max(1, Mathf.RoundToInt(combat.AttackDamage * Mathf.Max(0.1f, Stat(PlayerStat.SpiritSwordDamage))));
            var at = (Vector2)dead.transform.position;
            var exclude = new System.Collections.Generic.List<Health> { dead };
            var material = GhostMaterial();
            for (var i = 0; i < count; i++)
            {
                // Kılıçlar ayrı düşmanlara dağılır; yetmezse aynı düşmana gider.
                var target = WarriorTargets.Nearest(at, Range, exclude) ?? WarriorTargets.Nearest(at, Range, new[] { dead });
                if (target == null)
                    return;
                exclude.Add(target);
                var offset = new Vector2((i - (count - 1) * 0.5f) * Spread, 0f);
                if (ghostSprite == null)
                    ghostSprite = Resources.Load<Sprite>(GhostSpritePath);
                // Görsel yoksa kılıcın kendisi, camgöbeği tonla.
                var art = ghostSprite != null ? ghostSprite : combat.SwordSprite;
                FlyingBlade.Launch(at + offset, art, ghostSprite != null ? Color.white : GhostColor, material, body, target,
                    Speed, 0f, RiseSeconds, null, hit => Strike(hit, damage)).WithArtAngle(ghostSprite != null ? GhostArtAngle : 90f);
            }
            SfxPlayer.Play(SfxId.SwordSwing, at);
        }

        private Health Strike(Health target, int damage)
        {
            if (target == null || target.IsDead)
                return null;
            var away = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            target.TakeDamage(new DamageInfo(damage, away, Knockback, gameObject));
            return null;
        }
    }
}
