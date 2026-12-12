using System.Collections.Generic;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Core.Localization;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Takılı eşyaların tier ve takım etkileri:
    /// Demir takımda gelen her vuruşun hasarı sabit miktar azalır (en az 1 kalır; süreli hasara dokunmaz).
    /// Meteorit Kılıç'ın kırdığı tuzak (maviden itibaren) patlar ve çevresindeki düşmanlara vurur; turuncuda patlama yakındaki
    /// tuzakları da patlatır (zincirleme), patlatılabilen duvar (turuncu Meteorit Kalkan) da patlar. Meteorit takımında
    /// tuzak kırmak ve duvar dikmek kısa süre hasarı artırır.
    /// Buz Kılıcı vurduğunu yavaşlatır; mordan itibaren Z ile önüne buz dalgası gönderir (turuncuda zaten yavaş olanlar
    /// donar). Buz Kalkanı'yla başarılı blok saldırana buzlanma işler. Buz takımında yavaşlamış düşmanların vuruşu azalır.
    /// Diğer takımlar kendi dosyalarında (EquipmentEffects.&lt;Takım&gt;.cs). Z takılı kılıcın, R takılı kalkanın yeteneğidir.
    /// </summary>
    [RequireComponent(typeof(PlayerEquipment))]
    public partial class EquipmentEffects : MonoBehaviour, IIncomingDamageFilter, IOutgoingDamageModifier
    {
        /// <summary>Takım bonusunun hasar artışı bu kadar sürer (sn).</summary>
        public const float BoostSeconds = 3f;
        /// <summary>Patlamanın düşmanı itmesi.</summary>
        public const float BlastKnockback = 3f;
        public const string TrapBoostKey = "meteorite-trap";
        public const string WallBoostKey = "meteorite-wall";
        /// <summary>Buz dalgası: menzil (birim), açı (derece), yavaşlatma ve bekleme süresi (sn).</summary>
        public const float IceWaveRange = 3f;
        public const float IceWaveArc = 90f;
        public const float IceWaveSlow = 0.5f;
        public const float IceWaveCooldown = 8f;
        public const float IceWaveFps = 16f;

        [Tooltip("Efektlerin malzemesi (ışıktan etkilenmeyen sprite malzemesi; boşsa kılıç izininki).")]
        [SerializeField] private Material effectMaterial;
        [Tooltip("Buz dalgasının kareleri (PixelLab; sağa doğru, çapa ortada, 52 piksel = 1 birim: menzile denk).")]
        [SerializeField] private Sprite[] iceWaveFrames = new Sprite[0];

        private static readonly Collider2D[] Hits = new Collider2D[32];
        private readonly List<Health> targets = new List<Health>();
        private readonly Dictionary<string, float> boostEnds = new Dictionary<string, float>();
        private readonly List<string> expired = new List<string>();
        private PlayerEquipment equipment;
        private PlayerCombat combat;
        private PlayerUpgrades upgrades;
        private PlayerInputReader input;
        private float specialReadyAt = float.NegativeInfinity;
        private float shieldSpecialReadyAt = float.NegativeInfinity;

        /// <summary>Olasılıklı etkilerin zarı (0..1); testler sabit değer verebilir.</summary>
        public System.Func<float> Roll = () => Random.value;

        private PlayerEquipment Equipment => equipment != null ? equipment : equipment = GetComponent<PlayerEquipment>();

        public void SetEffectMaterial(Material material) => effectMaterial = material;

        public void SetIceWaveFrames(Sprite[] frames) => iceWaveFrames = frames ?? new Sprite[0];

        public Sprite[] IceWaveFrames => iceWaveFrames;

        public Material EffectMaterial
        {
            get
            {
                if (effectMaterial == null && TryGetComponent(out SwingTrail trail) && trail.Renderer != null)
                    effectMaterial = trail.Renderer.sharedMaterial;
                return effectMaterial;
            }
        }

        /// <summary>Hasardan sabit miktar düşer; en az 1 kalır (hasarsız vuruş hasarsız kalır).</summary>
        public static int ReduceFlat(int amount, float flat) =>
            amount <= 0 || flat <= 0f ? amount : Mathf.Max(1, amount - Mathf.RoundToInt(flat));

        /// <summary>Hasar oranla azalır; en az 1 kalır (hasarsız vuruş hasarsız kalır).</summary>
        public static int ReduceFraction(int amount, float fraction) =>
            amount <= 0 || fraction <= 0f ? amount : Mathf.Max(1, Mathf.RoundToInt(amount * (1f - Mathf.Clamp01(fraction))));

        public DamageInfo Filter(DamageInfo hit)
        {
            var amount = KnightFilter(hit.Amount);
            if (IsFire(hit.Kind))
                amount = AshFire(amount, false);
            var slowed = Equipment.SetEffect(EquipmentEffect.SetSlowedDamageReduction);
            if (slowed > 0f && hit.Source != null && Chill.IsSlowedNow(hit.Source.GetComponentInParent<Health>()))
                amount = ReduceFraction(amount, slowed);
            amount = SilverFilter(hit, amount);
            amount = BronzeFilter(amount);
            amount = StormFilter(hit, amount);
            amount = BloodFilter(amount);
            amount = RustFilter(hit, amount);
            amount = HolyFilter(hit, amount);
            amount = AncientFilter(amount);
            amount = AmethystFilter(hit, amount);
            amount = CursedFilter(amount);
            amount = ReduceFraction(amount, Equipment.Effect(EquipmentEffect.ArmorFraction));
            amount = ReduceFlat(amount, Equipment.SetEffect(EquipmentEffect.SetFlatDamageReduction));
            // Hiçlik takımının geçici kalkan puanları en son, kalan hasarı karşılar.
            amount = AbsorbWithShieldPoints(amount);
            return amount != hit.Amount ? hit.With(amount, hit.Knockback) : hit;
        }

        /// <summary>Kılıç bir düşmana indi: Buz Kılıcı yavaşlatır, Sarmaşık Kılıcı sabitleyebilir.</summary>
        public void OnSwordHit(Health target, int dealt)
        {
            if (dealt <= 0 || target == null)
                return;
            var slow = Equipment.Effect(EquipmentEffect.HitSlow);
            if (slow > 0f)
                Chill.Apply(target, slow, Equipment.Effect(EquipmentEffect.HitSlowSeconds));
            VineOnHit(target);
            ShadowOnHit();
            MagmaOnHit(target);
            VoidOnHit(target);
            StormOnHit(target, dealt);
            BloodOnHit(dealt);
            RustOnHit(target);
            StarOnHit(target);
            BrassOnHit(target, dealt);
            SeaOnHit(target);
            EmberOnHit(target);
            SwampOnHit(target);
            AncientOnHit(target);
            DwarvenOnHit(target);
            PhoenixOnHit(target);
        }

        /// <summary>
        /// Başarılı blok: Gölge Kalkanı kısa süre kritik ihtimali verir; Buz Kalkanı saldırana bir buzlanma yükü işler
        /// (3 yük dondurur); Sarmaşık Kalkanı sabitleyebilir.
        /// </summary>
        public void OnBlocked(DamageInfo hit)
        {
            ShadowOnBlock();
            VoidOnBlock();
            StormOnBlock();
            BloodOnBlock();
            BrassOnBlock();
            if (hit.Source == null)
                return;
            var attacker = hit.Source.GetComponentInParent<Health>();
            if (attacker == null || attacker.IsDead || attacker.Faction == Faction.Player)
                return;
            if (Equipment.Effect(EquipmentEffect.BlockFrost) > 0f)
                Chill.On(attacker).AddFrost(Equipment.Effect(EquipmentEffect.FreezeSeconds),
                    Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.ThawDamage)), gameObject);
            VineOnBlock(attacker);
            HolyOnBlock(hit, attacker);
            SeaOnBlock(attacker);
            SwampOnBlock(attacker);
            MagmaOnBlock(attacker);
            DwarvenOnBlock(attacker);
            ArcaneOnBlock(attacker);
        }


        /// <summary>Takılı kılıcın Z yeteneği.</summary>
        public enum SwordSpecial
        {
            None,
            IceWave,
            VineLash,
            MagmaSpray,
            VoidStep,
            ElfDash,
            StormSurge,
            BloodWave,
            SummonSkeletons,
            StarFall,
            SoundWave,
            WaterJet,
            GhostPhase,
            DwarfSlam,
            KnightCharge,
            PhoenixBolt,
            ArcaneWave,
        }

        public SwordSpecial Special =>
            Equipment.Effect(EquipmentEffect.IceWaveSeconds) > 0f ? SwordSpecial.IceWave :
            Equipment.Effect(EquipmentEffect.VineLashSeconds) > 0f ? SwordSpecial.VineLash :
            Equipment.Effect(EquipmentEffect.MagmaSprayDamage) > 0f ? SwordSpecial.MagmaSpray :
            Equipment.Effect(EquipmentEffect.VoidStepDistance) > 0f ? SwordSpecial.VoidStep :
            Equipment.Effect(EquipmentEffect.ElfDashDistance) > 0f ? SwordSpecial.ElfDash :
            Equipment.Effect(EquipmentEffect.StormSurgeSeconds) > 0f ? SwordSpecial.StormSurge :
            Equipment.Effect(EquipmentEffect.BloodWaveDamage) > 0f ? SwordSpecial.BloodWave :
            Equipment.Effect(EquipmentEffect.SummonSkeleton) > 0f || Equipment.Effect(EquipmentEffect.SummonArcher) > 0f ||
            Equipment.Effect(EquipmentEffect.SummonGiant) > 0f ? SwordSpecial.SummonSkeletons :
            Equipment.Effect(EquipmentEffect.StarFallDamage) > 0f ? SwordSpecial.StarFall :
            Equipment.Effect(EquipmentEffect.SoundWaveDamage) > 0f ? SwordSpecial.SoundWave :
            Equipment.Effect(EquipmentEffect.WaterJetDamage) > 0f ? SwordSpecial.WaterJet :
            Equipment.Effect(EquipmentEffect.GhostPhaseSeconds) > 0f ? SwordSpecial.GhostPhase :
            Equipment.Effect(EquipmentEffect.DwarfSlamDamage) > 0f ? SwordSpecial.DwarfSlam :
            Equipment.SetEffect(EquipmentEffect.SetKnightChargeDamage) > 0f ? SwordSpecial.KnightCharge :
            Equipment.Effect(EquipmentEffect.PhoenixBoltDamage) > 0f ? SwordSpecial.PhoenixBolt :
            Equipment.Effect(EquipmentEffect.ArcaneWaveDamage) > 0f ? SwordSpecial.ArcaneWave :
            SwordSpecial.None;

        /// <summary>Takılı kılıcın Z yeteneği var mı (ör. Buz Kılıcı mordan itibaren)?</summary>
        public bool HasSpecial => Special != SwordSpecial.None;

        public float SpecialCooldownSeconds => Special switch
        {
            SwordSpecial.IceWave => IceWaveCooldown,
            SwordSpecial.VineLash => VineLashCooldown,
            SwordSpecial.MagmaSpray => MagmaSprayCooldown,
            SwordSpecial.VoidStep => VoidStepCooldown,
            SwordSpecial.ElfDash => ElfDashCooldown,
            SwordSpecial.StormSurge => StormSurgeCooldown,
            SwordSpecial.BloodWave => BloodWaveCooldown,
            SwordSpecial.SummonSkeletons => SummonCooldown,
            SwordSpecial.StarFall => StarFallCooldown,
            SwordSpecial.SoundWave => SoundWaveCooldown,
            SwordSpecial.WaterJet => WaterJetCooldown,
            SwordSpecial.GhostPhase => GhostPhaseCooldown,
            SwordSpecial.DwarfSlam => DwarvenSlamCooldown,
            SwordSpecial.KnightCharge => KnightChargeCooldown,
            SwordSpecial.PhoenixBolt => PhoenixBoltCooldown,
            SwordSpecial.ArcaneWave => ArcaneWaveCooldown,
            _ => 0f,
        };

        public float SpecialCooldownRemaining => Mathf.Max(0f, specialReadyAt - Time.time);

        /// <summary>Z yeteneğinin açıklaması (HUD); yoksa null.</summary>
        public string SpecialDescription
        {
            get
            {
                string text;
                float E(EquipmentEffect effect) => Equipment.Effect(effect);
                switch (Special)
                {
                    case SwordSpecial.IceWave:
                        text = Loc.Format("skill.ice_wave", F(E(EquipmentEffect.IceWaveSeconds)), Mathf.RoundToInt(IceWaveSlow * 100f));
                        if (E(EquipmentEffect.IceWaveFreezes) > 0f)
                            text += "\n" + Loc.Get("skill.ice_wave.freezes");
                        break;
                    case SwordSpecial.VineLash:
                        text = Loc.Format("skill.vine_lash", F(VineLashRange), F(E(EquipmentEffect.VineLashSeconds)));
                        break;
                    case SwordSpecial.MagmaSpray:
                        text = Loc.Format("skill.magma_spray", F(E(EquipmentEffect.MagmaSprayDamage), "0"), F(MagmaSprayBurnSeconds, "0"));
                        if (E(EquipmentEffect.MagmaSprayExtends) > 0f)
                            text += "\n" + Loc.Get("skill.magma_spray.extends");
                        break;
                    case SwordSpecial.VoidStep:
                        text = Loc.Format("skill.void_step", F(E(EquipmentEffect.VoidStepDistance)));
                        break;
                    case SwordSpecial.ElfDash:
                        text = Loc.Format("skill.elf_dash", F(E(EquipmentEffect.ElfDashDistance)), F(E(EquipmentEffect.ElfDashDamage), "0"));
                        break;
                    case SwordSpecial.StormSurge:
                        text = Loc.Format("skill.storm_surge", F(E(EquipmentEffect.StormSurgeSeconds), "0"),
                            Mathf.RoundToInt(E(EquipmentEffect.StormSurgeBonus) * 100f));
                        break;
                    case SwordSpecial.BloodWave:
                        text = Loc.Format("skill.blood_wave", F(E(EquipmentEffect.BloodWaveDamage), "0"),
                            Mathf.RoundToInt(E(EquipmentEffect.BloodWaveHeal) * 100f));
                        break;
                    case SwordSpecial.SummonSkeletons:
                        text = Loc.Format("skill.summon_skeletons",
                            string.Join(", ", System.Linq.Enumerable.Select(SummonKinds(), CompanionName)));
                        break;
                    case SwordSpecial.StarFall:
                        text = Loc.Format("skill.star_fall", F(E(EquipmentEffect.StarFallDamage), "0"));
                        break;
                    case SwordSpecial.SoundWave:
                        text = Loc.Format("skill.sound_wave", F(E(EquipmentEffect.SoundWaveDamage), "0"), F(E(EquipmentEffect.SoundWaveStun)));
                        break;
                    case SwordSpecial.WaterJet:
                        text = Loc.Format("skill.water_jet", F(E(EquipmentEffect.WaterJetDamage), "0"));
                        break;
                    case SwordSpecial.DwarfSlam:
                        text = Loc.Format("skill.dwarf_slam", F(E(EquipmentEffect.DwarfSlamDamage), "0"), F(E(EquipmentEffect.DwarfSlamStun)));
                        break;
                    case SwordSpecial.ArcaneWave:
                        text = Loc.Format("skill.arcane_wave", F(E(EquipmentEffect.ArcaneWaveDamage), "0"));
                        if (E(EquipmentEffect.ArcaneWaveSlow) > 0f)
                            text += Loc.Format("skill.arcane_wave.slow", F(E(EquipmentEffect.ArcaneWaveSlow)));
                        if (E(EquipmentEffect.ArcaneEchoDamage) > 0f)
                            text += "\n" + Loc.Format("skill.arcane_wave.echo", F(E(EquipmentEffect.ArcaneEchoDamage), "0"));
                        break;
                    case SwordSpecial.PhoenixBolt:
                        text = Loc.Format("skill.phoenix_bolt", F(E(EquipmentEffect.PhoenixBoltDamage), "0"), F(PhoenixBoltBurnSeconds, "0"),
                            F(E(EquipmentEffect.PhoenixBoltBurn), "0"));
                        if (E(EquipmentEffect.PhoenixBoltTriggers) > 0f)
                            text += "\n" + Loc.Get("skill.phoenix_bolt.triggers");
                        break;
                    case SwordSpecial.KnightCharge:
                        text = Loc.Format("skill.knight_charge", F(Equipment.SetEffect(EquipmentEffect.SetKnightChargeDamage), "0"),
                            F(Equipment.SetEffect(EquipmentEffect.SetKnightChargeStun), "0"));
                        if (Equipment.SetEffect(EquipmentEffect.SetKnightChargeInvulnerable) > 0f)
                            text += "\n" + Loc.Get("skill.knight_charge.invulnerable");
                        break;
                    case SwordSpecial.GhostPhase:
                        text = Loc.Format("skill.ghost_phase", F(E(EquipmentEffect.GhostPhaseSeconds), "0"));
                        if (E(EquipmentEffect.GhostPhaseDamage) > 0f)
                            text += "\n" + Loc.Format("skill.ghost_phase.damage", F(E(EquipmentEffect.GhostPhaseDamage), "0"));
                        break;
                    default:
                        return null;
                }
                return text + "\n" + Loc.Format("skill.cooldown", F(SpecialCooldownSeconds));
            }
        }

        /// <summary>Z: yetenek varsa ve bekleme bittiyse kullanır.</summary>
        public bool TrySpecial()
        {
            var special = Special;
            if (special == SwordSpecial.None || Time.time < specialReadyAt)
                return false;
            // Şövalye hücumu yalnız kalkanla bloklarken başlar.
            if (special == SwordSpecial.KnightCharge && !Core.MobileTuning.Active && (Combat == null || !Combat.IsBlocking))
                return false;
            specialReadyAt = Time.time + SpecialCooldownSeconds;
            var aim = Combat != null ? Combat.Aim : Vector2.down;
            switch (special)
            {
                case SwordSpecial.IceWave:
                    IceWave(transform.position, aim);
                    break;
                case SwordSpecial.VineLash:
                    VineLash(transform.position, aim);
                    break;
                case SwordSpecial.MagmaSpray:
                    MagmaSpray(transform.position, aim);
                    break;
                case SwordSpecial.VoidStep:
                    VoidStep(aim);
                    break;
                case SwordSpecial.ElfDash:
                    ElfDash(aim);
                    break;
                case SwordSpecial.StormSurge:
                    StormSurge();
                    break;
                case SwordSpecial.BloodWave:
                    BloodWave(transform.position, aim);
                    break;
                case SwordSpecial.SummonSkeletons:
                    SummonSkeletons();
                    break;
                case SwordSpecial.StarFall:
                    StarFall(StarFallTarget(aim));
                    break;
                case SwordSpecial.SoundWave:
                    SoundWave(transform.position, aim);
                    break;
                case SwordSpecial.WaterJet:
                    WaterJet(transform.position, aim);
                    break;
                case SwordSpecial.GhostPhase:
                    StartGhostPhase();
                    break;
                case SwordSpecial.DwarfSlam:
                    DwarfSlam(transform.position, aim);
                    break;
                case SwordSpecial.KnightCharge:
                    StartKnightCharge(aim);
                    break;
                case SwordSpecial.PhoenixBolt:
                    PhoenixBolt(transform.position, aim);
                    break;
                case SwordSpecial.ArcaneWave:
                    ArcaneWave(transform.position, aim);
                    break;
            }
            return true;
        }

        /// <summary>Takılı kalkanın R yeteneği (Meteorit Kalkan'ın duvarı ShieldWallPlacer'da).</summary>
        public enum ShieldSpecial
        {
            None,
            FireAura,
            GhostDash,
            ShieldSlam,
            AshReflect,
        }

        public ShieldSpecial ShieldAbility =>
            Equipment.Effect(EquipmentEffect.FireAura) > 0f ? ShieldSpecial.FireAura :
            Equipment.Effect(EquipmentEffect.GhostDashDistance) > 0f ? ShieldSpecial.GhostDash :
            Equipment.Effect(EquipmentEffect.ShieldSlamStun) > 0f ? ShieldSpecial.ShieldSlam :
            Equipment.Effect(EquipmentEffect.AshReflectSeconds) > 0f ? ShieldSpecial.AshReflect : ShieldSpecial.None;

        public bool HasShieldSpecial => ShieldAbility != ShieldSpecial.None;

        public float ShieldSpecialCooldownSeconds => ShieldAbility switch
        {
            ShieldSpecial.FireAura => FireAuraCooldown,
            ShieldSpecial.GhostDash => GhostDashCooldown,
            ShieldSpecial.ShieldSlam => ShieldSlamCooldown,
            ShieldSpecial.AshReflect => AshReflectCooldown,
            _ => 0f,
        };

        public float ShieldSpecialCooldownRemaining => Mathf.Max(0f, shieldSpecialReadyAt - Time.time);

        /// <summary>R yeteneği şu an sürüyor mu (HUD kutusu parlar)?</summary>
        public bool IsShieldSpecialActive => IsFireAuraActive || HasGhostImage || IsAshReflecting;

        /// <summary>R yeteneğinin açıklaması (HUD); yoksa null.</summary>
        public string ShieldSpecialDescription => ShieldAbility switch
        {
            ShieldSpecial.FireAura => Loc.Format("skill.fire_aura", F(FireAuraSeconds, "0"), F(FireAuraRadius)) + "\n" +
                                      Loc.Format("skill.cooldown", F(FireAuraCooldown, "0")),
            ShieldSpecial.GhostDash => Loc.Format(Equipment.Effect(EquipmentEffect.GhostRecall) > 0f ? "skill.ghost_dash_recall" : "skill.ghost_dash",
                                           F(Equipment.Effect(EquipmentEffect.GhostDashDistance)),
                                           F(Equipment.Effect(EquipmentEffect.GhostReturnSeconds), "0")) + "\n" +
                                       Loc.Format("skill.cooldown", F(GhostDashCooldown, "0")),
            ShieldSpecial.ShieldSlam => Loc.Format("skill.shield_slam", F(Equipment.Effect(EquipmentEffect.ShieldSlamStun), "0")) + "\n" +
                                        Loc.Format("skill.cooldown", F(ShieldSlamCooldown, "0")),
            ShieldSpecial.AshReflect => Loc.Format("skill.ash_reflect", AshEnergy, F(Equipment.Effect(EquipmentEffect.AshReflectSeconds), "0"),
                                            F(Equipment.Effect(EquipmentEffect.AshReflectPerEnergy), "0"),
                                            Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.AshReflectFraction) * 100f)) + "\n" +
                                        Loc.Format("skill.cooldown", F(AshReflectCooldown, "0")),
            _ => null,
        };

        /// <summary>Açıklamadaki sayı: noktalı ondalık, varsayılan en fazla bir hane.</summary>
        private static string F(float value, string format = "0.#") =>
            value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>R: kalkanın yeteneği varsa ve bekleme bittiyse kullanır.</summary>
        public bool TryShieldSpecial()
        {
            var special = ShieldAbility;
            // Mordan itibaren hayalet dururken R hemen ona döndürür.
            if (special == ShieldSpecial.GhostDash && HasGhostImage && Equipment.Effect(EquipmentEffect.GhostRecall) > 0f)
            {
                ReturnToGhost();
                return true;
            }
            if (special == ShieldSpecial.None || Time.time < shieldSpecialReadyAt)
                return false;
            shieldSpecialReadyAt = Time.time + ShieldSpecialCooldownSeconds;
            if (special == ShieldSpecial.FireAura)
                StartFireAura();
            else if (special == ShieldSpecial.GhostDash)
                GhostDash(Combat != null ? Combat.Aim : Vector2.down);
            else if (special == ShieldSpecial.AshReflect)
                StartAshReflect();
            else if (special == ShieldSpecial.ShieldSlam)
                ShieldSlam(transform.position, Combat != null ? Combat.Aim : Vector2.down);
            return true;
        }

        /// <summary>
        /// Buz dalgası: önündeki konide düşmanlar IceWaveSeconds boyunca yavaşlar; turuncuda zaten yavaş olanlar aynı süre
        /// donar. İsabet sayısını döner.
        /// </summary>
        public int IceWave(Vector2 origin, Vector2 aim)
        {
            var seconds = Equipment.Effect(EquipmentEffect.IceWaveSeconds);
            if (seconds <= 0f)
                return 0;
            var freezes = Equipment.Effect(EquipmentEffect.IceWaveFreezes) > 0f;
            MeleeHitScanner.FindTargets(origin, aim, IceWaveRange, IceWaveArc, Faction.Enemy, targets);
            foreach (var target in targets)
            {
                if (freezes && Chill.IsSlowedNow(target))
                    Chill.On(target).Freeze(seconds, 0, gameObject);
                Chill.Apply(target, IceWaveSlow, seconds);
            }
            SfxPlayer.Play(SfxId.IceWave, origin);
            if (iceWaveFrames.Length > 0)
                EffectFlipbook.Play(iceWaveFrames, origin, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, IceWaveFps,
                    EffectMaterial, EquipmentVfx.SortingOrder);
            else
                EquipmentVfx.Cone(origin, aim, IceWaveRange, IceWaveArc, EquipmentVfx.FrostColor, EffectMaterial);
            return targets.Count;
        }

        /// <summary>Hasar artışı süreni (anahtar başına; yenisi süreyi yeniler).</summary>
        public bool IsBoosted(string key) => boostEnds.TryGetValue(key, out var end) && Time.time < end;

        /// <summary>seconds boyunca kılıç hasarı fraction oranında artar (0.2 = %20).</summary>
        public void Boost(string key, float fraction, float seconds)
        {
            if (fraction > 0f)
                TemporaryStat(key, StatModifier.Multiply(PlayerStat.AttackDamage, 1f + fraction), seconds);
        }

        /// <summary>seconds boyunca oyuncu değerine geçici ekleme (anahtar başına; yenisi süreyi ve değeri yeniler).</summary>
        public void TemporaryStat(string key, StatModifier modifier, float seconds)
        {
            if (seconds <= 0f)
                return;
            boostEnds[key] = Time.time + seconds;
            if (Upgrades != null && Upgrades.Stats != null)
                Upgrades.SetTemporaryModifiers(key, new[] { modifier });
        }

        /// <summary>Meteorit takımı: duvar dikildi (kalkan elden çıkmadan önce çağrılır: takım o an tam).</summary>
        public void OnWallPlaced()
        {
            var boost = Equipment.SetEffect(EquipmentEffect.SetWallDamageBoost);
            if (boost > 0f)
                Boost(WallBoostKey, boost, BoostSeconds);
        }

        /// <summary>Kılıç bir tuzağı kırdı: takım bonusu ve (varsa) patlama.</summary>
        public void OnTrapBroken(Vector2 position)
        {
            var boost = Equipment.SetEffect(EquipmentEffect.SetTrapBreakDamageBoost);
            if (boost > 0f)
                Boost(TrapBoostKey, boost, BoostSeconds);
            TrapBlast(position);
        }

        /// <summary>
        /// Kırılan tuzağın patlaması (kılıcın tierine göre): yarıçaptaki düşmanlar hasar alır. Zincirlemede yarıçaptaki
        /// tuzaklar da kırılıp patlar; patlatılabilen duvar da patlar. Kaç patlama olduğunu döner (patlama yoksa 0).
        /// </summary>
        public int TrapBlast(Vector2 position)
        {
            var radius = Equipment.Effect(EquipmentEffect.TrapBlastRadius);
            var damage = Mathf.RoundToInt(Equipment.Effect(EquipmentEffect.TrapBlastDamage));
            if (radius <= 0f || damage <= 0)
                return 0;
            var chain = Equipment.Effect(EquipmentEffect.TrapBlastChain) > 0f;

            var pending = new Queue<Vector2>();
            var reacted = new HashSet<IBlastReactive>();
            pending.Enqueue(position);
            var blasts = 0;
            while (pending.Count > 0)
            {
                var center = pending.Dequeue();
                blasts++;
                Explode(center, radius, damage);

                var count = Physics2D.OverlapCircle(center, radius, ContactFilter2D.noFilter, Hits);
                for (var i = 0; i < count; i++)
                {
                    var collider = Hits[i];
                    if (collider == null)
                        continue;
                    if (chain && collider.GetComponentInParent<IBreakable>() is IBreakable trap && !trap.IsBroken &&
                        trap is Component trapComponent)
                    {
                        var at = (Vector2)trapComponent.transform.position;
                        trap.Break();
                        pending.Enqueue(at);
                    }
                    else if (collider.GetComponentInParent<IBlastReactive>() is IBlastReactive reactive &&
                             reacted.Add(reactive) && reactive is Component reactiveComponent)
                    {
                        var at = (Vector2)reactiveComponent.transform.position;
                        if (reactive.ReactToBlast())
                            pending.Enqueue(at);
                    }
                }
            }
            return blasts;
        }

        private void Explode(Vector2 center, float radius, int damage)
        {
            MeleeHitScanner.FindTargets(center, Vector2.right, radius, 360f, Faction.Enemy, targets);
            foreach (var target in targets)
            {
                var direction = (Vector2)target.transform.position - center;
                target.TakeDamage(new DamageInfo(damage, direction, BlastKnockback, gameObject));
            }
            SfxPlayer.Play(SfxId.BossSlam, center);
            EquipmentVfx.Burst(center, radius, EquipmentVfx.MeteorColor, EffectMaterial);
        }

        private PlayerUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<PlayerUpgrades>();

        private PlayerCombat Combat => combat != null ? combat : combat = GetComponent<PlayerCombat>();

        private void OnEnable()
        {
            ShareStatusVisuals();
            Health.IncomingAmplifier = AmplifyIncoming;
            EnemyController.SpeedModifier = AmethystSpeedFactor;
            BonusGoldFor = AmethystBonusGold;
            if (Combat != null)
            {
                Combat.BrokeTrap += OnTrapBroken;
                Combat.HitLanded += OnHitLanded;
                Combat.Blocked += OnBlocked;
                Combat.Attacked += OnAttacked;
                Combat.Killed += SilverOnKill;
                Combat.Killed += RustOnKill;
                Combat.Killed += StarOnKill;
                Combat.Killed += OnHolyKill;
            }
            if (TryGetComponent(out Health ownHealth))
                ownHealth.Damaged += BronzeOnHurt;
            if (TryGetComponent(out Health hurtHealth))
            {
                hurtHealth.Damaged += HolyOnHurt;
                hurtHealth.Damaged += EmberOnHurt;
                hurtHealth.Damaged += ThornOnHurt;
                hurtHealth.Damaged += PhoenixOnHurt;
            }
            if (Dodge != null)
                Dodge.Dodged += OnDodged;
            Health.AnyDamaged += BoneOnAnyDamage;
            Health.AnyDamaged += CursedOnAnyDamage;
            Health.AnyDamaged += PhoenixOnAnyDamage;
            Health.AnyDamaged += AmethystOnAnyDamage;
            input = GetComponent<PlayerInputReader>();
            if (input != null)
            {
                input.SpecialPressed += OnSpecialPressed;
                input.ShieldSpecialPressed += OnShieldSpecialPressed;
            }
        }

        private void OnDisable()
        {
            if (Health.IncomingAmplifier?.Target == (object)this)
                Health.IncomingAmplifier = null;
            if (EnemyController.SpeedModifier?.Target == (object)this)
                EnemyController.SpeedModifier = null;
            if (BonusGoldFor?.Target == (object)this)
                BonusGoldFor = null;
            if (Combat != null)
            {
                Combat.BrokeTrap -= OnTrapBroken;
                Combat.HitLanded -= OnHitLanded;
                Combat.Blocked -= OnBlocked;
                Combat.Attacked -= OnAttacked;
                Combat.Killed -= SilverOnKill;
                Combat.Killed -= RustOnKill;
                Combat.Killed -= StarOnKill;
                Combat.Killed -= OnHolyKill;
            }
            if (input != null)
            {
                input.SpecialPressed -= OnSpecialPressed;
                input.ShieldSpecialPressed -= OnShieldSpecialPressed;
            }
            Burn.EnemyMaxHealthBonus = 0f;
            if (TryGetComponent(out Health ownHealth))
                ownHealth.Damaged -= BronzeOnHurt;
            if (TryGetComponent(out Health hurtHealth))
            {
                hurtHealth.Damaged -= HolyOnHurt;
                hurtHealth.Damaged -= EmberOnHurt;
                hurtHealth.Damaged -= ThornOnHurt;
                hurtHealth.Damaged -= PhoenixOnHurt;
            }
            ClearHoly();
            ClearEmber();
            ClearGhost();
            EndKnightCharge();
            if (Dodge != null)
                Dodge.Dodged -= OnDodged;
            Health.AnyDamaged -= BoneOnAnyDamage;
            Health.AnyDamaged -= CursedOnAnyDamage;
            Health.AnyDamaged -= PhoenixOnAnyDamage;
            Health.AnyDamaged -= AmethystOnAnyDamage;
        }

        private void OnHitLanded(Health target, Vector2 direction, float knockback, int dealt) => OnSwordHit(target, dealt);

        /// <summary>Yeni kılıç savurması (Hiçlik yarığının sayacı, Bronz'un Savaş Yükü).</summary>
        public void OnAttacked(int streak)
        {
            VoidOnAttack(streak);
            BronzeOnAttack();
            StarOnAttack();
            BrassOnAttack();
            SeaOnAttack();
            AncientOnAttack();
            DwarvenOnAttack();
        }

        /// <summary>Kılıç vuruşunun hasarı hedefe ulaşmadan: Savaş Yükü ekler, tam canlıya Gümüş ek hasarı.</summary>
        public int ModifyOutgoing(Health target, int damage) =>
            DwarvenOutgoing(target,
                ThornOutgoing(target, SwampOutgoing(target, SilverOutgoing(target, HolyOutgoing(target,
                    BronzeOutgoing(CursedOutgoing(AmethystOutgoing(target, damage))))))));

        private void OnHolyKill(Health target) => HolyOnKill(target);

        private void OnSpecialPressed() => TrySpecial();

        private void OnShieldSpecialPressed() => TryShieldSpecial();

        private void Update()
        {
            UpdateMagmaSet();
            UpdateElfSet();
            UpdateHoly();
            UpdateEmberSet();
            UpdateBloodBlock();
            UpdateCompanions();
            TickBloodDrain();
            TickFireAura();
            CloseDueRifts();
            LandFallingStars();
            TickWaterRegen();
            UpdateGhost();
            UpdateKnight();
            UpdatePhoenix();
            if (boostEnds.Count == 0)
                return;
            expired.Clear();
            foreach (var pair in boostEnds)
            {
                if (Time.time >= pair.Value)
                    expired.Add(pair.Key);
            }
            foreach (var key in expired)
            {
                boostEnds.Remove(key);
                if (Upgrades != null && Upgrades.Stats != null)
                    Upgrades.SetTemporaryModifiers(key, null);
            }
        }
    }
}
