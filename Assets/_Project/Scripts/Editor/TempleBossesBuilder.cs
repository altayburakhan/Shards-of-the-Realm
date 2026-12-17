using ShardsOfTheRealm.Gameplay.Enemies;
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
        public const int StoneWardenMaxHealth = 900;

        public const string SerpentMotherId = "SerpentMother";
        public const string SerpentMotherFolder = "SerpentMother";
        public const string SerpentMotherPrefix = "serpent_mother";
        public const string SerpentMotherName = "Yılan Ana";
        public const int SerpentMotherMaxHealth = 1350;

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

            DungeonSceneBuilder.BindBossDefinition(boss, SerpentMotherId);
            return SandboxSceneBuilder.SavePrefab(boss, PrefabPath(root, SerpentMotherId));
        }

        private static Sprite[] Frames(string folder, string prefix, string anim) =>
            SandboxSceneBuilder.EnemyFrames(folder, prefix, anim);
    }
}
