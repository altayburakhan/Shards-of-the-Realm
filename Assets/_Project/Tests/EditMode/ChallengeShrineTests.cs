using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ChallengeShrineTests
    {
        [Test]
        public void CursedArena_SealsARing_BiggerWaves_RingFallsWhenDone()
        {
            var go = new GameObject("Shrine", typeof(CircleCollider2D));
            var shrine = go.AddComponent<ChallengeShrine>();
            var spawned = new List<GameObject>();
            shrine.SpawnWave = (count, wave) =>
            {
                var list = new List<GameObject>();
                for (var i = 0; i < count; i++)
                {
                    var enemy = new GameObject($"W{wave}E{i}");
                    enemy.AddComponent<Health>().Configure(10, Faction.Enemy, 0f);
                    list.Add(enemy);
                    spawned.Add(enemy);
                }
                return list;
            };
            try
            {
                shrine.MakeCursed();
                Assert.IsTrue(shrine.Cursed);
                Assert.IsNull(shrine.ArenaWall, "Başlamadan halka yok");
                shrine.Interact(null);
                Assert.IsNotNull(shrine.ArenaWall, "Başlayınca kızıl halka kapanır");
                Assert.IsNotNull(shrine.ArenaWall.GetComponent<EdgeCollider2D>(), "İçinden geçilmez");
                Assert.AreEqual(ChallengeShrine.CursedWaveSizes[0], shrine.Alive, "Dalgalar büyük");

                var now = 0f;
                for (var wave = 0; wave < ChallengeShrine.CursedWaveSizes.Length; wave++)
                {
                    foreach (var enemy in spawned)
                        enemy.GetComponent<Health>().TakeDamage(new DamageInfo(100, Vector2.right));
                    shrine.Tick(now);
                    now += ChallengeShrine.WaveDelay + 0.01f;
                    shrine.Tick(now);
                }
                Assert.AreEqual(ChallengeShrine.Phase.Done, shrine.Current);
                Assert.IsNull(shrine.ArenaWall, "Bitince halka kalkar");
            }
            finally
            {
                foreach (var enemy in spawned)
                    Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Waves_StartOnInteract_NextAfterClearAndDelay_CompletesAfterLast()
        {
            var go = new GameObject("Shrine", typeof(CircleCollider2D));
            var shrine = go.AddComponent<ChallengeShrine>();
            var spawned = new List<GameObject>();
            shrine.SpawnWave = (count, wave) =>
            {
                var list = new List<GameObject>();
                for (var i = 0; i < count; i++)
                {
                    var enemy = new GameObject($"W{wave}E{i}");
                    enemy.AddComponent<Health>().Configure(10, Faction.Enemy, 0f);
                    list.Add(enemy);
                    spawned.Add(enemy);
                }
                return list;
            };
            var completed = 0;
            shrine.Completed += _ => completed++;
            try
            {
                shrine.Interact(null);
                Assert.AreEqual(ChallengeShrine.Phase.Running, shrine.Current);
                Assert.AreEqual(0, shrine.Wave);
                Assert.AreEqual(ChallengeShrine.WaveSizes[0], shrine.Alive);
                Assert.IsFalse(shrine.CanInteract, "Sürerken yeniden başlatılmaz");

                var now = 0f;
                for (var wave = 0; wave < ChallengeShrine.WaveSizes.Length; wave++)
                {
                    shrine.Tick(now);
                    Assert.AreEqual(wave, shrine.Wave, "Düşman yaşarken dalga ilerlemez");
                    foreach (var enemy in spawned)
                        enemy.GetComponent<Health>().TakeDamage(new DamageInfo(100, Vector2.right));
                    shrine.Tick(now);
                    shrine.Tick(now + ChallengeShrine.WaveDelay * 0.5f);
                    Assert.AreEqual(wave, shrine.Wave, "Bekleme bitmeden sıradaki gelmez");
                    now += ChallengeShrine.WaveDelay + 0.01f;
                    shrine.Tick(now);
                }
                Assert.AreEqual(ChallengeShrine.Phase.Done, shrine.Current);
                Assert.AreEqual(1, completed, "Üç dalga bitince ödül");
                Assert.AreEqual(3 + 4 + 5, spawned.Count);
            }
            finally
            {
                foreach (var enemy in spawned)
                    Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(go);
            }
        }
    }
}
