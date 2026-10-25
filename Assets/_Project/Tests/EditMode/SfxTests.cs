using NUnit.Framework;
using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.EditorTools;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using ShardsOfTheRealm.Gameplay.Player;
using ShardsOfTheRealm.UI;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class SfxTests
    {
        [Test]
        public void PickClip_NeverRepeatsTheLastOne_AndCoversAll()
        {
            Assert.AreEqual(0, SfxPlayer.PickClip(1, 0, 0.7f));
            var seen = new bool[3];
            for (var r = 0f; r < 1f; r += 0.05f)
            {
                var index = SfxPlayer.PickClip(3, 1, r);
                Assert.AreNotEqual(1, index, "Bir önceki klip tekrar çalmaz");
                seen[index] = true;
                seen[SfxPlayer.PickClip(3, -1, r)] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true }, seen);
        }

        [Test]
        public void Pan_And_DistanceVolume()
        {
            Assert.AreEqual(0f, SfxPlayer.Pan(0f, 8f));
            Assert.AreEqual(-SfxPlayer.MaxPan, SfxPlayer.Pan(-20f, 8f), 1e-4f);
            Assert.AreEqual(SfxPlayer.MaxPan * 0.5f, SfxPlayer.Pan(4f, 8f), 1e-4f);

            Assert.AreEqual(1f, SfxPlayer.DistanceVolume(0f));
            Assert.AreEqual(1f, SfxPlayer.DistanceVolume(SfxPlayer.HearRange * 0.5f));
            Assert.AreEqual(0.5f, SfxPlayer.DistanceVolume(SfxPlayer.HearRange * 1.25f), 1e-4f);
            Assert.AreEqual(0f, SfxPlayer.DistanceVolume(SfxPlayer.HearRange * 2f));
            Assert.IsTrue(SfxPlayer.CanPlay(float.NegativeInfinity, 0f, 0.1f));
            Assert.IsFalse(SfxPlayer.CanPlay(1f, 1.05f, 0.1f), "Aynı ses çok sık çalmaz");
        }

        [Test]
        public void Library_HasClipsForEverySound()
        {
            var library = AudioBuilder.GetOrCreateLibrary();
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
            {
                if (id == SfxId.None)
                    continue;
                var entry = library.Find(id);
                Assert.IsNotNull(entry, $"{id} sesi yok");
                Assert.IsNotEmpty(entry.clips, id.ToString());
                Assert.That(entry.volume, Is.InRange(0.01f, 1f), id.ToString());
            }
        }

        [Test]
        public void DamageSound_HurtAndDeath_DotTicksSilent()
        {
            Assert.AreEqual(SfxId.EnemyHurt, Health.DamageSound(Faction.Enemy, DamageKind.Hit, false));
            Assert.AreEqual(SfxId.EnemyDeath, Health.DamageSound(Faction.Enemy, DamageKind.Hit, true));
            Assert.AreEqual(SfxId.PlayerHurt, Health.DamageSound(Faction.Player, DamageKind.Hit, false));
            Assert.AreEqual(SfxId.PlayerDeath, Health.DamageSound(Faction.Player, DamageKind.Burn, true), "Yanarak ölmek de ölüm sesi");
            Assert.AreEqual(SfxId.None, Health.DamageSound(Faction.Player, DamageKind.Poison, false), "Zehir tıkı ses çıkarmaz");
            Assert.AreEqual(SfxId.Burn, Health.DamageSound(Faction.Player, DamageKind.Burn, false), "Yanma cızırdar");
        }

        [Test]
        public void Goblins_HaveGoblinVoices_OthersTheGenericOne()
        {
            foreach (var id in new[] { "Goblin", "GoblinArcher" })
            {
                var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{id}.asset");
                Assert.AreEqual(SfxId.GoblinHurt, definition.hurtSound, id);
                Assert.AreEqual(SfxId.GoblinDeath, definition.deathSound, id);
            }
            var skeleton = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Skeleton.asset");
            Assert.AreEqual(SfxId.SkeletonHurt, skeleton.hurtSound, "iskelet inler ve takırdar");
            Assert.AreEqual(SfxId.SkeletonDeath, skeleton.deathSound);
            Assert.IsTrue(SfxPlayer.IsEnemySound(SfxId.SkeletonDeath), "Düşman Sesi ayarı kısar");

            var go = new GameObject("Enemy", typeof(Health));
            try
            {
                var health = go.GetComponent<Health>();
                health.Configure(10, Faction.Enemy, 0f);
                Assert.AreEqual(SfxId.EnemyDeath, health.VoiceFor(DamageKind.Hit, true));
                health.SetVoice(SfxId.GoblinHurt, SfxId.GoblinDeath);
                Assert.AreEqual(SfxId.GoblinHurt, health.VoiceFor(DamageKind.Hit, false));
                Assert.AreEqual(SfxId.GoblinDeath, health.VoiceFor(DamageKind.Burn, true));
                Assert.AreEqual(SfxId.Burn, health.VoiceFor(DamageKind.Burn, false), "Yanma tıkı türden bağımsız");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UiSounds_AreASingleSteadyClip()
        {
            var library = AudioBuilder.GetOrCreateLibrary();
            foreach (var id in new[] { SfxId.UiHover, SfxId.UiClick, SfxId.UiBack })
            {
                Assert.AreEqual(1, library.Find(id).clips.Length, id.ToString());
                Assert.AreEqual(0f, library.Find(id).pitchJitter, id.ToString());
            }
        }

        [Test]
        public void BossAttacks_HaveTheirOwnSounds()
        {
            Assert.AreEqual(SfxId.BossSlam, BossController.AttackSound(BossAttack.Slam));
            Assert.AreEqual(SfxId.BossSlam, BossController.AttackSound(BossAttack.Stomp));
            Assert.AreEqual(SfxId.BossRoar, BossController.AttackSound(BossAttack.Charge));
            Assert.AreEqual(SfxId.EnemySwing, BossController.AttackSound(BossAttack.Slash));
        }

        [Test]
        public void Footsteps_EveryStepDistance_FirstStepComesEarly()
        {
            var travelled = PlayerMovement.StepDistance * 0.5f;
            var steps = 0;
            for (var i = 0; i < 100; i++)
            {
                if (PlayerMovement.Step(ref travelled, PlayerMovement.StepDistance * 0.11f))
                    steps++;
                if (i == 4)
                    Assert.AreEqual(1, steps, "İlk adım yarım yolda");
            }
            Assert.AreEqual(11, steps);
            Assert.IsFalse(PlayerMovement.Step(ref travelled, 0f), "Dururken adım yok");
            Assert.AreEqual(PlayerMovement.StepDistance * 0.5f, travelled, 1e-5f);
        }

        [Test]
        public void UiClick_BackButtonsSoundDifferent_AndEveryScenePlaysUiSounds()
        {
            var back = new GameObject(UiSfx.BackButtonName).AddComponent<UnityEngine.UI.Button>();
            var other = new GameObject("Restart").AddComponent<UnityEngine.UI.Button>();
            try
            {
                Assert.AreEqual(SfxId.UiBack, UiSfx.ClickSound(back));
                Assert.AreEqual(SfxId.UiClick, UiSfx.ClickSound(other));
            }
            finally
            {
                Object.DestroyImmediate(back.gameObject);
                Object.DestroyImmediate(other.gameObject);
            }

            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            foreach (var existing in listeners)
                Object.DestroyImmediate(existing);
            var player = AudioBuilder.AddPlayer();
            try
            {
                Assert.IsNotNull(player.Library);
                Assert.IsNotNull(player.GetComponent<UiSfx>(), "Düğme sesleri her sahnede");
                Assert.IsNotNull(Object.FindAnyObjectByType<AudioListener>(), "Kulak yoksa hiçbir ses duyulmaz");
                Assert.IsNull(player.EnsureListener(), "İkinci kulak eklenmez");
            }
            finally
            {
                Object.DestroyImmediate(player.gameObject);
            }
        }

        [Test]
        public void Play_WithoutPlayer_IsSilent()
        {
            Assert.DoesNotThrow(() => SfxPlayer.Play(SfxId.SwordSwing));
            Assert.DoesNotThrow(() => SfxPlayer.Play(SfxId.SwordHit, Vector3.one));
        }
    }
}
