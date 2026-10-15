using NUnit.Framework;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    public class ExitPortalLockTests
    {
        [Test]
        public void Locked_HidesPortal_ResetUnlocks()
        {
            var go = new GameObject("Exit", typeof(BoxCollider2D));
            var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(go.transform, false);
            var portal = go.AddComponent<ExitPortal>();

            try
            {
                portal.SetLocked(true);
                Assert.IsTrue(portal.IsLocked);
                Assert.IsFalse(sprite.enabled, "Kilitli çıkış görünmemeli");

                portal.ResetPortal();
                Assert.IsFalse(portal.IsLocked, "Yeni bölümde çıkış açık başlamalı");
                Assert.IsTrue(sprite.enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
