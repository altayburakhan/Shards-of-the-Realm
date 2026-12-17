using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Upgrades
{
    public enum PlayerStat
    {
        MaxHealth,
        MoveSpeed,
        AttackDamage,
        /// <summary>Saldırı sıklığı çarpanı: 1.15 = %15 daha sık saldırı (bekleme süresi bölünür).</summary>
        AttackSpeed,
        CritChance,
        BlockReduction,
        // Aşağıdakiler sona eklenir: asset'lerde değer sırası (int) olarak saklanıyor.
        /// <summary>Kılıcın düşmanı itme kuvveti (birim).</summary>
        Knockback,
        /// <summary>Kılıcın savurma açısı (derece).</summary>
        AttackArc,
        /// <summary>Saldırı menzili (birim).</summary>
        AttackRange,
        /// <summary>Blok yaparken hareket hızı çarpanı (1 = yavaşlama yok).</summary>
        BlockMoveMultiplier,
        /// <summary>Yüzyüze: düşman öldürünce hasar azaltmanın süresi (sn; 0 = yok).</summary>
        KillShieldSeconds,
        /// <summary>Yüzyüze: o süre boyunca gelen hasarın kesilen oranı.</summary>
        KillShieldReduction,
        /// <summary>Kalkanın koruduğu açı (derece, en fazla 360).</summary>
        BlockArc,
        /// <summary>Sağlam Kalkan: bloklanan saldırganın sersemleme süresi (sn).</summary>
        BlockStunSeconds,
        /// <summary>Kaplumbağa Kalkanı: blok saldırgana bu kadar hasar verir.</summary>
        BlockReflectDamage,
        /// <summary>Kaplumbağa Kalkanı: blok saldırgana azami canın bu oranı kadar hasar verir.</summary>
        BlockReflectMaxHealth,
        /// <summary>Karşı Saldırı: bloktan sonraki vuruşun hasar çarpanı (0 = karşı saldırı yok).</summary>
        CounterMultiplier,
        /// <summary>Karşı Saldırı: 1 ise karşı vuruş boss olmayan düşmanı doğrudan öldürür.</summary>
        CounterExecute,
        /// <summary>Karşı Saldırı: karşı vuruş öldürürse bu kadar sn hasar almazsın (buff da bu kadar sürer).</summary>
        CounterKillSeconds,
        /// <summary>Karşı Saldırı: karşı vuruş öldürürse geçici hareket hızı eklemesi (birim/sn).</summary>
        CounterKillMoveSpeed,
        /// <summary>Karşı Saldırı: karşı vuruş öldürürse geçici saldırı hızı eklemesi (0.6 = +%60).</summary>
        CounterKillAttackSpeed,
        /// <summary>Savurmada her sonraki düşmanın hasar azalması (0.1 = %10; Usta Savaşçı düşürür).</summary>
        CleaveFalloff,
        /// <summary>Ağır Darbe: itilen düşman yapıya çarparsa ek hasar.</summary>
        WallSlamDamage,
        /// <summary>Kan Tutkusu: kanama süresi (sn; 0 = kanama yok).</summary>
        BleedSeconds,
        /// <summary>Kan Tutkusu: bir düşmanda kanamanın en fazla kaç kat birikeceği.</summary>
        BleedMaxStacks,
        /// <summary>Kan Tutkusu: kanama hasarının oyuncuya can olarak dönen oranı.</summary>
        BleedLifesteal,
        /// <summary>Usta Savaşçı: Kombo saldırısında ileri atılma mesafesi (birim).</summary>
        ComboDash,
        /// <summary>Yuvarlanmanın bekleme süresi (sn; Takla Ustası azaltır).</summary>
        DodgeCooldown,
        /// <summary>Fiziksel Direnç: vuruş hasarı bu oran kadar azalır (süreli hasar değil; 0.03 = %3).</summary>
        PhysicalResistance,
        /// <summary>Kan Tutkusu: kanamanın kat başına saniyelik hasarı.</summary>
        BleedDamage,
        /// <summary>Savaş Ritmi: biriken en fazla yük (0 = yok).</summary>
        RhythmMaxStacks,
        /// <summary>Savaş Ritmi: yük başına kılıç hasarı artışı (0.02 = %2).</summary>
        RhythmDamagePerStack,
        /// <summary>Savaş Ritmi: yük başına saldırı hızı artışı (0.02 = %2).</summary>
        RhythmAttackSpeedPerStack,
        /// <summary>Savaş Ritmi: 1 ise yükler dolunca sıradaki savurma kesin kritik, ardından yükler boşalır.</summary>
        RhythmMaxCrit,
        /// <summary>Kusursuz Blok: şok dalgasının itme kuvveti (0 = yok).</summary>
        PerfectBlockKnockback,
        /// <summary>Kusursuz Blok: şok dalgasının sersemletme süresi (sn).</summary>
        PerfectBlockStunSeconds,
        /// <summary>Kusursuz Blok: şok dalgasının hasarı, kılıç hasarının oranı (1 = %100).</summary>
        PerfectBlockDamage,
        /// <summary>Kusursuz Blok: 1 ise şok dalgası yuvarlanma haklarını doldurur.</summary>
        PerfectBlockDodgeReset,
        /// <summary>Sağlam Kalkan 3. kademe: Gerilim sınırı bu oran kadar büyür (0.25 = %25).</summary>
        GritCapBonus,
        /// <summary>Zırh puanı (zırh parçaları): fiziksel hasar Armor / (Armor + 100) oranında azalır (PlayerUpgrades.ArmorFraction).</summary>
        Armor,
        /// <summary>Hasar tiplerine direnç (0.2 = %20 az; eksi değer zayıflık): DamageResistances'a yazılır.</summary>
        FireResistance,
        WaterResistance,
        LightningResistance,
        SoundResistance,
        RotResistance,
        PoisonResistance,
        BloodResistance,
        /// <summary>Sağlam Kalkan: bloktan dolan Gerilim bu oran kadar fazla (0.2 = %20).</summary>
        GritGainBonus,
        /// <summary>Toprak hasarına direnç (diğer tip dirençleri gibi).</summary>
        EarthResistance,
        /// <summary>Çatallanma: ileri atışın ek mermi/ışın sayısı.</summary>
        ForkCount,
        /// <summary>Çatallanma 3: isabet eden mermi bu kadar parçaya bölünür (0 = bölünmez).</summary>
        ForkSplit,
        /// <summary>Sekme: mermi ve ışının duvardan sekme sayısı.</summary>
        BounceCount,
        /// <summary>Sekme: her sekmede hasar artışı (0.15 = %15).</summary>
        BounceDamage,
        /// <summary>Sekme 3: 1 ise mermi düşmandan da sıradaki düşmana seker.</summary>
        BounceEnemies,
        /// <summary>Yörünge: çevrene atış bu kadar dönen küre olur (0 = halka).</summary>
        OrbitOrbs,
        /// <summary>Yörünge: kürelerin dönme süresi (sn).</summary>
        OrbitSeconds,
        /// <summary>Yörünge 3: 1 ise ışınlanınca küreler gidilen yöne fırlar.</summary>
        OrbitLaunch,
        /// <summary>Gecikme: ağır mermi değdiği yerde bu kadar sn sonra patlar (0 = gecikme yok).</summary>
        DelaySeconds,
        /// <summary>Gecikme: patlamanın hasar artışı (0.4 = %40).</summary>
        DelayDamage,
        /// <summary>Gecikme 2-3: ağır mermi yerine bırakılan tuzak sayısı (0 = atılır).</summary>
        DelayMines,
        /// <summary>Gecikme 3: tuzaklar arasındaki yıldırım çizgisinin hasarı, büyü hasarının oranı.</summary>
        DelayLinkDamage,
        /// <summary>Ayna Rünü: Yankı hayaleti bu kadar sn uzun kalır.</summary>
        MirrorSeconds,
        /// <summary>Ayna Rünü 2: dolu barla ışınlanınca aynı anda en çok bu kadar hayalet (sonraki ışınlanmalar da bırakır).</summary>
        MirrorGhosts,
        /// <summary>Ayna Rünü 3: hayalet ölürken son büyüyü bu kat güçle atar (0 = atmaz).</summary>
        MirrorFinale,
        /// <summary>Geniş Çubuk: element çubuğunun ek yuvası (3 + bu).</summary>
        BarCapacity,
        /// <summary>Geniş Çubuk 3: dolu çubukla atışın hasar artışı (0.25 = %25).</summary>
        FullBarDamage,
        /// <summary>Simya: 1 ise üçlü türetme açık (Çürük Alev, Yıldırım Bulutu, Obsidyen, Prizma).</summary>
        TripleDerive,
        /// <summary>Simya 2: türetilmiş elementlerin hasar artışı (0.2 = %20).</summary>
        DerivedDamageBonus,
        /// <summary>Simya 3: üçlü elementlerin hasar artışı (0.4 = %40).</summary>
        TripleDamageBonus,
        /// <summary>Simya 3: 1 ise üçlü element içeren her atış Yankı doldurur.</summary>
        TripleEcho,
        /// <summary>Kızıl Kor: Yanık bu kadar kez birikir (1 = birikmez).</summary>
        BurnStacks,
        /// <summary>Kızıl Kor 2: 1 ise yanan düşman ölünce Yanık yakındakine sıçrar.</summary>
        BurnSpread,
        /// <summary>Kızıl Kor 3: 1 ise Yanık'la ölen düşman küçük patlama yapar.</summary>
        BurnBlast,
        /// <summary>Bataklık Ruhu: Zehirli izinin süresi (sn; 0 = olağan iz süresi).</summary>
        PoisonMarkSeconds,
        /// <summary>Bataklık Ruhu 2: zehirli düşmanın büyülerden aldığı ek hasar (0.15 = %15).</summary>
        PoisonVulnerability,
        /// <summary>Bataklık Ruhu 3: 1 ise zehirli ölen düşmanın yerinde zehir birikintisi kalır.</summary>
        PoisonPuddle,
        /// <summary>Fırtına Kalbi: zincirin ek sıçrama sayısı.</summary>
        ChainBonusJumps,
        /// <summary>Fırtına Kalbi 2: 1 ise zincirin değdiği düşman Yüklü izi alır.</summary>
        ChainCharge,
        /// <summary>Fırtına Kalbi 3: zincir her sıçramada bu kadar güçlenir (0.1 = %10).</summary>
        ChainGrowth,
        /// <summary>Kasırga: her kaçıncı savurma 360° döner (0 = yok).</summary>
        WhirlEvery,
        /// <summary>Kasırga 3: dönen savurmanın ek hasarı (0.5 = %50).</summary>
        WhirlDamage,
        /// <summary>Yansıtan Kalkan: geri dönen merminin hasarı, ilk hasarına göre (1 = aynı).</summary>
        ReflectDamage,
        /// <summary>Yansıtan Kalkan 3: 1 ise geri dönen mermi düşmanları deler.</summary>
        ReflectPierce,
        /// <summary>Kalkan Fırlatma: fırlatılan kalkanın hasarı, kılıç hasarına göre (0.8 = %80).</summary>
        ShieldThrowDamage,
        /// <summary>Kalkan Fırlatma: kalkanın düşmandan düşmana sekme sayısı.</summary>
        ShieldThrowBounces,
        /// <summary>Ruh Kılıçları: hayalet kılıcın hasarı, kılıç hasarına göre (0.5 = %50).</summary>
        SpiritSwordDamage,
        /// <summary>Ruh Kılıçları: öldürülen düşmandan çıkan hayalet kılıç sayısı.</summary>
        SpiritSwordCount,
        /// <summary>
        /// Telefonda otomatik bloğun bir düşman saldırısına kalkma şansı (SHA-200; 0.5 = %50). PC'de blok elle,
        /// bu değer kullanılmaz.
        /// </summary>
        AutoBlockChance,
        /// <summary>Büyü Gücü (Elementçi, SHA-217): element büyüsü, tepkime, yanık ve zehir hasarı +(değer) oranında (0.2 = %20).</summary>
        ElementPower,
        /// <summary>Hızlı Söz (Rünbilimci, SHA-217): rün açıkken (çatal, sekme, yörünge, gecikme, ayna) büyü hasarı +(değer).</summary>
        RunePower,
        /// <summary>Spor Patlaması (Tapınak Kristali, SHA-286): ölen düşmanın spor bulutu bırakma şansı (0.25 = %25).</summary>
        SporeBurstChance,
        /// <summary>Spor Patlaması: bulutun zehir tıkı, saldırı hasarına göre (0.2 = %20, her 0.5 sn).</summary>
        SporeBurstDamage,
        /// <summary>Spor Patlaması: bulutun yarıçapına eklenen (birim).</summary>
        SporeBurstRadius,
        /// <summary>
        /// Telefonda otomatik bloğun kusursuz zamanlamaya denk gelme şansına eklenen (temel %30; Kusursuz Blok kartı).
        /// PC'de blok elle, bu değer kullanılmaz.
        /// </summary>
        PerfectBlockChance,
    }

    public enum StatOperation
    {
        Add,
        Multiply,
    }

    [Serializable]
    public struct StatModifier
    {
        public PlayerStat stat;
        public StatOperation operation;
        public float value;

        public StatModifier(PlayerStat stat, StatOperation operation, float value)
        {
            this.stat = stat;
            this.operation = operation;
            this.value = value;
        }

        public static StatModifier Add(PlayerStat stat, float value) => new StatModifier(stat, StatOperation.Add, value);
        public static StatModifier Multiply(PlayerStat stat, float value) => new StatModifier(stat, StatOperation.Multiply, value);

        /// <summary>Değeri oran olan (0.1 = %10) değerler: metinde yüzde olarak yazılır.</summary>
        public static bool IsFraction(PlayerStat stat)
        {
            switch (stat)
            {
                case PlayerStat.CritChance:
                case PlayerStat.AutoBlockChance:
                case PlayerStat.ElementPower:
                case PlayerStat.RunePower:
                case PlayerStat.SporeBurstChance:
                case PlayerStat.SporeBurstDamage:
                case PlayerStat.PerfectBlockChance:
                case PlayerStat.GritCapBonus:
                case PlayerStat.GritGainBonus:
                case PlayerStat.BlockReduction:
                case PlayerStat.BlockMoveMultiplier:
                case PlayerStat.KillShieldReduction:
                case PlayerStat.BlockReflectMaxHealth:
                case PlayerStat.CounterKillAttackSpeed:
                case PlayerStat.CleaveFalloff:
                case PlayerStat.BleedLifesteal:
                case PlayerStat.PhysicalResistance:
                case PlayerStat.FireResistance:
                case PlayerStat.WaterResistance:
                case PlayerStat.LightningResistance:
                case PlayerStat.SoundResistance:
                case PlayerStat.RotResistance:
                case PlayerStat.PoisonResistance:
                case PlayerStat.BloodResistance:
                case PlayerStat.EarthResistance:
                case PlayerStat.RhythmDamagePerStack:
                case PlayerStat.RhythmAttackSpeedPerStack:
                case PlayerStat.PerfectBlockDamage:
                case PlayerStat.BounceDamage:
                case PlayerStat.DelayDamage:
                case PlayerStat.DelayLinkDamage:
                case PlayerStat.FullBarDamage:
                case PlayerStat.DerivedDamageBonus:
                case PlayerStat.TripleDamageBonus:
                case PlayerStat.PoisonVulnerability:
                case PlayerStat.ChainGrowth:
                case PlayerStat.WhirlDamage:
                case PlayerStat.ReflectDamage:
                case PlayerStat.ShieldThrowDamage:
                case PlayerStat.SpiritSwordDamage:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Açıklamada yazılan sayı (işaretsiz; işaret ve % metindedir): çarpan değişimin yüzdesi (×1.3 ve ×0.7 -> 30),
        /// oran eklemesi yüzde (0.1 -> 10), öteki eklemeler olduğu gibi (+2 birim -> 2).
        /// </summary>
        public float ShownValue =>
            operation == StatOperation.Multiply ? Mathf.Abs(value - 1f) * 100f
            : IsFraction(stat) ? Mathf.Abs(value) * 100f
            : Mathf.Abs(value);
    }

    /// <summary>
    /// Oyuncunun değerleri: temel değer + yükseltmeler. Formül parşömenlerle aynı:
    /// (temel + tüm eklemeler) × tüm çarpanlar; sıra önemsiz.
    /// </summary>
    public class PlayerStats
    {
        private readonly float[] baseValues;
        private readonly List<StatModifier> modifiers = new List<StatModifier>();
        private readonly Dictionary<string, List<StatModifier>> groups = new Dictionary<string, List<StatModifier>>();

        public PlayerStats()
        {
            baseValues = new float[Enum.GetValues(typeof(PlayerStat)).Length];
            baseValues[(int)PlayerStat.AttackSpeed] = 1f;
        }

        public event Action Changed;

        public IReadOnlyList<StatModifier> Modifiers => modifiers;

        public void SetBase(PlayerStat stat, float value)
        {
            baseValues[(int)stat] = value;
            Changed?.Invoke();
        }

        public float GetBase(PlayerStat stat) => baseValues[(int)stat];

        public void AddModifiers(IEnumerable<StatModifier> added)
        {
            modifiers.AddRange(added);
            Changed?.Invoke();
        }

        /// <summary>
        /// Adlandırılmış değişken grubunu (ör. "weapon": takılı silahın etkisi) tümüyle değiştirir; boş liste grubu kaldırır.
        /// Yükseltmelerden ayrı tutulur: silah değişince eski silahın etkisi geri alınır, yükseltmeler kalır.
        /// </summary>
        public void SetGroup(string key, IEnumerable<StatModifier> groupModifiers)
        {
            var list = groupModifiers != null ? new List<StatModifier>(groupModifiers) : new List<StatModifier>();
            if (list.Count == 0)
                groups.Remove(key);
            else
                groups[key] = list;
            Changed?.Invoke();
        }

        /// <summary>Yükseltmelerin ve geçici etkilerin değişkenlerini siler; temel değerler ve ekipman kalır (cheat paneli).</summary>
        public void ClearUpgrades()
        {
            modifiers.Clear();
            var removed = new List<string>();
            foreach (var key in groups.Keys)
            {
                // Ekipman ve kalıcı gelişimler (Kamp) kalır.
                if (!key.StartsWith("equipment:", StringComparison.Ordinal) && key != PlayerUpgrades.MetaGroup)
                    removed.Add(key);
            }
            foreach (var key in removed)
                groups.Remove(key);
            Changed?.Invoke();
        }

        /// <summary>
        /// Aynı değere gelen yüzdelik yetenek bonusları üst üste bindikçe azalır (SHA-5): büyükten küçüğe sıralanır, her biri
        /// bir öncekinin bu katı etkiyle eklenir (1., 0.85, 0.72...). Düz eklemeler (ör. kristal parçasının -%3 direnci, +can),
        /// ekipman, Kamp gelişimleri ve olumsuz etkiler tam sayılır.
        /// </summary>
        public const float StackFalloff = 0.85f;
        public const string UpgradeGroupPrefix = "upgrade:";

        private readonly List<float> stackedPercents = new List<float>();

        /// <summary>
        /// Değer: (temel + eklemeler) × (1 + yüzdelerin toplamı). Yüzdeler (çarpanlar) birbirini çarpmaz, toplanır;
        /// yetenek bonusları ise üst üste bindikçe azalır (StackFalloff): üç kez +%20 hasar +%51 olur (20 + 17 + 14.4).
        /// Toplam -%100'ün altına inmez.
        /// </summary>
        public float Get(PlayerStat stat)
        {
            var add = 0f;
            var percent = 0f;
            stackedPercents.Clear();
            Accumulate(modifiers, stat, ref add, ref percent, true);
            foreach (var pair in groups)
                Accumulate(pair.Value, stat, ref add, ref percent, pair.Key.StartsWith(UpgradeGroupPrefix, StringComparison.Ordinal));
            percent += Diminished(stackedPercents);
            return Clamp(stat, (baseValues[(int)stat] + add) * Mathf.Max(0f, 1f + percent));
        }

        /// <summary>Üst üste binen bonusların toplamı: büyükten küçüğe, her biri StackFalloff katı azalarak.</summary>
        public static float Diminished(List<float> bonuses)
        {
            if (bonuses.Count == 0)
                return 0f;
            bonuses.Sort((a, b) => b.CompareTo(a));
            var total = 0f;
            var weight = 1f;
            foreach (var bonus in bonuses)
            {
                total += bonus * weight;
                weight *= StackFalloff;
            }
            return total;
        }

        private void Accumulate(List<StatModifier> list, PlayerStat stat, ref float add, ref float percent, bool fromUpgrades)
        {
            foreach (var modifier in list)
            {
                if (modifier.stat != stat)
                    continue;
                if (modifier.operation == StatOperation.Add)
                {
                    add += modifier.value;
                    continue;
                }
                var value = modifier.value - 1f;
                if (fromUpgrades && value > 0f)
                    stackedPercents.Add(value);
                else
                    percent += value;
            }
        }

        /// <summary>Anlamsız sonuçları sınırlar (negatif can, %100'ü aşan blok vb.).</summary>
        private static float Clamp(PlayerStat stat, float value)
        {
            switch (stat)
            {
                case PlayerStat.MaxHealth: return Mathf.Max(1f, value);
                case PlayerStat.CritChance: return Mathf.Clamp01(value);
                case PlayerStat.AutoBlockChance: return Mathf.Clamp(value, 0f, Core.MobileTuning.AutoBlockMaxChance);
                case PlayerStat.BlockReduction: return Mathf.Clamp01(value);
                case PlayerStat.KillShieldReduction: return Mathf.Clamp01(value);
                case PlayerStat.BlockMoveMultiplier: return Mathf.Clamp01(value);
                case PlayerStat.BlockArc: return Mathf.Clamp(value, 0f, 360f);
                case PlayerStat.CleaveFalloff: return Mathf.Clamp01(value);
                case PlayerStat.PhysicalResistance: return Mathf.Clamp(value, 0f, 0.9f);
                case PlayerStat.FireResistance:
                case PlayerStat.WaterResistance:
                case PlayerStat.LightningResistance:
                case PlayerStat.SoundResistance:
                case PlayerStat.RotResistance:
                case PlayerStat.PoisonResistance:
                case PlayerStat.BloodResistance:
                case PlayerStat.EarthResistance:
                    return Mathf.Clamp(value, -1f, 1f);
                case PlayerStat.BleedLifesteal: return Mathf.Clamp01(value);
                case PlayerStat.AttackSpeed: return Mathf.Max(0.1f, value);
                default: return Mathf.Max(0f, value);
            }
        }
    }
}
