using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>SHA-6: dar tünel ağzında düşman, gövdesi duvara takılacaksa düz gitmez, yol bulucuyla girer.</summary>
    public class EnemyCornerTests
    {
        [Test]
        public void WideClear_SeesTheCornerAThinLineMisses()
        {
            var wall = new GameObject("Wall", typeof(BoxCollider2D));
            try
            {
                Physics2D.SyncTransforms();
                var from = new Vector2(-2f, 0.7f);
                var to = new Vector2(2f, 0.7f);
                Assert.IsTrue(LineOfSight.IsClear(from, to), "İnce çizgi duvarın üstünden geçer");
                Assert.IsFalse(LineOfSight.IsWideClear(from, to, 0.3f), "Gövde genişliğiyle köşeye takılır");
                Assert.IsTrue(LineOfSight.IsWideClear(new Vector2(-2f, 1.2f), new Vector2(2f, 1.2f), 0.3f), "Yeterince uzaktan geçer");
            }
            finally
            {
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void NearThePlayer_GoesStraightOnlyWhenTheWayIsClear()
        {
            Assert.IsFalse(EnemyController.ShouldNavigate(0.8f, true), "Yakın ve önü açık: düz gider");
            Assert.IsTrue(EnemyController.ShouldNavigate(0.8f, false), "Yakın ama köşe var: yol bulucu");
            Assert.IsTrue(EnemyController.ShouldNavigate(EnemyController.DirectApproachDistance + 1f, true), "Uzak: yol bulucu");
        }
    }
}
