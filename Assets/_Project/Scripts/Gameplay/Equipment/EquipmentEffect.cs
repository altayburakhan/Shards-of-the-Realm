using System;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Eşyanın oyuncu değerlerinin (PlayerStat) dışındaki etkileri: değeri eşyanın temelinden ve tierinden toplanır.
    /// "Set" ile başlayanlar takım bonusudur: kılıç ve kalkan aynı takımdansa geçerli olur, iki parçadaki değerin büyüğü
    /// alınır. Asset'lerde sayı olarak saklanır: yenileri sona eklenir.
    /// </summary>
    public enum EquipmentEffect
    {
        /// <summary>Sonraki bölümlerde sandık olasılığına ekleme (0.02 = +%2).</summary>
        ChestChance,
        /// <summary>Normal bölüm bitince verilen ek altın.</summary>
        RoomGold,
        /// <summary>Takım: normal bölüm bitince envantere eklenen rastgele parşömen sayısı.</summary>
        SetScrollsPerRoom,
        /// <summary>Takım: gelen her vuruşun hasarından düşülen sabit miktar (en az 1 kalır).</summary>
        SetFlatDamageReduction,
        /// <summary>Kalkan vuruşuna ek hasar.</summary>
        BashDamage,
        /// <summary>Kalkan vuruşunun ek sersemletmesi (sn).</summary>
        BashStunSeconds,
        /// <summary>Kılıcın kırdığı tuzak patlar: çevresindeki düşmanlara bu kadar hasar.</summary>
        TrapBlastDamage,
        /// <summary>Tuzak patlamasının yarıçapı (birim).</summary>
        TrapBlastRadius,
        /// <summary>1 ise patlama yakındaki tuzakları da patlatır (zincirleme).</summary>
        TrapBlastChain,
        /// <summary>Takım: kılıç tuzak kırınca 3 sn bu oranda fazla hasar (0.2 = %20).</summary>
        SetTrapBreakDamageBoost,
        /// <summary>Yere dikilen duvarın çevresindeki düşmanların yavaşlaması (0.4 = %40).</summary>
        WallSlow,
        /// <summary>Duvarın çevresinde yavaşlatan alanın genişliği (birim).</summary>
        WallSlowRadius,
        /// <summary>Duvarın genişliği (birim; 0 ise tek barikat).</summary>
        WallWidth,
        /// <summary>1 ise duvar kılıcın tuzak patlamasıyla patlar (kalkan ele döner).</summary>
        WallExplodes,
        /// <summary>Takım: duvar dikilince 3 sn bu oranda fazla hasar (0.2 = %20).</summary>
        SetWallDamageBoost,
        /// <summary>Kılıçtan hasar alan düşman bu oranda yavaşlar (0.2 = %20).</summary>
        HitSlow,
        /// <summary>Kılıcın yavaşlatmasının süresi (sn).</summary>
        HitSlowSeconds,
        /// <summary>Z: önüne buz dalgası; isabet edenler bu kadar sn yavaşlar (0 = yetenek yok).</summary>
        IceWaveSeconds,
        /// <summary>1 ise buz dalgası zaten yavaş olanları aynı süre dondurur.</summary>
        IceWaveFreezes,
        /// <summary>Takım: yavaşlamış düşmanlardan alınan hasar bu oranda azalır (0.05 = %5).</summary>
        SetSlowedDamageReduction,
        /// <summary>1 ise başarılı blok saldırana bir buzlanma yükü işler (Chill.AddFrost).</summary>
        BlockFrost,
        /// <summary>Buzlanmayla donma süresi (sn).</summary>
        FreezeSeconds,
        /// <summary>Donan düşman çözülürken aldığı hasar.</summary>
        ThawDamage,
        /// <summary>Kılıç vuruşunun düşmanı sabitleme olasılığı (0.15 = %15).</summary>
        HitRootChance,
        /// <summary>Kılıç vuruşunun sabitleme süresi (sn).</summary>
        HitRootSeconds,
        /// <summary>Z: imlece doğru sarmaşık; isabet edenler bu kadar sn sabitlenir (0 = yetenek yok).</summary>
        VineLashSeconds,
        /// <summary>Takım: sabitlenen düşman başına yenilenen can.</summary>
        SetHealPerRoot,
        /// <summary>Bloklanan saldırganı sabitleme olasılığı.</summary>
        BlockRootChance,
        /// <summary>Blok sabitlemesinin süresi (sn).</summary>
        BlockRootSeconds,
        /// <summary>Kritik vuruşun çarpanına ekleme (genel ×2'nin üstüne; 0.5 = ×2.5).</summary>
        CritDamageBonus,
        /// <summary>Başarılı bloktan sonra 1 sn bu kadar kritik ihtimali (0.05 = +%5).</summary>
        BlockCritChance,
        /// <summary>Takım: kritik vuruş başına yenilenen can.</summary>
        SetHealPerCrit,
        /// <summary>Kılıç vuruşu düşmanı bu kadar sn yakar.</summary>
        HitBurnSeconds,
        /// <summary>Kılıcın yakmasının saniyedeki hasarı.</summary>
        HitBurnDamage,
        /// <summary>Z: önüne koni şeklinde magma; isabet edenlere bu kadar hasar (0 = yetenek yok).</summary>
        MagmaSprayDamage,
        /// <summary>1 ise magma, zaten yanan düşmanın kalan yanma süresine ekler.</summary>
        MagmaSprayExtends,
        /// <summary>Bloklanan saldırgan bu kadar sn yanar.</summary>
        BlockBurnSeconds,
        /// <summary>Blok yakmasının saniyedeki hasarı.</summary>
        BlockBurnDamage,
        /// <summary>1 ise R: etrafı alevle sarar (alev halkası).</summary>
        FireAura,
        /// <summary>Takım: yanan düşmanlar her yanma tıkında azami canlarının bu oranı kadar ek hasar alır (en az 1).</summary>
        SetBurnMaxHealthDamage,
        /// <summary>Her bu kadar isabetli savurmada vurulan düşmanın üstünde hiçlik yarığı açılır (0 = yok).</summary>
        RiftEveryHits,
        /// <summary>Yarığın düşmanları çektiği yarıçap (birim).</summary>
        RiftRadius,
        /// <summary>Yarık kapanırken çevresine bu kadar hasar verir.</summary>
        RiftCloseDamage,
        /// <summary>Z: imlece doğru bu kadar birim ışınlanma (0 = yetenek yok).</summary>
        VoidStepDistance,
        /// <summary>Takım: yarığın çektiği düşman başına 10 sn süren geçici kalkan puanı.</summary>
        SetShieldPerPull,
        /// <summary>Her bu kadar başarılı blokta çevredeki düşmanlar oyuncuya çekilir (0 = yok).</summary>
        BlockPullEvery,
        /// <summary>Blok çekişinin yarıçapı (birim).</summary>
        BlockPullRadius,
        /// <summary>Blok çekişinin süresi (sn).</summary>
        BlockPullSeconds,
        /// <summary>Tam canlı düşmana kılıcın ek hasarı (0.1 = %10).</summary>
        FullHealthDamageBonus,
        /// <summary>Tam canlı düşmanlardan alınan hasar bu oranda azalır.</summary>
        FullHealthDamageReduction,
        /// <summary>Takım: tam canlı düşmanı (tek vuruşta) öldürünce bu kadar sn hasar almazsın.</summary>
        SetFullHealthKillInvulnerable,
        /// <summary>Savaş Yükü başına kılıç hasarı (0 = yük yok).</summary>
        WarStackDamage,
        /// <summary>En fazla Savaş Yükü.</summary>
        WarStackMax,
        /// <summary>Son saldırıdan bu kadar sn sonra yükler sıfırlanır.</summary>
        WarStackSeconds,
        /// <summary>Takım: Savaş Yükü başına alınan hasardan düşülen.</summary>
        SetDamageReductionPerStack,
        /// <summary>Hasar aldıktan sonra 2 sn alınan hasar bu oranda azalır.</summary>
        HurtDamageReduction,
        /// <summary>Z: imlece doğru atılma mesafesi (birim; 0 = yetenek yok).</summary>
        ElfDashDistance,
        /// <summary>Atılmanın yol üzerindeki düşmanlara hasarı.</summary>
        ElfDashDamage,
        /// <summary>Takım: herhangi bir atılmadan (takla, Z) sonra hareket hızı bu oranda artar.</summary>
        SetDashSpeedBoost,
        /// <summary>Takım: atılma sonrası hızlanmanın süresi (sn).</summary>
        SetDashSpeedSeconds,
        /// <summary>Fazladan takla hakkı.</summary>
        ExtraDodgeCharges,
        /// <summary>Kılıç vuruşunun zincirleme yıldırım olasılığı (vuruşun yarısı kadar hasar düşmanlar arasında atlar).</summary>
        ChainLightningChance,
        /// <summary>Zincirleme yıldırımın en fazla kaç düşman arasında atladığı (vurulan dahil).</summary>
        ChainLightningTargets,
        /// <summary>Kılıç vuruşunun hedefe yıldırım düşürme olasılığı.</summary>
        LightningStrikeChance,
        /// <summary>Düşen yıldırımın ek hasarı (yakındakilere yarısı).</summary>
        LightningStrikeDamage,
        /// <summary>Düşen yıldırımın sıçradığı yakındaki düşman sayısı.</summary>
        LightningStrikeJumps,
        /// <summary>Z: iki yıldırım olasılığı süre boyunca bu kadar artar (0 = yetenek yok).</summary>
        StormSurgeBonus,
        /// <summary>Z'nin süresi (sn).</summary>
        StormSurgeSeconds,
        /// <summary>Takım: zincirleme yıldırımın bağladığı düşmanlar bu kadar sn bağlı kalır; birine verilen hasar hepsine.</summary>
        SetChainLinkSeconds,
        /// <summary>Gelen yıldırım hasarı bu oranda azalır.</summary>
        LightningResistance,
        /// <summary>Her başarılı blok yıldırım hasarını bu oranda artırır (yük başına).</summary>
        BlockLightningBonus,
        /// <summary>Blok yüklerinin süresi (sn; yeni blok yeniler).</summary>
        BlockLightningSeconds,
        /// <summary>En fazla blok yükü.</summary>
        BlockLightningStacks,
        /// <summary>Kılıç vuruşunun hasarının bu oranı can olarak geri gelir (eksik canın her %5'i +%1).</summary>
        Lifesteal,
        /// <summary>1 ise düşmana vurmadan 2 sn geçince her saniye azami canın %2'si (en az 2) gider (yakında düşman varken).</summary>
        BloodDrain,
        /// <summary>Z: öne kan dalgası, isabet edenlere bu kadar hasar (0 = yetenek yok).</summary>
        BloodWaveDamage,
        /// <summary>Kan dalgasının verdiği hasarın bu oranı can olarak geri gelir.</summary>
        BloodWaveHeal,
        /// <summary>Takım: can bu oranın altındayken alınan hasar azalır.</summary>
        SetLowHealthThreshold,
        /// <summary>Takım: düşük canda alınan hasarın azalma oranı.</summary>
        SetLowHealthReduction,
        /// <summary>Can %50'nin altındayken bloklanan saldırı kayıp canın bu oranını geri kazandırır.</summary>
        BlockHealLowHealth,
        /// <summary>Can %50'nin altındayken blok bu kadar artar.</summary>
        LowHealthBlockBonus,
        /// <summary>Can %50'nin üstündeyken blok bu kadar azalır.</summary>
        HighHealthBlockPenalty,
        /// <summary>Can %30'un altındayken alınan hasar bu oranda azalır.</summary>
        LowHealthDamageReduction,
        /// <summary>1 ise Z normal iskelet yoldaş çağırır (can 2x, hasar 0.5x oyuncunun hasarı).</summary>
        SummonSkeleton,
        /// <summary>1 ise Z okçu iskelet yoldaş çağırır (can 1x, hasar 0.5x).</summary>
        SummonArcher,
        /// <summary>1 ise Z dev iskelet yoldaş çağırır (can 3x, hasar 1x).</summary>
        SummonGiant,
        /// <summary>İskelet yoldaşların saldırı hızı bu oranda artar.</summary>
        CompanionAttackSpeed,
        /// <summary>Takım: iskelet yoldaşların saldırı hızı toplamda bu oranda artar (kalkanınkinin yerine, büyüğü).</summary>
        SetCompanionAttackSpeed,
        /// <summary>Takım: iskelet yoldaşların canı bu oranda artar.</summary>
        SetCompanionHealth,
        /// <summary>Öldürülen düşman bu olasılıkla ufak iskelet yoldaşa döner (can bölüm x2, hasar bölüm).</summary>
        CorpseSkeletonChance,
        /// <summary>Kılıç vuruşu bu kadar sn çürüme bulaştırır.</summary>
        RotSeconds,
        /// <summary>Çürümenin saniyedeki hasarı.</summary>
        RotDamage,
        /// <summary>Çürümüş düşman ölünce çürüme yakındaki bu kadar düşmana bulaşır.</summary>
        RotSpreadTargets,
        /// <summary>Çürümüş düşmanlardan alınan hasar bu oranda azalır.</summary>
        RotDamageReduction,
        /// <summary>Takım: çürümüş düşmanlardan alınan hasar bu oranda daha azalır.</summary>
        SetRotDamageReduction,
        /// <summary>Çürümüş düşmanı öldürünce kısa süre bütün hasar bu oranda azalır.</summary>
        RotKillReduction,
        /// <summary>Çürümüş düşman öldürmenin hasar azaltmasının süresi (sn).</summary>
        RotKillReductionSeconds,
        /// <summary>Yıldız patlamasının ek hasarı (0 = Yıldız Enerjisi yok); yakındakilere yarısı.</summary>
        StarBurstDamage,
        /// <summary>Yıldız Enerjisinin dolması için saldırı sayısı (temel 5; tier eksiltir).</summary>
        StarEnergyMax,
        /// <summary>Z: imlecin olduğu yere yıldız düşer, bu kadar hasar (0 = yetenek yok).</summary>
        StarFallDamage,
        /// <summary>Takım: yıldız patlaması başına 10 sn geçici kalkan puanı.</summary>
        SetShieldPerStarBurst,
        /// <summary>Takım: geçici kalkan puanları en fazla bu kadar birikir.</summary>
        SetShieldPointCap,
        /// <summary>Düşman öldürünce geçici kalkan puanı.</summary>
        KillShieldPoints,
        /// <summary>Öldürmenin geçici kalkan puanının süresi (sn).</summary>
        KillShieldSeconds,
        /// <summary>Öldürmenin geçici kalkan puanları en fazla bu kadar birikir.</summary>
        ShieldPointCap,
        /// <summary>Yankı: 2 sn içinde aynı düşmana tekrar vurulursa önceki vuruşun bu oranı kadar ek hasar (0 = yok).</summary>
        EchoPercent,
        /// <summary>Yankı tetiklenince yakındaki düşmanlara bu kadar hasar.</summary>
        EchoNearbyDamage,
        /// <summary>Z: geniş ses dalgası, bu kadar hasar (0 = yetenek yok).</summary>
        SoundWaveDamage,
        /// <summary>Ses dalgasının sersemletmesi (sn).</summary>
        SoundWaveStun,
        /// <summary>Takım: yankı tetiklenince düşman bu kadar sn saldıramaz.</summary>
        SetEchoDisarmSeconds,
        /// <summary>Başarılı bloktan sonraki 2 sn içindeki ilk saldırı, ana hedefe verdiğinin bu oranı kadar ek ses hasarı verir.</summary>
        CounterSoundPercent,
        /// <summary>1 ise karşı saldırının ek ses hasarının yarısı ana hedefin yakınındakilere de verilir.</summary>
        CounterSoundSplash,
        /// <summary>1 ise karşı saldırının ek ses hasarı o savurmada vurulan bütün düşmanlara yayılır.</summary>
        CounterSoundSpread,
        /// <summary>1 ise kılıç ölümsüzlere %200 fazla, canlılara %50 az hasar verir.</summary>
        HolyBlade,
        /// <summary>Bu kadar birim içindeki ölümsüzler can yenileyemez.</summary>
        UndeadHealBlockRadius,
        /// <summary>Ölümsüz öldürünce 6 birim içindeki bütün ölümsüzler bu kadar hasar alır.</summary>
        UndeadKillBlast,
        /// <summary>Ölümsüz öldürmek bu kadar can yeniler.</summary>
        UndeadKillHeal,
        /// <summary>Ölümsüzler bu kadar birim yakına gelemez (kaçar, saldıramaz).</summary>
        UndeadFearRadius,
        /// <summary>Takım: ölümsüzlerin verdiği hasar bu oranda azalır (1 = hiç hasar veremez).</summary>
        SetUndeadDamageReduction,
        /// <summary>Ölümsüzlerden alınan hasar bu oranda azalır.</summary>
        UndeadDamageReduction,
        /// <summary>Ölümsüz vurunca hareket hızı bu oranda artar.</summary>
        UndeadHitSpeed,
        /// <summary>Ölümsüz vurunca hızlanmanın süresi (sn).</summary>
        UndeadHitSpeedSeconds,
        /// <summary>1 ise bloklanan ölümsüz saldırısı vuruşun hasarı kadar iyileştirir.</summary>
        UndeadBlockHeal,
        /// <summary>Su Yükü: her saldırı bir yük; bu kadar yükte sonraki saldırı Su Yenilemesi tetikler (0 = yok).</summary>
        WaterStackMax,
        /// <summary>Yükler dolunca saldırının ek hasarı.</summary>
        WaterBurstDamage,
        /// <summary>Su Yenilemesi: saniyede bu kadar can.</summary>
        WaterRegenPerSecond,
        /// <summary>Su Yenilemesinin süresi (sn).</summary>
        WaterRegenSeconds,
        /// <summary>Z: imleç yönünde delip geçen su jeti, bu kadar hasar (0 = yetenek yok).</summary>
        WaterJetDamage,
        /// <summary>Takım: Su Yenilemesinin süresi bu kadar uzar (sn).</summary>
        SetWaterRegenSeconds,
        /// <summary>Başarılı blok saldıranı bu kadar birim geri iter.</summary>
        BlockPushDistance,
        /// <summary>Köz: her vuruş bir yük, 4 yükte hedef patlar ve bu kadar hasar alır (0 = yok).</summary>
        EmberBurstDamage,
        /// <summary>Köz patlaması ayrıca hedefin azami canının bu oranı kadar hasar.</summary>
        EmberBurstMaxHealth,
        /// <summary>1 ise köz yükü savurmada vurulan bütün düşmanlara işler (yoksa yalnız ana hedefe).</summary>
        EmberAllTargets,
        /// <summary>Takım: köz patlamasından sonra bu oranda fazla hasar.</summary>
        SetEmberBoost,
        /// <summary>Takım: köz patlamasının hasar artışının süresi (sn).</summary>
        SetEmberBoostSeconds,
        /// <summary>Hasar alınca vurana bırakılan köz yükü en fazla bu kadar (0 = yok).</summary>
        EmberRetaliateMax,
        /// <summary>Köz yükü başına düşmanın ateş direnci bu oranda düşer (ateş hasarı artar).</summary>
        EmberFireVulnerability,
        /// <summary>Kılıç vuruşu bu kadar sn Bataklık Hastalığı bulaştırır.</summary>
        DiseaseSeconds,
        /// <summary>Hastalığın saniyedeki zehir hasarı.</summary>
        DiseaseDamage,
        /// <summary>Hasta düşman ölünce hastalık bu kadar düşmana bulaşır.</summary>
        DiseaseSpreadTargets,
        /// <summary>Hastalığın ölen düşmandan bulaşabildiği mesafe (birim).</summary>
        DiseaseSpreadRadius,
        /// <summary>Takım: hastalıklı düşmanlara verilen hasar bu oranda artar (en az 1).</summary>
        SetDiseasedDamageBonus,
        /// <summary>Başarılı blok saldırana bu kadar sn hastalık ve bir yük işler.</summary>
        BlockDiseaseSeconds,
        /// <summary>3 hastalık yükü biriktiren düşman bu oranda yavaşlar.</summary>
        DiseaseSlow,
        /// <summary>Kılıcın Kadim Enerjisi bu kadar sn'de dolar (0 = yok); dolunca sonraki saldırı güçlenir.</summary>
        AncientSwordSeconds,
        /// <summary>Güçlendirilmiş saldırının ek hasarı.</summary>
        AncientBonusDamage,
        /// <summary>Güçlendirilmiş saldırı hedefin yakınındakilere bu kadar hasar yayar.</summary>
        AncientSplashDamage,
        /// <summary>Güçlendirilmiş saldırıdan sonra hareket hızı bu oranda artar.</summary>
        AncientSwordSpeed,
        /// <summary>Takım: güçlendirilmiş saldırıdan sonra bu kadar sn tuzaklar ve çukurlar etkilemez.</summary>
        SetAncientHazardImmunity,
        /// <summary>Kalkanın Kadim Enerjisi bu kadar sn'de dolar (0 = yok); dolunca alınan sonraki hasar 0 olur.</summary>
        AncientShieldSeconds,
        /// <summary>Kalkanın enerjisi hasarı sıfırlayınca bu kadar can.</summary>
        AncientShieldHeal,
        /// <summary>Kalkanın enerjisi hasarı sıfırlayınca hareket hızı bu oranda artar.</summary>
        AncientShieldSpeed,
        /// <summary>Kalkanın hızlanmasının süresi (sn).</summary>
        AncientShieldSpeedSeconds,
        /// <summary>Kılıç vuruşları düşmanın zırhını ve kalkanını yoksayar (ör. toprak elitinin taş zırhı).</summary>
        IgnoreArmor,
        /// <summary>Gelen vuruşların hasarı bu oranda azalır (zırh, en az 1).</summary>
        ArmorFraction,
        /// <summary>Takım: bosslara verilen bütün hasar bu oranda artar.</summary>
        SetBossDamageBonus,
        /// <summary>Oyuncu düşmanların içinden geçebilir.</summary>
        GhostPassEnemies,
        /// <summary>Z: bu kadar sn duvarların içinden geçilir (0 = yok).</summary>
        GhostPhaseSeconds,
        /// <summary>Z sürerken içinden geçilen düşmana bu kadar hasar.</summary>
        GhostPhaseDamage,
        /// <summary>Takım: Z süresince hareket hızı bu oranda artar.</summary>
        SetGhostPhaseSpeed,
        /// <summary>R: bu kadar birim ileri atılıp geride hayalet bırakılır (0 = yok).</summary>
        GhostDashDistance,
        /// <summary>R'den bu kadar sn sonra hayaletin yerine dönülür.</summary>
        GhostReturnSeconds,
        /// <summary>Hayalet dururken R'ye yeniden basınca hemen ona dönülür.</summary>
        GhostRecall,
        /// <summary>Sana saldıran düşman bu kadar hasar alır.</summary>
        ThornDamage,
        /// <summary>Sana saldıran düşman 2 sn bu oranda yavaşlar.</summary>
        ThornSlow,
        /// <summary>Son saldıranlarına verilen kılıç hasarı bu kadar artar.</summary>
        ThornAttackerDamage,
        /// <summary>Sana saldıran düşman bu kadar sn kanar.</summary>
        ThornBleedSeconds,
        /// <summary>Diken kanamasının saniyedeki hasarı.</summary>
        ThornBleedDamage,
        /// <summary>Kanayan saldırganın saldırısı bu oranda yavaşlar.</summary>
        ThornBleedAttackSlow,
        /// <summary>Takım: yakın dövüşle hasar alınca dikenler saldırgana bu kadar hasar verir.</summary>
        SetThornSpikeDamage,
        /// <summary>Takım: dikenlerin zehrinin süresi (sn).</summary>
        SetThornPoisonSeconds,
        /// <summary>Takım: dikenlerin zehrinin saniyedeki hasarı.</summary>
        SetThornPoisonDamage,
        /// <summary>Her bu kadarıncı savurma vurduklarını kısa süre sersemletir.</summary>
        DwarvenStunEvery,
        /// <summary>Her bu kadarıncı başarılı blok saldırganı kısa süre sersemletir.</summary>
        DwarvenBlockStunEvery,
        /// <summary>Z: kılıçla yer vuruşunun hasarı (0 = yok).</summary>
        DwarfSlamDamage,
        /// <summary>Yer vuruşunun boss olmayanları sersemletme süresi (sn).</summary>
        DwarfSlamStun,
        /// <summary>R: kalkanla yer vuruşunun sersemletme süresi (sn; 0 = yok).</summary>
        ShieldSlamStun,
        /// <summary>Takım: sersemlemiş düşmanlara verilen hasar bu oranda artar.</summary>
        SetStunnedDamageBonus,
        /// <summary>Takım: Z hücumunun (bloklarken) önündekilere hasarı (0 = yok).</summary>
        SetKnightChargeDamage,
        /// <summary>Takım: hücumun sersemletme süresi (sn).</summary>
        SetKnightChargeStun,
        /// <summary>Takım: hücum sırasında hasar alınmaz.</summary>
        SetKnightChargeInvulnerable,
        /// <summary>Öldürülen her düşman 1 Ruh Laneti (verilen hasar +1, alınan +0.5; kalıcı).</summary>
        CursedSoulSteal,
        /// <summary>Anka Kılıcı: Alev sınırı (0 = Alev yok); dolunca sonraki savurma patlar.</summary>
        PhoenixFlameMax,
        /// <summary>Alev patlamasının ateş hasarı (ana hedef ve çevresi).</summary>
        PhoenixBlastDamage,
        /// <summary>Patlamada ölen başına geri gelen Alev.</summary>
        PhoenixFlameOnKill,
        /// <summary>Patlama zırhı/direnci yoksayar.</summary>
        PhoenixIgnoreResist,
        /// <summary>Patlamada ölen her düşman sonraki patlamayı bu oranda güçlendirir (10 sn, en fazla 10).</summary>
        PhoenixKillBoost,
        /// <summary>Z: Anka'nın hasarı (0 = yok).</summary>
        PhoenixBoltDamage,
        /// <summary>Anka'nın yaktıklarına saniyedeki yanma hasarı (3 sn).</summary>
        PhoenixBoltBurn,
        /// <summary>Anka, Alevler doluysa patlamayı tetikler.</summary>
        PhoenixBoltTriggers,
        /// <summary>Ölünce bir kez dirilir (bir sonraki boss yenilince yeniden).</summary>
        PhoenixRevive,
        /// <summary>Anka Kalkanı: ölümcül hasarda çevreye bu kadar ateş hasarı (0 = yok).</summary>
        PhoenixDeathBlastDamage,
        /// <summary>Ölüm patlamasının yarıçapı (birim).</summary>
        PhoenixDeathBlastRadius,
        /// <summary>Alınan her hasar 1 Kül Enerjisi biriktirir (en fazla 5).</summary>
        PhoenixAshEnergy,
        /// <summary>R: kül yansımasının taban süresi (sn; 0 = yok).</summary>
        AshReflectSeconds,
        /// <summary>Harcanan her Kül Enerjisi başına ek süre (sn).</summary>
        AshReflectPerEnergy,
        /// <summary>Yansıyan hasar oranı.</summary>
        AshReflectFraction,
        /// <summary>Harcanan her Kül Enerjisi yansımayı bu oranda güçlendirir.</summary>
        AshReflectEnergyBonus,
        /// <summary>Uçan yaratıklara verilen kılıç hasarı bu oranda artar.</summary>
        FlyingDamageBonus,
        /// <summary>Bütün uçan yaratıklar (uzaklık fark etmez) bu oranda yavaşlar.</summary>
        FlyingSlow,
        /// <summary>Ölen uçan yaratık bu kadar fazladan altın düşürür.</summary>
        FlyingExtraGold,
        /// <summary>Uçan yaratıklardan gelen hasar bu oranda azalır.</summary>
        FlyingDamageReduction,
        /// <summary>Uçan yaratıklardan gelen hasar bu kadar azalır (en az 1).</summary>
        FlyingFlatReduction,
        /// <summary>Ölen uçan yaratığın güç küresi düşürme olasılığı.</summary>
        PowerOrbChance,
        /// <summary>Takım: uçan yaratıkların hasarı bu oranda azalır.</summary>
        SetFlyingDamageReduction,
        /// <summary>Bütün ateş hasarı bu oranda azalır (1 = hiç).</summary>
        FireResistance,
        /// <summary>Yanma hasarı bu oranda azalır.</summary>
        BurnDamageReduction,
        /// <summary>Yanma hasar vermez.</summary>
        BurnImmunity,
        /// <summary>Yanma hasar yerine aynı miktarda iyileştirir.</summary>
        BurnHeals,
        /// <summary>Takım: her ateş hasarı bu kadar iyileştirir.</summary>
        SetFireHeal,
        /// <summary>Büyü Kılıcı: savurma bütün çevreye vurur.</summary>
        ArcaneCircle,
        /// <summary>Savurma hasarının çarpanı (Büyü Kılıcı).</summary>
        ArcaneSwingDamage,
        /// <summary>Z: büyü dalgasının hasarı (0 = yok).</summary>
        ArcaneWaveDamage,
        /// <summary>Dalganın yavaşlatma süresi (sn).</summary>
        ArcaneWaveSlow,
        /// <summary>Vurulanların arkasındaki ikinci dalganın hasarı.</summary>
        ArcaneEchoDamage,
        /// <summary>Takım: dalganın her isabetinde 5 geçici kalkan puanı olasılığı.</summary>
        SetArcaneShieldChance,
        /// <summary>Büyü Kalkanı: blok her yönden gelen saldırıyı karşılar.</summary>
        ArcaneBlockAll,
        /// <summary>Bloğun verimi (azaltma oranı bununla çarpılır).</summary>
        BlockEfficiency,
        /// <summary>Bloklanan saldırgan 4 sn bu oranda fazla hasar alır.</summary>
        BlockSensitize,

        // ---- Giysiler (zırh, eldiven, ayakkabı; WearEffects). "WearSet" ile başlayanlar giysi takımı bonusudur:
        // zırhta aynı setin ayakkabısı ve eldiveni, eldiven ve ayakkabıda aynı setin zırhı takılıysa geçerli (WearSets).

        /// <summary>Gambeson, Kapitone Dolgu: bu kadar sn hasar almayınca dolgu dolar (0 = yok).</summary>
        PaddingSeconds,
        /// <summary>Dolu dolgunun sonraki darbeden düştüğü hasar (en az 1 kalır).</summary>
        PaddingBlock,
        /// <summary>Dolgu bir darbeyi emince 2 sn bu oranda hareket hızı.</summary>
        PaddingSpeedBoost,
        /// <summary>1 ise dolgu bir darbeyi emince 1 takla hakkı geri gelir.</summary>
        PaddingDodgeRefund,
        /// <summary>Giysi takımı: dolgu doluyken bu oranda hareket hızı.</summary>
        WearSetPaddingFullSpeed,
        /// <summary>Giysi takımı: dolgu emdiğinde vuran düşman bu kadar birim geri itilir.</summary>
        WearSetPaddingPush,
        /// <summary>Keten Eldiven, Seri Vuruş: Seri başına saldırı hızı (0 = yok).</summary>
        StreakAttackSpeed,
        /// <summary>En fazla Seri.</summary>
        StreakMax,
        /// <summary>Seri doluyken takla bekleme süresi bu oranda kısa.</summary>
        StreakDodgeCooldown,
        /// <summary>Seri doluyken savurmanın ikinci kez vurma olasılığı (yarı hasar).</summary>
        StreakDoubleHit,
        /// <summary>Giysi takımı: Seri doluyken dolgu bu kadar sn erken dolar (WearEffects.InstantFill ve üstü: hemen).</summary>
        WearSetStreakPaddingEarly,
        /// <summary>Keten Ayakkabı, Hafif Adım: takladan sonra bu oranda hareket hızı.</summary>
        DodgeSpeedBoost,
        /// <summary>Takla sonrası hızlanmanın süresi (sn).</summary>
        DodgeSpeedSeconds,
        /// <summary>Takla mesafesi bu oranda uzun.</summary>
        DodgeDistance,
        /// <summary>Giysi takımı: taklayla bir vuruştan kaçınca dolgu hemen dolar (1).</summary>
        WearSetEvadeFillsPadding,
        /// <summary>Giysi takımı: taklayla kaçınca 1 sn bu oranda saldırı hızı.</summary>
        WearSetEvadeAttackSpeed,
        /// <summary>Deri Zırh, Av Kokusu: her öldürmede yenilenen can.</summary>
        HuntKillHeal,
        /// <summary>Odadaki son düşmanı öldürünce (oda temizlenince) yenilenen can.</summary>
        HuntClearHeal,
        /// <summary>Av Kokusu katı başına saldırı hızı (kat: öldürme başına, HuntSeconds sürer).</summary>
        HuntAttackSpeed,
        /// <summary>En fazla Av Kokusu katı.</summary>
        HuntMaxStacks,
        /// <summary>Av Kokusu katının süresi (sn; her öldürmede yenilenir).</summary>
        HuntSeconds,
        /// <summary>Katlar doluyken ilk vuruşun hasar çarpanı (ör. 1.5); vuruş katları sıfırlar (0 = yok).</summary>
        HuntEmpowered,
        /// <summary>Giysi takımı: Av Kokusu katı başına hareket hızı.</summary>
        WearSetHuntMoveSpeed,
        /// <summary>Giysi takımı: oda temizlenince ek can.</summary>
        WearSetHuntClearHeal,
        /// <summary>Deri Eldiven: kritik vuruş düşmanı bu kadar sn sersemletir.</summary>
        CritStun,
        /// <summary>Kritikle öldürülen düşmanın ek altın düşürme olasılığı.</summary>
        CritKillGoldChance,
        /// <summary>Kritikle öldürmenin ek altını.</summary>
        CritKillGold,
        /// <summary>Giysi takımı: Av Kokusu katı başına kritik ihtimali.</summary>
        WearSetHuntCritChance,
        /// <summary>Deri Çizme, İz Sürücü: öldürünce bu oranda hareket hızı.</summary>
        KillSpeedBoost,
        /// <summary>Öldürme sonrası hızlanmanın süresi (sn).</summary>
        KillSpeedSeconds,
        /// <summary>Tuzaklardan (ve tehlikeli alanlardan) alınan hasar bu oranda az.</summary>
        TrapDamageReduction,
        /// <summary>Oda temizlenince sonraki odaya kadar bu oranda hareket hızı.</summary>
        ClearSpeedBoost,
        /// <summary>Giysi takımı: Av Kokusu katları bu kadar sn uzun sürer.</summary>
        WearSetHuntSeconds,
        /// <summary>Zincir Zırh, Halka Şıngırtısı: blokladığın her darbe bu kadar ek Gerilim verir.</summary>
        ChainBlockGrit,
        /// <summary>Kusursuz blok saldıranı bu kadar sn sersemletir.</summary>
        ChainPerfectStun,
        /// <summary>Kusursuz blok saldırana bu kadar Fiziksel hasar yansıtır.</summary>
        ChainPerfectReflect,
        /// <summary>Giysi takımı: Gerilim en az yarı doluyken alınan hasar bu oranda az.</summary>
        WearSetGritGuard,
        /// <summary>Zincir Eldiven, Karşı Vuruş: başarılı bloktan sonraki ilk vuruşa bu oranda ek hasar.</summary>
        CounterDamage,
        /// <summary>Kusursuz bloktan sonraki ilk vuruşa bu oranda ek hasar.</summary>
        CounterPerfectDamage,
        /// <summary>Karşı Vuruş isabet edince bu kadar Gerilim.</summary>
        CounterGrit,
        /// <summary>Karşı Vuruş Kalkan Darbesi'nin bekleme süresini bu kadar sn kısaltır.</summary>
        CounterBashCooldown,
        /// <summary>Giysi takımı: Karşı Vuruş düşmanı bu kadar sn sersemletir.</summary>
        WearSetCounterStun,
        /// <summary>Giysi takımı: Karşı Vuruş isabet edince bu kadar ek Gerilim.</summary>
        WearSetCounterGrit,
        /// <summary>Zincir Çizme, Sağlam Duruş: blokta hareket yavaşlaması bu oranda az.</summary>
        BlockSlowReduction,
        /// <summary>Blokta geri savrulma bu oranda az (1 = hiç savrulmaz).</summary>
        BlockKnockbackReduction,
        /// <summary>Giysi takımı: blok başına bu kadar ek Gerilim (Halka Şıngırtısı'na).</summary>
        WearSetChainBlockGrit,
        /// <summary>Çivili Deri Zırh, Perçin Dikeni: seni yakın dövüşte vuran düşman bu kadar Fiziksel hasar alır.</summary>
        RivetThorns,
        /// <summary>Blokladığın yakın dövüş vuruşunda geri tepmenin oranı (0.5 = yarısı, 1 = tamamı).</summary>
        RivetBlockFraction,
        /// <summary>Geri tepme düşmanın Fiziksel direncini 3 sn bu kadar düşürür (Zırh Delme).</summary>
        RivetArmorPierce,
        /// <summary>Giysi takımı: geri tepme düşmanı bu kadar sn kanatır.</summary>
        WearSetRivetBleedSeconds,
        /// <summary>Giysi takımı: geri tepme kanamasının saniyedeki hasarı.</summary>
        WearSetRivetBleedDamage,
        /// <summary>Çivili Eldiven, Çivili Yumruk: her vuruşun açtığı Delik başına düşmanın Fiziksel direnci bu kadar düşer.</summary>
        HolePierce,
        /// <summary>En fazla Delik.</summary>
        HoleMax,
        /// <summary>Delikler dolunca düşman bu kadar sn kanar.</summary>
        HoleBleedSeconds,
        /// <summary>Delik kanamasının saniyedeki hasarı.</summary>
        HoleBleedDamage,
        /// <summary>Giysi takımı: Perçin Dikeni'nin geri tepmesi düşmandaki Delik başına bu kadar artar.</summary>
        WearSetHoleThorns,
        /// <summary>Çivili Çizme, Dikenli Taban: takla yolundaki düşmanlar bu kadar Fiziksel hasar alır.</summary>
        SpikeStepDamage,
        /// <summary>Takla yolundakiler bu kadar sn kanar (saniyede SpikeStepBleedDamage).</summary>
        SpikeStepBleedSeconds,
        /// <summary>Dikenli Taban kanamasının saniyedeki hasarı.</summary>
        SpikeStepBleedDamage,
        /// <summary>Giysi takımı: takladan sonra 1 sn Perçin Dikeni geri tepmesi bu kat.</summary>
        WearSetSpikeThornsMultiplier,
        /// <summary>Giysi takımı: takla yolundaki her düşmana bir Delik (Çivili Eldiven de takılıysa).</summary>
        WearSetSpikeHoles,
        /// <summary>Halkalı Zırh, İletken Halkalar: her bu kadar darbede 1 Kıvılcım (en fazla SparkMax; 0 = yok).</summary>
        SparkEveryHits,
        /// <summary>Sonraki kılıç vuruşu Kıvılcım başına bu kadar Yıldırım hasarı boşaltır.</summary>
        SparkDamage,
        /// <summary>Boşalan yıldırım bu kadar yakındaki düşmana sıçrar (yarı hasar).</summary>
        SparkJumps,
        /// <summary>1 ise Yıldırım hasarı alınca hemen 1 Kıvılcım.</summary>
        SparkOnLightningHurt,
        /// <summary>Giysi takımı: bloklanan darbeler de Kıvılcım için sayılır (1).</summary>
        WearSetSparkBlocks,
        /// <summary>Giysi takımı: Kıvılcımlar dolunca 2 sn bu oranda hareket hızı.</summary>
        WearSetSparkFullSpeed,
        /// <summary>Halkalı Eldiven, Kıvılcım Kıvrımı: her bu kadar isabette yakındaki düşmanlara yıldırım sıçrar (0 = yok).</summary>
        ArcEveryHits,
        /// <summary>Sıçrayan yıldırımın hasarı.</summary>
        ArcDamage,
        /// <summary>Sıçrayan yıldırımın düşman sayısı.</summary>
        ArcTargets,
        /// <summary>Yıldırım'a zayıf düşmanları bu kadar sn sersemletir.</summary>
        ArcStunWeak,
        /// <summary>Giysi takımı: her sıçrama Kıvılcım sayacına bu kadar darbe ekler.</summary>
        WearSetArcSparkHits,
        /// <summary>Giysi takımı: her sıçrama doğrudan bu kadar Kıvılcım verir.</summary>
        WearSetArcSparks,
        /// <summary>Halkalı Çizme, Statik Adım: her bu kadar birim yürüyüşte Statik dolar (0 = yok).</summary>
        StaticEveryUnits,
        /// <summary>Dolu Statik sonraki vuruşa bu kadar Yıldırım hasarı ekler.</summary>
        StaticDamage,
        /// <summary>Statik yakındaki bu kadar düşmana sıçrar.</summary>
        StaticJumps,
        /// <summary>Giysi takımı: Statik dolunca bu kadar Kıvılcım.</summary>
        WearSetStaticSparks,
        /// <summary>Giysi takımı: Statik dolunca 1 sn bu oranda hareket hızı.</summary>
        WearSetStaticSpeed,
        /// <summary>Pul Zırh, Pul Uyumu: fiziksel olmayan bir tipten hasar alınca o tipe bu kadar direnç (0 = yok).</summary>
        AdaptResist,
        /// <summary>Uyumun süresi (sn).</summary>
        AdaptSeconds,
        /// <summary>Aynı anda uyum sağlanan tip sayısı (verilmezse 1).</summary>
        AdaptSlots,
        /// <summary>Üstündeki süreli hasarlar bu oranda kısa sürer.</summary>
        OverTimeShorten,
        /// <summary>Giysi takımı: uyum sürerken o tipte saldıran düşmanlara bu oranda fazla hasar.</summary>
        WearSetAdaptDamage,
        /// <summary>Pul Eldiven, Pul Keskinliği: kılıcın tipine zayıf düşmanlara bu oranda fazla hasar.</summary>
        KeenWeakBonus,
        /// <summary>Kılıcın tipine dirençli düşmanların direnci bu oranda az işler (bağışıklık hariç).</summary>
        KeenResistPierce,
        /// <summary>Giysi takımı: Pul Uyumu bu kadar sn uzun sürer.</summary>
        WearSetAdaptSeconds,
        /// <summary>Giysi takımı: uyum sağlanan tipte saldıran düşmanlara da Keskinlik işler (1).</summary>
        WearSetKeenAdapted,
        /// <summary>Pul Çizme, Kaygan Pullar: yavaşlatmalar bu oranda kısa sürer.</summary>
        SlowShorten,
        /// <summary>Sabitlenmeler bu oranda kısa sürer.</summary>
        RootShorten,
        /// <summary>Giysi takımı: uyum sürerken bu oranda hareket hızı.</summary>
        WearSetAdaptSpeed,
        /// <summary>Brigandin, Savaş Yarası: can bu oranın altındayken eşik altı sayılır (ör. 0.4).</summary>
        WoundThreshold,
        /// <summary>Eşik altında kılıç hasarı bu oranda fazla.</summary>
        WoundDamage,
        /// <summary>Eşik altında her öldürme bu kadar can yeniler.</summary>
        WoundKillHeal,
        /// <summary>Eşik altında bu oranda saldırı hızı.</summary>
        WoundAttackSpeed,
        /// <summary>Giysi takımı: bölümde eşiğin altına ilk düşüşte bu kadar sn hasar almazsın.</summary>
        WearSetWoundInvulnerable,
        /// <summary>Giysi takımı: eşiğin altına ilk düşüşte çevredeki düşmanlar bu kadar birim itilir.</summary>
        WearSetWoundPush,
        /// <summary>Brigandin Eldiven, Öfke: her hasar alışta bir kat (4 sn), kat başına kılıç hasarı bu oranda fazla.</summary>
        FuryDamage,
        /// <summary>En fazla Öfke katı.</summary>
        FuryMax,
        /// <summary>Öfke doluyken vuruşlar bu oranda can çalar.</summary>
        FuryLifesteal,
        /// <summary>Giysi takımı: eşik altındayken her hasar 2 Öfke katı verir (1).</summary>
        WearSetFuryDouble,
        /// <summary>Giysi takımı: eşik altındayken Öfke katları sönmez (1).</summary>
        WearSetFuryHold,
        /// <summary>Brigandin Çizme, Son Koşu: can bu oranın altındayken hızlanırsın.</summary>
        LastRunThreshold,
        /// <summary>Eşik altında bu oranda hareket hızı.</summary>
        LastRunSpeed,
        /// <summary>Eşik altında takla bekleme süresi bu oranda kısa.</summary>
        LastRunDodgeCooldown,
        /// <summary>1 ise bölümde eşiğin altına ilk düşüşte takla hakların dolar.</summary>
        LastRunRestoreDodge,
        /// <summary>Giysi takımı: eşik altındayken her öldürme bu kadar can daha yeniler.</summary>
        WearSetLastRunKillHeal,
        /// <summary>Göğüslük, Ön Levha: önünden gelen vuruşlar bu oranda az hasar verir.</summary>
        FrontPlate,
        /// <summary>Önden gelen okların sekme (hasar vermeme) olasılığı.</summary>
        ArrowDeflect,
        /// <summary>1 ise seken ok atana çarpar.</summary>
        ArrowReturn,
        /// <summary>Önden blokladığın vuruşlar bu oranda fazla Gerilim verir.</summary>
        FrontBlockGrit,
        /// <summary>Giysi takımı: arkadan gelen vuruşlar bu oranda az hasar verir.</summary>
        WearSetBackPlate,
        /// <summary>Demir Eldiven, Demir Pençe: Kalkan Darbesi'ne ek hasar.</summary>
        IronBashDamage,
        /// <summary>Kalkan Darbesi'nin ek sersemletmesi (sn).</summary>
        IronBashStun,
        /// <summary>Kalkan Darbesi'nin vurduğu her düşman bu kadar can yeniler.</summary>
        IronBashHeal,
        /// <summary>Giysi takımı: seken her ok bu kadar Gerilim verir.</summary>
        WearSetDeflectGrit,
        /// <summary>Giysi takımı: ok sekme olasılığına ekleme.</summary>
        WearSetDeflectChance,
        /// <summary>Demir Çizme, Demir Topuk: Kalkan Darbesi'nde bu kadar birim ileri atılırsın.</summary>
        BashLunge,
        /// <summary>Geri savrulma bu oranda az (her zaman).</summary>
        KnockbackReduction,
        /// <summary>1 ise atılırken yoldaki düşmanları itersin.</summary>
        BashLungePush,
        /// <summary>1 ise atılırken hasar almazsın.</summary>
        BashLungeInvulnerable,
        /// <summary>Giysi takımı: Kalkan Darbesi'nden sonra bu kadar sn Ön Levha arkayı da korur.</summary>
        WearSetBashGuardBack,
        /// <summary>Levha Zırh, Sarsılmaz: BigHitThreshold'dan büyük tek vuruşlardan düşülen hasar.</summary>
        BigHitReduction,
        /// <summary>Sersemletmeler bu oranda kısa sürer.</summary>
        StunShorten,
        /// <summary>Kale Duruşu: yerinde durduğun her saniye bu kadar Zırh (0 = yok).</summary>
        BulwarkPerSecond,
        /// <summary>Kale Duruşu'nun en fazla Zırhı.</summary>
        BulwarkMax,
        /// <summary>Giysi takımı: Yıldırım direncine ekleme (Levha'nın zayıflığını kapatır).</summary>
        WearSetPlateLightning,
        /// <summary>Giysi takımı: Kale Duruşu'nun en fazlasına ekleme.</summary>
        WearSetBulwarkMax,
        /// <summary>Levha Eldiven, Ağır El: her bu kadar savurmada bir Ağır Darbe (0 = yok).</summary>
        HeavyEvery,
        /// <summary>Ağır Darbe'nin ek hasarı (oran).</summary>
        HeavyDamage,
        /// <summary>Ağır Darbe'nin sersemletmesi (sn).</summary>
        HeavyStun,
        /// <summary>Ağır Darbe'yle duvara çarpan düşmanın ek hasarı.</summary>
        HeavyWallDamage,
        /// <summary>Giysi takımı: Kale Duruşu en yüksekteyken her savurma Ağır Darbe (1).</summary>
        WearSetBulwarkHeavy,
        /// <summary>Giysi takımı: yerinde dururken Ağır Darbe bu oranda fazla hasar.</summary>
        WearSetStillHeavyDamage,
        /// <summary>Levha Çizme, Sarsıntı: takla bitince çevreye bu kadar hasar.</summary>
        QuakeDamage,
        /// <summary>Sarsıntının yavaşlatması (oran, 1 sn).</summary>
        QuakeSlow,
        /// <summary>Sarsıntının sersemletmesi (sn).</summary>
        QuakeStun,
        /// <summary>Giysi takımı: takladan sonra Kale Duruşu sıfırlanmaz: bu oranı kalır (0.5 yarısı, 1 hepsi).</summary>
        WearSetBulwarkKeep,
        /// <summary>Şövalye Zırhı, Düello: Rakip'e bu oranda fazla hasar (0 = Düello yok).</summary>
        DuelDamage,
        /// <summary>Rakip'ten bu oranda az hasar.</summary>
        DuelGuard,
        /// <summary>Rakip ölünce yenilenen can.</summary>
        DuelKillHeal,
        /// <summary>1 ise Rakip ölünce sonraki Kalkan Darbesi Gerilim harcamaz.</summary>
        DuelFreeBash,
        /// <summary>Giysi takımı: Rakip ölünce bu kadar Gerilim.</summary>
        WearSetDuelGrit,
        /// <summary>Giysi takımı: Rakip ölünce 2 sn bu oranda hareket hızı.</summary>
        WearSetDuelSpeed,
        /// <summary>Şövalye Eldiveni, Onur: aynı düşmana art arda vuruş başına bu oranda fazla hasar (0 = yok).</summary>
        HonorDamage,
        /// <summary>En fazla Onur katı.</summary>
        HonorMax,
        /// <summary>1 ise hedef değişince katlar sıfırlanmaz, yarıya iner.</summary>
        HonorKeepHalf,
        /// <summary>Onur doluyken vurduğun düşman ölürse yenilenen can.</summary>
        HonorKillHeal,
        /// <summary>Onur dolunca sonraki vuruş Yemin Darbesi: bu kat hasar (0 = yok), sonra katlar sıfırlanır.</summary>
        OathStrike,
        /// <summary>Yemin Darbesi'nin sersemletmesi (sn).</summary>
        OathStun,
        /// <summary>Giysi takımı: Rakip'e vuruş bu kadar Onur katı verir.</summary>
        WearSetHonorRival,
        /// <summary>Giysi takımı: Rakip'e Yemin Darbesi bu kat hasar verir.</summary>
        WearSetOathRival,
        /// <summary>Şövalye Çizmesi, Hücum: 1 sn düz koşunca sonraki vuruş bu oranda fazla hasar (0 = yok).</summary>
        ChargeDamage,
        /// <summary>Hücum vuruşunun itmesi bu oranda fazla.</summary>
        ChargePush,
        /// <summary>Hücum vuruşunun sersemletmesi (sn).</summary>
        ChargeStun,
        /// <summary>Koşarken (Hücum dolarken ya da doluyken) oklardan alınan hasar bu oranda az.</summary>
        ChargeArrowGuard,
        /// <summary>Giysi takımı: Rakip'e Hücum vuruşu bu kadar Gerilim.</summary>
        WearSetChargeRivalGrit,
        /// <summary>Giysi takımı: Hücum Rakip'i bu kadar sn sersemletir.</summary>
        WearSetChargeRivalStun,
        /// <summary>Gölge Zırhı, Gölge Örtüsü: takladan sonra bu kadar sn Gölge (0 = yok).</summary>
        ShadowSeconds,
        /// <summary>Gölge'deki ilk vuruşa bu oranda ek hasar.</summary>
        ShadowStrike,
        /// <summary>1 ise Gölge'deyken okçular yeni ok atamaz.</summary>
        ShadowHideRanged,
        /// <summary>1 ise Gölge'deki ilk vuruş kesin kritik.</summary>
        ShadowCrit,
        /// <summary>Gölge'deyken alınan hasar bu oranda az.</summary>
        ShadowGuard,
        /// <summary>Giysi takımı: Gölge'den öldürme bir takla hakkı verir (1).</summary>
        WearSetShadowKillDodge,
        /// <summary>Giysi takımı: Gölge'den öldürme bu kadar sn yeniden Gölge.</summary>
        WearSetShadowKillShadow,
        /// <summary>Gölge Eldiveni, Gölge Bıçağı: arkadan vuruş bu oranda fazla hasar.</summary>
        BackstabDamage,
        /// <summary>Arkadan vuruşun kritik (kritik çarpanı kadar) olasılığı.</summary>
        BackstabCrit,
        /// <summary>Arkadan öldürünce 1 sn bu oranda hareket hızı.</summary>
        BackstabKillSpeed,
        /// <summary>1 ise arkadan öldürme takla beklemesini sıfırlar.</summary>
        BackstabKillDodge,
        /// <summary>Giysi takımı: Gölge'deyken her vuruş arkadan sayılır (1).</summary>
        WearSetShadowBackstab,
        /// <summary>Giysi takımı: Gölge bu kadar sn uzun sürer.</summary>
        WearSetShadowSeconds,
        /// <summary>Gölge Çizmesi, Sessiz Adım: düşmanların seni fark etme mesafesi bu oranda kısa.</summary>
        StealthAwareness,
        /// <summary>Seni fark etmemiş düşmana ilk vuruş bu oranda fazla hasar.</summary>
        AmbushDamage,
        /// <summary>1 ise fark etmemiş düşmana ilk vuruş kesin kritik (kritik çarpanı kadar).</summary>
        AmbushCrit,
        /// <summary>Gölge'deyken bu oranda hareket hızı.</summary>
        ShadowSpeed,
        /// <summary>Giysi takımı: Gölge'den öldürme 1 sn bu oranda hareket hızı.</summary>
        WearSetShadowKillSpeed,
        /// <summary>Ejder Pulu Zırh, Ejder Kanı: kılıç vuruşunun düşmanı yakma olasılığı.</summary>
        DragonIgnite,
        /// <summary>Ejder Kanı yakmasının süresi (sn; saniyede DragonBurnDamage Ateş).</summary>
        DragonBurnSeconds,
        /// <summary>Ejder Kanı yakmasının saniyedeki hasarı.</summary>
        DragonBurnDamage,
        /// <summary>Yanan düşmanlardan alınan hasar bu oranda az.</summary>
        BurningGuard,
        /// <summary>Ejder Kükremesi: can %30'un altına düşünce (bölümde bir kez) çevreye bu kadar Ateş hasarı (0 = yok).</summary>
        DragonRoar,
        /// <summary>Giysi takımı: yanan düşman ölünce yanma bu kadar yakındaki düşmana sıçrar.</summary>
        WearSetBurnSpread,
        /// <summary>Ejder Pulu Eldiven, Ejder Pençesi: yanan düşmanlara bu oranda fazla hasar.</summary>
        BurningDamage,
        /// <summary>Kılıçla vurduğun yanan düşmanın yanması bir kez bu kadar sn uzar.</summary>
        BurnExtend,
        /// <summary>Yanan düşman ölünce çevresine bu kadar Ateş hasarı patlar.</summary>
        BurnDeathBlast,
        /// <summary>1 ise patlama vurduklarını yakar.</summary>
        BurnDeathIgnite,
        /// <summary>Giysi takımı: Ejder Kanı'nın yakma olasılığına ekleme.</summary>
        WearSetDragonIgnite,
        /// <summary>Giysi takımı: Ejder Kükremesi'ne ek hasar.</summary>
        WearSetRoarDamage,
        /// <summary>Ejder Pulu Çizme, Ateş İzi: takla yolundaki iz bu kadar sn yanar (0 = yok).</summary>
        FireTrailSeconds,
        /// <summary>İzin üstünden geçen düşmanın yanmasının saniyedeki hasarı (2 sn).</summary>
        FireTrailDamage,
        /// <summary>İz üstündeyken bu oranda hareket hızı.</summary>
        FireTrailSpeed,
        /// <summary>Giysi takımı: Ejder Kanı yakmaları bu kadar sn uzun.</summary>
        WearSetDragonBurnSeconds,
        /// <summary>Giysi takımı: Ejder Kükremesi'nin alanı bu kadar birim geniş.</summary>
        WearSetRoarRadius,
        /// <summary>Kristal Zırh, Kristal Parçaları: parça sayısı (0 = yok).</summary>
        ShardCount,
        /// <summary>Bir parçanın emdiği hasar oranı (1 = tamamı).</summary>
        ShardAbsorb,
        /// <summary>Kırılan parçanın yeniden büyüme süresi (sn).</summary>
        ShardRegrow,
        /// <summary>Kırılan parça çevresine bu kadar Fiziksel hasar verir.</summary>
        ShardShatterDamage,
        /// <summary>Kırılan parçanın 1 sn yavaşlatması (oran).</summary>
        ShardShatterSlow,
        /// <summary>Giysi takımı: parça kırılınca bu kadar sn hasar almazsın.</summary>
        WearSetShardInvulnerable,
        /// <summary>Kristal Eldiven, Kristalleşme: bu kadar Kristalde düşman Kırılır (0 = yok).</summary>
        CrystallizeHits,
        /// <summary>Kırılan düşmana sonraki vuruşun ek hasarı.</summary>
        CrystallizeDamage,
        /// <summary>Kırılma düşmanı 0,5 sn bu oranda yavaşlatır.</summary>
        CrystallizeSlow,
        /// <summary>Kırılma ek hasarına düşmanın azami canının bu oranı (bosslarda üçte biri).</summary>
        CrystallizeMaxHealth,
        /// <summary>Giysi takımı: her Kırılma bir parçanın yeniden büyümesini bu kadar sn kısaltır.</summary>
        WearSetCrystallizeRegrow,
        /// <summary>Giysi takımı: Kırılma kırık bir parçayı hemen büyütür (en fazla bu kadar sn'de bir).</summary>
        WearSetCrystallizeInstant,
        /// <summary>Kristal Çizme, Kristal Kayma: takla bittiği yerde bu kadar sn kristal alan (0 = yok).</summary>
        CrystalFieldSeconds,
        /// <summary>Alandaki düşmanlar bu oranda yavaş.</summary>
        CrystalFieldSlow,
        /// <summary>Alana ilk giren düşman bu kadar sn donar.</summary>
        CrystalFieldFreeze,
        /// <summary>Giysi takımı: alanın içindeyken parçalar bu kat hızlı büyür (1.5 = %50 hızlı).</summary>
        WearSetFieldRegrow,
        /// <summary>Magma Asa: Ateş ve Magma büyüleri bu oranda güçlü; her atıştan sonra çubuğa bedava Ateş.</summary>
        StaffFire,
        /// <summary>Deniz Asa: Su ve Buhar büyüleri bu oranda güçlü; her atıştan sonra çubuğa bedava Su.</summary>
        StaffWater,
        /// <summary>Fırtına Asa: Yıldırım ve Fırtına büyüleri bu oranda güçlü; her atıştan sonra çubuğa bedava Yıldırım.</summary>
        StaffLightning,
        /// <summary>Kristal Asa: Toprak ve Kristal büyüleri bu oranda güçlü; her atıştan sonra çubuğa bedava Toprak.</summary>
        StaffEarth,
        /// <summary>Magma Odak: büyülerin yanık süresi bu oranda uzun.</summary>
        FocusBurnDuration,
        /// <summary>Deniz Odak: 1 ise tarif atışı (Z / R) ek beklemesiz.</summary>
        FocusRecipeHaste,
        /// <summary>Fırtına Odak: Fırtına zinciri bu kadar ek sıçrama.</summary>
        FocusChainJumps,
        /// <summary>Kristal Odak: delmeyen ağır mermi bu kadar düşman deler.</summary>
        FocusHeavyPierce,
        /// <summary>Asa + Odak takımı: her bu kadarıncı atışın başında çubuğa takımın türetilmiş elementi gelir.</summary>
        SetStaffDerivedEvery,

        // ---- Büyücü giysileri (yalnız büyücüye düşer; WearEffects.Mage). "WearSet" ile başlayanlar giysi takımı bonusu.

        /// <summary>Çırak Cübbesi, Sakin Zihin: bu kadar sn hasar almayınca dolar (0 = yok).</summary>
        MindSeconds,
        /// <summary>Dolu Sakin Zihin sonraki element büyüsünün hasarını bu oranda artırır (atınca boşalır).</summary>
        MindDamage,
        /// <summary>Sakin Zihin boşalınca bu kadar geçici kalkan puanı.</summary>
        MindWard,
        /// <summary>Giysi takımı: ışınlanmak Sakin Zihin'i hemen doldurur.</summary>
        WearSetMindBlink,
        /// <summary>Giysi takımı: Sakin Zihin doluyken bu oranda büyü hızı.</summary>
        WearSetMindCastSpeed,
        /// <summary>Çırak Çarığı: ışınlanınca BlinkSpeedSeconds sn bu oranda hareket hızı.</summary>
        BlinkSpeedBoost,
        /// <summary>Giysi takımı: ışınlanınca bu kadar Akış.</summary>
        WearSetBlinkFlow,
        /// <summary>Çırak Eldiveni, Akış: art arda atılan element büyülerinde Akış başına büyü hızı (0 = yok).</summary>
        FlowCastSpeed,
        /// <summary>En fazla Akış.</summary>
        FlowMax,
        /// <summary>Akış doluyken büyü hasarı bu oranda fazla.</summary>
        FlowFullDamage,
        /// <summary>Giysi takımı: Akış doluyken Sakin Zihin bu kadar sn erken dolar.</summary>
        WearSetFlowMindEarly,
        /// <summary>Ay Dokuma Cübbe, Ay Kalkanı: her element büyüsünde bu kadar geçici kalkan puanı (0 = yok).</summary>
        WardPerCast,
        /// <summary>Ay Kalkanı'nın biriktirebileceği en fazla kalkan puanı.</summary>
        WardMax,
        /// <summary>1 ise kalkan puanın varken vuruşlar seni itemez.</summary>
        WardSteady,
        /// <summary>Giysi takımı: her türetmede bu kadar kalkan puanı.</summary>
        WearSetWardDerive,
        /// <summary>Ay Dokuma Pabuç, Gelgit Adımı: ışınlanınca bu kadar geçici kalkan puanı.</summary>
        BlinkWard,
        /// <summary>Işınlandığın yerde bu yarıçaptaki düşmanlar geri itilir (0 = yok).</summary>
        BlinkPush,
        /// <summary>Giysi takımı: kalkan puanın varken ışınlanma bekleme süresi bu oranda kısa.</summary>
        WearSetWardBlinkCooldown,
        /// <summary>Ay Dokuma Eldiven, Ay Işığı: kalkan puanın varken büyü hasarı bu oranda fazla.</summary>
        WardDamage,
        /// <summary>Kalkan puanın varken bu kadar kritik şansı.</summary>
        WardCritChance,
        /// <summary>Giysi takımı: büyücü giysilerinin kalkan puanları bu kadar sn uzun sürer.</summary>
        WearSetWardDuration,
        /// <summary>Yıldız Dokuma Cübbe, Yıldız Yükü: türetme başına bir yük; yük başına büyü hasarı (0 = yok).</summary>
        StarChargeDamage,
        /// <summary>En fazla Yıldız Yükü.</summary>
        StarChargeMax,
        /// <summary>Giysi takımı: yükler dolunca ışınlanma hemen hazır olur.</summary>
        WearSetStarBlinkReset,
        /// <summary>Yıldız Dokuma Çizme, Kayan Yıldız: ışınlanınca vardığın yere düşen yıldızın hasarı (0 = yok).</summary>
        StarfallDamage,
        /// <summary>Kayan yıldızın Yıldız Yükü başına ek hasarı.</summary>
        StarfallPerCharge,
        /// <summary>Giysi takımı: kayan yıldız bir düşmana değerse bu kadar Yıldız Yükü.</summary>
        WearSetStarfallCharge,
        /// <summary>Yıldız Dokuma Eldiven, Takımyıldız: Yıldız Yükü başına kritik şansı (0 = yok).</summary>
        StarChargeCrit,
        /// <summary>1 ise yükler dolunca sıradaki element büyüsü kesin kritik, sonra yükler boşalır.</summary>
        StarFullCrit,
        /// <summary>Giysi takımı: kritik element büyüsü bu kadar Yıldız Yükü verir.</summary>
        WearSetCritStar,
        /// <summary>Hiçlik İpeği Cübbe, Faz Kayması: ışınlanınca bu kadar sn faz (0 = yok).</summary>
        PhaseSeconds,
        /// <summary>Faz sürerken gelen hasar bu oranda az.</summary>
        PhaseReduction,
        /// <summary>Giysi takımı: faz sürerken bu oranda hareket hızı.</summary>
        WearSetPhaseSpeed,
        /// <summary>Hiçlik İpeği Çizme, Hiçlik Adımı: düşman öldürmek ışınlanma beklemesini bu kadar sn kısaltır.</summary>
        KillBlinkRefund,
        /// <summary>Giysi takımı: düşman öldürmek bu kadar sn faz verir.</summary>
        WearSetKillPhase,
        /// <summary>Hiçlik İpeği Eldiven, Pusu: ışınlandıktan sonraki ilk element büyüsü bu oranda güçlü (0 = yok).</summary>
        BlinkAmbushDamage,
        /// <summary>Giysi takımı: Pusu büyüsü kesin kritik.</summary>
        WearSetAmbushCrit,

        // ---- Yeni asa ve odak takımları (SHA-113; MageCasting.Staffs). "Set" ile başlayanlar takım bonusu.

        /// <summary>Buz Asası: Su hasarı veren büyüler Buzlanma yükü ekler; 3 yükte düşman bu kadar sn donar.</summary>
        StaffFrostFreeze,
        /// <summary>Buz Kalbi: donan düşman çözülürken bu kadar hasar alır.</summary>
        FocusThawDamage,
        /// <summary>Takım: donan her düşman bu kadar geçici kalkan puanı.</summary>
        SetFrozenWard,
        /// <summary>Kan Asası: büyü hasarının bu oranı can olarak döner.</summary>
        StaffLifesteal,
        /// <summary>Kan Kadehi: canın yarının altındayken büyüler bu oranda güçlü.</summary>
        FocusLowHealthPower,
        /// <summary>Takım: büyüyle öldürdüğün her düşman bu kadar can.</summary>
        SetKillHeal,
        /// <summary>Kemik Asa: büyüyle ölen düşmandan bu olasılıkla ruh çıkar, en yakın düşmana uçar.</summary>
        StaffSoulChance,
        /// <summary>Kafatası: ruhun ek hasarı.</summary>
        FocusSoulDamage,
        /// <summary>Takım: her ruh bu kadar can verir.</summary>
        SetSoulHeal,
        /// <summary>Hiçlik Asası: her bu kadarıncı element büyüsü değdiği yerde girdap açar.</summary>
        StaffVortexEvery,
        /// <summary>Hiçlik Küresi: girdabın içindekilere saniyede bu kadar hasar.</summary>
        FocusVortexDamage,
        /// <summary>Takım: girdap kapanırken içindekilere bu kadar hasar.</summary>
        SetVortexBurst,
        /// <summary>Kadim Asa: element çubuğuna bu kadar ek yuva.</summary>
        StaffBarSlots,
        /// <summary>Kadim Asa: dolu çubukla atış bu oranda güçlü.</summary>
        StaffFullBarDamage,
        /// <summary>Kadim Tomar: 1 ise üçlü türetme açık (Simya gibi).</summary>
        FocusTripleDerive,
        /// <summary>Kadim Tomar: üçlü elementli büyüler bu oranda güçlü.</summary>
        FocusTripleDamage,
        /// <summary>Takım: dolu çubukla atışın beklemesi bu oranda kısa.</summary>
        SetFullBarHaste,
    }

    /// <summary>Bir etkinin değeri (StatModifier gibi; tier eklemeleri temel değere toplanır).</summary>
    [Serializable]
    public struct EquipmentEffectValue
    {
        public EquipmentEffect effect;
        public float value;

        public EquipmentEffectValue(EquipmentEffect effect, float value)
        {
            this.effect = effect;
            this.value = value;
        }

        /// <summary>Takım bonusu mu (kılıç ve kalkan aynı takımdansa; giysilerde giysi takımı tamsa geçerli)?</summary>
        public static bool IsSetBonus(EquipmentEffect effect) =>
            effect.ToString().StartsWith("Set", StringComparison.Ordinal) || IsWearSetBonus(effect);

        /// <summary>Giysi takımı bonusu mu ("WearSet...")?</summary>
        public static bool IsWearSetBonus(EquipmentEffect effect) =>
            effect.ToString().StartsWith("WearSet", StringComparison.Ordinal);
    }
}
