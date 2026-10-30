using System.Collections.Generic;
using System.Globalization;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Ekipman kutuları (HUD panelinin sağında): takılı kılıç ve kalkanın ikonu. Fare bir kutunun üstüne gelince
    /// üstünde parçanın adı ve özellikleri (değerler, yetenek, sandık bonusu) yazar. Parça değişince güncellenir;
    /// kalkan duvar olarak dikiliyse kalkan kutusu boş görünür.
    /// </summary>
    public class EquipmentPanel : MonoBehaviour
    {
        [SerializeField] private PlayerEquipment equipment;
        [SerializeField] private Image weaponIcon;
        [SerializeField] private Image shieldIcon;
        [SerializeField] private HudTooltip tooltip;

        public Sprite WeaponIcon => weaponIcon != null ? weaponIcon.sprite : null;
        public Sprite ShieldIcon => shieldIcon != null ? shieldIcon.sprite : null;
        public bool IsTooltipShown => tooltip != null && tooltip.IsShown;
        public string TooltipText => tooltip != null ? tooltip.Text : string.Empty;

        public void Configure(Image weapon, Image shield, HudTooltip hudTooltip)
        {
            weaponIcon = weapon;
            shieldIcon = shield;
            tooltip = hudTooltip;
        }

        public void Bind(PlayerEquipment playerEquipment)
        {
            if (isActiveAndEnabled)
                Unsubscribe();
            equipment = playerEquipment;
            if (isActiveAndEnabled)
                Subscribe();
            Refresh();
        }

        /// <summary>Yuvaları takılı parçalara göre çizer (parça değişince; testlerde elle).</summary>
        public void Refresh()
        {
            Show(weaponIcon, equipment != null ? equipment.Weapon : null);
            Show(shieldIcon, equipment != null ? equipment.Shield : null);
        }

        public void ShowTooltip(EquipmentSlot slot)
        {
            var item = Item(slot);
            var icon = slot == EquipmentSlot.Weapon ? weaponIcon : shieldIcon;
            if (tooltip == null || item == null || icon == null)
                return;
            // Kutunun (ikonun ebeveyni) hizasında.
            tooltip.Show(Describe(item, equipment.TierOf(slot)), (RectTransform)icon.transform.parent);
        }

        public void HideTooltip()
        {
            if (tooltip != null)
                tooltip.Hide();
        }

        public EquipmentDefinition Item(EquipmentSlot slot) =>
            equipment == null ? null : equipment.ItemIn(slot);

        /// <summary>
        /// Parçanın açıklaması: adı (tier renginde), tieri (kendi renginde), değer eklemeleri (tierinkiler dahil), yeteneği ve
        /// sandık bonusu; yoksa "Ek özelliği yok".
        /// </summary>
        public static string Describe(EquipmentDefinition item, EquipmentTier tier = EquipmentTier.White)
        {
            if (item == null)
                return string.Empty;
            tier = item.TierFor(tier);
            var sections = Sections(item, tier);
            var lines = new List<string> { TierLabel(item, tier) };
            lines.AddRange(sections.Stats);
            lines.AddRange(sections.Abilities);
            // Takım bonusları en sonda.
            foreach (var line in sections.SetBonus)
                lines.Add("Takım bonusu: " + line);
            if (lines.Count == 1)
                lines.Add("Ek özelliği yok");
            return HudTooltip.Format(item.displayName, string.Join("\n", lines), EquipmentTiers.ColorOf(tier));
        }

        /// <summary>Parçanın özellikleri bölüm bölüm: değerler, tuşlu/özel yetenekler (Z:, R:, kalkan vuruşu...) ve takım bonusu.</summary>
        public class ItemSections
        {
            public readonly List<string> Stats = new List<string>();
            public readonly List<string> Abilities = new List<string>();
            public readonly List<string> SetBonus = new List<string>();
        }

        /// <summary>Tier satırı ("Mor tier", kendi renginde) ya da tiersiz parçada "Efsane (tieri yok)".</summary>
        public static string TierLabel(EquipmentDefinition item, EquipmentTier tier) =>
            item.hasTiers ? EquipmentTiers.Colored(EquipmentTiers.NameOf(tier) + " tier", tier) : "Efsane (tieri yok)";

        public static ItemSections Sections(EquipmentDefinition item, EquipmentTier tier)
        {
            var sections = new ItemSections();
            if (item == null)
                return sections;
            tier = item.TierFor(tier);
            foreach (var modifier in item.ModifiersFor(tier))
            {
                var line = DescribeModifier(modifier);
                if (!string.IsNullOrEmpty(line))
                    sections.Stats.Add(line);
            }
            var ability = DescribeAbility(item.ability);
            if (!string.IsNullOrEmpty(ability))
                sections.Abilities.Add(ability);
            var chest = item.chestChanceBonus + item.EffectValue(EquipmentEffect.ChestChance, tier);
            if (chest > 0f)
                sections.Stats.Add($"2. sandık şansı +%{Percent(chest)}");
            foreach (EquipmentEffect effect in System.Enum.GetValues(typeof(EquipmentEffect)))
            {
                var line = DescribeEffect(effect, item.EffectValue(effect, tier));
                if (string.IsNullOrEmpty(line))
                    continue;
                if (EquipmentEffectValue.IsSetBonus(effect))
                    sections.SetBonus.Add(line);
                else
                    (IsKeyLine(line) ? sections.Abilities : sections.Stats).Add(line);
            }
            return sections;
        }

        /// <summary>Tuşa bağlı yetenek satırı mı ("Z: ...", "R: ...")?</summary>
        public static bool IsKeyLine(string line) =>
            line != null && line.Length > 2 && line[1] == ':' && char.IsUpper(line[0]);

        public static string DescribeModifier(StatModifier modifier)
        {
            var add = modifier.operation == StatOperation.Add;
            switch (modifier.stat)
            {
                case PlayerStat.AttackDamage:
                    return add ? $"Hasar +{Number(modifier.value)}" : $"Hasar +%{Percent(modifier.value - 1f)}";
                case PlayerStat.AttackRange:
                    return add ? $"Menzil +{Number(modifier.value)} birim" : $"Menzil +%{Percent(modifier.value - 1f)}";
                case PlayerStat.BlockReduction:
                    return add ? $"Blok +%{Percent(modifier.value)}" : null;
                case PlayerStat.AttackSpeed:
                    return add ? null : $"Saldırı hızı +%{Percent(modifier.value - 1f)}";
                case PlayerStat.MaxHealth:
                    return add ? $"Azami can +{Number(modifier.value)}" : $"Azami can +%{Percent(modifier.value - 1f)}";
                case PlayerStat.MoveSpeed:
                    return add ? null : $"Hareket hızı +%{Percent(modifier.value - 1f)}";
                case PlayerStat.CritChance:
                    return add ? $"Kritik ihtimali +%{Percent(modifier.value)}" : null;
                default:
                    return null;
            }
        }

        /// <summary>Etkinin açıklaması (değer 0 ise ya da sandık şansıysa null: sandık şansı ayrı satırda).</summary>
        public static string DescribeEffect(EquipmentEffect effect, float value)
        {
            if (value <= 0f)
                return null;
            switch (effect)
            {
                case EquipmentEffect.RoomGold: return $"Bölüm sonunda +{Number(value)} altın";
                case EquipmentEffect.SetScrollsPerRoom: return $"her bölüm sonunda {Number(value)} rastgele parşömen";
                case EquipmentEffect.SetFlatDamageReduction: return $"alınan hasar -{Number(value)}";
                case EquipmentEffect.BashDamage: return $"Kalkan vuruşu +{Number(value)} hasar";
                case EquipmentEffect.BashStunSeconds: return $"Kalkan vuruşu +{Number(value)} sn sersemletir";
                case EquipmentEffect.TrapBlastDamage: return $"Kırılan tuzak patlar: {Number(value)} hasar";
                case EquipmentEffect.TrapBlastRadius: return $"Patlama {Number(value)} birim çevreye yayılır";
                case EquipmentEffect.TrapBlastChain: return "Patlama yakındaki tuzakları da patlatır (zincirleme)";
                case EquipmentEffect.SetTrapBreakDamageBoost:
                    return $"tuzak kırınca {Number(EquipmentEffects.BoostSeconds)} sn %{Percent(value)} fazla hasar";
                case EquipmentEffect.WallSlow: return $"Duvarın çevresindeki düşmanlar %{Percent(value)} yavaşlar";
                case EquipmentEffect.WallSlowRadius: return $"Yavaşlatma alanı duvardan {Number(value)} birim";
                case EquipmentEffect.WallWidth: return $"Duvar {Number(value)} birimlik set olur";
                case EquipmentEffect.WallExplodes: return "Duvar, Meteorit Kılıç'ın patlamasıyla patlar";
                case EquipmentEffect.SetWallDamageBoost:
                    return $"duvar dikince {Number(EquipmentEffects.BoostSeconds)} sn %{Percent(value)} fazla hasar";
                case EquipmentEffect.HitSlow: return $"Vurduğun düşman %{Percent(value)} yavaşlar";
                case EquipmentEffect.HitSlowSeconds: return $"Yavaşlatma {Number(value)} sn sürer";
                case EquipmentEffect.IceWaveSeconds:
                    return $"Z: önüne buz dalgası, {Number(value)} sn %{Percent(EquipmentEffects.IceWaveSlow)} yavaşlatır";
                case EquipmentEffect.IceWaveFreezes: return "Buz dalgası zaten yavaş olanları dondurur";
                case EquipmentEffect.SetSlowedDamageReduction: return $"yavaşlamış düşmanlardan alınan hasar -%{Percent(value)}";
                case EquipmentEffect.BlockFrost:
                    return $"Blok saldırana buzlanma işler (her biri %{Percent(Gameplay.Combat.Chill.FrostSlowPerStack)} yavaşlatır, " +
                           $"{Gameplay.Combat.Chill.FrostStacksToFreeze}'ü dondurur; boss donmaz, 2 sn %30 daha yavaşlar)";
                case EquipmentEffect.FreezeSeconds: return $"Donma {Number(value)} sn sürer";
                case EquipmentEffect.ThawDamage: return $"Donan düşman çözülürken {Number(value)} hasar alır";
                case EquipmentEffect.HitRootChance: return $"Vuruş %{Percent(value)} ihtimalle düşmanı sabitler";
                case EquipmentEffect.HitRootSeconds: return $"Sabitleme {Number(value)} sn sürer";
                case EquipmentEffect.VineLashSeconds:
                    return $"Z: imlece doğru sarmaşık, isabet edenleri {Number(value)} sn sabitler";
                case EquipmentEffect.SetHealPerRoot: return $"sabitlenen düşman başına +{Number(value)} can";
                case EquipmentEffect.BlockRootChance: return $"Bloklanan düşman %{Percent(value)} ihtimalle sabitlenir";
                case EquipmentEffect.BlockRootSeconds: return $"Blok sabitlemesi {Number(value)} sn sürer";
                case EquipmentEffect.CritDamageBonus: return $"Kritik hasar +{Number(value)}x";
                case EquipmentEffect.BlockCritChance:
                    return $"Bloktan sonra {Number(EquipmentEffects.BlockCritSeconds)} sn kritik ihtimali +%{Percent(value)}";
                case EquipmentEffect.SetHealPerCrit: return $"kritik vuruş başına +{Number(value)} can";
                case EquipmentEffect.HitBurnSeconds: return $"Vurduğun düşman {Number(value)} sn yanar";
                case EquipmentEffect.HitBurnDamage: return $"Yanma saniyede {Number(value)} hasar";
                case EquipmentEffect.MagmaSprayDamage:
                    return $"Z: önüne koni şeklinde magma, {Number(value)} hasar ve {Number(EquipmentEffects.MagmaSprayBurnSeconds)} sn yanma";
                case EquipmentEffect.MagmaSprayExtends: return "Magma, yanan düşmanın kalan süresine eklenir";
                case EquipmentEffect.BlockBurnSeconds: return $"Bloklanan düşman {Number(value)} sn yanar";
                case EquipmentEffect.BlockBurnDamage: return $"Blok yanması saniyede {Number(value)} hasar";
                case EquipmentEffect.FireAura:
                    return $"R: {Number(EquipmentEffects.FireAuraSeconds)} sn etrafını alev sarar, yakındaki düşmanlar yanar";
                case EquipmentEffect.RiftEveryHits: return $"Her {Number(value)}. isabetli vuruşta hedefte hiçlik yarığı açılır";
                case EquipmentEffect.RiftRadius: return $"Yarık {Number(value)} birim içindeki düşmanları çeker";
                case EquipmentEffect.RiftCloseDamage: return $"Yarık kapanırken çevresine {Number(value)} hasar verir";
                case EquipmentEffect.VoidStepDistance: return $"Z: imlece doğru {Number(value)} birim ışınlanma";
                case EquipmentEffect.SetShieldPerPull:
                    return $"yarığın çektiği düşman başına {Number(EquipmentEffects.ShieldPointSeconds)} sn {Number(value)} geçici kalkan";
                case EquipmentEffect.BlockPullEvery: return $"Her {Number(value)} başarılı blokta çevredeki düşmanları kendine çekersin";
                case EquipmentEffect.BlockPullRadius: return $"Çekiş {Number(value)} birim çevreye uzanır";
                case EquipmentEffect.BlockPullSeconds: return $"Çekiş {Number(value)} sn sürer";
                case EquipmentEffect.FullHealthDamageBonus: return $"Tam canlı düşmanlara %{Percent(value)} ek hasar";
                case EquipmentEffect.FullHealthDamageReduction: return $"Tam canlı düşmanlardan alınan hasar -%{Percent(value)}";
                case EquipmentEffect.SetFullHealthKillInvulnerable:
                    return $"tam canlı düşmanı öldürünce {Number(value)} sn hasar almazsın";
                case EquipmentEffect.WarStackDamage: return $"Art arda her saldırı Savaş Yükü verir: yük başına +{Number(value)} hasar";
                case EquipmentEffect.WarStackMax: return $"En fazla {Number(value)} yük";
                case EquipmentEffect.WarStackSeconds: return $"Yükler son saldırıdan {Number(value)} sn sonra sıfırlanır";
                case EquipmentEffect.SetDamageReductionPerStack: return $"Savaş Yükü başına alınan hasar -{Number(value)}";
                case EquipmentEffect.HurtDamageReduction:
                    return $"Hasar aldıktan sonra {Number(EquipmentEffects.HurtReductionSeconds)} sn alınan hasar -%{Percent(value)}";
                case EquipmentEffect.ElfDashDistance: return $"Z: imlece doğru {Number(value)} birim atılma";
                case EquipmentEffect.ElfDashDamage: return $"Atılma yoldaki düşmanlara {Number(value)} hasar verir";
                case EquipmentEffect.SetDashSpeedBoost: return $"atılma ve takladan sonra hareket hızı +%{Percent(value)}";
                case EquipmentEffect.SetDashSpeedSeconds: return $"hızlanma {Number(value)} sn sürer";
                case EquipmentEffect.ExtraDodgeCharges: return $"+{Number(value)} takla hakkı";
                case EquipmentEffect.ChainLightningChance:
                    return $"Vuruş %{Percent(value)} ihtimalle zincirleme yıldırım: vuruşun yarısı kadar hasar";
                case EquipmentEffect.ChainLightningTargets: return $"Zincir en fazla {Number(value)} düşman arasında atlar";
                case EquipmentEffect.LightningStrikeChance: return $"Vuruş %{Percent(value)} ihtimalle hedefe yıldırım düşürür";
                case EquipmentEffect.LightningStrikeDamage: return $"Düşen yıldırım {Number(value)} ek hasar, yakındakilere yarısı";
                case EquipmentEffect.LightningStrikeJumps: return $"Düşen yıldırım {Number(value)} düşmana sıçrar";
                case EquipmentEffect.StormSurgeBonus: return $"Z: yıldırım ihtimalleri +%{Percent(value)}";
                case EquipmentEffect.StormSurgeSeconds: return $"Fırtına {Number(value)} sn sürer";
                case EquipmentEffect.SetChainLinkSeconds:
                    return $"zincirin bağladığı düşmanlar {Number(value)} sn bağlı kalır, birine verilen hasar hepsine";
                case EquipmentEffect.LightningResistance: return $"Yıldırım direnci %{Percent(value)}";
                case EquipmentEffect.BlockLightningBonus: return $"Her blok yıldırım hasarını %{Percent(value)} artırır";
                case EquipmentEffect.BlockLightningSeconds: return $"Blok yükleri {Number(value)} sn sürer";
                case EquipmentEffect.BlockLightningStacks: return $"En fazla {Number(value)} yük birikir";
                case EquipmentEffect.Lifesteal: return $"Vuruş hasarının %{Percent(value)} kadarı can olur (eksik canın her %5'i +%1)";
                case EquipmentEffect.BloodDrain:
                    return $"Düşmana {Number(EquipmentEffects.BloodDrainDelay)} sn vurmazsan saniyede azami canın " +
                           $"%{Percent(EquipmentEffects.BloodDrainFraction)} kadarı gider (öldürebilir!)";
                case EquipmentEffect.BloodWaveDamage: return $"Z: öne kan dalgası, {Number(value)} hasar";
                case EquipmentEffect.BloodWaveHeal: return $"Kan dalgasının hasarının %{Percent(value)} kadarı can olur";
                case EquipmentEffect.SetLowHealthThreshold: return $"can %{Percent(value)} altındayken";
                case EquipmentEffect.SetLowHealthReduction: return $"düşük canda alınan hasar -%{Percent(value)}";
                case EquipmentEffect.BlockHealLowHealth:
                    return $"Can %50'nin altındayken blok kayıp canın %{Percent(value)} kadarını geri verir";
                case EquipmentEffect.LowHealthBlockBonus: return $"Can %50'nin altındayken blok +%{Percent(value)}";
                case EquipmentEffect.HighHealthBlockPenalty: return $"Can %50'nin üstündeyken blok -%{Percent(value)}";
                case EquipmentEffect.LowHealthDamageReduction: return $"Can %30'un altındayken alınan hasar -%{Percent(value)}";
                case EquipmentEffect.SummonSkeleton: return "Z: iskelet yoldaş çağırır (can 2x, hasar 0.5x senin hasarın)";
                case EquipmentEffect.SummonArcher: return "Z: okçu iskelet yoldaş çağırır (can 1x, hasar 0.5x)";
                case EquipmentEffect.SummonGiant: return "Z: dev iskelet yoldaş çağırır (can 3x, hasar 1x)";
                case EquipmentEffect.CompanionAttackSpeed: return $"İskelet yoldaşların saldırı hızı +%{Percent(value)}";
                case EquipmentEffect.SetCompanionAttackSpeed: return $"iskeletlerin saldırı hızı toplamda +%{Percent(value)}";
                case EquipmentEffect.SetCompanionHealth: return $"iskeletlerin canı +%{Percent(value)}";
                case EquipmentEffect.CorpseSkeletonChance:
                    return $"Öldürülen düşman %{Percent(value)} ihtimalle ufak iskelet yoldaşa döner (can bölüm x2, hasar bölüm)";
                case EquipmentEffect.RotSeconds: return $"Vuruş {Number(value)} sn çürüme bulaştırır";
                case EquipmentEffect.RotDamage: return $"Çürüme saniyede {Number(value)} hasar";
                case EquipmentEffect.RotSpreadTargets:
                    return value >= 99f ? "Çürümüş düşman ölünce çürüme yakındaki düşmanlara bulaşır"
                        : $"Çürümüş düşman ölünce çürüme yakındaki {Number(value)} düşmana bulaşır";
                case EquipmentEffect.RotDamageReduction: return $"Çürümüş düşmanlardan alınan hasar -%{Percent(value)}";
                case EquipmentEffect.SetRotDamageReduction: return $"çürümüş düşmanlardan alınan hasar -%{Percent(value)} daha";
                case EquipmentEffect.RotKillReduction: return $"Çürümüş düşmanı öldürünce kısa süre alınan hasar -%{Percent(value)}";
                case EquipmentEffect.RotKillReductionSeconds: return $"Bu azaltma {Number(value)} sn sürer";
                case EquipmentEffect.StarBurstDamage:
                    return $"Yıldız patlaması: {Number(value)} ek hasar, yakındakilere yarısı";
                case EquipmentEffect.StarEnergyMax: return $"Her saldırı 1 Yıldız Enerjisi, {Number(value)} enerjide sonraki saldırı patlar";
                case EquipmentEffect.StarFallDamage: return $"Z: imlecin olduğu yere yıldız düşer, {Number(value)} hasar";
                case EquipmentEffect.SetShieldPerStarBurst:
                    return $"yıldız patlaması başına {Number(EquipmentEffects.ShieldPointSeconds)} sn {Number(value)} geçici kalkan";
                case EquipmentEffect.SetShieldPointCap: return $"geçici kalkan en fazla {Number(value)} puan";
                case EquipmentEffect.KillShieldPoints: return $"Düşman öldürünce {Number(value)} geçici kalkan puanı";
                case EquipmentEffect.KillShieldSeconds: return $"Puanlar {Number(value)} sn sürer";
                case EquipmentEffect.ShieldPointCap: return $"En fazla {Number(value)} puan birikir";
                case EquipmentEffect.EchoPercent:
                    return $"Yankı: {Number(EquipmentEffects.EchoSeconds)} sn içinde aynı düşmana tekrar vurunca önceki vuruşun %{Percent(value)} kadarı ek hasar, etkiler yeniden";
                case EquipmentEffect.EchoNearbyDamage: return $"Yankı yakındakilere {Number(value)} hasar verir";
                case EquipmentEffect.SoundWaveDamage: return $"Z: önüne geniş ses dalgası, {Number(value)} hasar";
                case EquipmentEffect.SoundWaveStun: return $"Ses dalgası {Number(value)} sn sersemletir";
                case EquipmentEffect.SetEchoDisarmSeconds: return $"yankı tetiklenince düşman {Number(value)} sn saldıramaz";
                case EquipmentEffect.CounterSoundPercent:
                    return $"Bloktan sonraki {Number(EquipmentEffects.CounterSeconds)} sn içindeki ilk saldırı %{Percent(value)} kadar ek ses hasarı verir";
                case EquipmentEffect.CounterSoundSplash: return "Ses hasarının yarısı ana hedefin yakınındakilere de";
                case EquipmentEffect.CounterSoundSpread: return "Ses hasarı o savurmada vurulan bütün düşmanlara yayılır";
                case EquipmentEffect.HolyBlade: return "Ölümsüzlere %200 fazla, canlılara %50 az hasar";
                case EquipmentEffect.UndeadHealBlockRadius: return $"{Number(value)} birim içindeki ölümsüzler can yenileyemez";
                case EquipmentEffect.UndeadKillBlast:
                    return $"Ölümsüz öldürünce {Number(EquipmentEffects.UndeadKillBlastRadius)} birim içindeki ölümsüzler {Number(value)} hasar alır";
                case EquipmentEffect.UndeadKillHeal: return $"Ölümsüz öldürmek {Number(value)} can yeniler";
                case EquipmentEffect.UndeadFearRadius: return $"Ölümsüzler {Number(value)} birim yakına gelemez, kaçar";
                case EquipmentEffect.SetUndeadDamageReduction:
                    return value >= 1f ? "ölümsüzler sana hasar veremez" : $"ölümsüzlerin hasarı -%{Percent(value)}";
                case EquipmentEffect.UndeadDamageReduction: return $"Ölümsüzlerden alınan hasar -%{Percent(value)}";
                case EquipmentEffect.UndeadHitSpeed: return $"Ölümsüz vurunca hareket hızı +%{Percent(value)}";
                case EquipmentEffect.UndeadHitSpeedSeconds: return $"Hızlanma {Number(value)} sn sürer";
                case EquipmentEffect.UndeadBlockHeal: return "Bloklanan ölümsüz saldırısı hasarı kadar iyileştirir";
                case EquipmentEffect.WaterStackMax:
                    return $"Her saldırı 1 Su Yükü, {Number(value)} yükte sonraki saldırı Su Yenilemesi başlatır";
                case EquipmentEffect.WaterBurstDamage: return $"Yükler dolunca saldırı {Number(value)} ek hasar verir";
                case EquipmentEffect.WaterRegenPerSecond: return $"Su Yenilemesi saniyede {Number(value)} can";
                case EquipmentEffect.WaterRegenSeconds: return $"Su Yenilemesi {Number(value)} sn sürer";
                case EquipmentEffect.WaterJetDamage:
                    return $"Z: imleç yönünde delip geçen su jeti, {Number(value)} hasar, her isabet Su Yenilemesi";
                case EquipmentEffect.SetWaterRegenSeconds: return $"Su Yenilemesi {Number(value)} sn uzar";
                case EquipmentEffect.BlockPushDistance: return $"Bloklanan saldırgan {Number(value)} birim geri itilir";
                case EquipmentEffect.EmberBurstDamage:
                    return $"Her vuruş 1 köz yükü, {EquipmentEffects.EmberStacksToBurst} yükte hedef patlar: {Number(value)} hasar";
                case EquipmentEffect.EmberBurstMaxHealth: return $"Köz patlaması azami canın %{Percent(value)} kadarı daha";
                case EquipmentEffect.EmberAllTargets: return "Köz yükü vurulan bütün düşmanlara işler";
                case EquipmentEffect.SetEmberBoost: return $"köz patlamasından sonra %{Percent(value)} fazla hasar";
                case EquipmentEffect.SetEmberBoostSeconds: return $"hasar artışı {Number(value)} sn sürer";
                case EquipmentEffect.EmberRetaliateMax: return $"Hasar alınca vurana köz yükü bırakılır (en fazla {Number(value)})";
                case EquipmentEffect.EmberFireVulnerability: return $"Köz yükü başına düşmanın ateş direnci -%{Percent(value)}";
                case EquipmentEffect.DiseaseSeconds: return $"Saldırı {Number(value)} sn Bataklık Hastalığı bulaştırır";
                case EquipmentEffect.DiseaseDamage: return $"Hastalık saniyede {Number(value)} zehir hasarı";
                case EquipmentEffect.DiseaseSpreadTargets:
                    return value >= 99f ? "Hasta düşman ölünce hastalık çevresindeki düşmanlara bulaşır"
                        : $"Hasta düşman ölünce hastalık yakındaki {Number(value)} düşmana bulaşır";
                case EquipmentEffect.DiseaseSpreadRadius: return $"Bulaşma {Number(value)} birim çevreye";
                case EquipmentEffect.SetDiseasedDamageBonus: return $"hastalıklı düşmanlara verilen hasar +%{Percent(value)}";
                case EquipmentEffect.BlockDiseaseSeconds: return $"Blok saldırana {Number(value)} sn hastalık ve 1 yük işler";
                case EquipmentEffect.DiseaseSlow:
                    return $"{EquipmentEffects.DiseaseStacksToSlow} yük biriktiren düşman %{Percent(value)} yavaşlar";
                case EquipmentEffect.SetKnightChargeDamage:
                    return $"Z (bloklarken): duvara kadar hücum, önündekilere {Number(value)} hasar";
                case EquipmentEffect.SetKnightChargeStun: return $"hücum {Number(value)} sn sersemletir";
                case EquipmentEffect.SetKnightChargeInvulnerable: return "hücum sırasında hasar almazsın";
                case EquipmentEffect.DwarvenStunEvery:
                    return $"Her {Number(value)}. saldırı {Number(EquipmentEffects.DwarvenStunSeconds)} sn sersemletir";
                case EquipmentEffect.DwarvenBlockStunEvery:
                    return $"Her {Number(value)}. blok saldırganı {Number(EquipmentEffects.DwarvenStunSeconds)} sn sersemletir";
                case EquipmentEffect.DwarfSlamDamage: return $"Z: önüne yer vuruşu, {Number(value)} hasar";
                case EquipmentEffect.DwarfSlamStun: return $"Yer vuruşu boss olmayanları {Number(value)} sn sersemletir";
                case EquipmentEffect.ShieldSlamStun: return $"R: kalkanla yer vuruşu, önündekiler {Number(value)} sn sersemler";
                case EquipmentEffect.SetStunnedDamageBonus: return $"sersemlemiş düşmanlara verilen hasar +%{Percent(value)}";
                case EquipmentEffect.ArcaneCircle: return "Saldırı koni yerine bütün çevrene vurur (açı artışı dairenin çapını büyütür)";
                case EquipmentEffect.ArcaneSwingDamage: return $"Saldırı hasarının %{Percent(value)}'ini verir";
                case EquipmentEffect.ArcaneWaveDamage: return $"Z: imlece büyü dalgası, içinden geçtiği her düşmana {Number(value)} hasar";
                case EquipmentEffect.ArcaneWaveSlow: return $"Dalga isabet edenleri {Number(value)} sn yavaşlatır";
                case EquipmentEffect.ArcaneEchoDamage: return $"Dalga vurduklarının arkasında ikinci dalga: {Number(value)} hasar";
                case EquipmentEffect.SetArcaneShieldChance:
                    return $"büyü dalgası hasar verince %{Percent(value)} olasılıkla {EquipmentEffects.ArcaneShieldPoints} geçici kalkan puanı";
                case EquipmentEffect.ArcaneBlockAll: return "Blok her yönden gelen saldırıyı karşılar";
                case EquipmentEffect.BlockEfficiency: return $"Blok verimi %{Percent(value)}";
                case EquipmentEffect.BlockSensitize:
                    return $"Bloklanan saldırgan {Number(EquipmentEffects.SensitizeSeconds)} sn %{Percent(value)} fazla hasar alır";
                case EquipmentEffect.FireResistance:
                    return value >= 1f ? "Ateş hasarı almazsın" : $"Ateş direnci %{Percent(value)}";
                case EquipmentEffect.BurnDamageReduction: return $"Yanma hasarı -%{Percent(value)}";
                case EquipmentEffect.BurnImmunity: return "Yanmaya bağışıklık";
                case EquipmentEffect.BurnHeals: return "Yanmak hasar yerine aynı miktarda iyileştirir";
                case EquipmentEffect.SetFireHeal: return $"ateş hasarı almak {Number(value)} iyileştirir";
                case EquipmentEffect.FlyingDamageBonus: return $"Uçan yaratıklara verilen hasar +%{Percent(value)}";
                case EquipmentEffect.FlyingSlow: return $"Bütün uçan yaratıklar %{Percent(value)} yavaş (uzaklık fark etmez)";
                case EquipmentEffect.FlyingExtraGold: return $"Uçan yaratıklar fazladan {Number(value)} altın düşürür";
                case EquipmentEffect.FlyingDamageReduction: return $"Uçan yaratıklardan alınan hasar -%{Percent(value)}";
                case EquipmentEffect.FlyingFlatReduction: return $"Uçan yaratıkların hasarı -{Number(value)} (uzaklık fark etmez)";
                case EquipmentEffect.PowerOrbChance:
                    return $"Uçan yaratıklar %{Percent(value)} olasılıkla güç küresi düşürür " +
                           $"({Number(EquipmentEffects.PowerOrbSeconds)} sn rastgele güçlenme)";
                case EquipmentEffect.SetFlyingDamageReduction: return $"uçan yaratıkların hasarı -%{Percent(value)}";
                case EquipmentEffect.PhoenixFlameMax:
                    return $"İsabet eden her saldırı 1 Alev (en fazla {Number(value)}); dolunca sonraki saldırı patlar";
                case EquipmentEffect.PhoenixBlastDamage: return $"Alev patlaması {Number(value)} ateş hasarı (ana hedef ve çevresi)";
                case EquipmentEffect.PhoenixFlameOnKill: return $"Patlamada ölen başına {Number(value)} Alev geri gelir";
                case EquipmentEffect.PhoenixIgnoreResist: return "Patlama ateş direncini ve zırhı yoksayar";
                case EquipmentEffect.PhoenixKillBoost:
                    return $"Patlamada ölen her düşman {Number(EquipmentEffects.PhoenixKillBoostSeconds)} sn sonraki patlamaya " +
                           $"+%{Percent(value)} (en fazla {EquipmentEffects.PhoenixKillBoostMax})";
                case EquipmentEffect.PhoenixBoltDamage: return $"Z: imlece Anka, yolundakilere {Number(value)} hasar";
                case EquipmentEffect.PhoenixBoltBurn:
                    return $"Anka {Number(EquipmentEffects.PhoenixBoltBurnSeconds)} sn saniyede {Number(value)} yakar";
                case EquipmentEffect.PhoenixBoltTriggers: return "Anka, Alevler doluysa patlamayı tetikler";
                case EquipmentEffect.PhoenixRevive: return "Ölünce bir kez dirilirsin (sonraki boss yenilince yeniden)";
                case EquipmentEffect.PhoenixDeathBlastDamage: return $"Ölümcül hasarda çevreye {Number(value)} ateş hasarı";
                case EquipmentEffect.PhoenixDeathBlastRadius: return $"Ölüm patlaması {Number(value)} birim (ölenlerin altını toplanır)";
                case EquipmentEffect.PhoenixAshEnergy:
                    return $"Aldığın her hasar 1 Kül Enerjisi (en fazla {EquipmentEffects.AshEnergyMax})";
                case EquipmentEffect.AshReflectSeconds: return $"R: bütün Kül Enerjisini harca, {Number(value)} sn yansıma";
                case EquipmentEffect.AshReflectPerEnergy: return $"enerji başına +{Number(value)} sn";
                case EquipmentEffect.AshReflectFraction: return $"aldığın hasarın %{Percent(value)}'i saldırgana ateş olur";
                case EquipmentEffect.AshReflectEnergyBonus: return $"her Kül Enerjisi yansımayı +%{Percent(value)} artırır";
                case EquipmentEffect.CursedSoulSteal:
                    return "Öldürdüğün her düşman 1 Ruh Laneti: verdiğin hasar +1, aldığın hasar +0.5 (sınırsız; " +
                           "silahı değiştirince lanet kalır)";
                case EquipmentEffect.ThornDamage: return $"Sana saldıran düşman {Number(value)} hasar alır";
                case EquipmentEffect.ThornSlow:
                    return $"Sana saldıran düşman {Number(EquipmentEffects.ThornSlowSeconds)} sn %{Percent(value)} yavaşlar";
                case EquipmentEffect.ThornAttackerDamage: return $"Sana saldıran düşmana verdiğin hasar +{Number(value)}";
                case EquipmentEffect.ThornBleedSeconds: return $"Sana saldıran düşman {Number(value)} sn kanar";
                case EquipmentEffect.ThornBleedDamage: return $"Kanama saniyede {Number(value)} hasar";
                case EquipmentEffect.ThornBleedAttackSlow: return $"Kanarken saldırı hızı -%{Percent(value)}";
                case EquipmentEffect.SetThornSpikeDamage:
                    return $"yakın dövüşle hasar alınca dikenler saldırgana {Number(value)} hasar verir";
                case EquipmentEffect.SetThornPoisonSeconds: return $"dikenler {Number(value)} sn zehirler";
                case EquipmentEffect.SetThornPoisonDamage: return $"diken zehri saniyede {Number(value)} hasar";
                case EquipmentEffect.GhostPassEnemies: return "Düşmanların içinden geçersin";
                case EquipmentEffect.GhostPhaseSeconds: return $"Z: {Number(value)} sn duvarların içinden geçersin";
                case EquipmentEffect.GhostPhaseDamage: return $"Z sırasında içinden geçtiğin düşmana {Number(value)} hasar";
                case EquipmentEffect.SetGhostPhaseSpeed: return $"Z süresince hareket hızı +%{Percent(value)}";
                case EquipmentEffect.GhostDashDistance: return $"R: {Number(value)} birim ileri atılır, geride hayaletini bırakırsın";
                case EquipmentEffect.GhostReturnSeconds: return $"{Number(value)} sn sonra hayaletine dönersin";
                case EquipmentEffect.GhostRecall: return "R'ye yeniden basınca hayaletine hemen dönersin";
                case EquipmentEffect.IgnoreArmor: return "Düşmanın zırhını ve kalkanını yoksayar";
                case EquipmentEffect.ArmorFraction: return $"Zırh: gelen hasar -%{Percent(value)}";
                case EquipmentEffect.SetBossDamageBonus: return $"bosslara verilen bütün hasar +%{Percent(value)}";
                case EquipmentEffect.AncientSwordSeconds: return $"Her {Number(value)} sn Kadim Enerji: sonraki saldırı güçlenir";
                case EquipmentEffect.AncientBonusDamage: return $"Güçlendirilmiş saldırı {Number(value)} ek hasar";
                case EquipmentEffect.AncientSplashDamage: return $"Güçlendirilmiş saldırı yakındakilere {Number(value)} hasar yayar";
                case EquipmentEffect.AncientSwordSpeed:
                    return $"Güçlendirilmiş saldırıdan sonra {Number(EquipmentEffects.AncientSwordSpeedSeconds)} sn hareket hızı +%{Percent(value)}";
                case EquipmentEffect.SetAncientHazardImmunity:
                    return $"güçlendirilmiş saldırıdan sonra {Number(value)} sn tuzaklar ve çukurlar etkilemez";
                case EquipmentEffect.AncientShieldSeconds: return $"Her {Number(value)} sn Kadim Enerji: alınan sonraki hasar 0 olur";
                case EquipmentEffect.AncientShieldHeal: return $"Hasar sıfırlanınca {Number(value)} can";
                case EquipmentEffect.AncientShieldSpeed: return $"Hasar sıfırlanınca hareket hızı +%{Percent(value)}";
                case EquipmentEffect.AncientShieldSpeedSeconds: return $"Hızlanma {Number(value)} sn sürer";
                case EquipmentEffect.SetBurnMaxHealthDamage:
                    return $"yanan düşmanlar her saniye azami canlarının %{Percent(value)} kadarı ek hasar alır";
                default: return null;
            }
        }

        public static string DescribeAbility(EquipmentAbility ability)
        {
            switch (ability)
            {
                case EquipmentAbility.ShieldBash: return "Kalkan vuruşu: sağ tık basılıyken sol tık";
                case EquipmentAbility.BreakTraps: return "Kılıcın değdiği tuzakları kırar";
                case EquipmentAbility.PlaceableWall: return "R: yere duvar olarak dikilir, R ile geri alınır";
                default: return null;
            }
        }

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static string Percent(float fraction) => Mathf.RoundToInt(fraction * 100f).ToString(CultureInfo.InvariantCulture);

        private static void Show(Image icon, EquipmentDefinition item)
        {
            if (icon == null)
                return;
            icon.sprite = EquipmentPickup.IconOf(item);
            icon.enabled = icon.sprite != null;
        }

        private void OnEquipped(EquipmentDefinition item) => Refresh();

        private void OnUnequipped(EquipmentSlot slot)
        {
            Refresh();
            HideTooltip();
        }

        private void Subscribe()
        {
            if (equipment == null)
                return;
            equipment.Equipped += OnEquipped;
            equipment.Unequipped += OnUnequipped;
        }

        private void Unsubscribe()
        {
            if (equipment == null)
                return;
            equipment.Equipped -= OnEquipped;
            equipment.Unequipped -= OnUnequipped;
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            HideTooltip();
        }
    }
}
