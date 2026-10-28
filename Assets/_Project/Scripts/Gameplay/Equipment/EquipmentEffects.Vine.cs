using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Sarmaşık takımı: Sarmaşık Kılıcı'nın vuruşu (maviden itibaren) olasılıkla düşmanı sabitler; mordan itibaren Z ile
    /// imlece doğru ince bir sarmaşık gönderir, isabet edenler sabitlenir. Sarmaşık Kalkanı'yla bloklanan saldırgan
    /// olasılıkla sabitlenir. Takımda sabitlenen her düşman oyuncuya can yeniler.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Sarmaşık (Z): uzunluk ve genişlik (birim), bekleme (sn).</summary>
        public const float VineLashRange = 5f;
        public const float VineLashWidth = 0.5f;
        public const float VineLashCooldown = 6f;
        public const float VineLashFps = 16f;

        [Tooltip("Sarmaşığın (Z) kareleri (PixelLab; sağa doğru, çapa ortada, 52 piksel = 1 birim: uzunluğa denk).")]
        [SerializeField] private Sprite[] vineLashFrames = new Sprite[0];
        [Tooltip("Sabitlenen düşmanın ayaklarına sarılan sarmaşıklar (döngü; çapa ayak hizasında).")]
        [SerializeField] private Sprite[] rootVineFrames = new Sprite[0];

        public Sprite[] VineLashFrames => vineLashFrames;
        public Sprite[] RootVineFrames => rootVineFrames;

        public void SetVineFrames(Sprite[] lash, Sprite[] root)
        {
            vineLashFrames = lash ?? new Sprite[0];
            rootVineFrames = root ?? new Sprite[0];
            ShareStatusVisuals();
        }

        /// <summary>Düşmanlardaki durum görselleri (sabitleme sarmaşıkları) oyuncunun karelerini kullanır.</summary>
        private void ShareStatusVisuals()
        {
            if (rootVineFrames.Length > 0)
            {
                Root.VineFrames = rootVineFrames;
                Root.VineMaterial = EffectMaterial;
            }
        }

        /// <summary>Düşmanı sabitler; takımda oyuncuya can yeniler. Sabitlendiyse true.</summary>
        public bool RootEnemy(Health target, float seconds)
        {
            if (Root.Apply(target, seconds) == null)
                return false;
            SfxPlayer.Play(SfxId.Root, target.transform.position);
            var heal = Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetHealPerRoot));
            if (heal > 0 && TryGetComponent(out Health health))
                health.Heal(heal);
            return true;
        }

        private void VineOnHit(Health target)
        {
            var chance = Equipment.Effect(EquipmentEffect.HitRootChance);
            if (chance > 0f && !target.IsDead && Roll() < chance)
                RootEnemy(target, Equipment.Effect(EquipmentEffect.HitRootSeconds));
        }

        private void VineOnBlock(Health attacker)
        {
            var chance = Equipment.Effect(EquipmentEffect.BlockRootChance);
            if (chance > 0f && Roll() < chance)
                RootEnemy(attacker, Equipment.Effect(EquipmentEffect.BlockRootSeconds));
        }

        /// <summary>Sarmaşık (Z): nişan yönünde ince bir şeritteki bütün düşmanlar sabitlenir. İsabet sayısını döner.</summary>
        public int VineLash(Vector2 origin, Vector2 aim)
        {
            var seconds = Equipment.Effect(EquipmentEffect.VineLashSeconds);
            if (seconds <= 0f)
                return 0;
            var direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            targets.Clear();
            MeleeHitScanner.FindTargetsInBox(origin + direction * (VineLashRange / 2f),
                new Vector2(VineLashRange, VineLashWidth), angle, Faction.Enemy, targets);
            var hits = 0;
            // RootEnemy can yenilerken listeyi değiştirmez ama kopya güvenli.
            foreach (var target in targets.ToArray())
            {
                if (RootEnemy(target, seconds))
                    hits++;
            }
            SfxPlayer.Play(SfxId.VineLash, origin);
            if (vineLashFrames.Length > 0)
                EffectFlipbook.Play(vineLashFrames, origin, angle, VineLashFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return hits;
        }
    }
}
