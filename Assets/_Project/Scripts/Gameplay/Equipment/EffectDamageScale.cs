using System.Collections.Generic;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşya etkilerinin sabit hasarları bölümle büyür (SHA-211). Patlama, yanma, diken, Z yeteneği gibi etkilerin hasarı
    /// sabit bir sayıydı; düşman canı bölüm başına %25 arttığı için 8. bölümden sonra bu etkiler iz bırakmıyordu. Çarpan:
    /// 1 + PerRoom × (bölüm - 1); 1. bölümde ve bölüm dışında (ana menü, Sandbox) 1. Oranlı etkiler (ör. "%40 fazla
    /// hasar") ve şans / süre değerleri büyümez. Açıklama kutusu aynı değeri okuduğu için ekranda o bölümdeki hasar yazar.
    /// </summary>
    public static class EffectDamageScale
    {
        /// <summary>
        /// Bölüm başına artış (düşman canı artışının biraz altında: etkiler eşyayı tamamlar, öne geçmez). SHA-267: 12 bölümlük
        /// bölgede 0.15 → 0.3.
        /// </summary>
        public const float PerRoom = 0.3f;

        /// <summary>Bölümle büyüyen sabit hasar etkileri.</summary>
        private static readonly HashSet<EquipmentEffect> Scaled = new HashSet<EquipmentEffect>
        {
            EquipmentEffect.BashDamage, EquipmentEffect.TrapBlastDamage, EquipmentEffect.ThawDamage,
            EquipmentEffect.HitBurnDamage, EquipmentEffect.MagmaSprayDamage, EquipmentEffect.BlockBurnDamage,
            EquipmentEffect.RiftCloseDamage, EquipmentEffect.WarStackDamage, EquipmentEffect.ElfDashDamage,
            EquipmentEffect.LightningStrikeDamage, EquipmentEffect.BloodWaveDamage, EquipmentEffect.RotDamage,
            EquipmentEffect.StarBurstDamage, EquipmentEffect.StarFallDamage, EquipmentEffect.EchoNearbyDamage,
            EquipmentEffect.SoundWaveDamage, EquipmentEffect.WaterBurstDamage, EquipmentEffect.WaterJetDamage,
            EquipmentEffect.EmberBurstDamage, EquipmentEffect.DiseaseDamage, EquipmentEffect.AncientBonusDamage,
            EquipmentEffect.AncientSplashDamage, EquipmentEffect.GhostPhaseDamage, EquipmentEffect.ThornDamage,
            EquipmentEffect.ThornAttackerDamage, EquipmentEffect.ThornBleedDamage, EquipmentEffect.SetThornSpikeDamage,
            EquipmentEffect.SetThornPoisonDamage, EquipmentEffect.DwarfSlamDamage, EquipmentEffect.SetKnightChargeDamage,
            EquipmentEffect.PhoenixBlastDamage, EquipmentEffect.PhoenixBoltDamage, EquipmentEffect.PhoenixBoltBurn,
            EquipmentEffect.PhoenixDeathBlastDamage, EquipmentEffect.ArcaneWaveDamage, EquipmentEffect.ArcaneEchoDamage,
            EquipmentEffect.WearSetRivetBleedDamage, EquipmentEffect.HoleBleedDamage, EquipmentEffect.SpikeStepDamage,
            EquipmentEffect.SpikeStepBleedDamage, EquipmentEffect.SparkDamage, EquipmentEffect.ArcDamage,
            EquipmentEffect.StaticDamage,
            // SHA-214: unutulanlar.
            EquipmentEffect.UndeadKillBlast, EquipmentEffect.IronBashDamage, EquipmentEffect.QuakeDamage,
            EquipmentEffect.DragonBurnDamage, EquipmentEffect.FireTrailDamage, EquipmentEffect.BurnDeathBlast,
            EquipmentEffect.RivetThorns, EquipmentEffect.ShardShatterDamage,
        };

        public static bool IsScaled(EquipmentEffect effect) => Scaled.Contains(effect);

        /// <summary>Bu bölümdeki çarpan.</summary>
        public static float For(int room) => 1f + PerRoom * UnityEngine.Mathf.Max(0, room - 1);

        /// <summary>Etkinin şu anki bölümdeki değeri (büyümeyen etkide aynı değer).</summary>
        public static float Apply(EquipmentEffect effect, float value) =>
            value != 0f && IsScaled(effect) ? value * For(EquipmentEffects.RoomNumber) : value;
    }
}
