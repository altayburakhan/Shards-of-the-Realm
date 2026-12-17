using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Yosunlu Tapınak bossları (SHA-276..278): BossController kalıplarıyla, kendi PixelLab kareleri ve değerleri.
    /// Efektler zindan bosslarınınkilerden (şok dalgası, yer sarsıntısı, sersemleme yıldızları).
    /// Değerler Data/Bosses/&lt;ad&gt;.asset'te (yoksa buradaki varsayılanlarla kurulur).
    /// </summary>
    public static class TempleBossesBuilder
    {
        public const string StoneWardenId = "StoneWarden";
        public const string StoneWardenFolder = "StoneWarden";
        public const string StoneWardenPrefix = "stone_warden";
        public const string StoneWardenName = "Taş Bekçi";
        public const int StoneWardenMaxHealth = 1150;

        public const string SerpentMotherId = "SerpentMother";
        public const string SerpentMotherFolder = "SerpentMother";
        public const string SerpentMotherPrefix = "serpent_mother";
        public const string SerpentMotherName = "Yılan Ana";
        public const int SerpentMotherMaxHealth = 1700;

        public const string RootKingId = "RootKing";
        public const string RootKingFolder = "RootKing";
        public const string RootKingPrefix = "root_king";
        public const string RootKingName = "Kök Kral";
        public const int RootKingMaxHealth = 2850;

        public static string PrefabPath(string root, string id) => $"{root}/Prefabs/Enemies/{id}.prefab";

        /// <summary>
        /// Taş Bekçi (bölgenin 1. ara bossu, 4. bölümden sonra): canlanan dev tapınak heykeli. Menzildeyse yeşim teberini
        /// savurur; arada rastgele özel saldırı: çevresine yere vuruş (şok dalgası), önündeki sütun boyunca ilerleyen yer
        /// sarsıntısı, duvara kadar hücum. Hücumdan sonra sersemler. Öfkesi yok; taş gövdesi geri tepmeden etkilenmez.
        /// </summary>
        public static GameObject CreateStoneWarden(string root)
        {
            var tuning = new BossTuning
            {
                slashIsBasic = true,
                slashReach = 2.6f,
                slashTelegraph = 0.75f,
                basicRecoverSeconds = 0.7f,
                specials = new[] { BossAttack.Slam, BossAttack.Stomp, BossAttack.Charge },
                randomOrder = true,
                specialCooldown = 3.5f,
                recoverSeconds = 1.6f,
                slamReach = 3.5f,
                slamTelegraph = 1f,
                stompTelegraph = 1.3f,
                stompWaves = 3,
                stompWaveSeconds = 0.6f,
                stompLength = 8f,
                stompWidth = 2.6f,
                stompWaveSpeed = DungeonSceneBuilder.MinotaurStompWaveSpeed,
                chargeTelegraph = 0.8f,
                chargeMaxSeconds = 4f,
                stunOnWall = false,
                chargeStunSeconds = 2.5f,
                maxChaseSeconds = 0f,
                enragedTimeScale = 1f,
            };
            var feet = new Vector2(0f, -0.6f);
            var boss = DungeonSceneBuilder.CreateDirectionalBoss(StoneWardenId, StoneWardenFolder, StoneWardenPrefix,
                StoneWardenName, StoneWardenMaxHealth, 70f, feet, tuning);
            var controller = boss.GetComponent<BossController>();
            controller.ConfigureCombat(2.2f, 36, 45, 45);
            controller.ConfigureAbilities(0, 28, 2f, 1f, true);

            var animations = boss.GetComponent<BossAnimationDriver>();
            // Teber savurma (8 kare): 0-4 kaldırıp geri çeker (uyarı boyunca 4. karede bekler), 5. karede savurur.
            animations.Configure(Frames(StoneWardenFolder, StoneWardenPrefix, "attack"), 4, 5);
            // Yere vuruş ve sarsıntı aynı klip: teberi iki eliyle kaldırıp yere çakar.
            animations.ConfigureSlam(Frames(StoneWardenFolder, StoneWardenPrefix, "slam"), 4, 5);
            animations.ConfigureCharge(Frames(StoneWardenFolder, StoneWardenPrefix, "charge"));
            animations.ConfigureStun(Frames(StoneWardenFolder, StoneWardenPrefix, "stun"));

            var effects = boss.GetComponent<BossEffects>();
            effects.ConfigureSlam(DungeonSceneBuilder.MadSoldierEffectFrames("slam_behind"),
                DungeonSceneBuilder.MadSoldierEffectFrames("slam_front"),
                tuning.slamReach * 2f * PixelArtTextureImporter.CharacterPixelsPerUnit / DungeonSceneBuilder.SlamEffectRingPixels);
            effects.ConfigureStomp(DungeonSceneBuilder.EffectFrames(DungeonSceneBuilder.MinotaurFolder, "stomp_wave"),
                tuning.stompWidth * PixelArtTextureImporter.CharacterPixelsPerUnit / DungeonSceneBuilder.StompBurstPixels);
            effects.ConfigureStun(DungeonSceneBuilder.MadSoldierEffectFrames("stunstars_behind"),
                DungeonSceneBuilder.MadSoldierEffectFrames("stunstars_front"));
            effects.ConfigureShake(DungeonSceneBuilder.MinotaurAxeShake, DungeonSceneBuilder.MinotaurStompShake);

            AddTechnique(boss, BossTechniqueKind.PetrifyGaze, 9f);
            DungeonSceneBuilder.BindBossDefinition(boss, StoneWardenId);
            return SandboxSceneBuilder.SavePrefab(boss, PrefabPath(root, StoneWardenId));
        }

        /// <summary>
        /// Yılan Ana (bölgenin 2. ara bossu, 8. bölümden sonra): kobra başlıklı yılan kraliçe, iki kavisli kılıç.
        /// Menzildeyse çapraz ikili savurma (iki vuruş); arada rastgele özel saldırı: kılıç kasırgası gibi dönerek
        /// kovalama ya da kobra gibi atılan hücum. İkisinden sonra da sersemler. Öfkesi yok.
        /// </summary>
        public static GameObject CreateSerpentMother(string root)
        {
            var tuning = new BossTuning
            {
                slashIsBasic = true,
                slashReach = 2.4f,
                slashTelegraph = 0.6f,
                basicComboHits = 2,
                basicRecoverSeconds = 0.6f,
                specials = new[] { BossAttack.Spin, BossAttack.Charge },
                randomOrder = true,
                specialCooldown = 3f,
                recoverSeconds = 1.5f,
                spinTelegraph = 1.2f,
                spinSeconds = 3.5f,
                spinTickSeconds = 0.45f,
                spinRadius = 2.3f,
                spinStunSeconds = 2f,
                chargeTelegraph = 0.6f,
                chargeMaxSeconds = 4f,
                stunOnWall = false,
                chargeStunSeconds = 2f,
                maxChaseSeconds = 0f,
                enragedTimeScale = 1f,
            };
            var feet = new Vector2(0f, -0.6f);
            var boss = DungeonSceneBuilder.CreateDirectionalBoss(SerpentMotherId, SerpentMotherFolder, SerpentMotherPrefix,
                SerpentMotherName, SerpentMotherMaxHealth, 55f, feet, tuning);
            var controller = boss.GetComponent<BossController>();
            controller.ConfigureCombat(3f, 28, 0, 50);
            controller.ConfigureAbilities(24, 0, 0f, 1f, true);

            var animations = boss.GetComponent<BossAnimationDriver>();
            // Çapraz savurma (8 kare): 0-4 kılıçları kaldırır (uyarı boyunca 4. karede bekler), 5. karede keser.
            animations.Configure(Frames(SerpentMotherFolder, SerpentMotherPrefix, "attack"), 4, 5);
            animations.ConfigureCharge(Frames(SerpentMotherFolder, SerpentMotherPrefix, "charge"));
            animations.ConfigureSpin(Frames(SerpentMotherFolder, SerpentMotherPrefix, "spin"));
            animations.ConfigureStun(Frames(SerpentMotherFolder, SerpentMotherPrefix, "stun"));

            var effects = boss.GetComponent<BossEffects>();
            effects.ConfigureSpin(DungeonSceneBuilder.EffectFrames(DungeonSceneBuilder.MinotaurFolder, "spin_behind"),
                DungeonSceneBuilder.EffectFrames(DungeonSceneBuilder.MinotaurFolder, "spin_front"));
            effects.ConfigureStun(DungeonSceneBuilder.MadSoldierEffectFrames("stunstars_behind"),
                DungeonSceneBuilder.MadSoldierEffectFrames("stunstars_front"));
            effects.ConfigureShake(DungeonSceneBuilder.MinotaurAxeShake * 0.6f, 0f);

            AddTechnique(boss, BossTechniqueKind.VenomSpit, 8f);
            DungeonSceneBuilder.BindBossDefinition(boss, SerpentMotherId);
            return SandboxSceneBuilder.SavePrefab(boss, PrefabPath(root, SerpentMotherId));
        }

        /// <summary>
        /// Kök Kral (bölgenin son bossu): tapınağı saran köklerin kralı. Menzildeyse pençesiyle savurur; arada rastgele özel
        /// saldırı: Diken Yağmuru (oyuncunun durduğu yerler sırayla mühürlenir, tavandan dikenli kök mızrakları düşer,
        /// değen süreli lanet alır), Sarmaşık Kementi (fırlattığı sarmaşık değerse oyuncuyu bir süre kendine bağlar),
        /// iki yumruğuyla yere vuruş (şok dalgası). Lanetli Şövalye'nin kalıpları; kalkanı yok. Öfkede daha hızlı ve
        /// daha çok diken.
        /// </summary>
        public static GameObject CreateRootKing(string root)
        {
            var tuning = new BossTuning
            {
                slashIsBasic = true,
                slashReach = 2.6f,
                slashTelegraph = 0.65f,
                basicComboHits = 1,
                enragedComboHits = 1,
                basicRecoverSeconds = 1f,
                specials = new[] { BossAttack.BladeRain, BossAttack.SoulChain, BossAttack.Slam },
                randomOrder = true,
                specialCooldown = 3.5f,
                recoverSeconds = 1f,
                slamReach = 3.5f,
                slamTelegraph = 1f,
                bladeRainTelegraph = 0.6f,
                chainTelegraph = 0.8f,
                chainReach = 8f,
                throwShieldOnEnrage = false,
                stunOnWall = false,
                maxChaseSeconds = 0f,
                enragedTimeScale = 1f,
            };
            var feet = new Vector2(0f, -0.6f);
            var boss = DungeonSceneBuilder.CreateDirectionalBoss(RootKingId, RootKingFolder, RootKingPrefix,
                RootKingName, RootKingMaxHealth, 70f, feet, tuning);
            var controller = boss.GetComponent<BossController>();
            controller.ConfigureCombat(2.6f, 34, 45, 0);
            controller.ConfigureKnight(RootKingValues(), null);
            controller.ConfigureKnightVfx(RootKingVfx());

            var animations = boss.GetComponent<BossAnimationDriver>();
            // Pençe savurma (8 kare): 0-5 kolunu geri çeker (uyarı boyunca 5. karede bekler), 6. karede savurur.
            animations.Configure(Frames(RootKingFolder, RootKingPrefix, "attack"), 5, 6);
            // İki yumrukla yere vuruş: 0-5 kollarını kaldırır, 6. karede yere iner.
            animations.ConfigureSlam(Frames(RootKingFolder, RootKingPrefix, "slam"), 5, 6);
            // Diken Yağmuru: kollarını açıp tacını parlatır; Sarmaşık Kementi: sarmaşığı kement gibi fırlatır.
            animations.ConfigureClip(BossAttack.BladeRain, Frames(RootKingFolder, RootKingPrefix, "cast"), 3, 4);
            animations.ConfigureClip(BossAttack.SoulChain, Frames(RootKingFolder, RootKingPrefix, "throw"), 3, 5);

            var effects = boss.GetComponent<BossEffects>();
            effects.ConfigureSlam(DungeonSceneBuilder.MadSoldierEffectFrames("slam_behind"),
                DungeonSceneBuilder.MadSoldierEffectFrames("slam_front"),
                tuning.slamReach * 2f * PixelArtTextureImporter.CharacterPixelsPerUnit / DungeonSceneBuilder.SlamEffectRingPixels);
            effects.ConfigureShake(DungeonSceneBuilder.MinotaurAxeShake, DungeonSceneBuilder.MinotaurStompShake);
            // Öfke: nabız, büyüme, parıltı, ışık ve buhar.
            boss.AddComponent<BossRage>().Configure(boss.transform.Find("Sprite").GetComponent<SpriteRenderer>(),
                LightingBuilder.UnlitMaterial(), feet);

            AddTechnique(boss, BossTechniqueKind.CreepingRoots, 10f);
            DungeonSceneBuilder.BindBossDefinition(boss, RootKingId);
            return SandboxSceneBuilder.SavePrefab(boss, PrefabPath(root, RootKingId));
        }

        /// <summary>Bölgeye özgü saldırı (SHA-283; BossTechnique), kendi bekleme süresiyle.</summary>
        public static void AddTechnique(GameObject boss, BossTechniqueKind kind, float cooldown)
        {
            if (!boss.TryGetComponent(out BossTechnique technique))
                technique = boss.AddComponent<BossTechnique>();
            technique.Configure(kind, cooldown, SandboxSceneBuilder.EffectFrames("GhostPuff", "ghostpuff"),
                LightingBuilder.UnlitMaterial());
        }

        /// <summary>Kök Kral'ın değerleri (Lanetli Şövalye kalıbı; yankı, hayalet ve kalkan yok).</summary>
        public static KnightTuning RootKingValues() => new KnightTuning
        {
            frontShield = false,
            enragedSpeedMultiplier = 1.2f,
            echoCount = 0,
            enragedEchoCount = 0,
            phantomCount = 0,
            enragedPhantomCount = 0,
            bladeCount = 7,
            enragedBladeCount = 10,
            bladeInterval = 0.32f,
            bladeFallDelay = 0.8f,
            bladeRadius = 0.85f,
            bladeDamage = 24,
            hexSeconds = 4f,
            hexBonus = 0.2f,
            chainSpeed = 11f,
            chainLength = 3f,
            chainSeconds = 3f,
            chainYankDamage = 6,
            throwDistance = 7f,
            throwSpeed = 12f,
        };

        /// <summary>
        /// Kök Kral'ın efektleri (Tools/enemy_art/root_king_vfx.py; Enemies/RootKing/Effects): yeşil mühür, zincir ucu ve
        /// lanet; dikenli kök mızrağı, sarmaşık halkası; mızrak yere saplanınca kök patlaması (Kök Kılıcı'nın efekti).
        /// </summary>
        public static KnightVfx RootKingVfx() => new KnightVfx
        {
            bladeSigil = DungeonSceneBuilder.EffectFrames(RootKingFolder, "blade_sigil"),
            bladeImpact = SandboxSceneBuilder.EffectFrames("RootVines", "rootvines"),
            chainHead = DungeonSceneBuilder.EffectFrames(RootKingFolder, "chain_head"),
            hexSkulls = DungeonSceneBuilder.EffectFrames(RootKingFolder, "hex_skulls"),
            ghostBlade = AssetDatabase.LoadAssetAtPath<Sprite>(
                $"{SandboxSceneBuilder.EnemyFramesFolder}{RootKingFolder}/Effects/root_spear.png"),
            chainLink = AssetDatabase.LoadAssetAtPath<Sprite>(
                $"{SandboxSceneBuilder.EnemyFramesFolder}{RootKingFolder}/Effects/vine_link.png"),
            material = LightingBuilder.UnlitMaterial(),
            silhouette = LightingBuilder.SilhouetteMaterial(),
        };

        private static Sprite[] Frames(string folder, string prefix, string anim) =>
            SandboxSceneBuilder.EnemyFrames(folder, prefix, anim);
    }
}
