using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Şövalye takımı: Şövalye Kılıcı azami can, Şövalye Kalkanı hasar verir. Takımda mordan itibaren Z (yalnız kalkanla
    /// bloklarken): nişan yönünde düz bir hatta duvara çarpana kadar koşulur; önüne çıkan her düşman bir kez hasar alır ve
    /// sersemler. Turuncuda koşu sırasında hasar alınmaz.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Hücum (Z): hız (birim/sn), çarpma genişliği (birim), en uzun süre (sn), bekleme (sn).</summary>
        public const float KnightChargeSpeed = 11f;
        public const float KnightChargeWidth = 1f;
        public const float KnightChargeMaxSeconds = 2.5f;
        public const float KnightChargeCooldown = 8f;
        /// <summary>Telefondaki kalkan darbesinin önde vurduğu şeridin boyu (birim; SHA-229).</summary>
        public const float MobileKnightReach = 2.5f;
        public const float KnightTrailFps = 16f;

        [Tooltip("Hücumun izi (döngü; sağa koşarken arkada kalan toz ve hız çizgileri, çapa ortada).")]
        [SerializeField] private Sprite[] knightChargeFrames = new Sprite[0];

        private readonly HashSet<Health> knightChargeHits = new HashSet<Health>();
        private bool knightCharging;
        private Vector2 knightChargeDirection;
        private float knightChargeEnds;
        private EffectFlipbook knightTrail;

        public Sprite[] KnightChargeFrames => knightChargeFrames;

        public void SetKnightFrames(Sprite[] charge) => knightChargeFrames = charge ?? new Sprite[0];

        /// <summary>Hücum sürüyor mu?</summary>
        public bool IsKnightCharging => knightCharging;

        /// <summary>Z: bloklanıyorsa hücum başlar. Başladıysa true.</summary>
        public bool StartKnightCharge(Vector2 aim)
        {
            if (Equipment.SetEffect(EquipmentEffect.SetKnightChargeDamage) <= 0f)
                return false;
            // Telefonda (SHA-229) koşu yok: kalkan şartı olmadan yerinde kalkan darbesi, önündeki şeritte hücumun hasarı ve
            // sersemletmesi.
            if (Core.MobileTuning.Active)
            {
                knightChargeDirection = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
                knightChargeHits.Clear();
                KnightChargeHit(transform.position, MobileKnightReach);
                SfxPlayer.Play(SfxId.KnightCharge, transform.position);
                EquipmentVfx.Cone(transform.position, knightChargeDirection, MobileKnightReach, 50f, EquipmentVfx.FrostColor, EffectMaterial);
                return true;
            }
            knightCharging = true;
            knightChargeDirection = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            knightChargeEnds = Time.time + KnightChargeMaxSeconds;
            knightChargeHits.Clear();
            if (knightChargeFrames.Length > 0)
            {
                knightTrail = EffectFlipbook.PlayLoop(knightChargeFrames, transform, KnightTrailFps, KnightChargeMaxSeconds,
                    EffectMaterial, EquipmentVfx.SortingOrder);
                if (knightTrail != null)
                    knightTrail.transform.rotation = Quaternion.Euler(0f, 0f,
                        Mathf.Atan2(knightChargeDirection.y, knightChargeDirection.x) * Mathf.Rad2Deg);
            }
            SfxPlayer.Play(SfxId.KnightCharge, transform.position);
            return true;
        }

        /// <summary>
        /// Hücumun bir adımı (Update'ten; testlerde elle): ileri gider, yoldaki düşmanlara vurur; duvara çarpınca ya da süre
        /// bitince durur. Bu adımda vurulan sayısını döner.
        /// </summary>
        public int KnightChargeStep(float deltaTime)
        {
            if (!knightCharging)
                return 0;
            var origin = (Vector2)transform.position;
            var step = KnightChargeSpeed * deltaTime;
            var reach = ClearDistance(origin, knightChargeDirection, step + 0.1f);
            var moved = Mathf.Min(step, Mathf.Max(0f, reach - 0.1f));
            var hits = KnightChargeHit(origin, moved + 0.6f);
            if (moved > 0f)
            {
                if (Application.isPlaying && TryGetComponent(out PlayerMovement movement))
                    movement.Dash(knightChargeDirection * KnightChargeSpeed, deltaTime * 1.5f);
                else
                    MoveTo(origin + knightChargeDirection * moved);
            }
            if (reach < step + 0.1f - 0.001f || Time.time >= knightChargeEnds)
                EndKnightCharge(reach < step + 0.1f - 0.001f);
            return hits;
        }

        private int KnightChargeHit(Vector2 origin, float length)
        {
            var damage = Mathf.RoundToInt(Equipment.SetEffect(EquipmentEffect.SetKnightChargeDamage));
            var stun = Equipment.SetEffect(EquipmentEffect.SetKnightChargeStun);
            var angle = Mathf.Atan2(knightChargeDirection.y, knightChargeDirection.x) * Mathf.Rad2Deg;
            targets.Clear();
            MeleeHitScanner.FindTargetsInBox(origin + knightChargeDirection * (length / 2f), new Vector2(length, KnightChargeWidth),
                angle, Faction.Enemy, targets);
            var hits = 0;
            foreach (var target in targets.ToArray())
            {
                if (!knightChargeHits.Add(target))
                    continue;
                target.TakeDamage(new DamageInfo(damage, knightChargeDirection, 3f, gameObject));
                Stun(target, stun);
                SfxPlayer.Play(SfxId.ShieldSlam, target.transform.position);
                hits++;
            }
            return hits;
        }

        /// <summary>Hücum biter (duvara çarpınca sarsıntılı bir ses).</summary>
        public void EndKnightCharge(bool hitWall = false)
        {
            if (!knightCharging)
                return;
            knightCharging = false;
            if (knightTrail != null)
                DestroyImmediateOrLater(knightTrail.gameObject);
            knightTrail = null;
            if (TryGetComponent(out PlayerMovement movement))
                movement.Dash(Vector2.zero, 0f);
            if (hitWall)
                SfxPlayer.Play(SfxId.DwarfSlam, transform.position);
        }

        /// <summary>Turuncu: hücum sürerken hasar alınmaz.</summary>
        private int KnightFilter(int amount) =>
            knightCharging && Equipment.SetEffect(EquipmentEffect.SetKnightChargeInvulnerable) > 0f ? 0 : amount;

        private void UpdateKnight()
        {
            if (knightCharging)
                KnightChargeStep(Time.deltaTime);
        }
    }
}
