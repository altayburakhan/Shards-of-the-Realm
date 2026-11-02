namespace ShardsOfTheRealm.Core.Audio
{
    /// <summary>
    /// Oyundaki ses olayları. Her biri Assets/_Project/Audio/Sfx altında aynı adlı bir klasör; klasördeki klipler o olayda
    /// rastgele çalınır. Sıra kaydedilmiş varlıklarda sayı olarak durur: yeni olay hep sona eklenir.
    /// </summary>
    public enum SfxId
    {
        None,

        // Dövüş
        SwordSwing,
        SwordHit,
        Block,
        ShieldBash,
        EnemySwing,
        ArrowShoot,
        ArrowImpact,
        EnemyHurt,
        EnemyDeath,

        // Oyuncu
        PlayerHurt,
        PlayerDeath,
        Dodge,
        Footstep,

        // Dünya
        ChestOpen,
        ItemPickup,
        ScrollPickup,
        ExitOpen,
        RoomTransition,
        SecretReveal,
        TrapFire,
        Breakable,
        AngelChime,

        // Elit ve boss
        Burn,
        Regen,
        BossRoar,
        BossTelegraph,
        BossSlam,
        BossWallHit,

        // Arayüz
        UiHover,
        UiClick,
        UiBack,
        UiConfirm,
        UiError,
        Purchase,
        UpgradeChosen,
        Victory,

        // Düşman türlerinin kendi sesleri (EnemyDefinition.hurtSound / deathSound)
        GoblinHurt,
        GoblinDeath,

        // Kırılabilir eşyalar (fıçı Breakable)
        PotBreak,

        // Çukura düşüş rüzgârı
        PitFall,

        // İskelet: zombi inlemesi ve kemik takırtısı (EnemyDefinition.hurtSound / deathSound)
        SkeletonHurt,
        SkeletonDeath,

        // Buz Kılıcı'nın Z yeteneği: buz dalgası
        IceWave,

        // Sarmaşık takımı: Z'nin sarmaşığı ve sabitlenen düşmana sarılan kökler
        VineLash,
        Root,

        // Magma takımı: Z'nin magma püskürtmesi ve R'nin alev halkası
        MagmaSpray,
        FireAura,

        // Hiçlik takımı: yarık (ve kalkanın çekişi), Z'nin ışınlanması
        VoidRift,
        VoidStep,

        // Elf Kılıcı'nın Z atılması
        ElfDash,

        // Şimşek takımı: zincirleme yıldırım, düşen yıldırım, Z fırtınası
        LightningChain,
        LightningStrike,
        StormSurge,

        // Kan Kılıcı'nın Z kan dalgası
        BloodWave,

        // Kemik takımı: iskelet yoldaş çağırma
        SkeletonSummon,

        // Yıldız takımı: yıldız patlaması ve Z yıldız düşüşü
        StarBurst,
        StarFall,

        // Pirinç takımı: yankı / karşı saldırının ses hasarı ve Z ses dalgası
        Echo,
        SoundWave,

        // Deniz Kılıcı'nın Z su jeti
        WaterJet,

        // Kor Kılıcı'nın köz patlaması
        EmberBurst,

        // Kadim takımı: enerjinin harcanması (güçlendirilmiş saldırı, sıfırlanan hasar)
        AncientPower,

        // Hayalet takımı: duvar geçişi (Z), hayalet atılması ve dönüşü (R)
        Ghost,

        // Cüce takımı: kılıçla yer vuruşu (Z), kalkanla yer vuruşu (R)
        DwarfSlam,
        ShieldSlam,

        // Şövalye takımı: hücumun başlaması (Z)
        KnightCharge,

        // Lanetli Kılıç: ruh çalma (Ruh Laneti birikir)
        SoulSteal,

        // Anka takımı: Anka (Z), alev ve ölüm patlaması, diriliş, kül yansıması (R)
        PhoenixBolt,
        PhoenixBlast,
        PhoenixRebirth,
        AshReflect,

        // Ametist Kalkanı: güç küresinin alınması
        PowerOrb,

        // Büyü takımı: büyü dalgası (Z) ve ikinci dalga
        ArcaneWave,
        ArcaneEcho,

        // Deli Asker'in sesi (tek seslendirmen): saldırı hazırlığında hırıltı, vuruşta bağırış, hücumda savaş çığlığı,
        // öfkelenince çığlık, hasar alınca inleme, duvara çarpınca sendeleme, ölüm çığlığı
        MadSoldierGrunt,
        MadSoldierShout,
        MadSoldierBattleCry,
        MadSoldierRage,
        MadSoldierHurt,
        MadSoldierStagger,
        MadSoldierDeath,

        // Giriş hikâyesi: kristalin parçalanması (buz kırılması; derin vuruş BossSlam ile birlikte çalınır) ve yazının
        // harf harf akarken çıkan 8-bit bip (Tools/audio/text_blip.py)
        CrystalShatter,
        StoryType,

        // Lanetli Şövalye: zırh ve miğfer içinden boğuk inleme; ağır kılıç savurması (metalik çınlama), kılıcın hayalet
        // yankısı, hayalet yansımaların geçişi, düşen hayalet kılıç, ruh zincirinin oyuncuyu yakalaması, öfke ve ölüm
        KnightSwing,
        KnightEcho,
        KnightPhantom,
        KnightBlade,
        KnightChain,
        KnightHurt,
        KnightRage,
        KnightDeath,
    }
}
