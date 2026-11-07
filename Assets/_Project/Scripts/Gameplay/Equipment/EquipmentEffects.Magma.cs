using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Magma takımı: Magma Kılıcı vurduğunu yakar; mordan itibaren Z ile önüne koni şeklinde magma püskürtür (hasar ve
    /// yanma; turuncuda zaten yananın süresine ekler). Magma Kalkanı'yla bloklanan saldırgan yanar; mordan itibaren R ile
    /// oyuncunun etrafı bir süre alevle sarılır, yakındaki düşmanlar her saniye yanar. Takımda yanan bütün düşmanlar
    /// (hangi kaynaktan olursa) her yanma tıkında azami canlarının bir oranı kadar ek hasar alır.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Magma (Z): menzil (birim), açı (derece), yanma süresi ve bekleme (sn).</summary>
        public const float MagmaSprayRange = 3f;
        public const float MagmaSprayArc = 60f;
        public const float MagmaSprayBurnSeconds = 3f;
        public const float MagmaSprayCooldown = 8f;
        public const float MagmaSprayFps = 12f;
        /// <summary>Alev halkası (R): süre, yarıçap (birim), yanma (sn, saniyedeki hasar), bekleme (sn).</summary>
        public const float FireAuraSeconds = 5f;
        public const float FireAuraRadius = 1.5f;
        public const float FireAuraBurnSeconds = 2f;
        public const int FireAuraBurnDamage = 3;
        public const float FireAuraCooldown = 12f;
        public const float FireAuraFps = 12f;
        /// <summary>Halkanın ortası: oyuncunun ayakları (gövde merkezine göre, birim).</summary>
        public static readonly Vector2 FeetOffset = new Vector2(0f, -0.55f);
        /// <summary>Halkanın arkası gövdenin (sıra 5) altında, önü kılıç ve kalkanın üstünde çizilir.</summary>
        public const int AuraBehindOrder = 4;

        [Tooltip("Magma püskürtmesinin (Z) kareleri (sağa doğru, çapa ortada).")]
        [SerializeField] private Sprite[] magmaSprayFrames = new Sprite[0];
        [Tooltip("Alev halkasının (R) oyuncunun arkasında kalan döngü kareleri (çapa ortada: ayaklar).")]
        [SerializeField] private Sprite[] fireAuraBehind = new Sprite[0];
        [Tooltip("Alev halkasının oyuncunun önünde kalan döngü kareleri.")]
        [SerializeField] private Sprite[] fireAuraFront = new Sprite[0];

        private float auraUntil = float.NegativeInfinity;
        private float auraNextTick;
        private EffectFlipbook auraBehindVisual;
        private EffectFlipbook auraFrontVisual;

        public Sprite[] MagmaSprayFrames => magmaSprayFrames;
        public Sprite[] FireAuraBehind => fireAuraBehind;
        public Sprite[] FireAuraFront => fireAuraFront;
        public bool IsFireAuraActive => Time.time < auraUntil;

        public void SetMagmaFrames(Sprite[] spray, Sprite[] auraBehind, Sprite[] auraFront)
        {
            magmaSprayFrames = spray ?? new Sprite[0];
            fireAuraBehind = auraBehind ?? new Sprite[0];
            fireAuraFront = auraFront ?? new Sprite[0];
        }

        private void MagmaOnHit(Health target)
        {
            Burn.Ignite(target, Equipment.Effect(EquipmentEffect.HitBurnSeconds),
                Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.HitBurnDamage)), gameObject);
        }

        private void MagmaOnBlock(Health attacker)
        {
            Burn.Ignite(attacker, Equipment.Effect(EquipmentEffect.BlockBurnSeconds),
                Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.BlockBurnDamage)), gameObject);
        }

        /// <summary>
        /// Magma (Z): önündeki konide düşmanlar hasar alır ve yanar (yanma hasarı kılıcınki; turuncuda yananın süresine
        /// eklenir). İsabet sayısını döner.
        /// </summary>
        public int MagmaSpray(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.MagmaSprayDamage));
            if (damage <= 0)
                return 0;
            var extend = Equipment.Effect(EquipmentEffect.MagmaSprayExtends) > 0f;
            var burnDamage = Mathf.Max(1, Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.HitBurnDamage)));
            MeleeHitScanner.FindTargets(origin, aim, MagmaSprayRange, MagmaSprayArc, Faction.Enemy, targets);
            foreach (var target in targets.ToArray())
            {
                var direction = (Vector2)target.transform.position - origin;
                target.TakeDamage(new DamageInfo(damage, direction, 0f, gameObject).WithType(DamageType.Fire));
                Burn.Ignite(target, MagmaSprayBurnSeconds, burnDamage, gameObject, extend);
            }
            SfxPlayer.Play(SfxId.MagmaSpray, origin);
            if (magmaSprayFrames.Length > 0)
                EffectFlipbook.Play(magmaSprayFrames, origin, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, MagmaSprayFps,
                    EffectMaterial, EquipmentVfx.SortingOrder);
            return targets.Count;
        }

        /// <summary>Alev halkası (R): FireAuraSeconds boyunca etrafındaki düşmanlar her saniye yanar.</summary>
        public void StartFireAura()
        {
            auraUntil = Time.time + FireAuraSeconds;
            auraNextTick = Time.time;
            SfxPlayer.Play(SfxId.FireAura, transform.position);
            auraBehindVisual = RestartAuraLoop(auraBehindVisual, fireAuraBehind, AuraBehindOrder);
            auraFrontVisual = RestartAuraLoop(auraFrontVisual, fireAuraFront, EquipmentVfx.SortingOrder);
            TickFireAura();
        }

        private EffectFlipbook RestartAuraLoop(EffectFlipbook current, Sprite[] frames, int order)
        {
            if (current != null)
                DestroyImmediate(current.gameObject);
            var loop = EffectFlipbook.PlayLoop(frames, transform, FireAuraFps, FireAuraSeconds, EffectMaterial, order);
            if (loop != null)
                loop.transform.localPosition = FeetOffset;
            return loop;
        }

        /// <summary>Alev halkasının saniyelik yakması (Update'ten; testlerde elle çağrılabilir). Yakılan sayısını döner.</summary>
        public int TickFireAura()
        {
            if (!IsFireAuraActive || Time.time < auraNextTick)
                return 0;
            auraNextTick = Time.time + 1f;
            MeleeHitScanner.FindTargets(transform.position, Vector2.right, FireAuraRadius, 360f, Faction.Enemy, targets);
            foreach (var target in targets)
                Burn.Ignite(target, FireAuraBurnSeconds, FireAuraBurnDamage, gameObject);
            return targets.Count;
        }

        /// <summary>Takım bonusu: yanan düşmanların yanma tıkına eklenen azami can oranı (her karede güncellenir).</summary>
        public void UpdateMagmaSet() => Burn.EnemyMaxHealthBonus = Equipment.SetEffect(EquipmentEffect.SetBurnMaxHealthDamage);
    }
}
