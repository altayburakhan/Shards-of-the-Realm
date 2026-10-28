using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Cüce takımı: Cüce Kılıcı'yla her 3. (maviden itibaren 2.) savurma vurduklarını kısa süre sersemletir; mordan itibaren
    /// Z ile kılıç önüne yere iner: küçük alanda hasar, boss olmayanlar sersemler. Cüce Kalkanı her 3. (maviden itibaren 2.)
    /// blokta saldırganı sersemletir; mordan itibaren R ile kalkan önüne yere iner, alandakiler uzun süre sersemler.
    /// Takımda sersemlemiş düşmanlara verilen hasar artar.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Kılıçla ve kalkanla sersemletmenin süresi (sn).</summary>
        public const float DwarvenStunSeconds = 0.2f;
        /// <summary>Kılıçla yer vuruşu (Z): alanın merkezinin oyuncudan uzaklığı ve yarıçapı (birim).</summary>
        public const float DwarvenSlamReach = 1.7f;
        public const float DwarvenSlamRadius = 1.8f;
        /// <summary>Kalkanla yer vuruşu (R): alanın merkezinin oyuncudan uzaklığı ve yarıçapı (birim).</summary>
        public const float ShieldSlamReach = 1.2f;
        public const float ShieldSlamRadius = 1.5f;
        /// <summary>Yer vuruşu görseli bu yarıçapa göre çizildi; büyük alanda büyütülür.</summary>
        private const float SlamArtRadius = 1.5f;
        /// <summary>Beklemeler (sn).</summary>
        public const float DwarvenSlamCooldown = 6f;
        public const float ShieldSlamCooldown = 10f;
        public const float DwarvenSlamFps = 14f;

        [Tooltip("Cüce Kılıcı'nın yer vuruşu (Z; çapa ortada).")]
        [SerializeField] private Sprite[] dwarfSlamFrames = new Sprite[0];
        [Tooltip("Cüce Kalkanı'nın yer vuruşu (R; çapa ortada).")]
        [SerializeField] private Sprite[] shieldSlamFrames = new Sprite[0];

        private int dwarvenSwings;
        private int dwarvenStunSwing = -1;
        private int dwarvenBlocks;

        public Sprite[] DwarfSlamFrames => dwarfSlamFrames;
        public Sprite[] ShieldSlamFrames => shieldSlamFrames;

        public void SetDwarvenFrames(Sprite[] slam, Sprite[] shieldSlam)
        {
            dwarfSlamFrames = slam ?? new Sprite[0];
            shieldSlamFrames = shieldSlam ?? new Sprite[0];
        }

        /// <summary>Canlı sersemlemiş mi (Stagger)?</summary>
        public static bool IsStunnedNow(Component target) =>
            target != null && target.TryGetComponent(out Stagger stagger) && stagger.IsStunned;

        private static void Stun(Health target, float seconds)
        {
            if (target != null && !target.IsDead && seconds > 0f && target.TryGetComponent(out Stagger stagger))
                stagger.Apply(Vector2.zero, 0f, seconds);
        }

        /// <summary>Yeni savurma: her N.'si vurduklarını sersemletir.</summary>
        private void DwarvenOnAttack()
        {
            var every = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.DwarvenStunEvery));
            if (every <= 0)
                return;
            dwarvenSwings++;
            if (dwarvenSwings % every == 0)
                dwarvenStunSwing = swingCount;
        }

        private void DwarvenOnHit(Health target)
        {
            if (dwarvenStunSwing == swingCount && dwarvenStunSwing >= 0)
                Stun(target, DwarvenStunSeconds);
        }

        /// <summary>Her N. başarılı blokta saldırgan sersemler.</summary>
        private void DwarvenOnBlock(Health attacker)
        {
            var every = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.DwarvenBlockStunEvery));
            if (every <= 0)
                return;
            dwarvenBlocks++;
            if (dwarvenBlocks % every == 0)
                Stun(attacker, DwarvenStunSeconds);
        }

        /// <summary>Takım: sersemlemiş düşmana verilen kılıç hasarı artar (en az 1).</summary>
        private int DwarvenOutgoing(Health target, int damage)
        {
            var bonus = Equipment.SetEffect(EquipmentEffect.SetStunnedDamageBonus);
            if (bonus <= 0f || damage <= 0 || !IsStunnedNow(target))
                return damage;
            return damage + Mathf.Max(1, Mathf.RoundToInt(damage * bonus));
        }

        /// <summary>Z: kılıç önüne yere iner; alandakiler hasar alır, boss olmayanlar sersemler. İsabet sayısını döner.</summary>
        public int DwarfSlam(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.DwarfSlamDamage));
            if (damage <= 0)
                return 0;
            var center = SlamCenter(origin, aim, DwarvenSlamReach);
            var stun = Equipment.Effect(EquipmentEffect.DwarfSlamStun);
            MeleeHitScanner.FindTargets(center, aim, DwarvenSlamRadius, 360f, Faction.Enemy, targets);
            foreach (var target in targets.ToArray())
            {
                target.TakeDamage(new DamageInfo(damage, (Vector2)target.transform.position - origin, 0f, gameObject));
                if (target.GetComponent<BossController>() == null)
                    Stun(target, stun);
            }
            SfxPlayer.Play(SfxId.DwarfSlam, center);
            if (dwarfSlamFrames.Length > 0)
            {
                var slam = EffectFlipbook.Play(dwarfSlamFrames, center, 0f, DwarvenSlamFps, EffectMaterial, EquipmentVfx.SortingOrder);
                if (slam != null)
                    slam.transform.localScale = Vector3.one * (DwarvenSlamRadius / SlamArtRadius);
            }
            return targets.Count;
        }

        /// <summary>R: kalkan önüne yere iner; alandakiler sersemler. Sersemleyen sayısını döner.</summary>
        public int ShieldSlam(Vector2 origin, Vector2 aim)
        {
            var stun = Equipment.Effect(EquipmentEffect.ShieldSlamStun);
            if (stun <= 0f)
                return 0;
            var center = SlamCenter(origin, aim, ShieldSlamReach);
            MeleeHitScanner.FindTargets(center, aim, ShieldSlamRadius, 360f, Faction.Enemy, targets);
            var stunned = 0;
            foreach (var target in targets.ToArray())
            {
                if (target.GetComponent<BossController>() != null || !target.TryGetComponent(out Stagger _))
                    continue;
                Stun(target, stun);
                stunned++;
            }
            SfxPlayer.Play(SfxId.ShieldSlam, center);
            if (shieldSlamFrames.Length > 0)
                EffectFlipbook.Play(shieldSlamFrames, center, 0f, DwarvenSlamFps, EffectMaterial, EquipmentVfx.SortingOrder);
            return stunned;
        }

        private static Vector2 SlamCenter(Vector2 origin, Vector2 aim, float reach) =>
            origin + (aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down) * reach;
    }
}
