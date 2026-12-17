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

        private static Sprite[] Frames(string folder, string prefix, string anim) =>
            SandboxSceneBuilder.EnemyFrames(folder, prefix, anim);
    }
}
