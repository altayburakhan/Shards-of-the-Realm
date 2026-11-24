using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Ses kütüphanesi: Assets/_Project/Audio/Sfx altındaki her klasör bir SfxId (adı aynı), içindeki klipler o olayın
    /// çeşitleri. Kurulurken her olayın kliplerinin ortalama gürlüğü ölçülüp eşitlenir, sonra Tuning tablosundaki
    /// çarpanla olaylar birbirine göre ayarlanır (adım sesi kısık, boss kükremesi gür). Sesler CC0 (CREDITS.txt).
    /// </summary>
    public static class AudioBuilder
    {
        public const string SfxFolder = "Assets/_Project/Audio/Sfx";
        public const string LibraryPath = "Assets/_Project/Data/Audio/SfxLibrary.asset";
        /// <summary>Ana menü müziği: Matthew Pablo, "Soliloquy" (CC-BY 3.0, Audio/Music/CREDITS.txt).</summary>
        public const string MenuMusicPath = "Assets/_Project/Audio/Music/soliloquy.mp3";
        /// <summary>Müzik efektlerin altında kalsın.</summary>
        public const float MenuMusicVolume = 0.5f;
        /// <summary>
        /// Zindan müzikleri (Audio/Music/CREDITS.txt): keşif (Hitctrl, "RPG Ambience - Dungeon", CC-BY 3.0, orkestral),
        /// altında ortam katmanı (Paul Wortmann, "Dark Cavern Ambient" 2, CC0) ve boss (Emma_MA, "Determined Pursuit", CC0).
        /// </summary>
        public const string DungeonMusicPath = "Assets/_Project/Audio/Music/rpg_ambience_dungeon.ogg";
        public const string DungeonAmbiencePath = "Assets/_Project/Audio/Music/dark_cavern_ambient.ogg";
        public const string BossMusicPath = "Assets/_Project/Audio/Music/determined_pursuit.wav";
        public const float DungeonMusicVolume = 0.45f;

        /// <summary>Eşitlenmiş kliplerin hedef gürlüğü (RMS).</summary>
        private const float TargetRms = 0.1f;

        private struct Tune
        {
            public float Volume;
            public float Pitch;
            public float Jitter;
            public float Interval;

            public Tune(float volume, float pitch = 1f, float jitter = 0.08f, float interval = 0.04f)
            {
                Volume = volume;
                Pitch = pitch;
                Jitter = jitter;
                Interval = interval;
            }
        }

        /// <summary>Olayların birbirine göre ayarı; tabloda olmayan olay Tune(0.8).</summary>
        private static readonly Dictionary<SfxId, Tune> Tuning = new Dictionary<SfxId, Tune>
        {
            { SfxId.SwordSwing, new Tune(0.55f, 1.05f) },
            { SfxId.SwordHit, new Tune(0.85f) },
            { SfxId.Block, new Tune(0.8f) },
            { SfxId.EnemySwing, new Tune(0.45f, 0.85f) },
            { SfxId.ArrowShoot, new Tune(0.4f, 1.6f, 0.1f) },
            { SfxId.ArrowImpact, new Tune(0.5f) },
            { SfxId.EnemyHurt, new Tune(0.5f, 1f, 0.12f, 0.06f) },
            { SfxId.EnemyDeath, new Tune(0.7f, 1f, 0.1f) },
            { SfxId.PlayerHurt, new Tune(0.85f) },
            { SfxId.PlayerDeath, new Tune(0.9f, 0.9f, 0f) },
            { SfxId.Dodge, new Tune(0.6f, 1.1f) },
            { SfxId.Footstep, new Tune(0.25f, 1f, 0.1f, 0.15f) },
            { SfxId.Burn, new Tune(0.35f, 1f, 0.1f, 0.25f) },
            { SfxId.Regen, new Tune(0.35f, 1.1f, 0.1f, 0.25f) },
            { SfxId.BossRoar, new Tune(1f, 0.85f, 0.05f, 0.5f) },
            { SfxId.BossTelegraph, new Tune(0.8f, 0.8f, 0.05f, 0.3f) },
            { SfxId.BossSlam, new Tune(1f, 0.8f) },
            { SfxId.BossWallHit, new Tune(0.9f, 0.8f) },
            // Deli Asker: aynı adamın sesi duyulsun diye perde az oynar; inleme her vuruşta değil.
            { SfxId.MadSoldierGrunt, new Tune(0.7f, 0.95f, 0.04f, 0.3f) },
            { SfxId.MadSoldierShout, new Tune(0.85f, 0.95f, 0.04f, 0.3f) },
            { SfxId.MadSoldierBattleCry, new Tune(0.95f, 0.95f, 0.03f, 0.5f) },
            { SfxId.MadSoldierRage, new Tune(1f, 0.92f, 0f, 1f) },
            { SfxId.MadSoldierHurt, new Tune(0.55f, 0.95f, 0.05f, 1.2f) },
            { SfxId.MadSoldierStagger, new Tune(0.85f, 0.95f, 0.03f, 0.5f) },
            { SfxId.MadSoldierDeath, new Tune(1f, 0.95f, 0f, 1f) },
            { SfxId.IceWave, new Tune(0.75f) },
            { SfxId.VineLash, new Tune(0.7f) },
            { SfxId.Root, new Tune(0.5f, 1f, 0.1f, 0.15f) },
            { SfxId.MagmaSpray, new Tune(0.75f) },
            { SfxId.FireAura, new Tune(0.7f) },
            { SfxId.VoidRift, new Tune(0.7f) },
            { SfxId.VoidStep, new Tune(0.7f) },
            { SfxId.ElfDash, new Tune(0.7f) },
            { SfxId.LightningChain, new Tune(0.55f, 1f, 0.1f, 0.08f) },
            { SfxId.LightningStrike, new Tune(0.7f, 1f, 0.1f, 0.08f) },
            { SfxId.StormSurge, new Tune(0.7f) },
            { SfxId.BloodWave, new Tune(0.75f) },
            { SfxId.SkeletonSummon, new Tune(0.7f) },
            { SfxId.StarBurst, new Tune(0.6f) },
            { SfxId.StarFall, new Tune(0.8f) },
            { SfxId.Echo, new Tune(0.5f, 1f, 0.1f, 0.08f) },
            { SfxId.SoundWave, new Tune(0.8f) },
            { SfxId.WaterJet, new Tune(0.75f) },
            { SfxId.EmberBurst, new Tune(0.85f, 1.1f) },
            { SfxId.AncientPower, new Tune(0.55f) },
            { SfxId.Ghost, new Tune(0.6f) },
            { SfxId.DwarfSlam, new Tune(0.8f) },
            { SfxId.ShieldSlam, new Tune(0.75f) },
            { SfxId.KnightCharge, new Tune(0.7f) },
            { SfxId.SoulSteal, new Tune(0.45f) },
            { SfxId.PhoenixBolt, new Tune(0.7f) },
            { SfxId.PhoenixBlast, new Tune(0.75f) },
            { SfxId.PhoenixRebirth, new Tune(0.8f) },
            { SfxId.AshReflect, new Tune(0.6f) },
            { SfxId.PowerOrb, new Tune(0.6f, 1.1f) },
            { SfxId.ArcaneWave, new Tune(0.65f) },
            { SfxId.ArcaneEcho, new Tune(0.5f) },
            // Lanetli Şövalye (Tools/audio/knight_voice.py): inleme seyrek çalınır (her vuruşta değil), kılıç ağır ve gür;
            // yankı ve kılıç yağmuru sık tekrarlandığı için kısık.
            { SfxId.KnightSwing, new Tune(0.8f, 1f, 0.06f, 0.1f) },
            { SfxId.KnightHurt, new Tune(0.6f, 1f, 0.05f, 0.5f) },
            { SfxId.KnightEcho, new Tune(0.55f, 1f, 0.06f, 0.1f) },
            { SfxId.KnightPhantom, new Tune(0.6f, 1f, 0.05f, 0.1f) },
            { SfxId.KnightBlade, new Tune(0.5f, 1f, 0.1f, 0.08f) },
            { SfxId.KnightChain, new Tune(0.75f, 1f, 0.05f, 0.2f) },
            { SfxId.KnightRage, new Tune(1f, 1f, 0f, 1f) },
            { SfxId.KnightDeath, new Tune(1f, 1f, 0f, 1f) },
            // Hikâye: kristal gür; yazı bipi kısık, perdesi hafif oynar, harf aralığından sık çalınabilir.
            { SfxId.CrystalShatter, new Tune(1f, 0.9f, 0.04f, 0.2f) },
            { SfxId.StoryType, new Tune(0.22f, 1f, 0.06f, 0.02f) },
            // Arayüz sesleri hep aynı tınlasın: tek klip, perde oynamaz.
            { SfxId.UiHover, new Tune(0.3f, 1f, 0f, 0.05f) },
            { SfxId.UiClick, new Tune(0.6f, 1f, 0f) },
            { SfxId.UiBack, new Tune(0.6f, 1f, 0f) },
            // Goblin sesleri (Little Robot Sound Factory, spookymodem; CC-BY): kısa kırpıldı, inleme orta, ölüm biraz gür.
            { SfxId.GoblinHurt, new Tune(0.4f, 1f, 0.1f, 0.1f) },
            { SfxId.GoblinDeath, new Tune(0.55f, 1f, 0.06f) },
            // İskelet: kısa inleme + takırtı; ölümde uzun inleme, kemik kırılması ve dağılan kemikler.
            { SfxId.SkeletonHurt, new Tune(0.45f, 1f, 0.1f, 0.1f) },
            { SfxId.SkeletonDeath, new Tune(0.6f, 1f, 0.06f) },
            { SfxId.Breakable, new Tune(0.7f, 1f, 0.1f) },
            { SfxId.PotBreak, new Tune(0.6f, 0.9f, 0.1f) },
            // Kılıç savurmasının yavaşlatılmışı: aşağı doğru uzayan bir rüzgâr.
            { SfxId.PitFall, new Tune(0.7f, 0.5f, 0.04f, 0.2f) },
            { SfxId.UiConfirm, new Tune(0.7f, 1f, 0f) },
            { SfxId.UiError, new Tune(0.6f, 1f, 0f) },
            { SfxId.Victory, new Tune(0.8f, 1f, 0f) },
        };

        /// <summary>Klasörlerden kütüphaneyi kurar ya da günceller.</summary>
        public static SfxLibrary GetOrCreateLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
            if (library == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
                library = ScriptableObject.CreateInstance<SfxLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.entries.Clear();
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                if (id == SfxId.None)
                    continue;
                var clips = LoadClips(id);
                if (clips.Length == 0)
                    continue;
                var tune = Tuning.TryGetValue(id, out var t) ? t : new Tune(0.8f);
                library.entries.Add(new SfxLibrary.Entry
                {
                    id = id,
                    clips = clips,
                    volume = Mathf.Clamp01(Loudness(clips) * tune.Volume),
                    pitch = tune.Pitch,
                    pitchJitter = tune.Jitter,
                    minInterval = tune.Interval,
                });
            }
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        public static AudioClip[] LoadClips(SfxId id)
        {
            var folder = $"{SfxFolder}/{id}";
            if (!AssetDatabase.IsValidFolder(folder))
                return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(c => c != null)
                .ToArray();
        }

        /// <summary>Kliplerin ortalama gürlüğünü hedefe getiren çarpan (ölçülemezse 1).</summary>
        private static float Loudness(AudioClip[] clips)
        {
            var total = 0f;
            var measured = 0;
            foreach (var clip in clips)
            {
                var rms = Rms(clip);
                if (rms <= 0f)
                    continue;
                total += rms;
                measured++;
            }
            return measured == 0 ? 1f : Mathf.Clamp(TargetRms / (total / measured), 0.1f, 1f);
        }

        /// <summary>Klibin sesli kısmının gürlüğü (sessiz baş/son sayılmaz).</summary>
        private static float Rms(AudioClip clip)
        {
            if (clip.loadType == AudioClipLoadType.Streaming || !clip.LoadAudioData())
                return 0f;
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0))
                return 0f;
            var sum = 0.0;
            var count = 0;
            foreach (var sample in data)
            {
                if (Mathf.Abs(sample) < 0.01f)
                    continue;
                sum += sample * sample;
                count++;
            }
            return count == 0 ? 0f : Mathf.Sqrt((float)(sum / count));
        }

        /// <summary>Sahneye ses çalıcısını ve arayüz düğmelerinin seslerini ekler.</summary>
        public static SfxPlayer AddPlayer()
        {
            var player = new GameObject("Sfx").AddComponent<SfxPlayer>();
            player.Configure(GetOrCreateLibrary());
            player.gameObject.AddComponent<UiSfx>();
            // Kulak kameraya sahnede kurulurken eklenir (Start'taki yedek eklemeye kalmasın).
            player.EnsureListener();
            return player;
        }

        /// <summary>Sahneye arka plan müziği ekler; uzun klip diye bellekte açılmadan akıtılarak çalınsın.</summary>
        public static MenuMusic AddMusic(string clipPath, float volume = MenuMusicVolume)
        {
            var music = new GameObject("Music").AddComponent<MenuMusic>();
            music.Configure(LoadMusic(clipPath), volume);
            return music;
        }

        /// <summary>Zindan müziği: keşif, ortam ve boss (run yoksa yalnızca keşif ve ortam; Sandbox).</summary>
        public static DungeonMusic AddDungeonMusic(DungeonRun run, Health player)
        {
            var music = new GameObject("Music").AddComponent<DungeonMusic>();
            music.Configure(LoadMusic(DungeonMusicPath), LoadMusic(DungeonAmbiencePath), LoadMusic(BossMusicPath),
                DungeonMusicVolume, run, player);
            return music;
        }

        /// <summary>
        /// Müzik klibi: uzun olduğu için bellekte açılmadan akıtılarak çalınır, sıkıştırılır (WAV kaynak da Vorbis olur).
        /// </summary>
        public static AudioClip LoadMusic(string clipPath)
        {
            if (AssetImporter.GetAtPath(clipPath) is AudioImporter importer)
            {
                var settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.Streaming || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.loadType = AudioClipLoadType.Streaming;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.6f;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        }
    }
}
