using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class EnemyWanderTests
    {
        [Test]
        public void AfterPause_WalksToPointNearHome_ThenPausesAgain()
        {
            var wander = new EnemyWander(Vector2.zero, 7);
            var position = Vector2.zero;
            var now = EnemyWander.MaxPause;

            var direction = wander.Tick(now, position, (a, b) => true);
            Assert.IsTrue(wander.IsWalking, "Bekleme bitince yürümeli");
            Assert.AreEqual(1f, direction.magnitude, 1e-4f);

            // Hedefe varana kadar yürü.
            for (var i = 0; i < 200 && wander.IsWalking; i++)
            {
                position += direction * 0.05f;
                now += 0.02f;
                direction = wander.Tick(now, position, (a, b) => true);
            }

            Assert.IsFalse(wander.IsWalking, "Varınca durmalı");
            Assert.AreEqual(Vector2.zero, direction);
            Assert.LessOrEqual(position.magnitude, EnemyWander.Radius + EnemyWander.ArriveDistance + 0.05f, "Evinden uzaklaşmamalı");
            Assert.AreEqual(Vector2.zero, wander.Tick(now + 0.1f, position, (a, b) => true), "Varınca biraz beklemeli");
        }

        [Test]
        public void BlockedEverywhere_StaysPut()
        {
            var wander = new EnemyWander(Vector2.zero, 3);
            Assert.AreEqual(Vector2.zero, wander.Tick(EnemyWander.MaxPause, Vector2.zero, (a, b) => false));
            Assert.IsFalse(wander.IsWalking);
        }

        [Test]
        public void Stuck_GivesUpAfterMaxWalk()
        {
            var wander = new EnemyWander(Vector2.zero, 5);
            var now = EnemyWander.MaxPause;
            wander.Tick(now, Vector2.zero, (a, b) => true);
            Assert.IsTrue(wander.IsWalking);

            Assert.AreEqual(Vector2.zero, wander.Tick(now + EnemyWander.MaxWalkSeconds, Vector2.zero, (a, b) => true));
            Assert.IsFalse(wander.IsWalking, "Takılan düşman vazgeçip beklemeli");
        }

        [Test]
        public void Restart_MovesHome()
        {
            var wander = new EnemyWander(Vector2.zero, 1);
            wander.Restart(new Vector2(10f, 4f), 0f);
            Assert.AreEqual(new Vector2(10f, 4f), wander.Home);
            Assert.IsFalse(wander.IsWalking);
        }
    }
}
