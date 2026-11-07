using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Kan takımı: Kan Kılıcı vuruşun hasarının bir oranını can olarak çalar (eksik canın her %5'i oranı %1 artırır); ama
    /// yakında düşman varken 2 sn düşmana vurulmazsa her saniye azami canın %2'si (en az 2) gider ve bu öldürebilir.
    /// Mordan itibaren Z ile öne kan dalgası gönderir (hasarının bir oranı can olur). Kan Kalkanı'yla can %50'nin altındayken
    /// blok güçlenir ve bloklanan saldırı kayıp canın bir kısmını geri verir; üstündeyken blok zayıflar; can %30'un altındayken
    /// alınan hasar azalır. Takımda can belli bir oranın altına düşünce alınan hasar azalır.
    /// </summary>
    public partial class EquipmentEffects
    {
        /// <summary>Düşmana vurmadan bu kadar sn geçince kan kaybı başlar; saniyede azami canın bu oranı (en az 2).</summary>
        public const float BloodDrainDelay = 2f;
        public const float BloodDrainFraction = 0.02f;
        public const int BloodDrainMinimum = 2;
        /// <summary>Kan kaybı yalnızca bu kadar birim içinde yaşayan bir düşman varken işler.</summary>
        public const float BloodDrainEnemyRange = 10f;
        /// <summary>Kan dalgası (Z): menzil (birim), açı (derece), bekleme (sn).</summary>
        public const float BloodWaveRange = 3f;
        public const float BloodWaveArc = 70f;
        public const float BloodWaveCooldown = 8f;
        public const float BloodWaveFps = 16f;
        /// <summary>Kan Kalkanı'nın eşikleri: blok değişimi ve bloğun can kazandırması %50'de, hasar azaltması %30'da.</summary>
        public const float BloodBlockThreshold = 0.5f;
        public const float BloodLowThreshold = 0.3f;
        /// <summary>Can çalma: eksik canın her LifestealRampStep'i için oran LifestealRampBonus artar.</summary>
        public const float LifestealRampStep = 0.05f;
        public const float LifestealRampBonus = 0.01f;
        public const string BloodBlockKey = "blood-block";

        [Tooltip("Kan dalgasının (Z) kareleri (sağa doğru, çapa ortada).")]
        [SerializeField] private Sprite[] bloodWaveFrames = new Sprite[0];

        private float lastEnemyHitAt = float.NegativeInfinity;
        private float nextDrainAt;
        private float appliedBloodBlock;

        public Sprite[] BloodWaveFrames => bloodWaveFrames;

        public void SetBloodFrames(Sprite[] wave) => bloodWaveFrames = wave ?? new Sprite[0];

        private Health OwnHealth => TryGetComponent(out Health health) ? health : null;

        /// <summary>Canın azami cana oranı (0..1).</summary>
        private float HealthFraction => OwnHealth != null && OwnHealth.Max > 0 ? (float)OwnHealth.Current / OwnHealth.Max : 1f;

        /// <summary>Şu anki can çalma oranı: kılıcın oranı ve eksik canın her %5'i için %1.</summary>
        public float LifestealRate
        {
            get
            {
                var rate = Equipment.Effect(EquipmentEffect.Lifesteal);
                return rate <= 0f ? 0f : rate + Mathf.Floor((1f - HealthFraction) / LifestealRampStep + 0.0001f) * LifestealRampBonus;
            }
        }

        private void BloodOnHit(int dealt)
        {
            lastEnemyHitAt = Time.time;
            var heal = Mathf.RoundToInt(dealt * LifestealRate);
            if (heal > 0 && OwnHealth != null)
                OwnHealth.Heal(heal);
        }

        /// <summary>Kan kaybı (Update'ten; testlerde elle çağrılabilir). Bu tıkta giden canı döner.</summary>
        public int TickBloodDrain()
        {
            if (Equipment.Effect(EquipmentEffect.BloodDrain) <= 0f || OwnHealth == null || OwnHealth.IsDead)
                return 0;
            if (Time.time < lastEnemyHitAt + BloodDrainDelay || Time.time < nextDrainAt)
                return 0;
            MeleeHitScanner.FindTargets(transform.position, Vector2.right, BloodDrainEnemyRange, 360f, Faction.Enemy, targets);
            if (targets.Count == 0)
                return 0;
            nextDrainAt = Time.time + 1f;
            var amount = Mathf.Max(BloodDrainMinimum, Mathf.RoundToInt(OwnHealth.Max * BloodDrainFraction));
            return OwnHealth.TakeDamageOverTime(amount, gameObject, DamageKind.Bleed);
        }

        /// <summary>Kan kaybının sayacını sıfırlar (yeni bölüm, testler): sanki şimdi vurulmuş gibi.</summary>
        public void ResetBloodDrain() => lastEnemyHitAt = Time.time;

        /// <summary>Kan dalgası (Z): önündeki konide düşmanlar hasar alır, verilen hasarın bir oranı can olur. İsabet sayısı.</summary>
        public int BloodWave(Vector2 origin, Vector2 aim)
        {
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.BloodWaveDamage));
            if (damage <= 0)
                return 0;
            MeleeHitScanner.FindTargets(origin, aim, BloodWaveRange, BloodWaveArc, Faction.Enemy, targets);
            var dealt = 0;
            foreach (var target in targets.ToArray())
                dealt += target.TakeDamage(new DamageInfo(damage, (Vector2)target.transform.position - origin, 2f, gameObject).WithType(DamageType.Blood));
            var heal = Mathf.RoundToInt(dealt * Equipment.Effect(EquipmentEffect.BloodWaveHeal));
            if (heal > 0 && OwnHealth != null)
                OwnHealth.Heal(heal);
            if (dealt > 0)
                lastEnemyHitAt = Time.time;
            SfxPlayer.Play(SfxId.BloodWave, origin);
            if (bloodWaveFrames.Length > 0)
                EffectFlipbook.Play(bloodWaveFrames, origin, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, BloodWaveFps,
                    EffectMaterial, EquipmentVfx.SortingOrder);
            return targets.Count;
        }

        /// <summary>Kan Kalkanı: can %50'nin altındayken bloklanan saldırı kayıp canın bir oranını geri verir.</summary>
        private void BloodOnBlock()
        {
            var rate = Equipment.Effect(EquipmentEffect.BlockHealLowHealth);
            if (rate <= 0f || OwnHealth == null || HealthFraction >= BloodBlockThreshold)
                return;
            var heal = Mathf.RoundToInt((OwnHealth.Max - OwnHealth.Current) * rate);
            if (heal > 0)
                OwnHealth.Heal(heal);
        }

        /// <summary>Kan Kalkanı'nın bloğu: can %50'nin altındayken artar, üstündeyken azalır (her karede güncellenir).</summary>
        public float BloodBlockChange
        {
            get
            {
                if (HealthFraction < BloodBlockThreshold)
                    return Equipment.Effect(EquipmentEffect.LowHealthBlockBonus);
                return -Equipment.Effect(EquipmentEffect.HighHealthBlockPenalty);
            }
        }

        public void UpdateBloodBlock()
        {
            var change = BloodBlockChange;
            if (Mathf.Approximately(change, appliedBloodBlock) || Upgrades == null || Upgrades.Stats == null)
                return;
            appliedBloodBlock = change;
            Upgrades.SetTemporaryModifiers(BloodBlockKey,
                Mathf.Approximately(change, 0f) ? null : new[] { StatModifier.Add(PlayerStat.BlockReduction, change) });
        }

        private int BloodFilter(int amount)
        {
            if (HealthFraction < BloodLowThreshold)
                amount = ReduceFraction(amount, Equipment.Effect(EquipmentEffect.LowHealthDamageReduction));
            var threshold = Equipment.SetEffect(EquipmentEffect.SetLowHealthThreshold);
            if (threshold > 0f && HealthFraction < threshold)
                amount = ReduceFraction(amount, Equipment.SetEffect(EquipmentEffect.SetLowHealthReduction));
            return amount;
        }
    }
}
